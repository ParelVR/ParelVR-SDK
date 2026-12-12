using ParelVR.WorldSDK;
using UnityEngine;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    internal enum AudioRoomsColourBy
    {
        Type,
        EchoTime,
        Size,
        Absorption,
        WallLoss,
        DoorState
    }

    /// <summary>The debugger's colours: fixed ones per kind, and one ramp (low to high) for every measured value.</summary>
    internal static class AudioRoomsDebugColours
    {
        internal static readonly Color Room = new Color(1f, 0.72f, 0.3f);
        internal static readonly Color Outdoors = new Color(0.45f, 0.78f, 1f);
        internal static readonly Color Opening = new Color(0.35f, 0.95f, 0.55f);
        internal static readonly Color Door = new Color(1f, 0.5f, 0.25f);
        internal static readonly Color Wall = new Color(0.85f, 0.85f, 0.9f);
        internal static readonly Color Neutral = new Color(0.6f, 0.6f, 0.65f);

        private static readonly Color[] Stops =
        {
            new Color(0.27f, 0.00f, 0.33f),
            new Color(0.23f, 0.32f, 0.55f),
            new Color(0.13f, 0.57f, 0.55f),
            new Color(0.37f, 0.79f, 0.38f),
            new Color(0.99f, 0.91f, 0.14f)
        };

        internal static Color Ramp(float t)
        {
            float x = Mathf.Clamp01(t) * (Stops.Length - 1);
            int i = Mathf.Min(Stops.Length - 2, (int)x);
            return Color.Lerp(Stops[i], Stops[i + 1], x - i);
        }

        /// <summary>What the ramp's two ends mean in this mode, for the legend; null for the Type and per-kind modes.</summary>
        internal static string[] RampEnds(AudioRoomsColourBy by)
        {
            switch (by)
            {
                case AudioRoomsColourBy.EchoTime: return new[] { "dry (0 s)", "long echo (3 s)" };
                case AudioRoomsColourBy.Size: return new[] { "10 m3", "10,000 m3" };
                case AudioRoomsColourBy.Absorption: return new[] { "hard (rings)", "soft (dead)" };
                case AudioRoomsColourBy.WallLoss: return new[] { "thin (0 dB)", "thick (60 dB)" };
                case AudioRoomsColourBy.DoorState: return new[] { "closed", "open" };
                default: return null;
            }
        }

        internal static Color ZoneColour(AudioRoomsColourBy by, ParelAudioRoomsData.Zone z)
        {
            if (z.outdoors) return Outdoors;
            switch (by)
            {
                case AudioRoomsColourBy.EchoTime: return Ramp(z.decaySeconds.mid / 3f);
                case AudioRoomsColourBy.Size: return Ramp((Mathf.Log10(Mathf.Max(z.volume, 1f)) - 1f) / 3f);
                case AudioRoomsColourBy.Absorption: return Ramp(z.absorptionArea.mid / Mathf.Max(z.surface, 0.01f));
                case AudioRoomsColourBy.Type: return Room;
                default: return Neutral;
            }
        }

        internal static Color OpeningColour(AudioRoomsColourBy by, ParelAudioRoomsData.Opening o, float open)
        {
            if (by == AudioRoomsColourBy.DoorState) return Ramp(open);
            return o.door >= 0 ? Door : Opening;
        }

        internal static Color WallColour(AudioRoomsColourBy by, ParelAudioRoomsData.Wall w) =>
            by == AudioRoomsColourBy.WallLoss ? Ramp(LossDb(w.transmission.mid) / 60f) : Wall;

        internal static float LossDb(float energyShare) => -ParelRaycastAudioVoice.ToDb(Mathf.Sqrt(energyShare));

        /// <summary>A sound's level after the rooms, -60 dB (dark) to 0 dB (bright).</summary>
        internal static Color Level(float gain) => Ramp(1f + ParelRaycastAudioVoice.ToDb(gain) / 60f);
    }
}
