using System;
using System.Collections.Generic;

namespace BreachProtocol.Core
{
    public sealed class EndlessZoneDefinition
    {
        public int CycleIndex { get; internal set; }
        public int DisplayIndex { get; internal set; }
        public string DisplayName { get; internal set; }
        public StageLayoutVariant LayoutVariant { get; internal set; }
        public ArenaSkeletonKind Skeleton { get; internal set; }
        public StageRule Rule { get; internal set; }
        public StageDeviceEffect DeviceEffect { get; internal set; }
    }

    public static class EndlessRules
    {
        public const int BossInterval = 5;
        public const int MaximumEnemiesPerWave = 14;
        public const int ZoneWaveSpan = BossInterval;
        public const int DistinctZoneCount = 6;

        /// <summary>第 1 至 5 波为第 0 区，之后每清完一次首领波进入下一区，第 31 波起循环并叠加周期序号。</summary>
        public static EndlessZoneDefinition ZoneForWave(int oneBasedWave)
        {
            int wave = Math.Max(1, oneBasedWave);
            int zeroBasedZone = (wave - 1) / ZoneWaveSpan;
            int cycle = zeroBasedZone / DistinctZoneCount;
            int slot = zeroBasedZone % DistinctZoneCount;
            EndlessZoneDefinition zone = CreateZone(slot);
            zone.CycleIndex = cycle;
            zone.DisplayIndex = zeroBasedZone;
            if (cycle > 0)
                zone.DisplayName = zone.DisplayName + " · 轮回 " + (cycle + 1);
            return zone;
        }

        public static StageSpec CreateZoneStage(int oneBasedWave)
        {
            EndlessZoneDefinition zone = ZoneForWave(oneBasedWave);
            return new StageSpec
            {
                Index = zone.DisplayIndex + 1,
                DisplayName = zone.DisplayName,
                SectorCode = "EZ-" + (zone.DisplayIndex + 1).ToString("00"),
                LayoutVariant = zone.LayoutVariant,
                Skeleton = zone.Skeleton,
                Rule = zone.Rule,
                DeviceEffect = zone.DeviceEffect,
                Waves = Array.Empty<WaveSpec>()
            };
        }

        private static EndlessZoneDefinition CreateZone(int slot)
        {
            switch (slot)
            {
                case 1:
                    return new EndlessZoneDefinition
                    {
                        DisplayName = "交叉泵站区",
                        LayoutVariant = StageLayoutVariant.Crossfire,
                        Skeleton = ArenaSkeletonKind.CrossFireLanes,
                        Rule = StageRule.SupplyHunt,
                        DeviceEffect = StageDeviceEffect.JammerPulse
                    };
                case 2:
                    return new EndlessZoneDefinition
                    {
                        DisplayName = "货运集装箱巷",
                        LayoutVariant = StageLayoutVariant.FreightYard,
                        Skeleton = ArenaSkeletonKind.FreightAisles,
                        Rule = StageRule.AbilitySurge,
                        DeviceEffect = StageDeviceEffect.SupplyCache
                    };
                case 3:
                    return new EndlessZoneDefinition
                    {
                        DisplayName = "低温管廊环",
                        LayoutVariant = StageLayoutVariant.ReactorRing,
                        Skeleton = ArenaSkeletonKind.RingPipeGallery,
                        Rule = StageRule.UltimateSurge,
                        DeviceEffect = StageDeviceEffect.CoolantBurst
                    };
                case 4:
                    return new EndlessZoneDefinition
                    {
                        DisplayName = "L 型装卸枢纽",
                        LayoutVariant = StageLayoutVariant.DockPlatform,
                        Skeleton = ArenaSkeletonKind.LShapeHub,
                        Rule = StageRule.PrecisionTrial,
                        DeviceEffect = StageDeviceEffect.OverdrivePulse
                    };
                case 5:
                    return new EndlessZoneDefinition
                    {
                        DisplayName = "外环高台阵地",
                        LayoutVariant = StageLayoutVariant.OuterCommandGallery,
                        Skeleton = ArenaSkeletonKind.HighlandCommand,
                        Rule = StageRule.FinalStand,
                        DeviceEffect = StageDeviceEffect.ShieldGenerator
                    };
                default:
                    return new EndlessZoneDefinition
                    {
                        DisplayName = "外环接驳训练区",
                        LayoutVariant = StageLayoutVariant.Standard,
                        Skeleton = ArenaSkeletonKind.LegacyCenter,
                        Rule = StageRule.Standard,
                        DeviceEffect = StageDeviceEffect.SupplyCache
                    };
            }
        }

