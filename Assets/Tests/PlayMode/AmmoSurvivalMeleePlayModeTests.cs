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
    public sealed class AmmoSurvivalMeleePlayModeTests
    {
        [UnitySetUp]
        public IEnumerator 进入干净主菜单并恢复标准弹药()
        {
            Time.timeScale = 1f;
            if (BreachGame.Instance)
            {
                BreachGame.Instance.SetAmmoMode(AmmoMode.Standard);
                BreachGame.Instance.SetDifficulty(DifficultyMode.Standard);
            }
            SceneManager.LoadScene("MainMenu");
            for (int i = 0; i < 40; i++)
            {
                yield return null;
                if (BreachGame.Instance && Object.FindObjectOfType<MainMenuController>())
                    break;
            }
            Assert.That(BreachGame.Instance, Is.Not.Null);
            BreachGame.Instance.SetAmmoMode(AmmoMode.Standard);
            BreachGame.Instance.SetDifficulty(DifficultyMode.Standard);
            BreachGame.Instance.SetCampaignSavePath(
                Path.Combine(Application.temporaryCachePath, "bp_ammo_survival_campaign.json"), true);
            BreachGame.Instance.Progress.HighestUnlockedStage = 20;
        }

        [UnityTearDown]
        public IEnumerator 清理弹药与时间缩放()
        {
            Time.timeScale = 1f;
            if (BreachGame.Instance)
                BreachGame.Instance.SetAmmoMode(AmmoMode.Standard);
            yield return null;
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
            game.Arena.Wave.Stop();
        }

        [UnityTest]
        public IEnumerator 主菜单弹药按钮可切换三档并保存()
        {
            GameObject buttonObject = GameObject.Find("弹药模式切换按钮");
            Assert.That(buttonObject, Is.Not.Null, "主菜单应提供弹药模式切换按钮");
            Button button = buttonObject.GetComponent<Button>();
            Assert.That(button, Is.Not.Null);
            Text label = buttonObject.GetComponentInChildren<Text>();
            Assert.That(label, Is.Not.Null);

            BreachGame game = BreachGame.Instance;
            game.SetAmmoMode(AmmoMode.Standard);
            MainMenuController menu = Object.FindObjectOfType<MainMenuController>();
            menu.RefreshAmmoMode();
            yield return null;
            Assert.That(label.text, Is.EqualTo("弹药：标准弹药"));

            button.onClick.Invoke();
            Assert.That(game.AmmoMode, Is.EqualTo(AmmoMode.InfiniteReserve));
            Assert.That(label.text, Is.EqualTo("弹药：无限备弹"));
            Assert.That(PlayerPrefs.GetInt("BreachProtocol.AmmoMode", -1), Is.EqualTo((int)AmmoMode.InfiniteReserve));

            button.onClick.Invoke();
            Assert.That(game.AmmoMode, Is.EqualTo(AmmoMode.InfiniteMagazine));
            Assert.That(label.text, Is.EqualTo("弹药：无限弹匣"));

            button.onClick.Invoke();
            Assert.That(game.AmmoMode, Is.EqualTo(AmmoMode.Standard));
            Assert.That(label.text, Is.EqualTo("弹药：标准弹药"));
        }

        [UnityTest]
        public IEnumerator 无限弹匣连射不减弹且免换弹_无限备弹打空仍换弹但不耗备弹()
        {
            BreachGame game = BreachGame.Instance;
            game.SetAmmoMode(AmmoMode.InfiniteMagazine);
            Assert.That(game.StartCampaign(1, 1), Is.True);
            yield return 等待进入竞技场();

            WeaponController weapons = game.Arena.Player.Weapons;
            Assert.That(weapons.InfiniteMagazine, Is.True);
            Assert.That(weapons.InfiniteReserve, Is.True);
            int capacity = weapons.CurrentWeapon.Spec.MagazineSize;
            int shotsFired = 0;
            Vector3 origin = game.Arena.Player.transform.position + Vector3.up * 1.5f;
            for (int i = 0; i < capacity + 10; i++)
            {
                weapons.CancelReload();
                if (weapons.ServerTryFire((byte)weapons.CurrentWeaponIndex, origin, Vector3.up, true, out _))
                    shotsFired++;
                weapons.Tick(0.2f, game.Input);
            }
            Assert.That(shotsFired, Is.GreaterThan(capacity), "无限弹匣应允许连续射击超过弹匣容量");
            Assert.That(weapons.CurrentWeapon.Magazine, Is.EqualTo(capacity), "无限弹匣射击后弹匣数量不变");
            Assert.That(weapons.IsReloading, Is.False);
            Assert.That(weapons.ServerTryReload((byte)weapons.CurrentWeaponIndex), Is.False, "无限弹匣拒绝手动换弹");

            Text ammoText = GameObject.Find("弹药") != null
                ? GameObject.Find("弹药").GetComponent<Text>()
                : null;
            Assert.That(ammoText, Is.Not.Null);
            Time.timeScale = 0f;
            yield return null;
            yield return null;
            Assert.That(ammoText.text, Is.EqualTo("∞ / ∞"));
            Time.timeScale = 1f;

            game.SetAmmoMode(AmmoMode.InfiniteReserve);
            Assert.That(game.StartCampaign(1, 1), Is.True);
            yield return 等待进入竞技场();
            weapons = game.Arena.Player.Weapons;
            Assert.That(weapons.InfiniteReserve, Is.True);
            Assert.That(weapons.InfiniteMagazine, Is.False);
            int reserveBefore = weapons.CurrentWeapon.Reserve;
            capacity = weapons.CurrentWeapon.Spec.MagazineSize;
            for (int i = 0; i < capacity + 6; i++)
            {
                weapons.CancelReload();
                weapons.Tick(0.25f, game.Input);
                weapons.ServerTryFire((byte)weapons.CurrentWeaponIndex, origin, Vector3.up, false, out _);
            }
            weapons.CancelReload();
            while (weapons.CurrentWeapon.Magazine > 0)
            {
                weapons.Tick(0.3f, game.Input);
                if (!weapons.ServerTryFire((byte)weapons.CurrentWeaponIndex, origin, Vector3.up, false, out _))
                    break;
            }
            Assert.That(weapons.CurrentWeapon.Magazine, Is.EqualTo(0), "无限备弹模式仍会打空当前弹匣");
            Assert.That(weapons.ServerTryReload((byte)weapons.CurrentWeaponIndex), Is.True);
            Assert.That(weapons.IsReloading, Is.True, "无限备弹模式打空后仍需换弹");
            for (int i = 0; i < 40; i++)
                weapons.Tick(0.1f, game.Input);
            Assert.That(weapons.CurrentWeapon.Magazine, Is.EqualTo(capacity));
            Assert.That(weapons.CurrentWeapon.Reserve, Is.EqualTo(reserveBefore), "无限备弹换弹后储备弹药不减少");
        }

        [UnityTest]
        public IEnumerator 三种元素近战模型与挥砍灼烧减速生效()
        {
            BreachGame game = BreachGame.Instance;
            game.SetAmmoMode(AmmoMode.Standard);
            game.SetDifficulty(DifficultyMode.Standard);
            Assert.That(game.StartCampaign(1, 3), Is.True);
            yield return 等待进入竞技场();

            ArenaController arena = game.Arena;
            PlayerController player = arena.Player;
            Assert.That(FindOpenMeleePair(player.transform.position, out Vector3 spotP, out Vector3 spotE), Is.True,
                "场地内应找到一块无遮挡的近战测试平地");
            Vector3 originPos = player.transform.position;
            player.ClearElementStatuses();
            player.Controller.enabled = false;
            player.transform.position = spotP;
            player.transform.rotation = Quaternion.identity;
            player.Controller.enabled = true;
            Physics.SyncTransforms();

            Time.timeScale = 0f;
            for (int i = RuntimeRegistry.Enemies.Count - 1; i >= 0; i--)
            {
                EnemyController other = RuntimeRegistry.Enemies[i];
                if (other && other.IsAlive)
                    Object.Destroy(other.gameObject);
            }
            yield return null;

            EnemyController frost = arena.SpawnEnemy(EnemyKind.FrostBruiser, spotP + new Vector3(-6f, 0f, 8f));
            EnemyController shock = arena.SpawnEnemy(EnemyKind.ShockStalker, spotP + new Vector3(6f, 0f, 8f));
            EnemyController raider = arena.SpawnEnemy(EnemyKind.FlameRaider, spotE);
            foreach (EnemyController e in new[] { frost, shock, raider })
            {
                Assert.That(e.Spec.IsMelee, Is.True);
                Assert.That(e.Spec.IsElementalMelee, Is.True);
                Assert.That(FindDeepChild(e.transform, "MeleeRightMount"), Is.Not.Null,
                    e.Spec.DisplayName + " 缺少右手近战武器挂点");
            }
            Object.Destroy(frost.gameObject);
            Object.Destroy(shock.gameObject);
            yield return null;

            raider.transform.rotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
            Physics.SyncTransforms();
            Assert.That(player.ElementStatus.MoveSpeedMultiplier(), Is.EqualTo(1f).Within(0.001f));

            for (int step = 0; step < 180 && raider.Combat.MeleeSwingCount == 0; step++)
            {
                player.ReceiveHealing(999f);
                player.Health.RestoreShield(player.Health.MaxShield);
                raider.transform.position = spotE;
                raider.transform.rotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
                Physics.SyncTransforms();
                raider.Perception.Tick(0.1f);
                raider.Combat.Tick(0.1f);
            }
            Time.timeScale = 1f;

            Assert.That(raider.Combat.MeleeSwingCount, Is.GreaterThan(0), "近战敌人应在正面扇形内完成挥砍");
            Assert.That(player.ElementStatus.BurnRemaining, Is.GreaterThan(0f), "炽刃突袭兵命中后应施加灼烧");
            Assert.That(player.ActiveElementHudText, Does.Contain("灼烧"));

            player.ApplyElementStatus(ElementEffectKind.Chill, 0f, 4f, 0.38f);
            Assert.That(player.ElementStatus.MoveSpeedMultiplier(), Is.LessThan(1f), "寒霜应降低玩家移动速度");
            player.ClearElementStatuses();
            player.transform.position = originPos;
        }

        private static Transform FindDeepChild(Transform root, string childName)
        {
            if (!root)
                return null;
            if (root.name == childName)
                return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDeepChild(root.GetChild(i), childName);
                if (found)
                    return found;
            }
            return null;
        }

        private static bool FindOpenMeleePair(Vector3 center, out Vector3 playerPos, out Vector3 enemyPos)
        {
            playerPos = Vector3.zero;
            enemyPos = Vector3.zero;
            Vector3[] directions = { Vector3.forward, Vector3.back, Vector3.right, Vector3.left };
            for (int x = -4; x <= 4; x++)
            {
                for (int z = -4; z <= 4; z++)
                {
                    Vector3 probe = center + new Vector3(x * 3f, 0f, z * 3f);
                    if (!TryGroundAt(probe, out Vector3 groundP))
                        continue;
                    for (int d = 0; d < directions.Length; d++)
                    {
                        Vector3 dir = directions[d];
                        if (!TryGroundAt(groundP + dir * 1.7f, out Vector3 groundE))
                            continue;
                        if (Mathf.Abs(groundE.y - groundP.y) > 0.15f)
                            continue;
                        Vector3 eye = groundP + Vector3.up * 1.15f;
                        Vector3 chest = groundE + Vector3.up * 0.9f;
                        Vector3 toChest = chest - eye;
                        if (Physics.Raycast(eye, toChest.normalized, toChest.magnitude - 0.2f,
                                Layers.GroundMask | (1 << Layers.EnergyWall), QueryTriggerInteraction.Collide))
                            continue;
                        playerPos = groundP + Vector3.up * 0.06f;
                        enemyPos = groundE + Vector3.up * 0.03f;
                        return true;
                    }
                }
            }
            return false;
        }

        private static bool TryGroundAt(Vector3 xz, out Vector3 ground)
        {
            if (Physics.Raycast(new Vector3(xz.x, 30f, xz.z), Vector3.down, out RaycastHit hit, 60f,
                    Layers.GroundMask, QueryTriggerInteraction.Ignore) && hit.normal.y > 0.92f)
            {
                ground = hit.point;
                return true;
            }
            ground = Vector3.zero;
            return false;
        }

        [UnityTest]
        public IEnumerator 清场波次会净化元素并恢复生命护盾()
        {
            BreachGame game = BreachGame.Instance;
            game.SetAmmoMode(AmmoMode.Standard);
            game.SetDifficulty(DifficultyMode.Standard);
            Assert.That(game.StartCampaign(0, 1), Is.True);
            yield return 等待进入竞技场();

            ArenaController arena = game.Arena;
            PlayerController player = arena.Player;
            DamageInfo hit = new DamageInfo
            {
                SourceTeam = Team.EnemyTeam,
                Amount = 90f,
                Point = player.transform.position,
                Direction = Vector3.forward,
                SourceName = "清场恢复测试伤害"
            };
            DamageSystem.Apply(player, in hit);
            player.ApplyElementStatus(ElementEffectKind.Burn, 5f, 5f, 0f);
            float healthBefore = player.Health.Health;
            Assert.That(player.ElementStatus.HasAny, Is.True);

            arena.OnWaveCleared(1);
            Assert.That(player.ElementStatus.HasAny, Is.False, "清场后灼烧和减速应被净化");
            float expectedHeal = player.Health.MaxHealth * SurvivalBalanceRules.WaveClearHealFraction;
            Assert.That(player.Health.Health, Is.EqualTo(Mathf.Min(player.Health.MaxHealth, healthBefore + expectedHeal))
                .Within(0.05f));
        }
 
        [UnityTest]
        public IEnumerator 非灵医角色脱战护盾恢复破阵击杀回血与开局生存实测()
        {
            BreachGame game = BreachGame.Instance;
            game.SetAmmoMode(AmmoMode.Standard);
            game.SetDifficulty(DifficultyMode.Standard);

            game.SelectedHeroIndex = 1;
            Assert.That(game.StartCampaign(1, 2), Is.True);
            yield return 等待进入竞技场();
            PlayerController hunter = game.Arena.Player;
            Assert.That(hunter.Health.MaxShield, Is.EqualTo(45f).Within(0.1f));
            DamageInfo hit = new DamageInfo
            {
                SourceTeam = Team.EnemyTeam,
                Amount = 55f,
                Point = hunter.transform.position,
                Direction = Vector3.forward,
                SourceName = "脱战护盾测试"
            };
            DamageSystem.Apply(hunter, in hit);
            Assert.That(hunter.Health.Shield, Is.LessThan(45f));
            for (int i = 0; i < 80; i++)
                hunter.Tick(0.1f);
            Assert.That(hunter.Health.Shield, Is.EqualTo(45f).Within(0.2f), "猎隼 8 秒未受伤后护盾应回满");

            game.SelectedHeroIndex = 0;
            Assert.That(game.StartCampaign(0, 2), Is.True);
            yield return 等待进入竞技场();
            PlayerController pozhen = game.Arena.Player;
            game.Arena.Wave.Stop();
            DamageInfo hpHit = hit;
            hpHit.SourceTeam = Team.EnemyTeam;
            hpHit.Amount = 70f;
            DamageSystem.Apply(pozhen, in hpHit);
            float pozhenHpBefore = pozhen.Health.Health;
            EnemyController target = game.Arena.SpawnEnemy(EnemyKind.Rifleman,
                pozhen.transform.position + pozhen.transform.forward * 5f);
            Assert.That(target, Is.Not.Null);
            DamageInfo lethal = new DamageInfo
            {
                SourceTeam = Team.PlayerTeam,
                PlayerSource = pozhen,
                Amount = 200f,
                Point = target.AimTransform.position,
                Direction = Vector3.forward,
                SourceName = "破阵测试射击"
            };
            DamageSystem.Apply(target, in lethal);
            Assert.That(target.IsAlive, Is.False, "测试靶兵应被击杀");
            Assert.That(pozhen.Health.Health, Is.GreaterThan(pozhenHpBefore + 13f), "破阵击杀应立刻恢复 14 点生命");

            // 第 16 关真实波次开启，保持 12 秒无操作或原地反击（不开诊断锁血），观察非灵医是否会被开局集火秒掉。
            int[] nonMedicIndices = { 0, 1, 2 };
            foreach (int heroIndex in nonMedicIndices)
            {
                game.SelectedHeroIndex = heroIndex;
                game.SetDifficulty(DifficultyMode.Standard);
                Assert.That(game.StartCampaign(heroIndex, 16), Is.True);
                yield return 等待进入竞技场();
                PlayerController hero = game.Arena.Player;
                UnityEngine.Random.InitState(20261226 + heroIndex);
                game.Arena.Wave.Start();
                float startTime = Time.time;
                while (Time.time - startTime < 12f && hero.IsAlive)
                    yield return null;
                Assert.That(hero.IsAlive, Is.True,
                    hero.Hero.DisplayName + " 在第 16 关真实波次开局 12 秒内不应倒下，剩余生命 " + hero.Health.Health.ToString("0"));
            }
        }
    }
}
