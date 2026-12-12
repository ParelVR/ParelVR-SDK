using ParelVR.WorldSDK;
using UnityEditor;
using UnityEngine;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// Play mode: every sound heard by Rooms, with the straight line through the walls and the way round through the
    /// openings, each coloured by how loud it arrives (middle pitches), and how much of its room echo reaches the listener.
    /// </summary>
    internal static class AudioRoomsDebugSounds
    {
        internal static void Draw(ParelAudioRoomsData data)
        {
            Transform ear = ParelRaycastAudioEngine.Ear();
            if (ear == null) return;
            Vector3 e = ear.position;
            foreach (ParelRaycastAudioVoice v in ParelRaycastAudioEngine.AllVoices)
            {
                if (v == null || v.Source == null || v.Owner == null || !v.Source.isPlaying) continue;
                if (v.Owner.hearing != ParelRaycastAudio.Hearing.Rooms) continue;
                Vector3 at = v.Source.transform.position;
                if (!data.Contains(at)) continue;
                DrawVoice(v, e, at);
            }
        }

        private static void DrawVoice(ParelRaycastAudioVoice v, Vector3 ear, Vector3 at)
        {
            float through = v.RawDirect[1];
            Handles.color = AudioRoomsDebugColours.Level(through);
            Handles.DrawDottedLine(ear, at, 3f);
            string text = $"{v.Source.name}  straight {Db(through)}";
            if (v.HasPath)
            {
                Handles.color = AudioRoomsDebugColours.Level(v.RawPath[1]);
                Handles.DrawAAPolyLine(3f, ear, v.PathPoint, at);
                text += $"  round {Db(v.RawPath[1])} (+{v.PathExtra:0.0} m)";
            }

            if (v.EchoSet) text += $"  echo {Db(v.RawEcho[1])}";

            Handles.Label(at + Vector3.up * 0.3f, text, EditorStyles.whiteMiniLabel);
        }

        private static string Db(float gain) => gain <= 0.0011f ? "silent" : $"{ParelRaycastAudioVoice.ToDb(gain):0} dB";
    }
}
