using System;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Binary min-heap of values keyed by float priority; ties pop in a repeatable order.</summary>
    internal sealed class MinHeap<T> where T : struct
    {
        float[] keys = new float[64];
        T[] values = new T[64];
        int count;

        internal int Count => count;

        internal void Clear() => count = 0;

        internal void Push(float key, T value)
        {
            if (count == keys.Length)
            {
                Array.Resize(ref keys, count * 2);
                Array.Resize(ref values, count * 2);
            }
            int i = count++;
            while (i > 0)
            {
                int parent = (i - 1) >> 1;
                if (keys[parent] <= key) break;
                keys[i] = keys[parent];
                values[i] = values[parent];
                i = parent;
            }
            keys[i] = key;
            values[i] = value;
        }

        internal bool TryPop(out float key, out T value)
        {
            if (count == 0)
            {
                key = 0;
                value = default;
                return false;
            }
            key = keys[0];
            value = values[0];
            count--;
            if (count > 0) SiftDown(keys[count], values[count]);
            return true;
        }

        void SiftDown(float key, T value)
        {
            int i = 0;
            while (true)
            {
                int child = 2 * i + 1;
                if (child >= count) break;
                if (child + 1 < count && keys[child + 1] < keys[child]) child++;
                if (keys[child] >= key) break;
                keys[i] = keys[child];
                values[i] = values[child];
                i = child;
            }
            keys[i] = key;
            values[i] = value;
        }
    }
}
