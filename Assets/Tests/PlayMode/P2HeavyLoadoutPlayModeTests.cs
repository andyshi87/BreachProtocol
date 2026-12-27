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
    public sealed class P2HeavyLoadoutPlayModeTests
    {
        private string _savePath;

        [UnitySetUp]
        public IEnumerator 进入干净主菜单并建立独立存档()
        {
            Time.timeScale = 1f;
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
                "bp_p2_heavy_" + Guid.NewGuid().ToString("N") + ".json");
            game.SetCampaignSavePath(_savePath, true);
        }

        [UnityTearDown]
        public IEnumerator 清理独立存档()
        {
            Time.timeScale = 1f;
            DeleteIfExists(_savePath);
            DeleteIfExists(_savePath + ".bak");
            DeleteIfExists(_savePath + ".tmp");
            yield return null;
        }

        [UnityTest]
        public IEnumerator V4研发为初始槽时第三槽可直接切换且不重复生成拾取物()
        {
            BreachGame game = BreachGame.Instance;
            CampaignRules.SetHeavyResearchLevel(game.Progress, InitialHeavyWeapon.V4, 1);
            Assert.That(CampaignRules.TrySetInitialHeavy(game.Progress, InitialHeavyWeapon.V4), Is.True);
            game.SaveCampaignProgress();

            Assert.That(game.StartCampaign(0, 1), Is.True);
            yield return 等待进入竞技场();
            game.Arena.Wave.Stop();
            WeaponController weapons = game.Arena.Player.Weapons;

            Assert.That(weapons.UsesCampaignHeavyLoadout, Is.True);
            Assert.That(weapons.UnlockedMask, Is.EqualTo((byte)0b1011));
            Assert.That(weapons.IsWeaponUnlocked(2), Is.False, "S-12 仍应锁定");
            Assert.That(weapons.IsWeaponUnlocked(3), Is.True, "V-4 应按固定下标解锁");
            Assert.That(weapons.IsWeaponUnlocked(4), Is.False, "AWM 仍应锁定");
            Assert.That(weapons.WeaponIndexForSlot(2), Is.EqualTo(3));
            Assert.That(weapons.WeaponIndexForSlot(3), Is.EqualTo(2));
            Assert.That(weapons.WeaponIndexForSlot(4), Is.EqualTo(4));
            Assert.That(weapons.CurrentWeaponIndex, Is.Zero, "开局仍使用 R-7");
            Assert.That(weapons.CurrentWeaponSlot, Is.Zero);

            Assert.That(weapons.TrySelectSlot(2), Is.True);
            Assert.That(weapons.CurrentWeaponIndex, Is.EqualTo(3));
            Assert.That(weapons.CurrentWeaponSlot, Is.EqualTo(2));
            Assert.That(weapons.TrySelectSlot(3), Is.False, "物理第 4 槽对应未研发的 S-12");
            Assert.That(weapons.CurrentWeaponIndex, Is.EqualTo(3));

            Assert.That(game.Arena.ActivePickups.Exists(pickup =>
                pickup && pickup.Kind == PickupKind.WeaponRailgun), Is.False, "已携带 V-4 不再生成重复拾取物");
            Assert.That(game.Arena.ActivePickups.Exists(pickup =>
                pickup && pickup.Kind == PickupKind.WeaponShotgun), Is.True);
            Assert.That(game.Arena.ActivePickups.Exists(pickup =>
                pickup && pickup.Kind == PickupKind.WeaponSniper), Is.True);
        }

        [UnityTest]
        public IEnumerator AWM研发为初始槽时第三槽为AWM且拾取物仍按固定身份生成()
        {
            BreachGame game = BreachGame.Instance;
            CampaignRules.SetHeavyResearchLevel(game.Progress, InitialHeavyWeapon.AWM, 1);
            Assert.That(CampaignRules.TrySetInitialHeavy(game.Progress, InitialHeavyWeapon.AWM), Is.True);
            game.SaveCampaignProgress();

            Assert.That(game.StartCampaign(0, 1), Is.True);
            yield return 等待进入竞技场();
            game.Arena.Wave.Stop();
            WeaponController weapons = game.Arena.Player.Weapons;

            Assert.That(weapons.UnlockedMask, Is.EqualTo((byte)0b10011));
            Assert.That(weapons.WeaponIndexForSlot(2), Is.EqualTo(4));
            Assert.That(weapons.WeaponIndexForSlot(3), Is.EqualTo(2));
            Assert.That(weapons.WeaponIndexForSlot(4), Is.EqualTo(3));
            Assert.That(weapons.TrySelectSlot(2), Is.True);
            Assert.That(weapons.CurrentWeaponIndex, Is.EqualTo(4));
            Assert.That(weapons.CurrentWeaponSlot, Is.EqualTo(2));
            Assert.That(weapons.TrySelectSlot(3), Is.False);

            Assert.That(game.Arena.ActivePickups.Exists(pickup =>
                pickup && pickup.Kind == PickupKind.WeaponSniper), Is.False, "已携带 AWM 不再生成重复拾取物");
            Assert.That(game.Arena.ActivePickups.Exists(pickup =>
                pickup && pickup.Kind == PickupKind.WeaponShotgun), Is.True);
            Assert.That(game.Arena.ActivePickups.Exists(pickup =>
                pickup && pickup.Kind == PickupKind.WeaponRailgun), Is.True);
        }

        [UnityTest]
        public IEnumerator 无尽模式不受战役初始重武器设置影响()
        {
            BreachGame game = BreachGame.Instance;
            CampaignRules.SetHeavyResearchLevel(game.Progress, InitialHeavyWeapon.AWM, 1);
            Assert.That(CampaignRules.TrySetInitialHeavy(game.Progress, InitialHeavyWeapon.AWM), Is.True);
            game.SaveCampaignProgress();

            Assert.That(game.StartEndless(0), Is.True);
            yield return 等待进入竞技场();
            game.Arena.Wave.Stop();
            WeaponController weapons = game.Arena.Player.Weapons;

            Assert.That(weapons.UsesCampaignHeavyLoadout, Is.False);
            Assert.That(weapons.UnlockedMask, Is.EqualTo((byte)0b011));
            Assert.That(weapons.WeaponIndexForSlot(2), Is.EqualTo(2));
            Assert.That(weapons.WeaponIndexForSlot(3), Is.EqualTo(3));
            Assert.That(weapons.WeaponIndexForSlot(4), Is.EqualTo(4));
            Assert.That(weapons.IsWeaponUnlocked(4), Is.False);
        }

        [UnityTest]
        public IEnumerator 终端可研发重武器并设置初始槽且主菜单同步显示()
        {
            BreachGame game = BreachGame.Instance;
            CampaignRules.Normalize(game.Progress, game.Campaign);
            game.Progress.StageCleared[4] = true;
            game.Progress.HighestUnlockedStage = 6;
            game.Progress.Credits = 1000;
            game.Progress.Alloy = 50;
            game.Progress.DataCores = 5;
            game.SaveCampaignProgress();

            CampaignTerminalPanel terminal = UnityEngine.Object.FindObjectOfType<CampaignTerminalPanel>();
            Assert.That(terminal, Is.Not.Null);
            terminal.Open();
            Button heavyTab = GameObject.Find("重武器研发按钮").GetComponent<Button>();
            Assert.That(heavyTab, Is.Not.Null);
            heavyTab.onClick.Invoke();
            yield return null;

            GameObject card = GameObject.Find("重武器研发S-12 破门霰弹枪");
            Assert.That(card, Is.Not.Null);
            Button action = card.transform.Find("研发按钮").GetComponent<Button>();
            Assert.That(action, Is.Not.Null);
            action.onClick.Invoke();
            yield return null;
            Assert.That(game.Progress.HeavyS12Level, Is.EqualTo(1));
            Assert.That(game.Progress.InitialHeavy, Is.EqualTo(InitialHeavyWeapon.None),
                "研发完成不自动替换初始选择");
            Assert.That(game.Progress.Credits, Is.EqualTo(640));
            Assert.That(game.Progress.Alloy, Is.EqualTo(38));
            Assert.That(game.Progress.DataCores, Is.EqualTo(4));

            action.onClick.Invoke();
            yield return null;
            Assert.That(game.Progress.InitialHeavy, Is.EqualTo(InitialHeavyWeapon.S12));
            terminal.Close();
            yield return null;
            Text summary = GameObject.Find("初始重武器说明").GetComponent<Text>();
            Assert.That(summary.text, Does.Contain("S-12"));
            Assert.That(summary.text, Does.Contain("第 3 槽"));
        }

        private IEnumerator 等待进入竞技场()
        {
            BreachGame game = BreachGame.Instance;
            for (int i = 0; i < 240; i++)
            {
                yield return null;
                if (SceneManager.GetActiveScene().name == "Arena" && game.Arena != null &&
                    game.Arena.Player != null && game.Arena.Wave != null &&
                    game.Arena.Wave.CurrentWaveNumber > 0)
                    break;
            }
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Arena"));
            Assert.That(game.Arena, Is.Not.Null);
            Assert.That(game.Arena.Player, Is.Not.Null);
            Assert.That(game.Arena.Wave, Is.Not.Null);
            Assert.That(game.Arena.Wave.CurrentWaveNumber, Is.GreaterThan(0));
        }

        private static void DeleteIfExists(string path)
        {
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
                File.Delete(path);
        }
    }
}
