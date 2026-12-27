using System;

namespace BreachProtocol.Core
{
    public static class AmmoModeRules
    {
        public const int OptionCount = 3;

        public static AmmoMode Normalize(AmmoMode mode)
        {
            int value = (int)mode;
            return value >= 0 && value < OptionCount ? mode : AmmoMode.Standard;
        }

        public static AmmoMode Next(AmmoMode mode)
        {
            int next = ((int)Normalize(mode) + 1) % OptionCount;
            return (AmmoMode)next;
        }

        public static bool HasInfiniteReserve(AmmoMode mode, bool trainingRange)
        {
            return trainingRange || Normalize(mode) != AmmoMode.Standard;
        }

        public static bool HasInfiniteMagazine(AmmoMode mode, bool trainingRange)
        {
            return !trainingRange && Normalize(mode) == AmmoMode.InfiniteMagazine;
        }

        public static string Label(AmmoMode mode)
        {
            switch (Normalize(mode))
            {
                case AmmoMode.InfiniteReserve: return "无限备弹";
                case AmmoMode.InfiniteMagazine: return "无限弹匣";
                default: return "标准弹药";
            }
        }

        public static string Summary(AmmoMode mode)
        {
            switch (Normalize(mode))
            {
                case AmmoMode.InfiniteReserve:
                    return "备弹永不耗尽，打空弹匣仍需换弹；单人战役/首领连战/无尽生效";
                case AmmoMode.InfiniteMagazine:
                    return "弹匣不减且免换弹，持续开火不受弹药限制；局域网联机由主机统一设置";
                default:
                    return "使用常规弹匣与备弹补给；局域网联机跟随主机的弹药模式";
            }
        }
    }

    public static class ElementStatusRules
    {
        public static string Label(ElementEffectKind element)
        {
            switch (element)
            {
                case ElementEffectKind.Burn: return "灼烧";
                case ElementEffectKind.Chill: return "寒霜减速";
                case ElementEffectKind.Shock: return "感电麻痹";
                default: return "无";
            }
        }

        /// <summary>纯平面扇形判定：先检查距离、高低差与扇形夹角，视线遮挡由运行时射线确认。</summary>
        public static bool IsInsideMeleeFan(float attackerX, float attackerZ, float forwardX, float forwardZ,
            float targetX, float targetZ, float range, float halfAngleDegrees, out float planarDistance)
        {
            float dx = targetX - attackerX;
            float dz = targetZ - attackerZ;
            planarDistance = (float)Math.Sqrt(dx * dx + dz * dz);
            if (planarDistance > range || planarDistance < 0.0001f)
                return planarDistance <= range;

            float fx = forwardX;
            float fz = forwardZ;
            float forwardLength = (float)Math.Sqrt(fx * fx + fz * fz);
            if (forwardLength < 0.0001f)
                return true;
            fx /= forwardLength;
            fz /= forwardLength;
            float dot = (dx * fx + dz * fz) / planarDistance;
            double angle = Math.Acos(Math.Max(-1.0, Math.Min(1.0, dot))) * (180.0 / Math.PI);
            return angle <= halfAngleDegrees;
        }
    }

    /// <summary>玩家身上的元素异常状态，纯 C# 计时，生命扣除与移速倍率由 PlayerController 读取。</summary>
    public sealed class ElementStatusModel
    {
        public float BurnRemaining { get; private set; }
        public float BurnDps { get; private set; }
        public float BurnSourceDamageScale { get; private set; } = 1f;
        public float ChillRemaining { get; private set; }
        public float ChillSlowFraction { get; private set; }
        public float ShockRemaining { get; private set; }
        public float ShockSlowFraction { get; private set; }

        public bool HasAny => BurnRemaining > 0f || ChillRemaining > 0f || ShockRemaining > 0f;

        public void Apply(ElementEffectKind element, float dps, float duration, float slowFraction,
            float sourceDamageScale)
        {
            if (duration <= 0f)
                return;
            switch (element)
            {
                case ElementEffectKind.Burn:
                    BurnDps = Math.Max(BurnDps, Math.Max(0f, dps));
                    BurnRemaining = Math.Max(BurnRemaining, duration);
                    BurnSourceDamageScale = Math.Max(0.05f, sourceDamageScale);
                    break;
                case ElementEffectKind.Chill:
                    ChillSlowFraction = Math.Max(ChillSlowFraction, Clamp01(slowFraction));
                    ChillRemaining = Math.Max(ChillRemaining, duration);
                    break;
                case ElementEffectKind.Shock:
                    ShockSlowFraction = Math.Max(ShockSlowFraction, Clamp01(slowFraction));
                    ShockRemaining = Math.Max(ShockRemaining, duration);
                    break;
            }
        }

