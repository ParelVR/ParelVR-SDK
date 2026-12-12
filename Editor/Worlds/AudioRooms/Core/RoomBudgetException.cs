using System;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Thrown when the octree needs more leaves than the budget; retry with double MinLeaf.</summary>
    public sealed class RoomBudgetException : Exception
    {
        public readonly int Budget;

        public RoomBudgetException(int budget)
            : base($"The audio rooms octree needs more than {budget} leaves; retry with a larger MinLeaf.")
        {
            Budget = budget;
        }
    }
}
