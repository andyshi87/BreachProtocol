using BreachProtocol.Core;
using NUnit.Framework;

namespace BreachProtocol.Tests.EditMode
{
    public sealed class BossRushRulesEditModeTests
    {
        [Test]
        public void 首领连战固定四个首领并继承原关卡模式()
        {
            CampaignSpec campaign = DefaultCatalog.Campaign();
            Assert.That(BossRushRules.RoundCount, Is.EqualTo(4));
            Assert.That(BossRushRules.GetBossStageIndex(-1), Is.Zero);
            Assert.That(BossRushRules.GetBossStageIndex(4), Is.Zero);

            int[] expectedIndices = { 5, 10, 15, 20 };
            for (int i = 0; i < expectedIndices.Length; i++)
            {
                StageSpec source = campaign.GetStage(expectedIndices[i]);
                StageSpec round = BossRushRules.CreateRound(campaign, i);
                Assert.That(round, Is.Not.Null);
                Assert.That(round.Index, Is.EqualTo(source.Index));
                Assert.That(round.IsBossStage, Is.True);
                Assert.That(round.BossPattern, Is.EqualTo(source.BossPattern));
                Assert.That(round.LayoutVariant, Is.EqualTo(source.LayoutVariant));
                Assert.That(round.DeviceEffect, Is.EqualTo(source.DeviceEffect));
                Assert.That(round.Rule, Is.EqualTo(source.Rule));
                Assert.That(round.ClearReward.Credits, Is.Zero);
                Assert.That(round.ClearReward.Alloy, Is.Zero);
                Assert.That(round.ClearReward.DataCores, Is.Zero);
                Assert.That(round.Waves, Has.Length.EqualTo(1));
                Assert.That(ContainsBoss(round.Waves[0]), Is.True);
            }
        }

        [Test]
        public void 首领连战波次为独立副本不会改写原战役()
        {
            CampaignSpec campaign = DefaultCatalog.Campaign();
            StageSpec source = campaign.GetStage(20);
            StageSpec round = BossRushRules.CreateRound(campaign, 3);
            int sourceWaveIndex = source.Waves.Length - 1;
            int originalCount = source.Waves[sourceWaveIndex].Entries[0].Count;

            round.Waves[0].Entries[0].Count = originalCount + 77;

            Assert.That(source.Waves[sourceWaveIndex].Entries[0].Count, Is.EqualTo(originalCount));
            Assert.That(round.Waves[0], Is.Not.SameAs(source.Waves[sourceWaveIndex]));
            Assert.That(BossRushRules.HasCompleteRoster(campaign), Is.True);
        }

        private static bool ContainsBoss(WaveSpec wave)
        {
            if (wave == null || wave.Entries == null)
                return false;
            for (int i = 0; i < wave.Entries.Length; i++)
            {
                if (wave.Entries[i] != null && wave.Entries[i].Kind == EnemyKind.Boss &&
                    wave.Entries[i].Count > 0)
                    return true;
            }
            return false;
        }
    }
}
