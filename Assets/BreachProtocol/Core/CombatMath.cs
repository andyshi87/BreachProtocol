using System;

namespace BreachProtocol.Core
{
    public readonly struct SpreadOffset
    {
        public readonly float X;
        public readonly float Y;

        public SpreadOffset(float x, float y)
        {
            X = x;
            Y = y;
        }
    }

    public readonly struct TtkResult
    {
        public readonly int Shots;
        public readonly float Seconds;

        public TtkResult(int shots, float seconds)
        {
            Shots = shots;
            Seconds = seconds;
        }
    }

    public static class CombatMath
    {
        public const float ReferenceAspect = 16f / 9f;

        public static float FalloffMultiplier(in WeaponSpec weapon, float distance)
        {
            if (distance <= weapon.FalloffStart)
                return 1f;
            if (distance >= weapon.FalloffEnd)
                return weapon.FalloffMinimum;
            float t = (distance - weapon.FalloffStart) / (weapon.FalloffEnd - weapon.FalloffStart);
            return 1f + (weapon.FalloffMinimum - 1f) * t;
        }

        public static float DamagePerShot(in WeaponSpec weapon, float distance, float zoneMultiplier)
        {
            return weapon.BaseDamage * zoneMultiplier * FalloffMultiplier(weapon, distance);
        }

        public static TtkResult TimeToKill(float targetHealth, in WeaponSpec weapon, float zoneMultiplier)
        {
            float damage = weapon.DamagePerTrigger * zoneMultiplier;
            int shots = Math.Max(1, (int)Math.Ceiling((targetHealth - 0.0001f) / damage));
            float seconds = (shots - 1) / weapon.FireRate;
            return new TtkResult(shots, seconds);
        }

        public static float VerticalFovFromHorizontal(float horizontalDegrees, float aspect)
        {
            double halfHorizontal = horizontalDegrees * Math.PI / 360.0;
            double vertical = 2.0 * Math.Atan(Math.Tan(halfHorizontal) / Math.Max(0.01, aspect));
            return (float)(vertical * 180.0 / Math.PI);
        }

        public static float HorizontalFovFromVertical(float verticalDegrees, float aspect)
        {
            double halfVertical = verticalDegrees * Math.PI / 360.0;
            double horizontal = 2.0 * Math.Atan(Math.Tan(halfVertical) * Math.Max(0.01, aspect));
            return (float)(horizontal * 180.0 / Math.PI);
        }

        public static float AdsSensitivityRatio(float adsHorizontalFov, float hipHorizontalFov)
        {
            double ads = Math.Tan(adsHorizontalFov * Math.PI / 360.0);
            double hip = Math.Tan(hipHorizontalFov * Math.PI / 360.0);
            return (float)(ads / hip);
        }

        // 用单位圆盘内的均匀采样生成圆形散布，避免横纵独立随机数形成方形分布。
        public static SpreadOffset SampleDisc(float radiusDegrees, float unitRadius, float unitAngle)
        {
            float radius = radiusDegrees * (float)Math.Sqrt(Math.Max(0f, Math.Min(1f, unitRadius)));
            double angle = unitAngle * Math.PI * 2.0;
            return new SpreadOffset(radius * (float)Math.Cos(angle), radius * (float)Math.Sin(angle));
        }
    }
}
