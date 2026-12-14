using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.WorldSDK
{
    /// <summary>One sound 3D Audio hears and what its hearing found last, read-only. Gains are for the middle pitches (0..1).</summary>
    public readonly struct ParelHeardSound
    {
        /// <summary>The most points <see cref="RayTargets"/> fills.</summary>
        public const int MostTargets = 8;

        private readonly ParelRaycastAudioVoice _v;

        internal ParelHeardSound(ParelRaycastAudioVoice v) => _v = v;

        public AudioSource Source => _v.Source;
        public ParelRaycastAudio Owner => _v.Owner;
        public ParelRaycastAudio.Hearing Hearing => _v.Owner.hearing;
        public float Radius => _v.Radius;
        public float Muffled => _v.Occlusion;
        public float Straight => _v.RawDirect[1];
        public bool GoesRound => _v.HasPath;
        public float Round => _v.RawPath[1];
        public float RoundExtra => _v.PathExtra;
        public bool HasEcho => _v.EchoSet;
        public float Echo => _v.RawEcho[1];
        public int Reflections => _v.ReflectionCount;
        public Vector3 ReflectionDirection(int i) => _v.ReflectionDir[i];
        public float ReflectionExtra(int i) => _v.ReflectionExtra[i];
        public float ReflectionGain(int i) => _v.ReflectionGain[i];

        /// <summary>The corners of the way round, from the ear's side; the sound comes after the last.</summary>
        public int Corners(Vector3[] into)
        {
            if (!_v.HasPath || into.Length == 0) return 0;
            into[0] = _v.PathPoint;
            if (Hearing == ParelRaycastAudio.Hearing.Rooms || _v.PathBends != 2 || into.Length < 2) return 1;
            into[1] = _v.PathPoint2;
            return 2;
        }

        /// <summary>
        /// The points its muffling rays go to, <see cref="MostTargets"/> at most; 0 when nothing can stand between,
        /// it does not muffle through walls, or Rooms hears it.
        /// </summary>
        public int RayTargets(Vector3 ear, Vector3[] into)
        {
            if (Hearing == ParelRaycastAudio.Hearing.Rooms || !_v.Owner.muffleThroughWalls || into.Length < MostTargets) return 0;
            return Mathf.Min(_v.Owner.RayTargets(_v, ear, into), MostTargets);
        }

        /// <summary>The walls on the muffling ray from the ear to one of its targets, as hearing meets them.</summary>
        public void Walls(Vector3 ear, Vector3 target, List<ParelAudioWall> into)
        {
            into.Clear();
            ParelRaycastAudioEngine.Transmit(ear, target, _v, _v.Owner, _v.Owner.occluders.value, out _, out _, out _, into);
        }

        public string Describe()
        {
            string text = $"{_v.Source.name}  straight {ParelAudioDebug.Db(Straight)}";
            if (GoesRound) text += $"  round {ParelAudioDebug.Db(Round)} (+{RoundExtra:0.0} m)";
            if (HasEcho) text += $"  echo {ParelAudioDebug.Db(Echo)}";
            return text;
        }
    }
}
