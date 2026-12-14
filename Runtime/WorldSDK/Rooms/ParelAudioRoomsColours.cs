using UnityEngine;

namespace ParelVR.WorldSDK
{
    public enum ParelAudioRoomsColourBy
    {
        Type,
        EchoTime,
        Size,
        Absorption,
        WallLoss,
        DoorState
    }

    /// <summary>The 3D Audio Rooms debug views' colours: fixed ones per kind, and one ramp (low to high) for every measured value.</summary>
    public static class ParelAudioRoomsColours
    {
        public static readonly Color Room = new Color(1f, 0.72f, 0.3f);
        public static readonly Color Outdoors = new Color(0.45f, 0.78f, 1f);
        public static readonly Color Opening = new Color(0.35f, 0.95f, 0.55f);
        public static readonly Color Door = new Color(1f, 0.5f, 0.25f);
        public static readonly Color Wall = new Color(0.85f, 0.85f, 0.9f);
        public static readonly Color Neutral = new Color(0.6f, 0.6f, 0.65f);

        private static readonly Color[] Stops =
        {
            new Color(0.27f, 0.00f, 0.33f),
            new Color(0.23f, 0.32f, 0.55f),
            new Color(0.13f, 0.57f, 0.55f),
            new Color(0.37f, 0.79f, 0.38f),
            new Color(0.99f, 0.91f, 0.14f)
        };

        public static Color Ramp(float t)
        {
            float x = Mathf.Clamp01(t) * (Stops.Length - 1);
            int i = Mathf.Min(Stops.Length - 2, (int)x);
            return Color.Lerp(Stops[i], Stops[i + 1], x - i);
        }

        /// <summary>What the ramp's two ends mean in this mode, for the legend; null for the Type and per-kind modes.</summary>
        public static string[] RampEnds(ParelAudioRoomsColourBy by)
        {
            switch (by)
            {
                case ParelAudioRoomsColourBy.EchoTime: return new[] { "dry (0 s)", "long echo (3 s)" };
                case ParelAudioRoomsColourBy.Size: return new[] { "10 m3", "10,000 m3" };
                case ParelAudioRoomsColourBy.Absorption: return new[] { "hard (rings)", "soft (dead)" };
                case ParelAudioRoomsColourBy.WallLoss: return new[] { "thin (0 dB)", "thick (60 dB)" };
                case ParelAudioRoomsColourBy.DoorState: return new[] { "closed", "open" };
                default: return null;
            }
        }

        public static Color ZoneColour(ParelAudioRoomsColourBy by, ParelAudioRoomsData.Zone z)
        {
            if (z.outdoors) return Outdoors;
            switch (by)
            {
                case ParelAudioRoomsColourBy.EchoTime: return Ramp(z.decaySeconds.mid / 3f);
                case ParelAudioRoomsColourBy.Size: return Ramp((Mathf.Log10(Mathf.Max(z.volume, 1f)) - 1f) / 3f);
                case ParelAudioRoomsColourBy.Absorption: return Ramp(z.absorptionArea.mid / Mathf.Max(z.surface, 0.01f));
                case ParelAudioRoomsColourBy.Type: return Room;
                default: return Neutral;
            }
        }

        public static Color OpeningColour(ParelAudioRoomsColourBy by, ParelAudioRoomsData.Opening o, float open)
        {
            if (by == ParelAudioRoomsColourBy.DoorState) return Ramp(open);
            return o.door >= 0 ? Door : Opening;
        }

        public static Color WallColour(ParelAudioRoomsColourBy by, ParelAudioRoomsData.Wall w) =>
            by == ParelAudioRoomsColourBy.WallLoss ? Ramp(LossDb(w.transmission.mid) / 60f) : Wall;

        public static float LossDb(float energyShare) => -ParelRaycastAudioVoice.ToDb(Mathf.Sqrt(energyShare));

        /// <summary>A sound's level after the rooms, -60 dB (dark) to 0 dB (bright).</summary>
        public static Color Level(float gain) => Ramp(1f + ParelRaycastAudioVoice.ToDb(gain) / 60f);
    }
}
