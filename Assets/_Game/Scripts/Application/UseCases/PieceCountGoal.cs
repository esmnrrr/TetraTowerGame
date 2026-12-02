using System;
using Game.Domain.Progression;

namespace Game.Application.UseCases
{
    public class PieceCountGoal : ILevelGoal
    {
        private readonly Func<int> placed;
        private readonly int target;

        public PieceCountGoal(Func<int> placed, int target) { this.placed = placed; this.target = target; }

        public bool IsReached() => placed() >= target;
        public string ProgressText => $"PIECES  {placed()} / {target}";
    }
}