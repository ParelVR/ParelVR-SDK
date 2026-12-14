using System.Collections.Generic;
using ParelVR.WorldSDK;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// Which probes stand under open sky and which are covered. A probe is covered when it sees less than the open-sky share of the
    /// sky, but a run of covered probes stays covered only where most of it has something overhead: a yard's corners, a
    /// street between tall walls and a hollow in the hills see little sky, yet no room is there without a roof. Room
    /// boxes decide for the probes inside them. A covered probe is deep in its room when the air between it and open sky
    /// runs at least the room depth: eaves, a ledge along a wall, a small porch and a walkway with open sides stay within
    /// reach of the sky past their edge, while a room behind its doorway, a wide porch's middle and a pavilion's middle do
    /// not. Open sky is the open probes' air, and the air far from any probe that sees open sky itself, as over the drop
    /// beside a walkway, where no probe stands. The sky seen cannot
    /// tell these apart: high under a 2 m eave a probe sees as little sky as in a room with a wide doorway. Counting
    /// level rays that strike walls cannot either: beside a building, its own walls and the terrain round it count.
    /// </summary>
    internal static class AudioRoomsKinds
    {
        /// <summary>Per point: does it see at least the open-sky share of the sky?</summary>
        internal static bool[] OpenAir(AudioRoomsSpaceQueries queries, ParelAudioRoomsSettings.Covered covered, System.Numerics.Vector3[] points)
        {
            float[] sky = queries.SkyView(points);
            var open = new bool[sky.Length];
            for (int p = 0; p < open.Length; p++) open[p] = sky[p] >= covered.openSky;
            return open;
        }

        /// <summary>Per point: does a roof stop at least the roofed share of its roof rays?</summary>
        internal static bool[] Roofed(AudioRoomsSpaceQueries queries, ParelAudioRoomsSettings.Covered covered, System.Numerics.Vector3[] points)
        {
            float[] roof = queries.Overhead(points);
            var roofed = new bool[roof.Length];
            for (int p = 0; p < roofed.Length; p++) roofed[p] = roof[p] >= covered.roofedShare;
            return roofed;
        }

        /// <summary>
        /// Per probe: true for open air; deep: covered and at least the room depth of air from open air. sky learns which
        /// of the covered probes' leaves farther than reach from their probe are open air.
        /// </summary>
        internal static bool[] Of(RoomSpace space, AudioRoomsSpaceQueries queries, List<ParelAudioRoom> rooms, ParelAudioRoomsSettings.Covered covered,
            LeafCheck sky, float reach, out bool[] deep)
        {
            bool[] open = OpenAir(queries, covered, space.Probes);
            OpenUnroofed(space, open, queries.Overhead(space.Probes), covered.roofedShare);
            var boxed = new bool[open.Length];
            for (int p = 0; p < open.Length; p++)
                foreach (ParelAudioRoom r in rooms)
                    if (r.WorldBounds.Contains(space.Probes[p].ToUnity())) (open[p], boxed[p]) = (r.outdoors, true);
            AskFar(space, open, boxed, sky, reach);
            deep = FarFromOpen(space, open, sky, covered.roomDepth);
            for (int p = 0; p < open.Length; p++)
                if (boxed[p]) deep[p] = !open[p];
            return open;
        }

        private static void AskFar(RoomSpace space, bool[] open, bool[] boxed, LeafCheck sky, float reach)
        {
            var far = new List<int>();
            for (int i = 0; i < space.Tree.LeafCount; i++)
            {
                int p = space.ProbeOfLeaf[i];
                if (space.Kept[i] && p >= 0 && !open[p] && !boxed[p] && LeafLabels.FarFromProbe(space, i, reach)) far.Add(i);
            }

            sky.Ask(far);
        }

        /// <summary>Per probe: covered, with at least the room depth of kept air between it and open air.</summary>
        private static bool[] FarFromOpen(RoomSpace space, bool[] open, LeafCheck sky, float depth)
        {
            var tree = space.Tree;
            var flood = new LeafFlood(tree);
            for (int i = 0; i < tree.LeafCount; i++)
                if (OpenAt(space, open, sky, i) && BordersCovered(space, open, sky, i)) flood.Seed(i, 0f);
            flood.Spread(null, i => space.Kept[i], depth);
            var deep = new bool[open.Length];
            for (int p = 0; p < deep.Length; p++) deep[p] = !open[p] && flood.Distance(space.ProbeLeaf[p]) >= depth;
            return deep;
        }

        private static bool OpenAt(RoomSpace space, bool[] open, LeafCheck sky, int leaf) =>
            space.Kept[leaf] && space.ProbeOfLeaf[leaf] >= 0 && (open[space.ProbeOfLeaf[leaf]] || sky.Yes(leaf));

        private static bool BordersCovered(RoomSpace space, bool[] open, LeafCheck sky, int leaf)
        {
            var tree = space.Tree;
            for (int k = tree.AdjStart[leaf]; k < tree.AdjStart[leaf + 1]; k++)
            {
                int j = tree.Adj[k];
                if (space.Kept[j] && space.ProbeOfLeaf[j] >= 0 && !OpenAt(space, open, sky, j)) return true;
            }

            return false;
        }

        private static void OpenUnroofed(RoomSpace space, bool[] open, float[] roof, float roofedShare)
        {
            var seen = new bool[open.Length];
            var run = new List<int>();
            for (int p = 0; p < open.Length; p++)
            {
                if (open[p] || seen[p]) continue;
                Gather(space, open, seen, p, run);
                float roofed = 0f;
                foreach (int q in run) roofed += roof[q];
                if (roofed >= roofedShare * run.Count) continue;
                foreach (int q in run) open[q] = true;
            }
        }

        /// <summary>The covered probes joined to the first through covered neighbours.</summary>
        private static void Gather(RoomSpace space, bool[] open, bool[] seen, int first, List<int> run)
        {
            run.Clear();
            run.Add(first);
            seen[first] = true;
            for (int k = 0; k < run.Count; k++)
                foreach (int q in space.ProbeNeighbours[run[k]])
                {
                    if (open[q] || seen[q]) continue;
                    seen[q] = true;
                    run.Add(q);
                }
        }
    }
}
