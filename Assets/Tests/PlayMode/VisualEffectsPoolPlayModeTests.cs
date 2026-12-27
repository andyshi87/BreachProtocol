using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BreachProtocol.Tests.PlayMode
{
    public sealed class VisualEffectsPoolPlayModeTests
    {
        [UnityTest]
        public IEnumerator 连续曳光复用对象池且数量有上限()
        {
            GameObject root = new GameObject("曳光池测试容器");
            try
            {
                for (int i = 0; i < FxTracerPool.MaximumCapacity + 20; i++)
                {
                    VisualEffects.SpawnTracer(root.transform, Vector3.zero,
                        new Vector3(0f, 0f, 8f + i), Color.cyan, 0.04f, 0.5f);
                }

                FxTracerPool pool = root.GetComponent<FxTracerPool>();
                Assert.That(pool, Is.Not.Null);
                Assert.That(pool.PooledCount, Is.EqualTo(FxTracerPool.MaximumCapacity));
                Assert.That(root.transform.childCount, Is.EqualTo(FxTracerPool.MaximumCapacity));
                Assert.That(pool.ActiveCount, Is.EqualTo(FxTracerPool.MaximumCapacity));
            }
            finally
            {
                Object.Destroy(root);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator 曳光节点提前销毁时池更新不访问已销毁渲染器()
        {
            GameObject root = new GameObject("曳光池销毁顺序测试容器");
            try
            {
                for (int i = 0; i < 4; i++)
                {
                    VisualEffects.SpawnTracer(root.transform, Vector3.zero,
                        new Vector3(0f, 0f, 6f + i), Color.cyan, 0.04f, 0.5f);
                }
                Object.Destroy(root.transform.GetChild(0).gameObject);
                yield return null;
                LogAssert.NoUnexpectedReceived();
            }
            finally
            {
                Object.Destroy(root);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator 闪光与火花改用复用粒子系统且不再生成不透明几何体()
        {
            GameObject root = new GameObject("粒子池测试容器");
            try
            {
                VisualEffects.SpawnFlash(root.transform, Vector3.zero, Color.cyan, 0.2f, 0.2f);
                VisualEffects.SpawnBurst(root.transform, Vector3.zero, new Color(1f, 0.7f, 0.3f),
                    12, 4f, 0.05f, 0.4f);
                yield return null;
                FxParticlePool pool = root.GetComponent<FxParticlePool>();
                Assert.That(pool, Is.Not.Null);
                ParticleSystem[] systems = root.GetComponentsInChildren<ParticleSystem>();
                Assert.That(systems.Length, Is.EqualTo(2), "闪光与火花应复用两个粒子系统");
                int particleCount = 0;
                for (int i = 0; i < systems.Length; i++)
                    particleCount += systems[i].particleCount;
                Assert.That(particleCount, Is.GreaterThanOrEqualTo(2), "粒子应实际发射");
                Assert.That(root.GetComponentsInChildren<MeshRenderer>(), Is.Empty,
                    "不应再生成不透明的闪光球或火花方块");
            }
            finally
            {
                Object.Destroy(root);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator 连续地面圆环复用线渲染器且数量有上限()
        {
            GameObject root = new GameObject("圆环池测试容器");
            try
            {
                for (int i = 0; i < 60; i++)
                    VisualEffects.SpawnRing(root.transform, Vector3.zero, 1f + i * 0.02f,
                        Color.cyan, 0.5f, 0.12f, 0.2f);

                FxRingPool pool = root.GetComponent<FxRingPool>();
                Assert.That(pool, Is.Not.Null);
                Assert.That(pool.PooledCount, Is.EqualTo(36));
                Assert.That(pool.ActiveCount, Is.EqualTo(36));
                Assert.That(root.transform.childCount, Is.EqualTo(36));
            }
            finally
            {
                Object.Destroy(root);
            }
            yield return null;
        }
    }
}
