using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BreachProtocol.Tests.PlayMode
{
    public sealed class BossAndLodPlayModeTests
    {
        [UnityTest]
        public IEnumerator 远景敌人模型带骨骼网格与四组循环动作()
        {
            GameObject prefab = Resources.Load<GameObject>("Models/enemy_assault_lod1");
            Assert.That(prefab, Is.Not.Null, "缺少 Models/enemy_assault_lod1 资源");
            GameObject instance = UnityEngine.Object.Instantiate(prefab);
            try
            {
                yield return null;
                Animation[] animations = instance.GetComponentsInChildren<Animation>(true);
                Assert.That(animations.Length, Is.GreaterThan(0), "远景模型缺少 Legacy 动画组件");
                Assert.That(instance.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length,
                    Is.GreaterThan(0), "远景模型仍是无骨骼静态网格");

                HashSet<string> clipNames = CollectClipNames(animations);
                AssertClipPresent(clipNames, "Idle");
                AssertClipPresent(clipNames, "Run");
                AssertClipPresent(clipNames, "Fire");
                AssertClipPresent(clipNames, "Hit");
            }
            finally
            {
                UnityEngine.Object.Destroy(instance);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator 星蚀典狱长模型拥有独立轮廓与四组动作()
        {
            GameObject eclipsePrefab = Resources.Load<GameObject>("Models/boss_eclipse_warden");
            GameObject stormPrefab = Resources.Load<GameObject>("Models/boss_storm_marshal");
            Assert.That(eclipsePrefab, Is.Not.Null, "缺少 Models/boss_eclipse_warden 资源");
            Assert.That(stormPrefab, Is.Not.Null, "缺少第 15 关首领模型 boss_storm_marshal");

            GameObject eclipse = UnityEngine.Object.Instantiate(eclipsePrefab);
            GameObject storm = UnityEngine.Object.Instantiate(stormPrefab);
            try
            {
                yield return null;
                Bounds eclipseBounds = CalculateBounds(eclipse);
                Bounds stormBounds = CalculateBounds(storm);
                Assert.That(eclipseBounds.size.y, Is.GreaterThan(stormBounds.size.y + 0.12f),
                    "星蚀典狱长应比天穹执政官拥有更高的高冠与背部蚀环轮廓");

                HashSet<string> clipNames = CollectClipNames(
                    eclipse.GetComponentsInChildren<Animation>(true));
                AssertClipPresent(clipNames, "Idle");
                AssertClipPresent(clipNames, "Run");
                AssertClipPresent(clipNames, "Fire");
                AssertClipPresent(clipNames, "Hit");
            }
            finally
            {
                UnityEngine.Object.Destroy(eclipse);
                UnityEngine.Object.Destroy(storm);
            }
            yield return null;
        }

        private static HashSet<string> CollectClipNames(Animation[] animations)
        {
            HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < animations.Length; i++)
            {
                Animation animation = animations[i];
                if (!animation)
                    continue;
                foreach (AnimationState state in animation)
                    names.Add(state.name);
            }
            return names;
        }

        private static void AssertClipPresent(HashSet<string> clipNames, string requested)
        {
            foreach (string name in clipNames)
            {
                if (name.Equals(requested, StringComparison.OrdinalIgnoreCase) ||
                    name.IndexOf(requested, StringComparison.OrdinalIgnoreCase) >= 0)
                    return;
            }
            Assert.Fail("模型缺少动画片段：" + requested + "；实际片段：" + string.Join(", ", clipNames));
        }

        private static Bounds CalculateBounds(GameObject root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            Assert.That(renderers.Length, Is.GreaterThan(0), "模型没有可计算包围盒的渲染器");
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }
    }
}
