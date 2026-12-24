using UnityEngine;

namespace ParelVR.ItemSDK
{
    /// <summary>
    /// The size a portal frame is modelled at, and the space it may fill. Portals in ParelVR are sized for the player
    /// who drops them (the opening is twice their height across, 3.15 m to 7.8 m), so a frame is modelled once at the
    /// reference size below and the game scales it evenly to each portal. These numbers are the game's own gate.
    /// <para>Model in metres. Origin: on the floor, under the middle of the opening. The opening is a circle in the
    /// X/Y plane (X right, Y up); players walk through it along Z.</para>
    /// </summary>
    public static class ParelPortalFrameSpec
    {
        /// <summary>The reference player's height (m). Their portal's opening is twice this across.</summary>
        public const float ReferencePlayerHeight = 1.75f;

        /// <summary>The opening's radius at the reference size (m): 3.50 m across.</summary>
        public const float OpeningRadius = ReferencePlayerHeight;

        /// <summary>How high the middle of the opening is above the floor (m). The game's gate rests on its housing.</summary>
        public const float CentreHeight = OpeningRadius * 1.32f - 0.01f;

        /// <summary>Nothing may come closer to the middle than this (m): the doorway players walk through and see through.</summary>
        public const float ClearRadius = OpeningRadius * 0.975f;

        /// <summary>The built-in ring: its band from the opening out to the housing's edge (m), and its clamps' reach.</summary>
        public const float RingInner = OpeningRadius * 1.1f, RingOuter = OpeningRadius * 1.32f, ClampReach = OpeningRadius * 1.44f;

        /// <summary>The frame must fit inside this radius round the middle (m).</summary>
        public const float MaxRadius = OpeningRadius * 1.6f;

        /// <summary>The frame may reach this far in front of and behind the opening (m).</summary>
        public const float MaxHalfDepth = 0.4f;

        /// <summary>How far below the floor the frame may reach (m): it rests on the floor, it may sink a little into it.</summary>
        public const float MaxSink = 0.02f;

        /// <summary>The world card hangs from the top of the frame, at about this height (m) unless the frame names a Sign Anchor.</summary>
        public static float SignHeight => CentreHeight + ClampReach;

        /// <summary>Triangle budgets (the whole frame): PC, and Quest.</summary>
        public const int MaxTrianglesPc = 40000, MaxTrianglesQuest = 12000;

        /// <summary>The middle of the opening, in the frame's own space.</summary>
        public static Vector3 Centre => new Vector3(0f, CentreHeight, 0f);

        /// <summary>Metres as the templates write them: "2.30 m (230 cm)".</summary>
        public static string Both(float metres) => metres.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " m ("
            + Mathf.RoundToInt(metres * 100f).ToString(System.Globalization.CultureInfo.InvariantCulture) + " cm)";
    }
}
