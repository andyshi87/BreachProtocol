using System;

namespace BreachProtocol.Core
{
    /// <summary>首领对高台站位发起点名迫击的触发、预警和反制参数。</summary>
    public static class BossCounterplayRules
    {
        private const float BoundaryTolerance = 0.0001f;
        public const float MinimumElevation = 1.25f;
        public const float ExposureSeconds = 1.25f;
        public const float MaximumHorizontalRange = 32f;
        public const float WindupSeconds = 1.20f;
        public const float BlastRadius = 3.8f;
        public const float VerticalTolerance = 2f;
        public const float DamageScale = 2.5f;
        public const float CooldownSeconds = 8f;
        public const float InterruptedCooldownSeconds = 4f;

        public static bool SupportsHighGroundStrike(BossPattern pattern)
        {
            return pattern == BossPattern.StormMarshal || pattern == BossPattern.EclipseWarden;
        }

        public static bool IsHighGroundTarget(float targetY, float bossY)
        {
            return targetY - bossY >= MinimumElevation - BoundaryTolerance;
        }

        public static bool IsWithinTriggerRange(float deltaX, float deltaZ)
        {
            float maximum = MaximumHorizontalRange;
            return deltaX * deltaX + deltaZ * deltaZ <= maximum * maximum + BoundaryTolerance;
        }

        public static bool IsInsideBlast(float deltaX, float deltaY, float deltaZ)
        {
            return deltaX * deltaX + deltaZ * deltaZ <= BlastRadius * BlastRadius + BoundaryTolerance &&
                   Math.Abs(deltaY) <= VerticalTolerance + BoundaryTolerance;
        }

        public static float StrikeDamage(float bossDamagePerShot)
        {
            return Math.Max(0f, bossDamagePerShot) * DamageScale;
        }
    }
}
