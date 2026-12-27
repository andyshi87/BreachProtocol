using System;
using System.Collections.Generic;

namespace BreachProtocol.Core
{
    public enum EndlessUpgradeId
    {
        WeaponDamage = 0,
        FireRate = 1,
        FastReload = 2,
        Headshot = 3,
        MaxHealth = 4,
        Armor = 5,
        AbilityRecovery = 6,
        MoveSpeed = 7,
        GrenadeRecovery = 8,
        UltimateCharge = 9,
        HeavyDamage = 10,
        HeavyFireRate = 11,
        HeavyMagazine = 12,
        HeavyStability = 13,
        CloseQuarters = 14,
        LongRange = 15,
        MarkedHunter = 16,
        BossBreaker = 17,
        FieldRecovery = 18,
        ShieldRecycle = 19,
        UltimateDuration = 20,
        GrenadeDamage = 21,
        GrenadeRadius = 22,
        KillHeal = 23
    }

    public enum EliteAffix
    {
        None = 0,
        Juggernaut = 1,
        Overclocked = 2,
        Suppressor = 3
    }

    public sealed class EndlessUpgradeDefinition
    {
        public EndlessUpgradeId Id;
        public string Title;
        public string Description;
        public string BuildLabel;
        public string Rarity;
        public int MaxStacks;
    }

    /// <summary>无尽强化的候选、精英事件与数值说明集中放在核心层，界面和战斗共用同一份规则。</summary>
    public static class EndlessProgressionRules
    {
        public const int ChoicesPerWave = 3;
        public const int FirstEliteWave = 3;
        public const int EliteWaveInterval = 3;
        public const int EliteKillUpgradeCount = 1;
        public const int UpgradeCount = 24;

        private static readonly EndlessUpgradeDefinition[] Definitions =
        {
            Upgrade(EndlessUpgradeId.WeaponDamage, "高压弹头", "所有武器基础伤害提高 18%。", "火力", "常规", 24),
            Upgrade(EndlessUpgradeId.FireRate, "快循环枪机", "所有武器射速提高 10%。", "火力", "常规", 20),
            Upgrade(EndlessUpgradeId.FastReload, "速换弹仓", "换弹耗时缩短 12%，最多降至原本的 42%（7 层）。", "持续输出", "常规", 7),
            Upgrade(EndlessUpgradeId.Headshot, "弱点测绘", "爆头倍率额外提高 20%。", "精准", "稀有", 24),
            Upgrade(EndlessUpgradeId.MaxHealth, "战地扩容", "最大生命提高 20，并立刻恢复 20 点生命。", "生存", "常规", 30),
            Upgrade(EndlessUpgradeId.Armor, "复合装甲", "受到的所有伤害降低 6%，最高累计 45%（8 层）。", "生存", "稀有", 8),
            Upgrade(EndlessUpgradeId.AbilityRecovery, "战术冷却", "技能 Q 与 E 的冷却恢复速度提高 15%。", "技能", "常规", 20),
            Upgrade(EndlessUpgradeId.MoveSpeed, "轻量骨架", "移动速度提高 5%，开镜时同样生效。", "机动", "常规", 12),
            Upgrade(EndlessUpgradeId.GrenadeRecovery, "破片补给链", "手榴弹充能恢复速度提高 18%。", "战术道具", "稀有", 16),
            Upgrade(EndlessUpgradeId.UltimateCharge, "终极回路", "伤害与击杀获得的终极充能提高 18%。", "终极技能", "史诗", 16),
            Upgrade(EndlessUpgradeId.HeavyDamage, "重型枪管", "重武器伤害提高 15%，与高压弹头同池相加。", "重武器", "稀有", 8),
            Upgrade(EndlessUpgradeId.HeavyFireRate, "重型复进机", "重武器射速提高 6%，与快循环枪机同池相加。", "重武器", "常规", 8),
            Upgrade(EndlessUpgradeId.HeavyMagazine, "高压供弹", "S-12、V-4 与 AWM 的弹匣容量各增加 1 发。", "重武器", "稀有", 4),
            Upgrade(EndlessUpgradeId.HeavyStability, "重型稳定器", "重武器散布降低 10%，最低保留 50%。", "重武器", "常规", 5),
            Upgrade(EndlessUpgradeId.CloseQuarters, "近距压制", "9 米内武器伤害提高 8%。", "火力", "稀有", 6),
            Upgrade(EndlessUpgradeId.LongRange, "远距校准", "18 米外武器伤害提高 8%。", "火力", "稀有", 6),
            Upgrade(EndlessUpgradeId.MarkedHunter, "标记猎杀", "对被标记敌人造成的武器伤害提高 10%。", "精准", "稀有", 6),
            Upgrade(EndlessUpgradeId.BossBreaker, "破甲弹芯", "对所有首领造成的武器伤害提高 8%。", "首领", "史诗", 6),
            Upgrade(EndlessUpgradeId.FieldRecovery, "战地自愈", "5 秒未受伤后，每秒恢复 3 点生命。", "生存", "稀有", 6),
            Upgrade(EndlessUpgradeId.ShieldRecycle, "护盾回收", "每次清波获得 10 点临时护盾，持续 30 秒。", "生存", "稀有", 5),
            Upgrade(EndlessUpgradeId.UltimateDuration, "超频延时", "终极技能持续时间提高 10%。", "终极技能", "史诗", 5),
            Upgrade(EndlessUpgradeId.GrenadeDamage, "破片增伤", "破片手榴弹伤害提高 18%。", "战术道具", "稀有", 6),
            Upgrade(EndlessUpgradeId.GrenadeRadius, "破片扩散", "破片手榴弹爆炸半径提高 8%。", "战术道具", "常规", 5),
            Upgrade(EndlessUpgradeId.KillHeal, "击杀修复", "每次击杀恢复 2 点生命。", "生存", "稀有", 8)
        };

