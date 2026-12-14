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
        private static readonly Vector3[] Corners = new Vector3[2];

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
                DrawVoice(new ParelHeardSound(v), e, at);
            }
        }

        private static void DrawVoice(ParelHeardSound s, Vector3 ear, Vector3 at)
        {
            Handles.color = ParelAudioRoomsColours.Level(s.Straight);
            Handles.DrawDottedLine(ear, at, 3f);
            if (s.Corners(Corners) > 0)
            {
                Handles.color = ParelAudioRoomsColours.Level(s.Round);
                Handles.DrawAAPolyLine(3f, ear, Corners[0], at);
            }

            Handles.Label(at + Vector3.up * 0.3f, s.Describe(), EditorStyles.whiteMiniLabel);
        }
    }
}
