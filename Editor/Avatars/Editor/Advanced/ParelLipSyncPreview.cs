using System.Collections.Generic;
using ParelVR.AvatarSDK;
using UnityEditor;
using UnityEngine;

namespace ParelVR.SDK.Avatars.Inspectors
{
    internal sealed class ParelLipSyncPreview : EditorWindow
    {
        private const double PaintInterval = 1.0 / 30.0;
        private const float Silent = -80f;
        private static readonly GUIContent VoiceLabel = new GUIContent("Voice", "What the mouth hears: a clip, played on a loop, or your microphone.");
        private static readonly GUIContent ClipLabel = new GUIContent("Clip", "Speech works best. The editor has to read its samples, which Load Type Decompress On Load allows.");
        private static readonly GUIContent DeviceLabel = new GUIContent("Microphone");
        private static readonly GUIContent[] Voices = { new GUIContent("Audio clip"), new GUIContent("Microphone") };

        private ParelAvatarDescriptor _avatar;
        private ParelLipSyncMouth _mouth;
        private ParelPreviewSound _sound;
        private AudioClip _clip;
        private int _voice, _device, _descriptorVersion, _sections;
        private double _heard, _painted;
        private string _problem;
        private ParelSectionEdits _edits;

        public static void Open(ParelAvatarDescriptor avatar)
        {
            var window = GetWindow<ParelLipSyncPreview>(true, "Lip sync preview");
            window.Stop();
            window._avatar = avatar;
            window._problem = null;
        }

        private bool UsesMicrophone => _voice == 1;

        private bool CanPreview => ParelPreviewAvatar.CanCopy(_avatar, false);

        private bool CanStart => UsesMicrophone ? Microphone.devices.Length > 0 : _clip != null;

        private void OnEnable()
        {
            _edits = new ParelSectionEdits(Sections);
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private void OnDisable()
        {
            EditorApplication.update -= Tick;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            Stop();
            _edits.Dispose();
        }

        private void OnGUI()
        {
            if (!CanPreview)
            {
                EditorGUILayout.HelpBox(EditorApplication.isPlayingOrWillChangePlaymode
                    ? "The lip sync preview runs outside Play Mode."
                    : "Open it from the Lip Sync & Face section of an avatar in a scene.", MessageType.Info);
                return;
            }
            using (new EditorGUI.DisabledScope(_mouth != null))
            {
                _voice = EditorGUILayout.Popup(VoiceLabel, _voice, Voices);
                if (!UsesMicrophone) _clip = (AudioClip)EditorGUILayout.ObjectField(ClipLabel, _clip, typeof(AudioClip), false);
                else if (Microphone.devices.Length > 0) _device = EditorGUILayout.Popup(DeviceLabel, Mathf.Min(_device, Microphone.devices.Length - 1), Microphone.devices);
                else EditorGUILayout.HelpBox("No microphone is connected.", MessageType.Info);
            }
            using (new EditorGUI.DisabledScope(_mouth == null && !CanStart))
            {
                if (GUILayout.Button(_mouth != null ? "Stop" : UsesMicrophone ? "Listen in the Scene view" : "Play in the Scene view"))
                {
                    if (_mouth != null) Stop();
                    else Begin();
                }
            }
            if (_problem != null) EditorGUILayout.HelpBox(_problem, MessageType.Warning);
            if (_mouth != null) Meters();
        }

        private void Meters()
        {
            ParelAvatarLipSync section = _mouth.Section;
            float decibels = _mouth.Volume > 0f ? Mathf.Max(Silent, 20f * Mathf.Log10(_mouth.Volume)) : Silent;
            float quietest = section.QuietestVolume * 20f, loudest = section.LoudestVolume * 20f;
            EditorGUILayout.Space();
            Bar($"Voice  {decibels:0} dB", Mathf.InverseLerp(quietest, loudest, decibels));
            EditorGUILayout.LabelField($"The mouth moves from {quietest:0} to {loudest:0} dB.", EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.Space();
            for (int s = 0; s < ParelAvatarLipSync.SoundCount; s++)
            {
                Bar($"{(ParelAvatarLipSync.Sound)s}  {_mouth.SoundLevels[s] * 100f:0}%", _mouth.SoundLevels[s]);
            }
            if (_mouth.MovesJaw) Bar($"Jaw  {_mouth.JawOpening * 100f:0}%", _mouth.JawOpening);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Moves", _mouth.Moves, EditorStyles.wordWrappedLabel);
            _edits.Draw();
        }

        private static void Bar(string text, float fill) => EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(), Mathf.Clamp01(fill), text);

        private void Begin()
        {
            if (!CanPreview || !CanStart) return;
            _mouth = ParelLipSyncMouth.Start(_avatar, out _problem);
            if (_mouth == null) return;
            double now = EditorApplication.timeSinceStartup;
            _sound = UsesMicrophone
                ? ParelPreviewSound.FromMicrophone(Microphone.devices[Mathf.Min(_device, Microphone.devices.Length - 1)], out _problem)
                : ParelPreviewSound.FromClip(_clip, now, out _problem);
            if (_sound == null)
            {
                Stop();
                return;
            }
            _descriptorVersion = EditorUtility.GetDirtyCount(_avatar);
            _sections = ParelPreviewAvatar.SectionsVersion(_avatar);
            _heard = now;
            _edits.Remember();
        }

        private void Stop()
        {
            _sound?.Dispose();
            _sound = null;
            _mouth?.Dispose();
            _mouth = null;
            SceneView.RepaintAll();
        }

        private void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingEditMode) Stop();
        }

        private void Tick()
        {
            if (_mouth == null) return;
            if (!CanPreview || !Follow())
            {
                Stop();
                Repaint();
                return;
            }
            _edits.Check(this);
            double now = EditorApplication.timeSinceStartup;
            int count = _sound.Take(now, out float[] samples);
            _mouth.Hear(samples, count, (float)(now - _heard));
            _heard = now;
            SceneView.RepaintAll();
            if (now - _painted < PaintInterval) return;
            _painted = now;
            Repaint();
        }

        private IEnumerable<ParelAvatarSection> Sections()
        {
            yield return ParelAdvancedAvatarDescriptor.For<ParelAvatarLipSync>(_avatar);
        }

        private bool Follow()
        {
            int descriptor = EditorUtility.GetDirtyCount(_avatar);
            int sections = ParelPreviewAvatar.SectionsVersion(_avatar);
            if (descriptor == _descriptorVersion && sections == _sections) return true;
            _sections = sections;
            if (descriptor == _descriptorVersion)
            {
                _problem = _mouth.Rebuild();
                return _problem == null;
            }
            _descriptorVersion = descriptor;
            _mouth.Dispose();
            _mouth = ParelLipSyncMouth.Start(_avatar, out _problem);
            return _mouth != null;
        }
    }
}
