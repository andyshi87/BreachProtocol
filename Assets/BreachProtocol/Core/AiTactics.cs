using System;

namespace BreachProtocol.Core
{
    /// <summary>由关卡配置换算出的 AI 参数。数值限制在可通关范围内，便于逐关调参。</summary>
    public sealed class AiDifficultyProfile
    {
        public float Scalar;
        public float ReactionMultiplier;
        public float SpreadMultiplier;
        public float VisionBonus;
        public float FlankDistance;
        public float StrafePeriod;
        public float AlertRadius;
        public float HearingMultiplier;
    }

    public static class AiTactics
    {
        public static AiDifficultyProfile ProfileFor(float configured)
        {
            float scalar = Math.Max(0.5f, Math.Min(1.5f, configured <= 0f ? 1f : configured));
            return new AiDifficultyProfile
            {
                Scalar = scalar,
                ReactionMultiplier = Clamp(1.22f - 0.28f * scalar, 0.78f, 1.10f),
                SpreadMultiplier = Clamp(1.28f - 0.28f * scalar, 0.78f, 1.12f),
                VisionBonus = (scalar - 1f) * 24f,
                FlankDistance = Clamp(2.2f + 2.5f * scalar, 2.4f, 5.6f),
                StrafePeriod = Clamp(4.6f - 1.6f * scalar, 2.4f, 4.8f),
                AlertRadius = Clamp(11f + 6f * scalar, 12f, 20f),
                HearingMultiplier = Clamp(0.85f + 0.20f * scalar, 0.8f, 1.2f)
            };
        }

        public static float StageScalar(int oneBasedStageIndex)
        {
            return Clamp(0.85f + Math.Max(0, oneBasedStageIndex - 1) * 0.04f, 0.85f, 1.25f);
        }

        public static float HearingRange(EnemyKind kind, float hearingMultiplier)
        {
            float baseRange = kind == EnemyKind.Rifleman ? 26f :
                kind == EnemyKind.Heavy ? 18f :
                kind == EnemyKind.Boss ? 30f :
                kind == EnemyKind.FrostBruiser ? 20f :
                kind == EnemyKind.FlameRaider || kind == EnemyKind.ShockStalker ? 26f : 21f;
            return baseRange * Clamp(hearingMultiplier, 0.8f, 1.2f);
        }

        public static bool IsBossPhaseTwo(float healthNormalized)
        {
            return healthNormalized <= 0.5f;
        }

        public static int PhaseTwoBurstBonus(int baseBurstCount)
        {
            return Math.Max(1, baseBurstCount) + 1;
        }

        private static float Clamp(float value, float minimum, float maximum)
        {
            return value < minimum ? minimum : value > maximum ? maximum : value;
        }
    }

    /// <summary>短时间连续击杀计数；连杀奖励由战斗控制器按当前模式结算。</summary>
    public sealed class KillChainTracker
    {
        public float WindowSeconds = 4f;
        public int Count { get; private set; }
        public int Best { get; private set; }
        public float Remaining { get; private set; }

        public int RegisterKill()
        {
            Count = Remaining > 0f ? Count + 1 : 1;
            Remaining = Math.Max(0.1f, WindowSeconds);
            if (Count > Best)
                Best = Count;
            return Count;
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f || Remaining <= 0f)
                return;
            Remaining = Math.Max(0f, Remaining - deltaTime);
            if (Remaining <= 0f)
                Count = 0;
        }

        public void Reset()
        {
            Count = 0;
            Best = 0;
            Remaining = 0f;
        }
    }
}
