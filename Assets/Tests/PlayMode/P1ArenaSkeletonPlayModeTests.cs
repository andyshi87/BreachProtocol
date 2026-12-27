using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BreachProtocol.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BreachProtocol.Tests.PlayMode
{
    public sealed class P1ArenaSkeletonPlayModeTests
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
            BreachGame.Instance.SetDifficulty(DifficultyMode.Standard);
            BreachGame.Instance.SetCampaignSavePath(
                Path.Combine(Application.temporaryCachePath, "bp_p1_skeleton_test.json"), true);
        }

        [TearDown]
        public void 恢复时间()
        {
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator 第二至十五关去掉默认中央平台并使用专属骨架几何()
        {
            Time.timeScale = 0f;
            BreachGame game = BreachGame.Instance;
            string[] genericNames = { "中央平台", "西侧掩体A", "北侧横梁", "平台中央识别章", "东侧掩体B", "平台立柱西" };
            string[] expectedMarkers =
            {
                "泵廊西北斜压墙", "货巷集装箱_0", "环廊八角管墙_1", "门闸左门柱",
                "深层管廊_西纵管0", "低槽跨桥_北联络桥", "装卸L掩体_横臂", "前廊十字井台_西前座",
                "熔核散热塔_0", "断轨货场_斜轨基座0", "低温泵井_八角井壁0", "高台阵地_西指挥台",
                "双廊上层_侧廊西", "天穹阵列塔_西0"
            };
            int[] stages = { 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 };

            GameObject root = new GameObject("P1骨架批量验证根");
            try
            {
                for (int i = 0; i < stages.Length; i++)
                {
                    int stageIndex = stages[i];
                    StageSpec stage = game.Campaign.GetStage(stageIndex);
                    ArenaLayout layout = ArenaBuilder.Build(root.transform, stage);
                    Transform[] children = layout.GeometryRoot.GetComponentsInChildren<Transform>(true);
                    HashSet<string> names = new HashSet<string>();
                    for (int j = 0; j < children.Length; j++)
                    {
                        if (!children[j])
                            continue;
                        names.Add(children[j].name);
                        for (int g = 0; g < genericNames.Length; g++)
                        {
                            if (children[j].name != genericNames[g])
                                continue;
                            Assert.That(children[j].GetComponentsInChildren<Collider>(true).Length, Is.EqualTo(0),
                                "第 " + stageIndex + " 关不应再出现带碰撞的旧通用掩体 " + genericNames[g]);
                        }
                    }
                    Assert.That(names.Contains(expectedMarkers[i]), Is.True,
                        "第 " + stageIndex + " 关缺少骨架标志物 " + expectedMarkers[i]);

                    AssertReachable(layout.PlayerStart, "第 " + stageIndex + " 关玩家起点");
                    Assert.That(layout.EnemySpawns.Count, Is.GreaterThanOrEqualTo(8),
                        "第 " + stageIndex + " 关可用敌人出生点不足 8 个，实际 " + layout.EnemySpawns.Count);
                    NavMeshPath path = new NavMeshPath();
                    for (int e = 0; e < layout.EnemySpawns.Count; e++)
                    {
                        Vector3 spawn = layout.EnemySpawns[e];
                        Assert.That(NavMesh.SamplePosition(spawn, out NavMeshHit hit, 1.2f, NavMesh.AllAreas), Is.True,
                            "第 " + stageIndex + " 关敌人出生点 " + e + " 不在 NavMesh 上");
                        Assert.That(NavMesh.CalculatePath(layout.PlayerStart, hit.position, NavMesh.AllAreas, path), Is.True);
                        Assert.That(path.status, Is.EqualTo(NavMeshPathStatus.PathComplete),
                            "第 " + stageIndex + " 关敌人出生点 " + e + " 路径不完整");
                        Vector3 a = hit.position;
                        Vector3 b = layout.PlayerStart;
                        float planar = Mathf.Sqrt((a.x - b.x) * (a.x - b.x) + (a.z - b.z) * (a.z - b.z));
                        Assert.That(planar, Is.GreaterThanOrEqualTo(GameRules.MinimumSpawnDistance + 0.4f),
                            "第 " + stageIndex + " 关出生点 " + e + " 距玩家起点过近");
                    }

                    AssertPickupPoints(layout, stageIndex);

                    bool foundReachableDeck = false;
                    for (int j = 0; j < children.Length; j++)
                    {
                        Transform child = children[j];
                        if (!child || !child.name.EndsWith("_上层落点"))
                            continue;
                        if (NavMesh.SamplePosition(child.position, out NavMeshHit deckHit, 1.2f, NavMesh.AllAreas) &&
                            NavMesh.CalculatePath(layout.PlayerStart, deckHit.position, NavMesh.AllAreas, path) &&
                            path.status == NavMeshPathStatus.PathComplete)
                        {
                            foundReachableDeck = true;
                            break;
                        }
                    }
                    Assert.That(foundReachableDeck, Is.True, "第 " + stageIndex + " 关高层平台必须能从地面完整走到");

                    Object.DestroyImmediate(layout.GeometryRoot.gameObject);
                    yield return null;
                }
            }
            finally
            {
                Time.timeScale = 1f;
                if (root)
                    Object.DestroyImmediate(root);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator 不同骨架的出生点与掩体布局互不相同()
        {
            Time.timeScale = 0f;
            GameObject root = new GameObject("P1骨架差异验证根");
            try
            {
                ArenaLayout crossFire = ArenaBuilder.Build(root.transform, BreachGame.Instance.Campaign.GetStage(2));
                Vector3 crossPlayer = crossFire.PlayerStart;
                int crossCoverCount = CountNamedWithPrefix(crossFire.GeometryRoot, "泵廊");
                Vector3 crossSpawn0 = crossFire.EnemySpawns[0];
                Object.DestroyImmediate(crossFire.GeometryRoot.gameObject);
                yield return null;

                ArenaLayout freight = ArenaBuilder.Build(root.transform, BreachGame.Instance.Campaign.GetStage(3));
                int freightCoverCount = CountNamedWithPrefix(freight.GeometryRoot, "货巷");
                Vector3 freightSpawn0 = freight.EnemySpawns[0];

                Assert.That(crossPlayer, Is.Not.EqualTo(freight.PlayerStart));
                Assert.That(crossSpawn0, Is.Not.EqualTo(freightSpawn0));
                Assert.That(crossCoverCount, Is.Not.EqualTo(freightCoverCount));
                Assert.That(freightCoverCount, Is.GreaterThan(0));
                Object.DestroyImmediate(freight.GeometryRoot.gameObject);
            }
            finally
            {
                Time.timeScale = 1f;
                if (root)
                    Object.DestroyImmediate(root);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator 无尽第五波选完强化后原地换区且保留强化叠层与武器()
        {
            BreachGame game = BreachGame.Instance;
            Assert.That(game.StartEndless(2), Is.True);
            for (int i = 0; i < 160; i++)
            {
                yield return null;
                if (SceneManager.GetActiveScene().name == "Arena" && game.Arena != null)
                    break;
            }
            ArenaController arena = game.Arena;
            Assert.That(arena, Is.Not.Null);
            PlayerController player = arena.Player;
            player.SetDiagnosticInvulnerable(true);
            arena.Wave.Stop();

            Assert.That(arena.CurrentStage, Is.Null);
            Assert.That(arena.EndlessZoneIndex, Is.EqualTo(0));
            ArenaLayout initialLayout = ReadLayout(arena);
            Assert.That(initialLayout, Is.Not.Null);
            Assert.That(initialLayout.Variant, Is.EqualTo(StageLayoutVariant.Standard));

            Assert.That(player.ApplyEndlessUpgrade(EndlessUpgradeId.WeaponDamage), Is.True);
            Assert.That(player.ApplyEndlessUpgrade(EndlessUpgradeId.WeaponDamage), Is.True);
            int stacksBefore = player.GetEndlessStacks(EndlessUpgradeId.WeaponDamage);
            float multiplierBefore = player.DamageDealtMultiplier;
            int unlockedBefore = player.Weapons.UnlockedMask;
            HeroId heroBefore = player.Hero.Id;

            arena.BeginEndlessUpgradeSelection(5);
            int guard = 0;
            while (arena.EndlessSelectionsRemaining > 0 && guard++ < 10)
                arena.ChooseEndlessUpgrade(0);

            Assert.That(arena.IsEndlessMode, Is.True);
            Assert.That(arena.CurrentStage, Is.Null, "无尽换区后 CurrentStage 仍须保持 null");
            Assert.That(arena.EndlessZoneIndex, Is.EqualTo(1));
            Assert.That(arena.LayoutVariant, Is.EqualTo(StageLayoutVariant.Crossfire));
            Assert.That(player.Hero.Id, Is.EqualTo(heroBefore));
            Assert.That(player.GetEndlessStacks(EndlessUpgradeId.WeaponDamage), Is.GreaterThanOrEqualTo(stacksBefore));
            Assert.That(player.DamageDealtMultiplier, Is.GreaterThanOrEqualTo(multiplierBefore - 0.001f));
            Assert.That(player.Weapons.UnlockedMask & unlockedBefore, Is.EqualTo(unlockedBefore), "换区不能重置已解锁武器");
            Vector3 expectedStart = ReadLayout(arena).PlayerStart;
            Assert.That(Vector3.Distance(player.transform.position, expectedStart), Is.LessThan(1.0f), "玩家应被传送到新区出生点");

            Assert.That(arena.EnemySpawnPoints.Count, Is.GreaterThanOrEqualTo(8));
            NavMeshPath path = new NavMeshPath();
            for (int i = 0; i < arena.EnemySpawnPoints.Count; i++)
            {
                Vector3 spawn = arena.EnemySpawnPoints[i];
                Assert.That(NavMesh.SamplePosition(spawn, out NavMeshHit hit, 1.2f, NavMesh.AllAreas), Is.True);
                Assert.That(NavMesh.CalculatePath(player.transform.position, hit.position, NavMesh.AllAreas, path), Is.True);
                Assert.That(path.status, Is.EqualTo(NavMeshPathStatus.PathComplete));
            }

            Assert.That(arena.HasStageDevice, Is.True, "第 1 区交叉泵站应生成可破坏战术终端");
            arena.ActivateStageDevice(arena.StageDevice.Effect, arena.StageDevice.transform.position);
            Assert.That(arena.StageDeviceActivated, Is.True);

            // 同一帧连续跨过第 10 波首领节点，验证连续同步换区不残留旧碰撞或孤立 NavMesh。
            arena.TransitionToEndlessZone(11);
            Assert.That(arena.EndlessZoneIndex, Is.EqualTo(2), "进入第 11 波应切换到第 2 区集装箱货巷");
            Assert.That(arena.LayoutVariant, Is.EqualTo(StageLayoutVariant.FreightYard));
            Assert.That(arena.CurrentStage, Is.Null);
            Assert.That(arena.EnemySpawnPoints.Count, Is.GreaterThanOrEqualTo(8));
            arena.Wave.Stop();
            yield return null;
        }

        [UnityTest]
        public IEnumerator 四个Blender骨架构件已导入并被多座骨架实际使用()
        {
            Time.timeScale = 0f;
            string[] paths =
            {
                "Models/skeleton_pump_valve",
                "Models/skeleton_cargo_pallet",
                "Models/skeleton_catwalk_arch",
                "Models/skeleton_coolant_tank"
            };
            for (int i = 0; i < paths.Length; i++)
                Assert.That(ModelLibrary.Exists(paths[i]), Is.True, "缺少 Blender 构件资源 " + paths[i]);

            GameObject root = new GameObject("P1 Blender构件验证根");
            try
            {
                string[] expectedProps =
                {
                    "泵廊西前隔板", "货巷南西挡箱", "货巷西巷龙门吊架", "环廊外西北泵箱",
                    "门闸南入口龙门拱架", "装卸L掩体_北转角箱", "断轨货场_西南枕木堆",
                    "低温泵井_外置泵塔1", "双廊中段龙门拱架"
                };
                int[] stages = { 2, 3, 3, 4, 5, 8, 11, 12, 14 };
                HashSet<string> seen = new HashSet<string>();
                for (int i = 0; i < stages.Length; i++)
                {
                    StageSpec stage = BreachGame.Instance.Campaign.GetStage(stages[i]);
                    ArenaLayout layout = ArenaBuilder.Build(root.transform, stage);
                    Transform prop = FindDeep(layout.GeometryRoot, expectedProps[i]);
                    Assert.That(prop, Is.Not.Null, "第 " + stages[i] + " 关缺少构件节点 " + expectedProps[i]);

                    Transform visual = FindDeep(prop, expectedProps[i] + " Blender 外观");
                    Assert.That(visual, Is.Not.Null, expectedProps[i] + " 未生成 Blender 外观子节点");
                    Renderer[] renderers = visual.GetComponentsInChildren<Renderer>(true);
                    Assert.That(renderers.Length, Is.GreaterThan(0), expectedProps[i] + " 没有渲染器");

                    if (expectedProps[i].Contains("龙门拱架") || expectedProps[i].Contains("龙门吊架"))
                    {
                        // 拱架只在左右立柱放碰撞盒，中间通道保持开放。
                        BoxCollider[] boxes = prop.GetComponentsInChildren<BoxCollider>(true);
                        Assert.That(boxes.Length, Is.EqualTo(2), expectedProps[i] + " 应只给两根立柱配碰撞盒");
                    }
                    else
                    {
                        BoxCollider box = prop.GetComponentInChildren<BoxCollider>(true);
                        Assert.That(box, Is.Not.Null, expectedProps[i] + " 缺少精确碰撞盒");
                        Assert.That(box.size.y, Is.GreaterThan(1f));
                    }
                    seen.Add(expectedProps[i]);
                    Object.DestroyImmediate(layout.GeometryRoot.gameObject);
                    yield return null;
                }
                Assert.That(seen.Count, Is.EqualTo(expectedProps.Length));
            }
            finally
            {
                if (root)
                    Object.DestroyImmediate(root);
            }
            yield return null;
        }

        private static Transform FindDeep(Transform root, string name)
        {
            if (!root)
                return null;
            if (root.name == name)
                return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDeep(root.GetChild(i), name);
                if (found)
                    return found;
            }
            return null;
        }

        private static ArenaLayout ReadLayout(ArenaController arena)
        {
            FieldInfo field = arena.GetType().GetField("_layout", BindingFlags.Instance | BindingFlags.NonPublic);
            return field != null ? field.GetValue(arena) as ArenaLayout : null;
        }

        private static void AssertReachable(Vector3 point, string label)
        {
            Assert.That(NavMesh.SamplePosition(point, out NavMeshHit hit, 1.5f, NavMesh.AllAreas), Is.True, label + " 不在 NavMesh 附近");
            Assert.That(hit.position.y, Is.EqualTo(point.y).Within(1.4f), label + " 与导航面高度差过大");
        }

        private static void AssertPickupPoints(ArenaLayout layout, int stageIndex)
        {
            Assert.That(layout.MedicalPickups.Count, Is.GreaterThanOrEqualTo(2), "第 " + stageIndex + " 关医疗点过少");
            Assert.That(layout.AmmoPickups.Count, Is.GreaterThanOrEqualTo(2), "第 " + stageIndex + " 关弹药点过少");
            Assert.That(layout.WeaponPickups.Count, Is.GreaterThanOrEqualTo(2), "第 " + stageIndex + " 关武器点过少");
            Assert.That(layout.RailPickups.Count, Is.GreaterThanOrEqualTo(2), "第 " + stageIndex + " 关轨道枪点过少");
            NavMeshPath path = new NavMeshPath();
            for (int i = 0; i < layout.MedicalPickups.Count; i++)
                AssertCompletePath(layout.PlayerStart, layout.MedicalPickups[i], path, "医疗点");
            for (int i = 0; i < layout.AmmoPickups.Count; i++)
                AssertCompletePath(layout.PlayerStart, layout.AmmoPickups[i], path, "弹药点");
            for (int i = 0; i < layout.WeaponPickups.Count; i++)
                AssertCompletePath(layout.PlayerStart, layout.WeaponPickups[i], path, "武器点");
            for (int i = 0; i < layout.RailPickups.Count; i++)
                AssertCompletePath(layout.PlayerStart, layout.RailPickups[i], path, "轨道枪点");
        }

        private static void AssertCompletePath(Vector3 from, Vector3 to, NavMeshPath path, string label)
        {
            Assert.That(NavMesh.SamplePosition(to, out NavMeshHit hit, 1.2f, NavMesh.AllAreas), Is.True, label + " 未落在 NavMesh 上");
            Assert.That(NavMesh.CalculatePath(from, hit.position, NavMesh.AllAreas, path), Is.True);
            Assert.That(path.status, Is.EqualTo(NavMeshPathStatus.PathComplete), label + " 路径不完整");
        }

        private static int CountNamedWithPrefix(Transform root, string prefix)
        {
            int count = 0;
            Transform[] children = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
                if (children[i] && children[i].name.StartsWith(prefix) && children[i].GetComponent<Collider>() != null)
                    count++;
            return count;
        }
    }
}
