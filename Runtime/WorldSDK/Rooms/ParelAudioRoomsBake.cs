using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.WorldSDK
{
    /// <summary>
    /// Holds a scene's 3D Audio Rooms data and its doors. The build adds and fills it; it is not added by hand.
    /// </summary>
    [AddComponentMenu("")]
    [DisallowMultipleComponent]
    public sealed class ParelAudioRoomsBake : MonoBehaviour
    {
        public ParelAudioRoomsData data;
        public ParelAudioOpening[] doors = new ParelAudioOpening[0];

        private static readonly List<ParelAudioRoomsBake> Loaded = new List<ParelAudioRoomsBake>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Loaded.Clear();

        private void OnEnable()
        {
            if (!Loaded.Contains(this)) Loaded.Add(this);
        }

        private void OnDisable() => Loaded.Remove(this);

        /// <summary>The loaded rooms that hold <paramref name="p"/>, or null.</summary>
        internal static ParelAudioRoomsBake Around(Vector3 p)
        {
            for (int i = 0; i < Loaded.Count; i++)
            {
                ParelAudioRoomsBake bake = Loaded[i];
                if (bake != null && bake.data != null && bake.data.Contains(p)) return bake;
            }

            return null;
        }

        internal float DoorOpen(int door) =>
            door >= 0 && door < doors.Length && doors[door] != null && doors[door].isActiveAndEnabled ? doors[door].Open : 1f;
    }
}
