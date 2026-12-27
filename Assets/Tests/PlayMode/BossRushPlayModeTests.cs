using System.Collections;
using System.IO;
using BreachProtocol.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace BreachProtocol.Tests.PlayMode
{
    public sealed class BossRushPlayModeTests
    {
        [UnitySetUp]
        public IEnumerator 返回主菜单()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("MainMenu");
            for (int i = 0; i < 30; i++)
            {
                yield return null;
                if (BreachGame.Instance && Object.FindObjectOfType<MainMenuController>())
                    break;
            }
            Assert.That(BreachGame.Instance, Is.Not.Null);
            BreachGame.Instance.SetCampaignSavePath(
                Path.Combine(Application.temporaryCachePath, "bp_boss_rush_campaign.json"), true);
        }

        [UnityTest]
        public IEnumerator 首领连战按顺序推进且与战役存档隔离()
        {
            BreachGame game = BreachGame.Instance;
            MainMenuController menu = Object.FindObjectOfType<MainMenuController>();
            bool hasBossRushEntry = false;
            Text[] menuTexts = menu.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < menuTexts.Length; i++)
            {
                if (menuTexts[i].text == "首领连战")
                {
                    hasBossRushEntry = true;
                    break;
                }
            }
            Assert.That(hasBossRushEntry, Is.True, "主菜单应提供首领连战入口");
            int selectedStageBefore = game.SelectedStageIndex;
            int creditsBefore = game.Progress.Credits;

            Assert.That(game.StartBossRush(1), Is.True);
            for (int i = 0; i < 120; i++)
            {
                yield return null;
                if (SceneManager.GetActiveScene().name == "Arena" && game.Arena != null)
                    break;
            }
            Assert.That(game.IsBossRushRun, Is.True);
            Assert.That(game.IsCampaignRun, Is.False);
            Assert.That(game.Arena.IsBossRushMode, Is.True);
            Assert.That(game.Arena.IsCampaignMode, Is.False);
            Assert.That(game.Arena.CurrentStage.Index, Is.EqualTo(5));
            Assert.That(game.AwardFieldLoot(50), Is.Zero);
            Assert.That(game.Progress.Credits, Is.EqualTo(creditsBefore));
            Assert.That(game.SelectedStageIndex, Is.EqualTo(selectedStageBefore));

            Assert.That(game.AdvanceBossRushRound(), Is.True);
            for (int i = 0; i < 120; i++)
            {
                yield return null;
                if (SceneManager.GetActiveScene().name == "Arena" && game.Arena != null &&
                    game.Arena.CurrentStage != null && game.Arena.CurrentStage.Index == 10)
                    break;
            }
            Assert.That(game.Arena.CurrentStage.Index, Is.EqualTo(10));
            Assert.That(game.Arena.IsBossRushMode, Is.True);
            Assert.That(game.Arena.IsCampaignMode, Is.False);
            Assert.That(game.BossRushRound, Is.EqualTo(1));
            Assert.That(game.Progress.Credits, Is.EqualTo(creditsBefore));
        }
    }
}