        public static WaveSpec CreateWave(int oneBasedWave)
        {
            int wave = Math.Max(1, oneBasedWave);
            bool bossWave = wave % BossInterval == 0;
            int tier = Math.Min(12, (wave - 1) / BossInterval);
            int assault;
            int rifle;
            int flame = 0;
            int frost = 0;
            int shock = 0;
            int heavy = 0;
            int boss = 0;

            if (bossWave)
            {
                assault = 2 + Math.Min(1, tier / 3);
                rifle = tier >= 2 ? 1 : 0;
                flame = 1;
                shock = wave >= 10 ? 1 : 0;
                boss = 1;
            }
            else
            {
                assault = 2 + Math.Min(2, (wave - 1) / 6);
                rifle = wave >= 2 ? 1 + Math.Min(2, (wave - 2) / 8) : 0;
                flame = wave >= 2 ? 1 + Math.Min(1, (wave - 2) / 10) : 0;
                frost = wave >= 6 ? 1 : 0;
                shock = wave >= 8 ? 1 : 0;
                heavy = wave >= 4 ? 1 : 0;
            }

            List<WaveEntrySpec> entries = new List<WaveEntrySpec>(4);
            if (assault > 0)
                entries.Add(Entry(EnemyKind.Assault, assault));
            if (rifle > 0)
                entries.Add(Entry(EnemyKind.Rifleman, rifle));
            if (flame > 0)
                entries.Add(Entry(EnemyKind.FlameRaider, flame));
            if (frost > 0)
                entries.Add(Entry(EnemyKind.FrostBruiser, frost));
            if (shock > 0)
                entries.Add(Entry(EnemyKind.ShockStalker, shock));
            if (heavy > 0)
                entries.Add(Entry(EnemyKind.Heavy, heavy));
            if (boss > 0)
                entries.Add(Entry(EnemyKind.Boss, boss));

            return new WaveSpec
            {
                Index = wave - 1,
                Entries = entries.ToArray(),
                PreparationSeconds = bossWave ? 2.5f : Math.Max(1.4f, 2.8f - wave * 0.025f),
                WarningSeconds = bossWave ? 1.1f : 0.85f
            };
        }

        public static BossPattern BossPatternForWave(int oneBasedWave)
        {
            int wave = Math.Max(1, oneBasedWave);
            if (wave % BossInterval != 0)
                return BossPattern.Standard;
            int cycle = ((wave / BossInterval) - 1) % 4;
            switch (cycle)
            {
                case 0: return BossPattern.Breacher;
                case 1: return BossPattern.MoltenOverlord;
                case 2: return BossPattern.StormMarshal;
                default: return BossPattern.EclipseWarden;
            }
        }

        public static float EnemyHealthMultiplier(int oneBasedWave)
        {
            int steps = Math.Max(0, Math.Min(60, oneBasedWave - 1));
            return 1f + steps * 0.04f;
        }

        public static float EnemyDamageMultiplier(int oneBasedWave)
        {
            return SurvivalBalanceRules.EndlessDamageMultiplier(oneBasedWave);
        }

        public static float BossHealthMultiplier(int oneBasedWave)
        {
            int steps = Math.Max(0, Math.Min(50, oneBasedWave - 1));
            return 1f + steps * 0.05f;
        }

        public static float BossDamageMultiplier(int oneBasedWave)
        {
            return SurvivalBalanceRules.EndlessBossDamageMultiplier(oneBasedWave);
        }

        public static float AiDifficulty(int oneBasedWave)
        {
            int steps = Math.Max(0, Math.Min(50, oneBasedWave - 1));
            return 1f + steps * 0.0125f;
        }

        public static int CalculateScore(int waveReached, int kills)
        {
            return Math.Max(1, waveReached) * 500 + Math.Max(0, kills) * 100;
        }

        private static WaveEntrySpec Entry(EnemyKind kind, int count)
        {
            return new WaveEntrySpec { Kind = kind, Count = Math.Max(0, count) };
        }
    }
}