        /// <summary>返回本帧应受到的灼烧伤害（已由调用方按关卡倍率预缩放的每秒伤害推进）。</summary>
        public float Tick(float deltaTime)
        {
            if (deltaTime <= 0f)
                return 0f;
            float burnDamage = 0f;
            if (BurnRemaining > 0f)
            {
                float active = Math.Min(BurnRemaining, deltaTime);
                burnDamage = BurnDps * active;
                BurnRemaining = Math.Max(0f, BurnRemaining - deltaTime);
                if (BurnRemaining <= 0f)
                    BurnDps = 0f;
            }
            if (ChillRemaining > 0f)
            {
                ChillRemaining = Math.Max(0f, ChillRemaining - deltaTime);
                if (ChillRemaining <= 0f)
                    ChillSlowFraction = 0f;
            }
            if (ShockRemaining > 0f)
            {
                ShockRemaining = Math.Max(0f, ShockRemaining - deltaTime);
                if (ShockRemaining <= 0f)
                    ShockSlowFraction = 0f;
            }
            return burnDamage;
        }

        public float MoveSpeedMultiplier()
        {
            float multiplier = 1f;
            if (ChillRemaining > 0f)
                multiplier *= 1f - ChillSlowFraction;
            if (ShockRemaining > 0f)
                multiplier *= 1f - ShockSlowFraction;
            return Math.Max(0.35f, multiplier);
        }

        public string HudSummary()
        {
            string text = "";
            if (BurnRemaining > 0f)
                text = "灼烧 " + BurnRemaining.ToString("0.0") + "s";
            if (ChillRemaining > 0f)
                text += (text.Length > 0 ? " · " : "") + "寒霜 " + ChillRemaining.ToString("0.0") + "s";
            if (ShockRemaining > 0f)
                text += (text.Length > 0 ? " · " : "") + "感电 " + ShockRemaining.ToString("0.0") + "s";
            return text;
        }

        public void Clear()
        {
            BurnRemaining = 0f;
            BurnDps = 0f;
            BurnSourceDamageScale = 1f;
            ChillRemaining = 0f;
            ChillSlowFraction = 0f;
            ShockRemaining = 0f;
            ShockSlowFraction = 0f;
        }

        private static float Clamp01(float value) => value < 0f ? 0f : value > 0.85f ? 0.85f : value;
    }

    public static class SurvivalBalanceRules
    {
        /// <summary>每波清完后回到安全补给节奏，灵医仍保留最强的持续脱战回复优势。</summary>
        public const float WaveClearHealFraction = 0.35f;
        public const float MedicWaveClearHealFraction = 0.45f;
        public const float StandardMedicalHeal = 55f;
        public const float MiniMedicalHeal = 24f;

        /// <summary>战役敌人伤害倍率不再一路翻倍到 3 倍以上，后期靠兵种组合与近战压迫制造难度。</summary>
        public static float CampaignDamageCurve(float authoredMultiplier, int stageIndex)
        {
            if (authoredMultiplier <= 0f)
                return 1f;
            // 作者表保留原数值作资产兼容；运行时在第 3 关后逐步收敛，避免十几关后单轮齐射清空血条。
            if (stageIndex <= 2)
                return Math.Max(0.70f, Math.Min(1.0f, authoredMultiplier));
            float desired = 0.95f + (stageIndex - 2) * 0.025f;
            desired = Math.Min(1.38f, desired);
            return (float)Math.Round(Math.Min(authoredMultiplier, desired), 3);
        }

        /// <summary>第 12 关后逐步收敛敌血倍率，保留前十一关和作者表的资产兼容。</summary>
        public static float CampaignHealthCurve(float authoredMultiplier, int stageIndex)
        {
            if (authoredMultiplier <= 0f)
                return 1f;
            if (stageIndex <= 11)
                return authoredMultiplier;
            float desired = 1.85f + (stageIndex - 11) * 0.07f;
            return (float)Math.Round(Math.Min(authoredMultiplier, desired), 3);
        }

        public static float EndlessDamageMultiplier(int oneBasedWave)
        {
            int steps = Math.Max(0, Math.Min(60, oneBasedWave - 1));
            return (float)Math.Round(Math.Min(1.75, 1.0 + steps * 0.015), 3);
        }

        public static float EndlessBossDamageMultiplier(int oneBasedWave)
        {
            int steps = Math.Max(0, Math.Min(50, oneBasedWave - 1));
            return (float)Math.Round(Math.Min(1.45, 1.0 + steps * 0.009), 3);
        }
    }
}
