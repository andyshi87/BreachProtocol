using System;

namespace BreachProtocol.Core
{
    public static class BossRushRules
    {
        private static readonly int[] BossStageIndices = { 5, 10, 15, 20 };

        public static int RoundCount => BossStageIndices.Length;

        public static int GetBossStageIndex(int roundIndex)
        {
            if (roundIndex < 0 || roundIndex >= BossStageIndices.Length)
                return 0;
            return BossStageIndices[roundIndex];
        }

        public static StageSpec CreateRound(CampaignSpec campaign, int roundIndex)
        {
            if (campaign == null || roundIndex < 0 || roundIndex >= BossStageIndices.Length)
                return null;
            StageSpec source = campaign.GetStage(BossStageIndices[roundIndex]);
            if (source == null || !source.IsBossStage)
                return null;

            WaveSpec finalWave = FindBossWave(source);
            if (finalWave == null || finalWave.Entries == null || finalWave.Entries.Length == 0)
                return null;
            WaveEntrySpec[] entries = new WaveEntrySpec[finalWave.Entries.Length];
            for (int i = 0; i < entries.Length; i++)
            {
                WaveEntrySpec entry = finalWave.Entries[i];
                entries[i] = new WaveEntrySpec
                {
                    Kind = entry.Kind,
                    Count = Math.Max(1, entry.Count)
                };
            }

            WaveSpec roundWave = new WaveSpec
            {
                Index = 1,
                Entries = entries,
                PreparationSeconds = Math.Min(Math.Max(finalWave.PreparationSeconds, 1.5f), 2.5f),
                WarningSeconds = Math.Min(Math.Max(finalWave.WarningSeconds, 1.0f), 1.5f)
            };
            return new StageSpec
            {
                Index = source.Index,
                DisplayName = source.DisplayName,
                SectorCode = source.SectorCode,
                Description = "首领连战第 " + (roundIndex + 1) + " 轮：" + source.BossName +
                              "。战斗不计入战役奖励与补给强化。",
                BossStage = true,
                BossName = source.BossName,
                EnemyHealthMultiplier = source.EnemyHealthMultiplier,
                EnemyDamageMultiplier = source.EnemyDamageMultiplier,
                BossHealthMultiplier = source.BossHealthMultiplier,
                BossDamageMultiplier = source.BossDamageMultiplier,
                BossPattern = source.BossPattern,
                LayoutVariant = source.LayoutVariant,
                DeviceEffect = source.DeviceEffect,
                Rule = source.Rule,
                AiDifficulty = source.AiDifficulty,
                Waves = new[] { roundWave },
                ClearReward = new LootRewardSpec()
            };
        }

        public static bool HasCompleteRoster(CampaignSpec campaign)
        {
            for (int i = 0; i < BossStageIndices.Length; i++)
            {
                if (CreateRound(campaign, i) == null)
                    return false;
            }
            return true;
        }

        private static WaveSpec FindBossWave(StageSpec stage)
        {
            if (stage.Waves == null)
                return null;
            for (int w = stage.Waves.Length - 1; w >= 0; w--)
            {
                WaveSpec wave = stage.Waves[w];
                if (wave == null || wave.Entries == null)
                    continue;
                for (int e = 0; e < wave.Entries.Length; e++)
                {
                    if (wave.Entries[e] != null && wave.Entries[e].Kind == EnemyKind.Boss &&
                        wave.Entries[e].Count > 0)
                        return wave;
                }
            }
            return null;
        }
    }
}
