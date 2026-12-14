using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.WorldSDK
{
    /// <summary>A wall a muffling ray met: where, and how much of the middle pitches it lets through (0..1).</summary>
    public readonly struct ParelAudioWall
    {
        public readonly Collider Collider;
        public readonly Vector3 Point;
        public readonly float Through;

        internal ParelAudioWall(Collider collider, Vector3 point, float through)
        {
            Collider = collider;
            Point = point;
            Through = through;
        }

        public float LossDb => -ParelRaycastAudioVoice.ToDb(Through);
    }

    /// <summary>
    /// Read-only 3D Audio for debug tools in the game and the editor: the sounds being heard, what their hearing found,
    /// and the Rooms around the listener.
    /// </summary>
    public static class ParelAudioDebug
    {
        private static ParelAudioRoomsBake _bake;

        public static Transform Listener => ParelRaycastAudioEngine.Ear();

        public static void Sounds(List<ParelHeardSound> into)
        {
            into.Clear();
            foreach (ParelRaycastAudioVoice v in ParelRaycastAudioEngine.AllVoices)
                if (v != null && v.Source != null && v.Owner != null) into.Add(new ParelHeardSound(v));
        }

        public static bool TryHeard(AudioSource source, out ParelHeardSound sound)
        {
            sound = default;
            if (source == null || !ParelRaycastAudioEngine.BySource.TryGetValue(source, out ParelRaycastAudioVoice v)) return false;
            if (v == null || v.Owner == null) return false;
            sound = new ParelHeardSound(v);
            return true;
        }

        /// <summary>The Rooms bake hearing uses now, else the first one in the open scenes.</summary>
        public static ParelAudioRoomsBake RoomsBake
        {
            get
            {
                ParelAudioRoomsHearing rooms = ParelRaycastAudioEngine.Rooms;
                if (rooms != null && rooms.Bake != null) return rooms.Bake;
                if (_bake == null || !_bake.gameObject.activeInHierarchy) _bake = Object.FindAnyObjectByType<ParelAudioRoomsBake>();
                return _bake;
            }
        }

        /// <summary>The room the listener is in, while hearing uses <paramref name="data"/>; -1 otherwise.</summary>
        public static int ListenerRoom(ParelAudioRoomsData data)
        {
            ParelAudioRoomsHearing rooms = ParelRaycastAudioEngine.Rooms;
            return rooms != null && rooms.Data == data ? rooms.ListenerZone : -1;
        }

        public static float DoorOpen(ParelAudioRoomsBake bake, ParelAudioRoomsData.Opening o) => ParelAudioRoomsEnergy.Open(bake, o);

        public static string RoomLabel(int i, ParelAudioRoomsData.Zone z) => z.outdoors
            ? $"Room {i}  outdoors"
            : $"Room {i}  {z.volume:0} m3  echo {z.decaySeconds.mid:0.0} s{(z.enclosure > 0f ? $"  closed {z.enclosure * 100f:0}%" : "")}  soaks {z.absorptionArea.mid / Mathf.Max(z.surface, 0.01f):0.00}";

        public static string OpeningLabel(ParelAudioRoomsBake bake, ParelAudioRoomsData.Opening o)
        {
            float open = DoorOpen(bake, o);
            string what = o.door >= 0 ? $"door {open * 100f:0}% open" : "opening";
            return $"{what}  {o.area:0.0} m2  passes {ParelAudioRoomsEnergy.Passing(bake, o, 1):0.00} m2";
        }

        public static string WallLabel(ParelAudioRoomsData.Wall w) =>
            $"wall {w.area:0} m2  {ParelAudioRoomsColours.LossDb(w.transmission.mid):0} dB";

        public static string Db(float gain) => gain <= 0.0011f ? "silent" : $"{ParelRaycastAudioVoice.ToDb(gain):0} dB";
    }
}
