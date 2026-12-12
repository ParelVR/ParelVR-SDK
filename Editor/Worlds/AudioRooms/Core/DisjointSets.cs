namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Union-find over 0..count-1 with path halving.</summary>
    internal sealed class DisjointSets
    {
        readonly int[] parent;

        internal DisjointSets(int count)
        {
            parent = new int[count];
            for (int i = 0; i < count; i++) parent[i] = i;
        }

        internal int Find(int i)
        {
            while (parent[i] != i)
            {
                parent[i] = parent[parent[i]];
                i = parent[i];
            }
            return i;
        }

        internal bool IsRoot(int i) => parent[i] == i;

        /// <summary>Hangs one root under another chosen root.</summary>
        internal void Attach(int root, int under) => parent[root] = under;

        internal void Union(int a, int b)
        {
            a = Find(a);
            b = Find(b);
            if (a < b) parent[b] = a;
            else if (b < a) parent[a] = b;
        }
    }
}
