using System;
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
    public sealed class P2AmmoIsolationPlayModeTests
    {
        private string _savePath;

        [UnitySetUp]
        public IEnumerator 进入干净主菜单并建立独立存档()
        {
            Time.timeScale = 1f;
            if (BreachGame.Instance)
                BreachGame.Instance.SetAmmoMode(AmmoMode.Standard);
            SceneManager.LoadScene("MainMenu");
            for (int i = 0; i < 40; i++)
            {
                yield return null;
                if (BreachGame.Instance && UnityEngine.Object.FindObjectOfType<MainMenuController>())
                    break;
            }
            Assert.That(BreachGame.Instance, Is.Not.Null);
            BreachGame game = BreachGame.Instance;
            game.SetAmmoMode(AmmoMode.Standard);
            game.SetDifficulty(DifficultyMode.Standard);
            _savePath = Path.Combine(Application.temporaryCachePath,
                "bp_p2_ammo_" + Guid.NewGuid().ToString("N") + ".json");
            game.SetCampaignSavePath(_savePath, true);
        }

        [UnityTearDown]
        public IEnumerator 恢复标准弹药并清理独立存档()
        {
            Time.timeScale = 1f;
            if (BreachGame.Instance)
                BreachGame.Instance.SetAmmoMode(AmmoMode.Standard);
            DeleteIfExists(_savePath);
            DeleteIfExists(_savePath + ".bak");
            DeleteIfExists(_savePath + ".tmp");
            yield return null;
        }

        [UnityTest]
        public IEnumerator 无限弹匣开局只结算重复档补给且运行中切回标准不补记解锁()
        {
            BreachGame game = BreachGame.Instance;
            game.SetAmmoMode(AmmoMode.InfiniteMagazine);
            Assert.That(game.StartCampaign(0, 1), Is.True);
            yield return 等待进入竞技场();
            game.Arena.Wave.Stop();
            Assert.That(game.ActiveRunAmmoMode, Is.EqualTo(AmmoMode.InfiniteMagazine));

            StageSpec stage = game.Campaign.GetStage(1);
            LootRewardSpec expected = CampaignRules.CalculateStageReward(stage, false,
                game.Campaign.RepeatClearRewardMultiplier, 0);
            game.SetAmmoMode(AmmoMode.Standard);

            Assert.That(game.RecordStageClear(stage, out LootRewardSpec reward, out bool firstClear,
                out bool formalClear), Is.True);
            Assert.That(game.ActiveRunAmmoMode, Is.EqualTo(AmmoMode.InfiniteMagazine));
            Assert.That(formalClear, Is.False);
            Assert.That(firstClear, Is.False);
            Assert.That(reward.Credits, Is.EqualTo(expected.Credits));
            Assert.That(game.Progress.Credits, Is.EqualTo(expected.Credits));
            Assert.That(game.Progress.StageCleared[0], Is.False);
            Assert.That(game.Progress.HighestUnlockedStage, Is.EqualTo(1));
            Assert.That(game.SelectedStageIndex, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator 无限备弹可发首通奖励并推进正式最高关卡()
        {
            BreachGame game = BreachGame.Instance;
            game.SetAmmoMode(AmmoMode.InfiniteReserve);
            Assert.That(game.StartCampaign(0, 1), Is.True);
            yield return 等待进入竞技场();
            game.Arena.Wave.Stop();

            StageSpec stage = game.Campaign.GetStage(1);
            Assert.That(game.RecordStageClear(stage, out LootRewardSpec reward, out bool firstClear,
                out bool formalClear), Is.True);
            Assert.That(formalClear, Is.True);
            Assert.That(firstClear, Is.True);
            Assert.That(reward.Credits, Is.EqualTo(stage.ClearReward.Credits));
            Assert.That(game.Progress.StageCleared[0], Is.True);
            Assert.That(game.Progress.HighestUnlockedStage, Is.EqualTo(2));
            Assert.That(game.SelectedStageIndex, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator 无限备弹无尽开局不写最佳纪录且运行中改标准仍无效()
        {
            BreachGame game = BreachGame.Instance;
            game.SetAmmoMode(AmmoMode.InfiniteReserve);
            Assert.That(game.StartEndless(0), Is.True);
            yield return 等待进入竞技场();
            game.Arena.Wave.Stop();
            int bestWave = game.EndlessBestWave;
            int bestKills = game.EndlessBestKills;
            int bestScore = game.EndlessBestScore;
            game.Stats.WaveReached = Mathf.Max(1000, bestWave + 100);
            game.Stats.Kills = Mathf.Max(10000, bestKills + 1000);
            game.SetAmmoMode(AmmoMode.Standard);

            Assert.That(game.RecordEndlessRun(), Is.False);
            Assert.That(game.ActiveRunAmmoMode, Is.EqualTo(AmmoMode.InfiniteReserve));
            Assert.That(game.EndlessBestWave, Is.EqualTo(bestWave));
            Assert.That(game.EndlessBestKills, Is.EqualTo(bestKills));
            Assert.That(game.EndlessBestScore, Is.EqualTo(bestScore));
        }

        [UnityTest]
        public IEnumerator 非标准弹药首领连战保留当前轮数但不写最佳纪录()
        {
            BreachGame game = BreachGame.Instance;
            game.SetAmmoMode(AmmoMode.InfiniteReserve);
            Assert.That(game.StartBossRush(0), Is.True);
            yield return 等待进入竞技场();
            game.Arena.Wave.Stop();
            int bestRounds = game.BossRushBestRounds;
            float bestTime = game.BossRushBestTimeSeconds;
            int completions = game.BossRushCompletions;

            game.RecordBossRushRoundClear();

            Assert.That(game.BossRushClearedRounds, Is.EqualTo(1));
            Assert.That(game.BossRushBestRounds, Is.EqualTo(bestRounds));
            Assert.That(game.BossRushBestTimeSeconds, Is.EqualTo(bestTime));
            Assert.That(game.BossRushCompletions, Is.EqualTo(completions));
        }

        [UnityTest]
        public IEnumerator 主菜单明确提示无限弹匣不推进解锁且不计纪录()
        {
            BreachGame game = BreachGame.Instance;
            game.SetAmmoMode(AmmoMode.InfiniteMagazine);
            MainMenuController menu = UnityEngine.Object.FindObjectOfType<MainMenuController>();
            menu.RefreshAmmoMode();
            yield return null;
            bool found = false;
            Text[] texts = UnityEngine.Object.FindObjectsOfType<Text>();
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i].text.Contains("不推进解锁") && texts[i].text.Contains("不计最佳纪录"))
                {
                    found = true;
                    break;
                }
            }
            Assert.That(found, Is.True);
        }

        private IEnumerator 等待进入竞技场()
        {
            BreachGame game = BreachGame.Instance;
            for (int i = 0; i < 180; i++)
            {
                yield return null;
                if (SceneManager.GetActiveScene().name == "Arena" && game.Arena != null &&
                    game.Arena.Player != null && game.Arena.Wave != null)
                    break;
            }
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Arena"));
            Assert.That(game.Arena, Is.Not.Null);
            Assert.That(game.Arena.Wave, Is.Not.Null);
        }

        private static void DeleteIfExists(string path)
        {
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
                File.Delete(path);
        }
    }
}
