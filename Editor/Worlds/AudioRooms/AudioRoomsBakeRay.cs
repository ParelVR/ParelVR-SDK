using UnityEngine;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>One sound ray of the bake: where it is, where it goes, its energy per band, whose it is.</summary>
    internal struct BakeRay
    {
        public Vector3 from, dir;
        public float e0, e1, e2;
        public float travelled;
        public int bounces, owner;
        public uint random;
        public bool alive;

        public float NextRandom()
        {
            random ^= random << 13;
            random ^= random >> 17;
            random ^= random << 5;
            return (random >> 8) * (1f / 16777216f);
        }

        public Vector3 RandomDirection()
        {
            float z = NextRandom() * 2f - 1f, a = NextRandom() * Mathf.PI * 2f;
            float r = Mathf.Sqrt(Mathf.Max(0f, 1f - z * z));
            return new Vector3(r * Mathf.Cos(a), r * Mathf.Sin(a), z);
        }

        public static BakeRay Start(Vector3 from, int owner, int index)
        {
            var ray = new BakeRay { from = from, e0 = 1f, e1 = 1f, e2 = 1f, owner = owner, alive = true, random = (uint)index * 2654435761u + 0x9E3779B9u };
            if (ray.random == 0) ray.random = 1;
            ray.dir = ray.RandomDirection();
            return ray;
        }

        public float Energy(int band) => band == 0 ? e0 : band == 1 ? e1 : e2;

        public void Scale(float k0, float k1, float k2)
        {
            e0 *= k0;
            e1 *= k1;
            e2 *= k2;
        }
    }
}
