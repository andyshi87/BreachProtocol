using System.Collections.Generic;
using BreachProtocol.Core;
using NUnit.Framework;

namespace BreachProtocol.Tests.EditMode
{
    public sealed class P1LayoutAndEndlessEditModeTests
    {
        [Test]
        public void 第二至十五关解析为独立骨架且首关保留旧骨架()
        {
            CampaignSpec campaign = DefaultCatalog.Campaign();
            Assert.That(CampaignRules.ResolveSkeleton(campaign.GetStage(1).Skeleton, campaign.GetStage(1).LayoutVariant),
                Is.EqualTo(ArenaSkeletonKind.LegacyCenter));
            Assert.That(CampaignRules.ResolveSkeleton(ArenaSkeletonKind.LegacyCenter, StageLayoutVariant.Standard),
                Is.EqualTo(ArenaSkeletonKind.LegacyCenter));

            ArenaSkeletonKind previous = ArenaSkeletonKind.LegacyCenter;
            HashSet<ArenaSkeletonKind> seen = new HashSet<ArenaSkeletonKind>();
            for (int stageIndex = 2; stageIndex <= 15; stageIndex++)
            {
                StageSpec stage = campaign.GetStage(stageIndex);
                ArenaSkeletonKind resolved = CampaignRules.ResolveSkeleton(stage.Skeleton, stage.LayoutVariant);
                Assert.That(resolved, Is.Not.EqualTo(ArenaSkeletonKind.LegacyCenter), "第 " + stageIndex + " 关应使用独立空间骨架");
                Assert.That(resolved, Is.Not.EqualTo(previous), "相邻关卡不应复用同一种空间骨架：" + stageIndex);
                seen.Add(resolved);
                previous = resolved;
            }
            Assert.That(seen.Count, Is.EqualTo(14), "第 2 至 15 关每关都应拥有不重复的独立空间骨架");

            for (int stageIndex = 16; stageIndex <= 20; stageIndex++)
            {
                StageSpec stage = campaign.GetStage(stageIndex);
                Assert.That(CampaignRules.ResolveSkeleton(stage.Skeleton, stage.LayoutVariant),
                    Is.EqualTo(ArenaSkeletonKind.LegacyCenter));
            }
        }

        [Test]
        public void 显式骨架覆盖默认映射且空资产回退到布局推导()
        {
            Assert.That(CampaignRules.ResolveSkeleton(ArenaSkeletonKind.LegacyCenter, StageLayoutVariant.Crossfire),
                Is.EqualTo(ArenaSkeletonKind.CrossFireLanes));
            Assert.That(CampaignRules.ResolveSkeleton(ArenaSkeletonKind.LegacyCenter, StageLayoutVariant.ReactorRing),
                Is.EqualTo(ArenaSkeletonKind.RingPipeGallery));
            Assert.That(CampaignRules.ResolveSkeleton(ArenaSkeletonKind.SunkenTrench, StageLayoutVariant.Crossfire),
                Is.EqualTo(ArenaSkeletonKind.SunkenTrench));
        }

        [Test]
        public void 无尽分区按首领波次轮换并在第三十一波进入下一轮循环()
        {
            Assert.That(EndlessRules.ZoneForWave(1).DisplayIndex, Is.EqualTo(0));
            Assert.That(EndlessRules.ZoneForWave(5).DisplayIndex, Is.EqualTo(0));
            Assert.That(EndlessRules.ZoneForWave(6).DisplayIndex, Is.EqualTo(1));
            Assert.That(EndlessRules.ZoneForWave(10).DisplayIndex, Is.EqualTo(1));
            Assert.That(EndlessRules.ZoneForWave(11).DisplayIndex, Is.EqualTo(2));
            Assert.That(EndlessRules.ZoneForWave(26).DisplayIndex, Is.EqualTo(5));
            Assert.That(EndlessRules.ZoneForWave(30).DisplayIndex, Is.EqualTo(5));
            Assert.That(EndlessRules.ZoneForWave(31).DisplayIndex, Is.EqualTo(6));
            Assert.That(EndlessRules.ZoneForWave(31).CycleIndex, Is.EqualTo(1));
            Assert.That(EndlessRules.ZoneForWave(31).Skeleton, Is.EqualTo(ArenaSkeletonKind.LegacyCenter));

            for (int slot = 1; slot <= 5; slot++)
            {
                int wave = slot * EndlessRules.ZoneWaveSpan + 1;
                StageSpec zoneStage = EndlessRules.CreateZoneStage(wave);
                Assert.That(zoneStage.Skeleton, Is.Not.EqualTo(ArenaSkeletonKind.LegacyCenter));
                Assert.That(zoneStage.DeviceEffect, Is.Not.EqualTo(StageDeviceEffect.None));
                Assert.That(zoneStage.Rule, Is.Not.EqualTo(StageRule.Standard));
                Assert.That(CampaignRules.ResolveSkeleton(zoneStage.Skeleton, zoneStage.LayoutVariant),
                    Is.EqualTo(zoneStage.Skeleton));
            }

            WaveSpec bossWave = EndlessRules.CreateWave(5);
            bool hasBoss = false;
            for (int i = 0; i < bossWave.Entries.Length; i++)
                if (bossWave.Entries[i].Kind == EnemyKind.Boss && bossWave.Entries[i].Count > 0)
                    hasBoss = true;
            Assert.That(hasBoss, Is.True);
            Assert.That(EndlessRules.BossPatternForWave(5), Is.EqualTo(BossPattern.Breacher));
        }

        [Test]
        public void 作战终端场地标签对第2至15关显示骨架名而对第1和16至20关保留地标名()
        {
            CampaignSpec campaign = DefaultCatalog.Campaign();
            for (int i = 2; i <= 15; i++)
            {
                StageSpec stage = campaign.GetStage(i);
                ArenaSkeletonKind skeleton = CampaignRules.ResolveSkeleton(stage.Skeleton, stage.LayoutVariant);
                Assert.That(skeleton, Is.Not.EqualTo(ArenaSkeletonKind.LegacyCenter));
                Assert.That(CampaignRules.SkeletonLabel(skeleton), Does.Contain("骨架"));
            }
            Assert.That(campaign.GetStage(1).Skeleton, Is.EqualTo(ArenaSkeletonKind.LegacyCenter));
            Assert.That(campaign.GetStage(16).Skeleton, Is.EqualTo(ArenaSkeletonKind.LegacyCenter));
        }
    }
}
