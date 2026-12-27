using BreachProtocol.Core;
using NUnit.Framework;

namespace BreachProtocol.Tests.EditMode
{
    public sealed class P2FoundationEditModeTests
    {
        [Test]
        public void 三档弹药的战役解锁奖励与纪录资格符合甲方案()
        {
            Assert.That(AmmoEligibilityRules.AllowsCampaignClear(AmmoMode.Standard), Is.True);
            Assert.That(AmmoEligibilityRules.AllowsCampaignClear(AmmoMode.InfiniteReserve), Is.True);
            Assert.That(AmmoEligibilityRules.AllowsCampaignClear(AmmoMode.InfiniteMagazine), Is.False);
            Assert.That(AmmoEligibilityRules.AllowsFirstClearReward(AmmoMode.InfiniteReserve), Is.True);
            Assert.That(AmmoEligibilityRules.AllowsFirstClearReward(AmmoMode.InfiniteMagazine), Is.False);

            for (int i = 0; i < AmmoModeRules.OptionCount; i++)
            {
                AmmoMode mode = (AmmoMode)i;
                Assert.That(AmmoEligibilityRules.AllowsRepeatClearReward(mode), Is.True);
                Assert.That(AmmoEligibilityRules.AllowsFailureSalvage(mode), Is.True);
                Assert.That(AmmoEligibilityRules.AllowsEndlessRecord(mode),
                    Is.EqualTo(mode == AmmoMode.Standard));
                Assert.That(AmmoEligibilityRules.AllowsBossRushRecord(mode),
                    Is.EqualTo(mode == AmmoMode.Standard));
            }
        }

        [Test]
        public void 重武器初始第三槽按武器身份重排并保持五把武器()
        {
            Assert.That(string.Join(",", HeavyWeaponLoadoutRules.OrderedWeaponIds(InitialHeavyWeapon.None)),
                Is.EqualTo("r7,p9,s12,v4,awm"));
            Assert.That(string.Join(",", HeavyWeaponLoadoutRules.OrderedWeaponIds(InitialHeavyWeapon.V4)),
                Is.EqualTo("r7,p9,v4,s12,awm"));
            Assert.That(string.Join(",", HeavyWeaponLoadoutRules.OrderedWeaponIds(InitialHeavyWeapon.AWM)),
                Is.EqualTo("r7,p9,awm,s12,v4"));
            Assert.That(HeavyWeaponLoadoutRules.InitialUnlockedMask(InitialHeavyWeapon.None),
                Is.EqualTo(0b011));
            Assert.That(HeavyWeaponLoadoutRules.InitialUnlockedMask(InitialHeavyWeapon.V4),
                Is.EqualTo(0b111));
            Assert.That(HeavyWeaponLoadoutRules.CanonicalIndex("s12"), Is.EqualTo(2));
            Assert.That(HeavyWeaponLoadoutRules.CanonicalIndex("awm"), Is.EqualTo(4));
        }

        [Test]
        public void 未研发的重武器选择会被归一为不携带()
        {
            CampaignProgress progress = new CampaignProgress
            {
                InitialHeavy = InitialHeavyWeapon.AWM
            };

            CampaignRules.Normalize(progress, DefaultCatalog.Campaign());

            Assert.That(progress.InitialHeavy, Is.EqualTo(InitialHeavyWeapon.None));
            Assert.That(CampaignRules.TrySetInitialHeavy(progress, InitialHeavyWeapon.AWM), Is.False);

            progress.HeavyAWMLevel = 1;
            Assert.That(CampaignRules.TrySetInitialHeavy(progress, InitialHeavyWeapon.AWM), Is.True);
            Assert.That(CampaignRules.ResolveInitialHeavy(progress), Is.EqualTo(InitialHeavyWeapon.AWM));
        }

        [Test]
        public void 无限备弹正式解锁而无限弹匣只结算重复档补给()
        {
            CampaignSpec campaign = DefaultCatalog.Campaign();
            StageSpec stage = campaign.GetStage(1);

            CampaignProgress reserve = new CampaignProgress { HighestUnlockedStage = 1 };
            Assert.That(CampaignRules.ApplyStageClearForMode(reserve, campaign, stage, 1f,
                AmmoMode.InfiniteReserve, out LootRewardSpec reserveReward, out bool reserveFirst,
                out bool reserveFormal), Is.True);
            Assert.That(reserveFormal, Is.True);
            Assert.That(reserveFirst, Is.True);
            Assert.That(reserve.StageCleared[0], Is.True);
            Assert.That(reserve.HighestUnlockedStage, Is.EqualTo(2));
            Assert.That(reserveReward.Credits, Is.EqualTo(stage.ClearReward.Credits));

            CampaignProgress magazine = new CampaignProgress { HighestUnlockedStage = 1 };
            LootRewardSpec expected = CampaignRules.CalculateStageReward(stage, false,
                campaign.RepeatClearRewardMultiplier, 0);
            Assert.That(CampaignRules.ApplyStageClearForMode(magazine, campaign, stage, 1f,
                AmmoMode.InfiniteMagazine, out LootRewardSpec magazineReward, out bool magazineFirst,
                out bool magazineFormal), Is.True);
            Assert.That(magazineFormal, Is.False);
            Assert.That(magazineFirst, Is.False);
            Assert.That(magazine.StageCleared[0], Is.False);
            Assert.That(magazine.HighestUnlockedStage, Is.EqualTo(1));
            Assert.That(magazineReward.Credits, Is.EqualTo(expected.Credits));
            Assert.That(magazine.Credits, Is.EqualTo(expected.Credits));
        }
    }
}
