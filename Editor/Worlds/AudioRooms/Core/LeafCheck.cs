using System;
using System.Collections.Generic;
using System.Numerics;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// A yes-or-no question about leaves, answered at their centres (open air, a roof overhead): asked in batches, each
    /// leaf at most once. A leaf not asked about answers no.
    /// </summary>
    public sealed class LeafCheck
    {
        private readonly RoomTree _tree;
        private readonly Func<Vector3[], bool[]> _check;
        private readonly sbyte[] _state;

        public LeafCheck(RoomTree tree, Func<Vector3[], bool[]> check)
        {
            _tree = tree;
            _check = check;
            _state = new sbyte[tree.LeafCount];
        }

        internal void Ask(List<int> leaves)
        {
            var asked = new List<int>();
            foreach (int i in leaves)
            {
                if (_state[i] != 0) continue;
                _state[i] = -1;
                asked.Add(i);
            }
            bool[] answer = BatchQuery.Run(_check, asked.Count, k => _tree.Centre(asked[k]));
            for (int k = 0; k < asked.Count; k++) _state[asked[k]] = answer[k] ? (sbyte)1 : (sbyte)-1;
        }

        internal bool Yes(int leaf) => _state[leaf] > 0;
    }
}
