using System;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Dinic max-flow with integer capacities and an iterative blocking-flow search. Reusable after <see cref="Reset"/>.</summary>
    internal sealed class MaxFlow
    {
        internal const long Infinite = long.MaxValue / 4;

        int nodes, edges;
        int[] head = new int[16], level = new int[16], iter = new int[16], queue = new int[16], path = new int[16];
        int[] to = new int[16], next = new int[16];
        long[] cap = new long[16];

        /// <summary>After <see cref="Run"/>: the total flow, which is the capacity of a min-cut.</summary>
        internal long Flow { get; private set; }

        internal void Reset(int nodeCount)
        {
            nodes = nodeCount;
            edges = 0;
            Flow = 0;
            Fit(ref head, nodeCount);
            Fit(ref level, nodeCount);
            Fit(ref iter, nodeCount);
            Fit(ref queue, nodeCount);
            Fit(ref path, nodeCount);
            for (int i = 0; i < nodeCount; i++) head[i] = -1;
        }

        internal void AddEdge(int u, int v, long forward, long backward)
        {
            Fit(ref to, edges + 2);
            Fit(ref next, edges + 2);
            Fit(ref cap, edges + 2);
            Link(u, v, forward);
            Link(v, u, backward);
        }

        internal void Run(int source, int sink)
        {
            while (true)
            {
                Levels(source);
                if (level[sink] < 0) return;
                Array.Copy(head, iter, nodes);
                Augment(source, sink);
            }
        }

        /// <summary>After <see cref="Run"/>: the nodes start reaches (forward) or that reach start (backward) through unsaturated edges.</summary>
        internal bool[] Residual(int start, bool forward)
        {
            var seen = new bool[nodes];
            seen[start] = true;
            queue[0] = start;
            for (int read = 0, write = 1; read < write; read++)
            {
                for (int e = head[queue[read]]; e >= 0; e = next[e])
                {
                    if ((forward ? cap[e] : cap[e ^ 1]) <= 0 || seen[to[e]]) continue;
                    seen[to[e]] = true;
                    queue[write++] = to[e];
                }
            }
            return seen;
        }

        void Link(int u, int v, long capacity)
        {
            to[edges] = v;
            cap[edges] = capacity;
            next[edges] = head[u];
            head[u] = edges++;
        }

        void Levels(int source)
        {
            for (int i = 0; i < nodes; i++) level[i] = -1;
            level[source] = 0;
            queue[0] = source;
            for (int read = 0, write = 1; read < write; read++)
            {
                int u = queue[read];
                for (int e = head[u]; e >= 0; e = next[e])
                {
                    if (cap[e] <= 0 || level[to[e]] >= 0) continue;
                    level[to[e]] = level[u] + 1;
                    queue[write++] = to[e];
                }
            }
        }

        void Augment(int source, int sink)
        {
            int depth = 0, u = source;
            while (true)
            {
                if (u == sink)
                {
                    depth = PushPath(depth);
                    u = depth == 0 ? source : to[path[depth - 1]];
                    continue;
                }
                int e = iter[u];
                while (e >= 0 && (cap[e] <= 0 || level[to[e]] != level[u] + 1)) e = next[e];
                iter[u] = e;
                if (e >= 0)
                {
                    path[depth++] = e;
                    u = to[e];
                    continue;
                }
                if (depth == 0) return;
                level[u] = -1;
                depth--;
                u = depth == 0 ? source : to[path[depth - 1]];
            }
        }

        /// <summary>Pushes the bottleneck along the current path; returns the depth of its first saturated edge.</summary>
        int PushPath(int depth)
        {
            long flow = Infinite;
            for (int k = 0; k < depth; k++) flow = Math.Min(flow, cap[path[k]]);
            Flow += flow;
            int saturated = depth;
            for (int k = 0; k < depth; k++)
            {
                cap[path[k]] -= flow;
                cap[path[k] ^ 1] += flow;
                if (cap[path[k]] == 0 && saturated == depth) saturated = k;
            }
            return saturated;
        }

        static void Fit<T>(ref T[] array, int size)
        {
            if (array.Length < size) Array.Resize(ref array, Math.Max(size, array.Length * 2));
        }
    }
}
