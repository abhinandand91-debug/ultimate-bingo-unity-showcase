using System;
using Bingo.Core;
using UnityEngine;

namespace Bingo.App
{
    /// <summary>One level: what to achieve, how fast the balls come, how long the round is and what earns stars.</summary>
    [Serializable]
    public sealed class LevelDefinition
    {
        public string title = "Level";
        public ObjectiveKind objective = ObjectiveKind.Lines;
        [Tooltip("Lines to complete, or points to reach. Ignored for Corners / X / Blackout.")]
        public int target = 1;

        [Min(10f)] public float roundSeconds = 120f;
        [Min(0.5f)] public float callIntervalSeconds = 5f;
        [Tooltip("0 = plain random calls; higher = more of the called numbers are on your card, so levels stay winnable.")]
        [Range(0f, 1f)] public float cardBias = 0.4f;

        [Tooltip("Score for the 2nd and 3rd star. The 1st star is for meeting the objective.")]
        public int secondStarScore = 600;
        public int thirdStarScore = 1400;

        [Header("First-clear reward")]
        public PowerUpId rewardPowerUp = PowerUpId.AutoMark;
        [Min(0)] public int rewardCharges = 1;

        public LevelObjective Objective => new LevelObjective(objective, target);

        /// <summary>0 when the objective was not met, otherwise 1 to 3.</summary>
        public int StarsFor(bool objectiveMet, int score)
        {
            if (!objectiveMet) return 0;
            int stars = 1;
            if (score >= secondStarScore) stars++;
            if (score >= thirdStarScore) stars++;
            return stars;
        }
    }
}
