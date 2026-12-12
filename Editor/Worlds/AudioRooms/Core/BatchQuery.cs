using System;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Calls a geometry callback over many items in large batches.</summary>
    internal static class BatchQuery
    {
        internal const int Size = 1 << 16;

        internal static bool[] Run<T>(Func<T[], bool[]> query, int count, Func<int, T> item)
        {
            var result = new bool[count];
            for (int from = 0; from < count; from += Size)
            {
                var batch = new T[Math.Min(Size, count - from)];
                for (int k = 0; k < batch.Length; k++) batch[k] = item(from + k);
                bool[] answer = query(batch);
                if (answer == null || answer.Length != batch.Length)
                    throw new InvalidOperationException("A geometry callback must return one result per item.");
                Array.Copy(answer, 0, result, from, answer.Length);
            }
            return result;
        }
    }
}
