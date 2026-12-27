using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BreachProtocol.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace BreachProtocol.Tests.PlayMode
{
    public sealed class NewModesPlayModeTests
    {
        [UnitySetUp]
        public IEnumerator 返回主菜单并恢复标准难度()
        {
            if (BreachGame.Instance)
                BreachGame.Instance.SetDifficulty(DifficultyMode.Standard);
            Time.timeScale = 1f;
            SceneManager.LoadScene("MainMenu");
            for (int i = 0; i < 30; i++)
            {
                yield return null;
                if (BreachGame.Instance && Object.FindObjectOfType<MainMenuController>())
                    break;
            }
            Assert.That(BreachGame.Instance, Is.Not.Null);
            BreachGame.Instance.SetDifficulty(DifficultyMode.Standard);
            BreachGame.Instance.SetCampaignSavePath(
                Path.Combine(Application.temporaryCachePath, "bp_new_modes_campaign.json"), true);
        }

        [UnityTearDown]
        public IEnumerator 清理测试状态()
        {
            Time.timeScale = 1f;
            if (BreachGame.Instance)
                BreachGame.Instance.SetDifficulty(DifficultyMode.Standard);
            yield return null;
        }

        private IEnumerator 进入竞技场()
        {
            BreachGame game = BreachGame.Instance;
            for (int i = 0; i < 160; i++)
            {
                yield return null;
                if (SceneManager.GetActiveScene().name == "Arena" && game.Arena != null)
                    break;
            }
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Arena"));
            Assert.That(game.Arena, Is.Not.Null);
            Assert.That(game.Arena.Player, Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator 主菜单提供难度训练靶场和无尽生存入口()
        {
            bool hasDifficulty = false;
            bool hasTraining = false;
            bool hasEndless = false;
            Text[] texts = Object.FindObjectsOfType<Text>();
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i].text == "难度：标准")
                    hasDifficulty = true;
                if (texts[i].text == "训练靶场")
                    hasTraining = true;
                if (texts[i].text.StartsWith("无尽生存"))
                    hasEndless = true;
            }
            Assert.That(hasDifficulty, Is.True, "主菜单应展示当前难度并可切换");
            Assert.That(hasTraining, Is.True, "主菜单应提供训练靶场入口");
            Assert.That(hasEndless, Is.True, "主菜单应提供无尽生存入口");

            BreachGame game = BreachGame.Instance;
            Assert.That(game.CycleDifficulty(), Is.EqualTo(DifficultyMode.Hard));
            Assert.That(game.CycleDifficulty(), Is.EqualTo(DifficultyMode.Standard));
            yield return null;
        }

        [UnityTest]
        public IEnumerator 困难难度会提高敌人生命与伤害()
        {
            BreachGame game = BreachGame.Instance;
            game.SetDifficulty(DifficultyMode.Hard);
            game.Progress.HighestUnlockedStage = Mathf.Max(1, game.Progress.HighestUnlockedStage);
            Assert.That(game.StartCampaign(0, 1), Is.True);
            yield return 进入竞技场();
            ArenaController arena = game.Arena;
            arena.Wave.Stop();
            EnemySpec source = game.Config.GetEnemySpecs()[0];
            StageSpec stage = arena.CurrentStage;
            EnemyController enemy = arena.SpawnEnemy(EnemyKind.Assault, arena.EnemySpawnPoints[0]);
            float expectedHealth = source.MaxHealth * stage.EnemyHealthMultiplier *
                                   DifficultyRules.EnemyHealthMultiplier(DifficultyMode.Hard);
            float expectedDamage = source.DamagePerShot * stage.EnemyDamageMultiplier *
                                   DifficultyRules.EnemyDamageMultiplier(DifficultyMode.Hard);
            Assert.That(enemy.Spec.MaxHealth, Is.EqualTo(expectedHealth).Within(0.05f));
            Assert.That(enemy.Spec.DamagePerShot, Is.EqualTo(expectedDamage).Within(0.01f));
            arena.Wave.Stop();
        }

        [UnityTest]
        public IEnumerator 训练靶场不刷敌人且解锁全武器无限备弹并记录靶场积分()
        {
            BreachGame game = BreachGame.Instance;
            Assert.That(game.StartTrainingRange(0), Is.True);
            yield return 进入竞技场();
            ArenaController arena = game.Arena;
            WeaponController weapons = arena.Player.Weapons;
            Assert.That(game.IsTrainingRangeRun, Is.True);
            Assert.That(arena.IsTrainingMode, Is.True);
            Assert.That(arena.IsCampaignMode, Is.False);
            Assert.That(arena.Wave.Finished, Is.True);
            Assert.That(arena.Wave.IsEndlessWaveStream, Is.False);
            Assert.That(arena.AliveEnemyCount, Is.Zero);
            Assert.That(arena.TrainingTargets.Count, Is.EqualTo(TrainingRules.TargetCount));
            Assert.That(Mathf.Abs(arena.TrainingTargets[0].transform.position.x -
                                  arena.TrainingTargets[1].transform.position.x), Is.GreaterThan(6f),
                "中央上下两排训练靶应左右错开，不能前后重叠");
            Assert.That(GameObject.Find("训练射击线"), Is.Not.Null,
                "训练场应提供可见的射击线标识");
            for (int i = 0; i < weapons.WeaponCount; i++)
                Assert.That(weapons.IsWeaponUnlocked(i), Is.True, "靶场应解锁全部五把武器");
            Assert.That(weapons.InfiniteReserve, Is.True, "靶场备弹应为无限");

            int creditsBefore = game.Progress.Credits;
            TrainingTarget target = arena.TrainingTargets[0];
            DamageInfo info = new DamageInfo
            {
                SourceTeam = Team.PlayerTeam,
                PlayerSource = arena.Player,
                Amount = 36f,
                Point = target.AimTransform.position,
                Direction = Vector3.forward,
                HitZone = HitZoneType.Torso,
                SourceName = "训练测试"
            };
            float applied = DamageSystem.Apply(target, in info);
            Assert.That(applied, Is.EqualTo(36f).Within(0.01f));
            Assert.That(target.HitCount, Is.EqualTo(1));
            Assert.That(target.IsAlive, Is.True, "训练靶命中后应保留，便于连续计分");
            Assert.That(arena.TrainingHits, Is.EqualTo(1));
            Assert.That(arena.TrainingScore, Is.EqualTo(36));
            Assert.That(game.Progress.Credits, Is.EqualTo(creditsBefore),
                "靶场计分不能写入战役信用点");
            Assert.That(arena.Player.Hero.Id, Is.EqualTo(HeroId.Pozhen));
        }

        [UnityTest]
        public IEnumerator 训练靶场五把武器均能通过权威射线命中靶子()
        {
            BreachGame game = BreachGame.Instance;
            Assert.That(game.StartTrainingRange(0), Is.True);
            yield return 进入竞技场();
            ArenaController arena = game.Arena;
            WeaponController weapons = arena.Player.Weapons;
            TrainingTarget target = arena.TrainingTargets[0];

            for (int weaponIndex = 0; weaponIndex < weapons.WeaponCount; weaponIndex++)
            {
                if (weapons.CurrentWeaponIndex != weaponIndex)
                    Assert.That(weapons.ServerTrySwitch((byte)weaponIndex), Is.True);
                yield return new WaitForSecondsRealtime(1.1f);

                Vector3 point = target.AimTransform.position;
                Vector3 origin = point + Vector3.back * 3f;
                Vector3 direction = point - origin;
                Physics.SyncTransforms();
                int hitsBefore = target.HitCount;
                bool fired = weapons.ServerTryFire((byte)weaponIndex, origin, direction, true,
                    out ShotOutcome outcome);

                Assert.That(fired, Is.True, "第 " + (weaponIndex + 1) + " 把武器应能正常开火");
                Assert.That(outcome.HitEnemy, Is.True,
                    "第 " + (weaponIndex + 1) + " 把武器的射线应命中训练靶");
                Assert.That(target.HitCount, Is.GreaterThan(hitsBefore),
                    "命中后应累加训练靶计数");
            }

            Assert.That(arena.TrainingHits, Is.GreaterThanOrEqualTo(weapons.WeaponCount));
            Assert.That(arena.TrainingScore, Is.GreaterThan(0));
        }

        [UnityTest]
        public IEnumerator 训练靶场重置成绩会清空统计且保持当前训练()
        {
            BreachGame game = BreachGame.Instance;
            Assert.That(game.StartTrainingRange(0), Is.True);
            yield return 进入竞技场();
            ArenaController arena = game.Arena;
            TrainingTarget target = arena.TrainingTargets[0];
            DamageInfo info = new DamageInfo
            {
                SourceTeam = Team.PlayerTeam,
                PlayerSource = arena.Player,
                Amount = 36f,
                Point = target.AimTransform.position,
                Direction = Vector3.forward,
                HitZone = HitZoneType.Head,
                SourceName = "训练重置测试"
            };
            DamageSystem.Apply(target, in info);
            Assert.That(arena.TrainingHits, Is.EqualTo(1));
            Assert.That(arena.TrainingScore, Is.GreaterThan(0));
            Assert.That(target.HitCount, Is.EqualTo(1));
            Assert.That(game.Stats.DamageDealt, Is.GreaterThan(0f));

            arena.ResetTrainingStats();
            yield return null;

            Assert.That(arena.IsTrainingMode, Is.True);
            Assert.That(arena.IsEnded, Is.False, "重置成绩后应继续留在当前训练场");
            Assert.That(arena.TrainingHits, Is.Zero);
            Assert.That(arena.TrainingHeadshots, Is.Zero);
            Assert.That(arena.TrainingScore, Is.Zero);
            Assert.That(target.HitCount, Is.Zero);
            Assert.That(game.Stats.DamageDealt, Is.Zero);
            Assert.That(arena.TrainingTargets.Count, Is.EqualTo(TrainingRules.TargetCount));
        }

        [UnityTest]
        public IEnumerator 训练靶场结束训练会显示专用报告且不发战役奖励()
        {
            BreachGame game = BreachGame.Instance;
            Assert.That(game.StartTrainingRange(0), Is.True);
            yield return 进入竞技场();
            ArenaController arena = game.Arena;
            TrainingTarget target = arena.TrainingTargets[0];
            DamageInfo info = new DamageInfo
            {
                SourceTeam = Team.PlayerTeam,
                PlayerSource = arena.Player,
                Amount = 30f,
                Point = target.AimTransform.position,
                Direction = Vector3.forward,
                HitZone = HitZoneType.Head,
                SourceName = "训练报告测试"
            };
            DamageSystem.Apply(target, in info);
            int creditsBefore = game.Progress.Credits;

            arena.FinishTrainingSession();
            yield return null;

            HudController hud = Object.FindObjectOfType<HudController>();
            Assert.That(hud, Is.Not.Null);
            Assert.That(hud.ResultVisible, Is.True);
            Assert.That(arena.IsEnded, Is.True);
            Assert.That(arena.Victory, Is.True);
            Assert.That(FindHudText(hud, "结算标题"), Is.EqualTo("训练报告"));
            Assert.That(FindHudText(hud, "结算副标题"), Does.Contain("不写入战役档案"));
            Assert.That(FindHudText(hud, "结算评语"), Does.Contain("训练得分"));
            Assert.That(HasHudText(hud, "HITS"), Is.True);
            Assert.That(HasHudText(hud, "SCORE"), Is.True);
            Assert.That(game.Progress.Credits, Is.EqualTo(creditsBefore),
                "结束训练查看报告不能发放战役奖励");
        }

        [UnityTest]
        public IEnumerator 训练暂停会切换标题摘要和训练专用按钮()
        {
            BreachGame game = BreachGame.Instance;
            Assert.That(game.StartTrainingRange(0), Is.True);
            yield return 进入竞技场();
            ArenaController arena = game.Arena;
            TrainingTarget target = arena.TrainingTargets[0];
            DamageInfo info = new DamageInfo
            {
                SourceTeam = Team.PlayerTeam,
                PlayerSource = arena.Player,
                Amount = 36f,
                Point = target.AimTransform.position,
                Direction = Vector3.forward,
                HitZone = HitZoneType.Head,
                SourceName = "训练暂停测试"
            };
            DamageSystem.Apply(target, in info);

            InvokePrivate(arena, "PauseGame");
            yield return null;

            HudController hud = Object.FindObjectOfType<HudController>();
            Assert.That(hud, Is.Not.Null);
            Assert.That(hud.PauseVisible, Is.True);
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(FindHudText(hud, "暂停标题"), Is.EqualTo("训练暂停"));
            Assert.That(FindHudText(hud, "暂停摘要"), Does.Contain("命中"));
            Assert.That(FindHudText(hud, "暂停摘要"), Does.Contain("爆头"));
            Assert.That(FindHudText(hud, "暂停摘要"), Does.Contain("得分"));
            Assert.That(FindHudButton(hud, "继续训练"), Is.Not.Null);
            Assert.That(FindHudButton(hud, "结束训练并查看报告").gameObject.activeInHierarchy, Is.True);
            Assert.That(FindHudButton(hud, "重置训练成绩").gameObject.activeInHierarchy, Is.True);
            Assert.That(FindHudButton(hud, "脱离卡点").gameObject.activeInHierarchy, Is.False);
            Assert.That(FindHudButton(hud, "重新开始").gameObject.activeInHierarchy, Is.False);

            InvokePrivate(arena, "ResumeGame");
            yield return null;
            Assert.That(hud.PauseVisible, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        [UnityTest]
        public IEnumerator 无尽生存使用动态波次且不占用战役关卡状态()
        {
            BreachGame game = BreachGame.Instance;
            Assert.That(game.StartEndless(2), Is.True);
            yield return 进入竞技场();
            ArenaController arena = game.Arena;
            Assert.That(game.IsEndlessRun, Is.True);
            Assert.That(game.IsCampaignRun, Is.False);
            Assert.That(arena.IsEndlessMode, Is.True);
            Assert.That(arena.IsCampaignMode, Is.False);
            Assert.That(arena.CurrentStage, Is.Null);
            Assert.That(arena.Wave.IsEndlessWaveStream, Is.True);
            Assert.That(arena.Wave.TotalWaves, Is.EqualTo(int.MaxValue));
            Assert.That(arena.Wave.CurrentWaveNumber, Is.EqualTo(1));
            Assert.That(arena.Wave.RemainingEnemies, Is.GreaterThan(0));
            Assert.That(arena.Player.Hero.Id, Is.EqualTo(HeroId.Fortress));

            arena.Wave.Tick(10f);
            Assert.That(arena.Wave.Phase, Is.EqualTo(WavePhase.Spawning),
                "无尽第一波准备时间结束后应继续正常刷怪，而不是结算胜利");
            arena.Wave.Stop();
        }

        [UnityTest]
        public IEnumerator 无尽生存HUD会预告下一首领波次()
        {
            BreachGame game = BreachGame.Instance;
            Assert.That(game.StartEndless(0), Is.True);
            yield return 进入竞技场();
            ArenaController arena = game.Arena;
            yield return null;
            yield return null;
            HudController hud = Object.FindObjectOfType<HudController>();
            Assert.That(hud, Is.Not.Null);
            Assert.That(FindHudText(hud, "波次阶段"), Does.Contain("下一首领 第 5 波"));
            arena.Wave.Tick(100f);
            arena.Wave.Tick(0.01f);
            yield return null;
            Assert.That(arena.Wave.WarningActive, Is.True);
            Assert.That(FindHudText(hud, "波次阶段"), Does.Contain("下一首领 第 5 波"));
            game.Arena.Wave.Stop();
        }

        [UnityTest]
        public IEnumerator 无尽生存清空前四波后第五波会生成首领()
        {
            BreachGame game = BreachGame.Instance;
            Assert.That(game.StartEndless(1), Is.True);
            yield return 进入竞技场();
            ArenaController arena = game.Arena;
            int safety = 0;

            while (arena.Wave.CurrentWaveNumber < EndlessRules.BossInterval && safety++ < 1600)
            {
                arena.Wave.Tick(0.6f);
                KillSpawnedEnemies(arena, false);
                while (arena.Wave.AwaitingUpgrade)
                    arena.ChooseEndlessUpgrade(0);
            }
            Assert.That(arena.Wave.CurrentWaveNumber, Is.EqualTo(EndlessRules.BossInterval),
                "连续清空波次后应进入第五波");

            bool bossSpawned = false;
            safety = 0;
            while (!bossSpawned && safety++ < 400)
            {
                arena.Wave.Tick(0.6f);
                for (int i = 0; i < RuntimeRegistry.Enemies.Count; i++)
                {
                    EnemyController enemy = RuntimeRegistry.Enemies[i];
                    if (enemy && enemy.IsAlive && enemy.Spec != null && enemy.Spec.IsBoss)
                    {
                        bossSpawned = true;
                        break;
                    }
                }
                if (!bossSpawned)
                    KillSpawnedEnemies(arena, true);
                while (arena.Wave.AwaitingUpgrade)
                    arena.ChooseEndlessUpgrade(0);
            }

            Assert.That(bossSpawned, Is.True, "第五波应实际生成首领，而不是只存在于波次定义中");
            Assert.That(arena.Wave.CurrentWaveNumber, Is.EqualTo(EndlessRules.BossInterval));
            arena.Wave.Stop();
        }

        [UnityTest]
        public IEnumerator 手榴弹独立库存按G投掷并自动充能()
        {
            BreachGame game = BreachGame.Instance;
            Assert.That(game.StartTrainingRange(0), Is.True);
            yield return 进入竞技场();
            PlayerController player = game.Arena.Player;
            GrenadeController grenades = player.Grenades;
            Assert.That(grenades, Is.Not.Null, "本地玩家应创建独立手榴弹槽位");
            Assert.That(grenades.Charges, Is.EqualTo(GrenadeController.MaxCharges));
            int projectilesBefore = game.Arena.ActiveProjectileCount;
            Assert.That(grenades.TryThrow(player.transform.forward), Is.True);
            Assert.That(grenades.Charges, Is.EqualTo(1));
            Assert.That(game.Arena.ActiveProjectileCount, Is.EqualTo(projectilesBefore + 1));
            Assert.That(grenades.TryThrow(player.transform.forward), Is.True);
            Assert.That(grenades.TryThrow(player.transform.forward), Is.False, "没有充能时不能继续投掷");
            grenades.DiagnosticSetRecharge(0, 0.01f);
            grenades.Tick(0.1f, null);
            Assert.That(grenades.Charges, Is.EqualTo(1), "充能计时归零后应补充一枚手榴弹");
            Assert.That(grenades.RechargeRemaining, Is.GreaterThan(17f));
            game.Arena.Wave.Stop();
        }

        [UnityTest]
        public IEnumerator AWM通过独立拾取解锁并采用低倍率长焦开镜()
        {
            BreachGame game = BreachGame.Instance;
            Assert.That(game.StartEndless(0), Is.True);
            yield return 进入竞技场();
            ArenaController arena = game.Arena;
            WeaponController weapons = arena.Player.Weapons;
            Assert.That(weapons.WeaponCount, Is.EqualTo(5));
            Assert.That(weapons.IsWeaponUnlocked(4), Is.False);
            Pickup sniper = Pickup.Create(arena, PickupKind.WeaponSniper,
                arena.Player.transform.position + Vector3.up * 0.4f);
            arena.RegisterPickup(sniper);
            Assert.That(sniper.TryCollect(arena.Player), Is.True);
            Assert.That(weapons.IsWeaponUnlocked(4), Is.True);
            Assert.That(weapons.CurrentWeaponIndex, Is.EqualTo(4));
            Assert.That(weapons.CurrentWeapon.Spec.Id, Is.EqualTo("awm"));
            Assert.That(weapons.CurrentWeapon.Spec.AdsFovScale, Is.EqualTo(0.30f).Within(0.001f));
            Assert.That(weapons.CurrentWeapon.Spec.HeadMultiplier, Is.GreaterThan(2.5f));
            Time.timeScale = 0f;
            weapons.DiagnosticSetAiming(true);
            HudController hud = Object.FindObjectOfType<HudController>();
            Assert.That(hud, Is.Not.Null);
            hud.Refresh(1f, false);
            Assert.That(weapons.IsAiming, Is.True);
            Assert.That(GameObject.Find("AWM 狙击镜遮罩"), Is.Not.Null,
                "AWM 开镜应显示独立狙击镜遮罩");
            weapons.DiagnosticSetAiming(false);
            hud.Refresh(1f, false);
            Assert.That(GameObject.Find("AWM 狙击镜遮罩"), Is.Null,
                "AWM 收镜后应恢复普通视野与 HUD 准星");
            Time.timeScale = 1f;
            arena.Wave.Stop();
        }

        [UnityTest]
        public IEnumerator 无尽清波暂停推进并展示三个不重复强化()
        {
            BreachGame game = BreachGame.Instance;
            Assert.That(game.StartEndless(1), Is.True);
            yield return 进入竞技场();
            ArenaController arena = game.Arena;
            int safety = 0;
            while (!arena.Wave.AwaitingUpgrade && safety++ < 160)
            {
                arena.Wave.Tick(0.6f);
                KillSpawnedEnemies(arena, false);
            }
            Assert.That(arena.Wave.AwaitingUpgrade, Is.True);
            Assert.That(arena.IsEndlessChoiceOpen, Is.True);
            Assert.That(arena.CurrentEndlessChoices.Count, Is.EqualTo(3));
            Assert.That(arena.Wave.CurrentWaveNumber, Is.EqualTo(1), "未选择强化前不得推进波次");
            Assert.That(new HashSet<EndlessUpgradeId>(new[]
            {
                arena.CurrentEndlessChoices[0].Id,
                arena.CurrentEndlessChoices[1].Id,
                arena.CurrentEndlessChoices[2].Id
            }).Count, Is.EqualTo(3));
            int stacksBefore = arena.Player.EndlessUpgradesApplied;
            arena.ChooseEndlessUpgrade(0);
            Assert.That(arena.IsEndlessChoiceOpen, Is.False);
            Assert.That(arena.Player.EndlessUpgradesApplied, Is.EqualTo(stacksBefore + 1));
            Assert.That(arena.Wave.CurrentWaveNumber, Is.EqualTo(2));
            arena.Wave.Stop();
        }

        [UnityTest]
        public IEnumerator 第三波精英实际加成并在击破后追加强化机会与手雷()
        {
            BreachGame game = BreachGame.Instance;
            Assert.That(game.StartEndless(0), Is.True);
            yield return 进入竞技场();
            ArenaController arena = game.Arena;
            int safety = 0;
            while (arena.Wave.CurrentWaveNumber < 3 && safety++ < 600)
            {
                arena.Wave.Tick(0.6f);
                KillSpawnedEnemies(arena, false);
                while (arena.Wave.AwaitingUpgrade)
                    arena.ChooseEndlessUpgrade(0);
            }
            Assert.That(arena.Wave.CurrentWaveNumber, Is.EqualTo(3));

            EnemyController elite = null;
            safety = 0;
            while (!elite && safety++ < 120)
            {
                arena.Wave.Tick(0.6f);
                for (int i = 0; i < RuntimeRegistry.Enemies.Count; i++)
                {
                    EnemyController candidate = RuntimeRegistry.Enemies[i];
                    if (candidate && candidate.IsAlive && candidate.IsElite)
                    {
                        elite = candidate;
                        break;
                    }
                }
            }
            Assert.That(elite, Is.Not.Null, "第三波应生成实际精英敌人");
            Assert.That(elite.EliteAffix, Is.EqualTo(EliteAffix.Juggernaut));
            Assert.That(elite.Spec.MaxHealth, Is.GreaterThan(120f));
            arena.Player.Grenades.DiagnosticSetRecharge(1, 8f);
            for (int i = 0; i < 6; i++)
            {
                Pickup oldDrop = Pickup.Create(arena, PickupKind.MiniMedical,
                    new Vector3(-12f + i * 1.5f, 0.4f, -10f), true);
                arena.RegisterPickup(oldDrop);
            }
            int pendingBefore = arena.PendingEliteUpgradeSelections;
            DamageInfo kill = new DamageInfo
            {
                SourceTeam = Team.PlayerTeam,
                PlayerSource = arena.Player,
                Amount = 99999f,
                Point = elite.AimTransform.position,
                Direction = Vector3.forward,
                HitZone = HitZoneType.Torso,
                SourceName = "精英事件测试"
            };
            DamageSystem.Apply(elite, in kill);
            Assert.That(arena.PendingEliteUpgradeSelections, Is.EqualTo(pendingBefore + 1));
            Assert.That(arena.Player.Grenades.Charges, Is.EqualTo(GrenadeController.MaxCharges));
            Assert.That(arena.ActivePickups.Exists(pickup =>
                    pickup && pickup.IsEnemyDrop && pickup.Kind == PickupKind.MiniAmmo),
                Is.True, "场上掉落已满时，精英击破仍应替换旧掉落并生成医疗与弹药补给");

            safety = 0;
            while (!arena.Wave.AwaitingUpgrade && safety++ < 200)
            {
                arena.Wave.Tick(0.6f);
                KillSpawnedEnemies(arena, false);
            }
            Assert.That(arena.Wave.AwaitingUpgrade, Is.True);
            Assert.That(arena.EndlessSelectionsRemaining, Is.EqualTo(2),
                "精英追加强化应与清波基础强化叠加在同一轮选择队列");
            arena.ChooseEndlessUpgrade(0);
            Assert.That(arena.IsEndlessChoiceOpen, Is.True);
            Assert.That(arena.EndlessSelectionsRemaining, Is.EqualTo(1));
            arena.ChooseEndlessUpgrade(0);
            Assert.That(arena.IsEndlessChoiceOpen, Is.False);
            Assert.That(arena.Wave.CurrentWaveNumber, Is.EqualTo(4));
            arena.Wave.Stop();
        }

        [UnityTest]
        public IEnumerator 压制监军只在近身范围降低技能冷却恢复()
        {
            BreachGame game = BreachGame.Instance;
            Assert.That(game.StartEndless(0), Is.True);
            yield return 进入竞技场();
            ArenaController arena = game.Arena;
            PlayerController player = arena.Player;
            EnemySpec source = DefaultCatalog.Enemies()[0];
            EnemySpec suppressor = EndlessProgressionRules.ApplyEliteAffix(
                source, EliteAffix.Suppressor, 9);
            GameObject enemyObject = new GameObject("压制监军测试");
            enemyObject.transform.SetParent(arena.DynamicRoot, false);
            EnemyController enemy = enemyObject.AddComponent<EnemyController>();
            enemy.Initialize(arena, suppressor,
                player.transform.position + player.transform.forward * 4f, player);
            float baseline = player.QCooldownRecoveryMultiplier;
            player.Tick(0.02f);
            Assert.That(player.QCooldownRecoveryMultiplier,
                Is.EqualTo(baseline * 0.75f).Within(0.001f),
                "压制监军 10 米内应把 Q/E 冷却恢复压到 75%");
            Object.Destroy(enemyObject);
            yield return null;
            player.Tick(0.02f);
            Assert.That(player.QCooldownRecoveryMultiplier,
                Is.EqualTo(baseline).Within(0.001f),
                "离开压制范围或击破后冷却恢复应恢复");
            arena.Wave.Stop();
        }

        private static void KillSpawnedEnemies(ArenaController arena, bool keepBoss)
        {
            if (!arena || !arena.Player)
                return;
            for (int i = RuntimeRegistry.Enemies.Count - 1; i >= 0; i--)
            {
                EnemyController enemy = RuntimeRegistry.Enemies[i];
                if (!enemy || !enemy.IsAlive || (keepBoss && enemy.Spec != null && enemy.Spec.IsBoss))
                    continue;
                DamageInfo kill = new DamageInfo
                {
                    SourceTeam = Team.PlayerTeam,
                    PlayerSource = arena.Player,
                    Amount = 9999f,
                    Point = enemy.AimTransform.position,
                    Direction = Vector3.forward,
                    HitZone = HitZoneType.Torso,
                    SourceName = "无尽波次推进测试"
                };
                DamageSystem.Apply(enemy, in kill);
            }
        }

        private static string FindHudText(HudController hud, string objectName)
        {
            Text[] texts = hud.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i] && texts[i].name == objectName)
                    return texts[i].text;
            }
            return null;
        }

        private static Button FindHudButton(HudController hud, string objectName)
        {
            Button[] buttons = hud.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                Text label = buttons[i] ? buttons[i].GetComponentInChildren<Text>(true) : null;
                if (label && label.text == objectName)
                    return buttons[i];
            }
            Assert.Fail("找不到界面按钮：" + objectName);
            return null;
        }

        private static bool HasHudText(HudController hud, string text)
        {
            Text[] texts = hud.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i] && texts[i].text == text)
                    return true;
            }
            return false;
        }

        private static void InvokePrivate(object target, string methodName)
        {
            Assert.That(target, Is.Not.Null);
            MethodInfo method = target.GetType().GetMethod(methodName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null, "找不到私有方法：" + methodName);
            method.Invoke(target, null);
        }
    }
}
