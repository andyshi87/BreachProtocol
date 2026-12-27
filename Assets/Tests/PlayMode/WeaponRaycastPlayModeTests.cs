using System.Collections;
using BreachProtocol.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BreachProtocol.Tests.PlayMode
{
    public sealed class WeaponRaycastPlayModeTests
    {
        [UnityTest]
        public IEnumerator 贴墙一米命中且穿过拾取物触发区并忽略玩家自身()
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            GameObject pickup = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            GameObject triggerZone = GameObject.CreatePrimitive(PrimitiveType.Cube);
            GameObject self = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            try
            {
                wall.name = "测试墙";
                wall.layer = Layers.World;
                wall.transform.position = new Vector3(300f, 2f, 301.05f);
                wall.transform.localScale = new Vector3(4f, 4f, 0.1f);

                pickup.name = "触发拾取物";
                pickup.layer = Layers.Pickup;
                pickup.transform.position = new Vector3(300f, 1.5f, 300.45f);
                pickup.GetComponent<Collider>().isTrigger = true;

                triggerZone.name = "无关触发区";
                triggerZone.layer = Layers.TriggerZone;
                triggerZone.transform.position = new Vector3(300f, 1.5f, 300.70f);
                triggerZone.GetComponent<Collider>().isTrigger = true;

                self.name = "射线查询者";
                self.layer = Layers.Player;
                self.transform.position = new Vector3(300f, 1.5f, 300f);
                self.transform.localScale = new Vector3(0.8f, 1.8f, 0.8f);
                Physics.SyncTransforms();

                Ray ray = new Ray(new Vector3(300f, 1.5f, 300f), Vector3.forward);
                bool hit = CombatQueries.RaycastForTeam(Team.PlayerTeam, ray, 5f, out RaycastHit result);
                Assert.That(hit, Is.True);
                Assert.That(result.collider, Is.EqualTo(wall.GetComponent<Collider>()));
                Assert.That(result.distance, Is.InRange(0.95f, 1.05f));
            }
            finally
            {
                Object.Destroy(wall);
                Object.Destroy(pickup);
                Object.Destroy(triggerZone);
                Object.Destroy(self);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator 己方能量墙被自己射线忽略但阻挡敌方射线()
        {
            GameObject arenaObject = new GameObject("测试用竞技场容器");
            ArenaController arena = arenaObject.AddComponent<ArenaController>();
            GameObject wallObject = null;
            try
            {
                EnergyWall wall = EnergyWall.Create(arena, Team.PlayerTeam, new Vector3(350f, 1.5f, 351f),
                    Quaternion.identity, 4f, 2.2f, 6f, 400f);
                wallObject = wall.gameObject;
                Physics.SyncTransforms();
                Ray ray = new Ray(new Vector3(350f, 1.5f, 350f), Vector3.forward);

                bool own = CombatQueries.RaycastForTeam(Team.PlayerTeam, ray, 2f, out RaycastHit ownHit);
                Assert.That(own && ownHit.collider.GetComponentInParent<EnergyWall>(), Is.False,
                    "玩家射线不应命中己方能量墙");

                bool enemy = CombatQueries.RaycastForTeam(Team.EnemyTeam, ray, 2f, out RaycastHit enemyHit);
                Assert.That(enemy, Is.True);
                Assert.That(enemyHit.collider.GetComponentInParent<EnergyWall>(), Is.EqualTo(wall));
            }
            finally
            {
                if (wallObject)
                    Object.Destroy(wallObject);
                Object.Destroy(arenaObject);
            }
            yield return null;
        }
    }
}