        public static EndlessUpgradeDefinition Get(EndlessUpgradeId id)
        {
            for (int i = 0; i < Definitions.Length; i++)
                if (Definitions[i].Id == id)
                    return Definitions[i];
            return Definitions[0];
        }

        public static EndlessUpgradeDefinition[] CreateChoices(int oneBasedWave, int seed)
        {
            return CreateChoices(oneBasedWave, seed, null);
        }

        /// <summary>按当前叠层优先抽取未满上限的卡；未满卡不足三张时才用满层卡补足，避免后期无法推进。</summary>
        public static EndlessUpgradeDefinition[] CreateChoices(int oneBasedWave, int seed, IReadOnlyList<int> currentStacks)
        {
            int[] pool = new int[Definitions.Length];
            for (int i = 0; i < pool.Length; i++)
                pool[i] = i;
            uint state = unchecked((uint)(seed * 73856093) ^ (uint)(Math.Max(1, oneBasedWave) * 19349663) ^ 0x9E3779B9u);
            for (int i = pool.Length - 1; i > 0; i--)
            {
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;
                int target = (int)(state % (uint)(i + 1));
                int swap = pool[i];
                pool[i] = pool[target];
                pool[target] = swap;
            }

            if (currentStacks != null)
            {
                int[] ordered = new int[pool.Length];
                int writeIndex = 0;
                for (int pass = 0; pass < 2; pass++)
                {
                    for (int i = 0; i < pool.Length; i++)
                    {
                        EndlessUpgradeDefinition definition = Definitions[pool[i]];
                        bool capped = definition.MaxStacks > 0 &&
                                      (int)definition.Id < currentStacks.Count &&
                                      currentStacks[(int)definition.Id] >= definition.MaxStacks;
                        if ((pass == 0 && !capped) || (pass == 1 && capped))
                            ordered[writeIndex++] = pool[i];
                    }
                }
                pool = ordered;
            }

            EndlessUpgradeDefinition[] choices = new EndlessUpgradeDefinition[ChoicesPerWave];
            for (int i = 0; i < choices.Length; i++)
                choices[i] = Definitions[pool[i]];
            return choices;
        }

        public static bool IsEliteEventWave(int oneBasedWave)
        {
            int wave = Math.Max(1, oneBasedWave);
            return wave >= FirstEliteWave && wave % EliteWaveInterval == 0 && wave % EndlessRules.BossInterval != 0;
        }

        public static EliteAffix EliteAffixForWave(int oneBasedWave)
        {
            if (!IsEliteEventWave(oneBasedWave))
                return EliteAffix.None;
            int cycle = Math.Max(0, oneBasedWave / EliteWaveInterval - 1) % 3;
            return cycle == 0 ? EliteAffix.Juggernaut :
                cycle == 1 ? EliteAffix.Overclocked : EliteAffix.Suppressor;
        }

        public static string EliteTitle(EliteAffix affix)
        {
            switch (affix)
            {
                case EliteAffix.Juggernaut: return "重装督军";
                case EliteAffix.Overclocked: return "过载猎手";
                case EliteAffix.Suppressor: return "压制监军";
                default: return "精英";
            }
        }

        public static string EliteDescription(EliteAffix affix)
        {
            switch (affix)
            {
                case EliteAffix.Juggernaut: return "生命提高 90%，移速降低 12%，击破后获得一次强化选择与补给。";
                case EliteAffix.Overclocked: return "移速提高 25%，伤害提高 30%，击破后获得一次强化选择与补给。";
                case EliteAffix.Suppressor: return "附近玩家的技能冷却恢复降低 25%，击破后恢复技能冷却并提供强化选择。";
                default: return string.Empty;
            }
        }

        public static bool CanApplyUpgrade(EndlessUpgradeId id, int currentStacks)
        {
            EndlessUpgradeDefinition definition = Get(id);
            return definition.MaxStacks <= 0 || currentStacks < definition.MaxStacks;
        }

        public static EnemySpec ApplyEliteAffix(EnemySpec source, EliteAffix affix, int oneBasedWave)
        {
            if (source == null || affix == EliteAffix.None || source.IsBoss)
                return source;
            EnemySpec result = source.Clone();
            result.DisplayName = EliteTitle(affix) + " · " + source.DisplayName;
            result.Elite = affix;
            float waveScale = 1f + Math.Min(0.35f, Math.Max(0, oneBasedWave - FirstEliteWave) * 0.015f);
            switch (affix)
            {
                case EliteAffix.Juggernaut:
                    result.MaxHealth *= 1.90f * waveScale;
                    result.MoveSpeed *= 0.88f;
                    break;
                case EliteAffix.Overclocked:
                    result.MaxHealth *= 1.35f * waveScale;
                    result.MoveSpeed *= 1.25f;
                    result.DamagePerShot *= 1.30f;
                    result.BurstInterval *= 0.84f;
                    break;
                case EliteAffix.Suppressor:
                    result.MaxHealth *= 1.50f * waveScale;
                    result.DamagePerShot *= 1.12f;
                    result.BurstInterval *= 1.08f;
                    break;
            }
            return result;
        }

        private static EndlessUpgradeDefinition Upgrade(EndlessUpgradeId id, string title, string description,
            string buildLabel, string rarity, int maxStacks)
        {
            return new EndlessUpgradeDefinition
            {
                Id = id,
                Title = title,
                Description = description,
                BuildLabel = buildLabel,
                Rarity = rarity,
                MaxStacks = maxStacks
            };
        }
    }
}
