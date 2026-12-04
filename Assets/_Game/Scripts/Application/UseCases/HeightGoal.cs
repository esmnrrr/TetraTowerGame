using UnityEngine;
using Game.Domain.Progression;

namespace Game.Application.UseCases
{
    public class HeightGoal : ILevelGoal
    {
        private readonly TowerHeightMeter meter;
        private readonly float target;

        public HeightGoal(TowerHeightMeter meter, float target) { this.meter = meter; this.target = target; }

        public bool IsReached() => meter.Measure() >= target;
        public string ProgressText => $"HEIGHT  {Mathf.Min(meter.Measure(), target):0.0} / {target:0.0}";
    }
}