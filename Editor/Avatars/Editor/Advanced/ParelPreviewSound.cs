using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ParelVR.SDK.Avatars.Inspectors
{
    internal sealed class ParelPreviewSound : IDisposable
    {
        private static readonly Type ClipPlayer = typeof(Editor).Assembly.GetType("UnityEditor.AudioUtil");

        private readonly AudioClip _source;
        private readonly string _device;
        private readonly float[] _voice;
        private readonly int _rate = AudioSettings.outputSampleRate;
        private float[] _read = Array.Empty<float>();
        private float[] _taken = Array.Empty<float>();
        private int _position;
        private double _clock;

        private ParelPreviewSound(AudioClip source, string device, float[] voice)
        {
            _source = source;
            _device = device;
            _voice = voice;
        }

        public static ParelPreviewSound FromClip(AudioClip clip, double now, out string problem)
        {
            problem = null;
            if (clip.loadState != AudioDataLoadState.Loaded) clip.LoadAudioData();
            float[] voice = FirstChannel(clip);
            if (voice == null)
            {
                problem = $"The editor hears {clip.name} as silence: set its Load Type to Decompress On Load, or pick another clip.";
                return null;
            }
            AudioClip aloud = AudioClip.Create(clip.name, voice.Length, 1, clip.frequency, false);
            aloud.hideFlags = HideFlags.HideAndDontSave;
            aloud.SetData(voice, 0);
            PlayAloud("PlayPreviewClip", aloud, 0, true);
            return new ParelPreviewSound(aloud, null, voice) { _clock = now };
        }

        public static ParelPreviewSound FromMicrophone(string device, out string problem)
        {
            problem = null;
            Microphone.GetDeviceCaps(device, out int lowest, out int highest);
            int rate = highest > 0 ? Mathf.Clamp(AudioSettings.outputSampleRate, lowest, highest) : AudioSettings.outputSampleRate;
            AudioClip recording = Microphone.Start(device, true, 1, rate);
            if (recording != null) return new ParelPreviewSound(recording, device, null) { _position = Microphone.GetPosition(device) };
            problem = $"{device} would not start recording.";
            return null;
        }

        public int Take(double now, out float[] samples)
        {
            samples = _taken;
            int fresh = _device == null ? ClipFrames(now) : (Microphone.GetPosition(_device) - _position + _source.samples) % _source.samples;
            if (fresh <= 0) return 0;
            if (_voice != null) Replay(fresh);
            else Record(fresh);
            _position = (_position + fresh) % _source.samples;
            int count = (int)((long)fresh * _rate / _source.frequency);
            Fit(ref _taken, count);
            Resample(_read.AsSpan(0, fresh), _taken.AsSpan(0, count), (double)_source.frequency / _rate);
            samples = _taken;
            return count;
        }

        public void Dispose()
        {
            if (_device == null) PlayAloud("StopAllPreviewClips");
            else Microphone.End(_device);
            Object.DestroyImmediate(_source);
        }

        private void Replay(int fresh)
        {
            Fit(ref _read, fresh);
            int first = Math.Min(fresh, _voice.Length - _position);
            Array.Copy(_voice, _position, _read, 0, first);
            Array.Copy(_voice, 0, _read, first, fresh - first);
        }

        private void Record(int fresh)
        {
            int channels = _source.channels;
            Fit(ref _read, fresh * channels);
            _source.GetData(_read.AsSpan(0, fresh * channels), _position);
            for (int i = 0; i < fresh; i++) _read[i] = _read[i * channels];
        }

        private int ClipFrames(double now)
        {
            int frames = Math.Min((int)((now - _clock) * _source.frequency), _source.samples);
            _clock += (double)frames / _source.frequency;
            return frames;
        }

        private static float[] FirstChannel(AudioClip clip)
        {
            int channels = clip.channels, step = Math.Max(clip.frequency, 1);
            var voice = new float[clip.samples];
            var chunk = new float[step * channels];
            bool heard = false;
            for (int at = 0; at < clip.samples; at += step)
            {
                int frames = Math.Min(step, clip.samples - at);
                if (!clip.GetData(chunk.AsSpan(0, frames * channels), at)) return null;
                for (int i = 0; i < frames; i++)
                {
                    voice[at + i] = chunk[i * channels];
                    heard |= voice[at + i] != 0f;
                }
            }
            return heard ? voice : null;
        }

        private static void Resample(ReadOnlySpan<float> source, Span<float> into, double step)
        {
            for (int i = 0; i < into.Length; i++)
            {
                double at = i * step;
                int a = Math.Min((int)at, source.Length - 1);
                int b = Math.Min(a + 1, source.Length - 1);
                into[i] = source[a] + (source[b] - source[a]) * (float)(at - a);
            }
        }

        private static void Fit(ref float[] buffer, int length)
        {
            if (buffer.Length < length) buffer = new float[Mathf.NextPowerOfTwo(length)];
        }

        private static void PlayAloud(string method, params object[] arguments) =>
            ClipPlayer?.GetMethod(method, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.Invoke(null, arguments);
    }
}
