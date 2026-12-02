using UnityEngine;

namespace Game.Domain.Progression
{
    public static class StarEvaluator
    {
        public static int EvaluateStars(LevelDefinition levelDef, bool goalReached, int droppedPieceCount, float secondsLeft = -1f)
        {
            if (!goalReached) return 0;

            int stars = 1;

            if (droppedPieceCount <= levelDef.maxAllowedDropsForStar2) stars = 2;

            bool timeOk = !levelDef.isTimed || levelDef.star3SecondsLeft <= 0f || secondsLeft >= levelDef.star3SecondsLeft;
            if (droppedPieceCount <= levelDef.maxAllowedDropsForStar3 && timeOk) stars = 3;

            return stars;
        }
    }
}