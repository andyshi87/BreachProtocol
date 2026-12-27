using System.Collections.Generic;
using BreachProtocol.Core;
using NUnit.Framework;

namespace BreachProtocol.Tests.EditMode
{
    public sealed class StageLayoutContentEditModeTests
    {
        [Test]
        public void 关卡变体映射覆盖新增中段布局且不挤占旧关卡()
        {
            CampaignSpec campaign = DefaultCatalog.Campaign();
            Assert.That(campaign.GetStage(2).LayoutVariant, Is.EqualTo(StageLayoutVariant.Crossfire));
            Assert.That(campaign.GetStage(4).LayoutVariant, Is.EqualTo(StageLayoutVariant.ReactorRing));
            Assert.That(campaign.GetStage(6).LayoutVariant, Is.EqualTo(StageLayoutVariant.TwinLaneDepot));
            Assert.That(campaign.GetStage(7).LayoutVariant, Is.EqualTo(StageLayoutVariant.CoolingTowerYard));
            Assert.That(campaign.GetStage(8).LayoutVariant, Is.EqualTo(StageLayoutVariant.DockPlatform));
            Assert.That(campaign.GetStage(9).LayoutVariant, Is.EqualTo(StageLayoutVariant.OperationsHub));

            StageLayoutVariant[] expected =
            {
                StageLayoutVariant.BrokenRailHub,
                StageLayoutVariant.CryoPumpRing,
                StageLayoutVariant.RadarWell,
                StageLayoutVariant.OuterCommandGallery,
                StageLayoutVariant.StormCorridor
            };
            HashSet<StageLayoutVariant> seen = new HashSet<StageLayoutVariant>();
            for (int i = 0; i < expected.Length; i++)
            {
                StageLayoutVariant actual = campaign.GetStage(11 + i).LayoutVariant;
                Assert.That(actual, Is.EqualTo(expected[i]));
                Assert.That(seen.Add(actual), Is.True, "第 11 至 15 关不应复用同一个新变体");
            }
        }

        [Test]
        public void 战前情报标签覆盖全部场地终端与首领类型()
        {
            CampaignSpec campaign = DefaultCatalog.Campaign();
            StageSpec finalStage = campaign.GetStage(15);
            Assert.That(CampaignRules.LayoutLabel(finalStage.LayoutVariant), Is.EqualTo("天穹走廊"));
            Assert.That(CampaignRules.DeviceEffectLabel(finalStage.DeviceEffect), Is.EqualTo("首领干扰器"));
            Assert.That(CampaignRules.DeviceEffectSummary(finalStage.DeviceEffect), Does.Contain("首领"));
            Assert.That(CampaignRules.BossPatternLabel(finalStage.BossPattern), Is.EqualTo("天穹执政官"));

            foreach (StageLayoutVariant variant in System.Enum.GetValues(typeof(StageLayoutVariant)))
                Assert.That(CampaignRules.LayoutLabel(variant), Is.Not.Null.And.Not.Empty,
                    "场地 " + variant + " 缺少战前情报标签");
            foreach (StageDeviceEffect effect in System.Enum.GetValues(typeof(StageDeviceEffect)))
            {
                Assert.That(CampaignRules.DeviceEffectLabel(effect), Is.Not.Null.And.Not.Empty,
                    "终端 " + effect + " 缺少战前情报标签");
                Assert.That(CampaignRules.DeviceEffectSummary(effect), Is.Not.Null.And.Not.Empty,
                    "终端 " + effect + " 缺少效果说明");
            }
            foreach (BossPattern pattern in System.Enum.GetValues(typeof(BossPattern)))
                Assert.That(CampaignRules.BossPatternLabel(pattern), Is.Not.Null.And.Not.Empty,
                    "首领 " + pattern + " 缺少战前情报标签");
        }
    }
}
