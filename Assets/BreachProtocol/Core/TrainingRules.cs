using System;

namespace BreachProtocol.Core
{
    public static class TrainingRules
    {
        public const int TargetCount = 6;

        public static int HitScore(float damage, bool headshot)
        {
            int points = (int)Math.Round(Math.Max(0f, damage), MidpointRounding.AwayFromZero);
            return headshot ? points * 2 : points;
        }

        public static string DistanceLabel(float meters)
        {
            return Math.Max(0, (int)Math.Round(meters)) + " m";
        }
    }
}
