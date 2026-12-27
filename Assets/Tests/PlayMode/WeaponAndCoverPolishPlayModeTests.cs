using System.Collections;
using System.IO;
using BreachProtocol.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BreachProtocol.Tests.PlayMode
{
    public sealed class WeaponAndCoverPolishPlayModeTests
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
                Path.Combine(Application.temporaryCachePath, "bp_weapon_cover_test.json"), true);
        }

        [TearDown]
        public void 恢复时间()
        {
            Time.timeScale = 1f;
        }

        private IEnumerator 进入训练场(int heroIndex)
        {
            BreachGame game = BreachGame.Instance;
            game.StartArena(heroIndex);
            for (int i = 0; i < 120; i++)
            {
                yield return null;
                if (SceneManager.GetActiveScene().name == "Arena" && game.Arena != null)
                    break;
            }
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Arena"));
            Assert.That(game.Arena, Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator 三种地面掉落武器使用对应真模()
        {
            yield return 进入训练场(0);
            ArenaController arena = BreachGame.Instance.Arena;
            Vector3 basePos = new Vector3(40f, 1f, 40f);
            Pickup shotgun = Pickup.Create(arena, PickupKind.WeaponShotgun, basePos);
            Pickup rail = Pickup.Create(arena, PickupKind.WeaponRailgun, basePos + Vector3.right * 3f);
            Pickup sniper = Pickup.Create(arena, PickupKind.WeaponSniper, basePos - Vector3.right * 3f);
            yield return null;

            Assert.That(shotgun.transform.Find("武器真模挂点/S-12 霰弹枪真模"), Is.Not.Null);
            Assert.That(rail.transform.Find("武器真模挂点/V-4 轨道步枪真模"), Is.Not.Null);
            Assert.That(sniper.transform.Find("武器真模挂点/AWM 反器材狙击枪真模"), Is.Not.Null);
            foreach (Pickup pickup in new[] { shotgun, rail, sniper })
            {
                Transform weaponMount = pickup.transform.Find("武器真模挂点");
                Assert.That(weaponMount, Is.Not.Null);
                Renderer[] renderers = weaponMount.GetComponentsInChildren<Renderer>(true);
                Assert.That(renderers[0].sharedMaterials.Length, Is.GreaterThan(1), "地面武器必须由多材质分件真模组成");
                Bounds bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                    bounds.Encapsulate(renderers[i].bounds);
                float longSide = Mathf.Max(bounds.size.x, bounds.size.z);
                float shortSide = Mathf.Min(bounds.size.x, bounds.size.z);
                Assert.That(longSide, Is.InRange(0.7f, 1.62f), "枪械侧向展示应保有完整枪管轮廓且不过大");
                Assert.That(shortSide, Is.LessThan(0.75f), "枪械短轴不应过宽");
            }
        }

        [UnityTest]
        public IEnumerator 第一人称枪口火光采用细束结构且枪体使用MW67贴图()
        {
            GameObject cameraObject = new GameObject("视图模型测试相机");
            try
            {
                cameraObject.AddComponent<Camera>();
                WeaponViewModel viewModel = WeaponViewModel.Create(cameraObject.transform);
                yield return null;
                viewModel.PlayFire();
                yield return null;

                Transform flash = cameraObject.transform.Find(
                    "第一人称武器模型/R-7 视图模型/枪口闪光");
                Assert.That(flash, Is.Not.Null);
                Assert.That(flash.gameObject.activeInHierarchy, Is.True);
                Renderer[] flashParts = flash.GetComponentsInChildren<Renderer>(true);
                Assert.That(flashParts.Length, Is.EqualTo(4), "枪口火光应由核心和三束细长火舌组成");

                Transform rifle = cameraObject.transform.Find(
                    "第一人称武器模型/R-7 视图模型/R-7 MW67 主武器");
                Assert.That(rifle, Is.Not.Null);
                bool foundSourceMaterial = false;
                foreach (Renderer renderer in rifle.GetComponentsInChildren<Renderer>(true))
                {
                    foreach (Material material in renderer.sharedMaterials)
                    {
                        if (!material || !material.name.StartsWith("MW67_MCX",
                                System.StringComparison.OrdinalIgnoreCase))
                            continue;
                        foundSourceMaterial = true;
                        Assert.That(material.GetTexture("_BaseMap"), Is.Not.Null, "缺少枪体颜色贴图");
                        Assert.That(material.GetTexture("_BumpMap"), Is.Not.Null, "缺少枪体法线贴图");
                        Assert.That(material.GetTexture("_MetallicGlossMap"), Is.Not.Null, "缺少金属度与光滑度贴图");
                        Assert.That(material.GetTexture("_OcclusionMap"), Is.Not.Null, "缺少环境遮蔽贴图");
                        Assert.That(material.GetFloat("_BumpScale"), Is.GreaterThan(0f));
                    }
                }
                Assert.That(foundSourceMaterial, Is.True, "R-7 应使用 MW67_MCX 主材质");
            }
            finally
            {
                Object.Destroy(cameraObject);
            }
        }

        [UnityTest]
        public IEnumerator 五把第一人称武器都使用对应的MW67主材质()
        {
            GameObject cameraObject = new GameObject("五把武器材质测试相机");
            try
            {
                cameraObject.AddComponent<Camera>();
                WeaponViewModel.Create(cameraObject.transform);
                yield return null;
                string[] models =
                {
                    "R-7 视图模型/R-7 MW67 主武器",
                    "P-9 视图模型/P-9 MW67 主武器",
                    "S-12 视图模型/S-12 MW67 主武器",
                    "V-4 视图模型/V-4 MW67 主武器",
                    "AWM 视图模型/AWM MW67 主武器"
                };
                string[] expectedMaterials =
                {
                    "MW67_MCX", "MW67_Deagle", "MW67_Benelli", "MW67_Uzi", "MW67_MCXRecon"
                };
                for (int i = 0; i < models.Length; i++)
                {
                    Transform model = cameraObject.transform.Find("第一人称武器模型/" + models[i]);
                    Assert.That(model, Is.Not.Null, models[i]);
                    bool found = false;
                    foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
                    {
                        foreach (Material material in renderer.sharedMaterials)
                        {
                            if (!material || !material.name.StartsWith(expectedMaterials[i],
                                    System.StringComparison.OrdinalIgnoreCase))
                                continue;
                            found = true;
                            Assert.That(material.GetTexture("_BaseMap"), Is.Not.Null,
                                expectedMaterials[i] + " 缺少颜色贴图");
                            Assert.That(material.GetTexture("_BumpMap"), Is.Not.Null,
                                expectedMaterials[i] + " 缺少法线贴图");
                        }
                    }
                    Assert.That(found, Is.True, models[i] + " 没有使用 " + expectedMaterials[i]);
                }
            }
            finally
            {
                Object.Destroy(cameraObject);
            }
        }

        [UnityTest]
        public IEnumerator Blender掩体外观完全落入实体碰撞盒内且门柱油桶不穿透()
        {
            yield return 进入训练场(0);
            ArenaController arena = BreachGame.Instance.Arena;
            Transform geometry = null;
            GameObject coverModel = FindDeep(geometry, "西侧掩体A Blender 外观");
            Assert.That(coverModel, Is.Not.Null);
            GameObject coverBody = FindDeep(geometry, "西侧掩体A");
            Assert.That(coverBody, Is.Not.Null);
            BoxCollider coverCollider = coverBody.GetComponent<BoxCollider>();
            Assert.That(coverCollider, Is.Not.Null, "掩体必须有 BoxCollider");

            Bounds colliderBounds = coverCollider.bounds;
            Bounds modelBounds = new Bounds();
            Renderer[] renderers = coverModel.GetComponentsInChildren<Renderer>(true);
            bool first = true;
            foreach (Renderer r in renderers)
            {
                if (!r.enabled)
                    continue;
                if (first)
                {
                    modelBounds = r.bounds;
                    first = false;
                }
                else
                    modelBounds.Encapsulate(r.bounds);
            }
            Assert.That(modelBounds.min.x, Is.GreaterThanOrEqualTo(colliderBounds.min.x - 0.02f),
                "掩体模型左缘超出碰撞盒");
            Assert.That(modelBounds.max.x, Is.LessThanOrEqualTo(colliderBounds.max.x + 0.02f),
                "掩体模型右缘超出碰撞盒");
            Assert.That(modelBounds.min.z, Is.GreaterThanOrEqualTo(colliderBounds.min.z - 0.02f),
                "掩体模型后缘超出碰撞盒");
            Assert.That(modelBounds.max.z, Is.LessThanOrEqualTo(colliderBounds.max.z + 0.02f),
                "掩体模型前缘超出碰撞盒");

            Physics.SyncTransforms();
            Vector3 leftShot = new Vector3(modelBounds.min.x + 0.04f, colliderBounds.center.y, colliderBounds.min.z - 1.5f);
            Assert.That(Physics.Raycast(leftShot, Vector3.forward, 3.5f, Layers.GroundMask, QueryTriggerInteraction.Ignore),
                Is.True, "掩体边缘处横向射击不得直接穿墙");

            GameObject eastPost = GameObject.Find("东通道门框实体立柱1");
            Assert.That(eastPost, Is.Not.Null, "门框立柱应有专属碰撞盒");
            Assert.That(eastPost.layer, Is.EqualTo(Layers.World));
            Collider postCol = eastPost.GetComponent<Collider>();
            Assert.That(postCol, Is.Not.Null);
            Vector3 postCenter = postCol.bounds.center;
            Assert.That(Physics.Linecast(postCenter - Vector3.right * 1.2f, postCenter + Vector3.right * 1.2f,
                Layers.GroundMask, QueryTriggerInteraction.Ignore), Is.True, "门框立柱横向射线必须被拦截");

            GameObject barrel = FindObjectStartingWith(geometry, "西墙油桶A");
            Assert.That(barrel, Is.Not.Null);
            Assert.That(barrel.layer, Is.EqualTo(Layers.World));
            Collider barrelCol = barrel.GetComponent<Collider>();
            Assert.That(barrelCol, Is.Not.Null);
            Assert.That(barrelCol.isTrigger, Is.False);
        }

        [UnityTest]
        public IEnumerator 玩家贴掩体边缘射击不会绕过掩体打到墙后目标()
        {
            yield return 进入训练场(0);
            ArenaController arena = BreachGame.Instance.Arena;
            PlayerController player = arena.Player;
            Time.timeScale = 0f;
            player.SetDiagnosticInvulnerable(true);

            GameObject wall = new GameObject("测试用实心掩体墙");
            wall.layer = Layers.World;
            wall.transform.position = new Vector3(58f, 0.9f, 60f);
            BoxCollider wallCollider = wall.AddComponent<BoxCollider>();
            wallCollider.size = new Vector3(6f, 1.8f, 1.4f);
            Physics.SyncTransforms();

            Vector3 pos = new Vector3(59.1f, 0.02f, 58.6f);
            player.SetDiagnosticPosition(pos);
            player.transform.rotation = Quaternion.Euler(0f, 0f, 0f);

            Vector3 exposedCameraPos = new Vector3(61.4f, 1.15f, 60.2f);
            Vector3 targetPos = new Vector3(64.2f, 1.15f, 60.9f);
            EnemyController enemy = arena.SpawnEnemy(EnemyKind.Assault, targetPos);
            enemy.transform.position = targetPos;
            enemy.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            enemy.Locomotion.StopAndDisable();
            Physics.SyncTransforms();

            player.Weapons.ServerTrySwitch(0);
            Vector3 dir = (targetPos - exposedCameraPos).normalized;
            Physics.SyncTransforms();
            Vector3 chest = player.transform.position + Vector3.up * Mathf.Min(player.BodyHeight * 0.64f, 1.15f);
            bool chestToCameraBlocked = Physics.Linecast(chest, exposedCameraPos, Layers.GroundMask, QueryTriggerInteraction.Ignore);
            Assert.That(chestToCameraBlocked, Is.True, "测试前置：胸口到探出的相机连线必须穿过掩体侧棱");
            RaycastHit unguardedHit = CombatQueries.FindNearestForTeam(Team.PlayerTeam, new Ray(exposedCameraPos, dir), 30f);
            Assert.That(unguardedHit.collider && unguardedHit.collider.GetComponentInParent<EnemyController>() == enemy, Is.True,
                "测试前置：若不收回起点，直接从探出的相机位置开火应能命中墙侧后方的敌人");
            float hpBefore = enemy.Health.Health;
            bool accepted = player.Weapons.ServerTryFire(0, exposedCameraPos, dir, true, out _);
            Assert.That(accepted, Is.True);
            Assert.That(enemy.Health.Health, Is.EqualTo(hpBefore).Within(0.01f),
                "胸口仍在掩体后时不应隔着掩体侧棱穿墙打中侧前方敌人");

            enemy.ReceiveDamage(new DamageInfo
            {
                SourceTeam = Team.PlayerTeam,
                Amount = 99999f,
                Point = enemy.transform.position,
                Direction = Vector3.up,
                SourceName = "测试清理"
            });
            UnityEngine.Object.Destroy(wall);
            Time.timeScale = 1f;
            yield return null;
        }

        [UnityTest]
        public IEnumerator 能量墙拥有导航挖洞障碍且敌人不会穿过能量墙()
        {
            yield return 进入训练场(2);
            ArenaController arena = BreachGame.Instance.Arena;
            PlayerController player = arena.Player;
            player.SetDiagnosticInvulnerable(true);

            Vector3 basePos = new Vector3(0f, 0.05f, -11f);
            Vector3 away = FindOpenDirection(basePos);
            player.SetDiagnosticPosition(basePos);
            player.transform.rotation = Quaternion.LookRotation(away, Vector3.up);
            Physics.SyncTransforms();

            Assert.That(player.Abilities.TryActivateQ(), Is.True, "堡垒能量墙应成功释放");
            EnergyWall wall = Object.FindObjectOfType<EnergyWall>();
            Assert.That(wall, Is.Not.Null);
            NavMeshObstacle obstacle = wall.GetComponent<NavMeshObstacle>();
            Assert.That(obstacle, Is.Not.Null, "能量墙必须带 NavMeshObstacle");
            Assert.That(obstacle.carving, Is.True);
            Physics.SyncTransforms();
            yield return null;

            Vector3 wallCenter = wall.transform.position;
            Vector3 wallForward = wall.transform.forward;
            Vector3 enemyStart = wallCenter + wallForward * 2.4f;
            enemyStart.y = 0.05f;
            EnemyController enemy = arena.SpawnEnemy(EnemyKind.Assault, enemyStart);
            enemy.transform.position = enemyStart;
            enemy.transform.rotation = Quaternion.LookRotation(-wallForward, Vector3.up);
            enemy.Perception.ShareContact(player.transform.position, 10f);
            yield return null;

            Time.timeScale = 1f;
            float elapsed = 0f;
            while (elapsed < 1.8f && wall != null && enemy != null)
            {
                if (player)
                    player.SetDiagnosticInvulnerable(true);
                Vector3 goal = wallCenter - wallForward * 3.5f;
                goal.y = player.transform.position.y;
                player.SetDiagnosticPosition(goal);
                if (enemy && enemy.IsAlive)
                    enemy.Perception.ShareContact(player.transform.position, 10f);
                yield return null;
                elapsed += Time.deltaTime;
            }

            Assert.That(wall != null && enemy != null, Is.True, "测试期间墙与敌人都应仍存在");
            float signedSide = Vector3.Dot(enemy.transform.position - wall.transform.position, wall.transform.forward);
            Assert.That(signedSide, Is.GreaterThan(-0.55f),
                "敌人不应穿过能量墙到达背侧（当前相对墙面偏移 " + signedSide.ToString("F2") + "m）");
            enemy.ReceiveDamage(new DamageInfo
            {
                SourceTeam = Team.PlayerTeam,
                Amount = 99999f,
                Point = enemy.transform.position,
                Direction = Vector3.up,
                SourceName = "测试清理"
            });
        }

        private static Vector3 FindOpenDirection(Vector3 basePos)
        {
            Vector3[] dirs = { Vector3.forward, Vector3.back, Vector3.left, Vector3.right };
            for (int i = 0; i < dirs.Length; i++)
            {
                Vector3 ahead = basePos + dirs[i] * 4.0f;
                if (!Physics.Linecast(basePos + Vector3.up, ahead + Vector3.up, Layers.GroundMask,
                        QueryTriggerInteraction.Ignore) && NavMesh.SamplePosition(ahead, out _, 1f, NavMesh.AllAreas))
                    return dirs[i];
            }
            return Vector3.forward;
        }

        private static GameObject FindDeep(Transform root, string exactName)
        {
            if (!root)
            {
                foreach (GameObject sceneRoot in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                {
                    GameObject found = FindDeep(sceneRoot.transform, exactName);
                    if (found)
                        return found;
                }
                return null;
            }
            if (root.name == exactName)
                return root.gameObject;
            for (int i = 0; i < root.childCount; i++)
            {
                GameObject found = FindDeep(root.GetChild(i), exactName);
                if (found)
                    return found;
            }
            return null;
        }

        private static GameObject FindObjectStartingWith(Transform root, string prefix)
        {
            if (!root)
            {
                foreach (GameObject sceneRoot in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                {
                    GameObject found = FindObjectStartingWith(sceneRoot.transform, prefix);
                    if (found)
                        return found;
                }
                return null;
            }
            if (root.name.StartsWith(prefix))
                return root.gameObject;
            for (int i = 0; i < root.childCount; i++)
            {
                GameObject found = FindObjectStartingWith(root.GetChild(i), prefix);
                if (found)
                    return found;
            }
            return null;
        }
    }
}
