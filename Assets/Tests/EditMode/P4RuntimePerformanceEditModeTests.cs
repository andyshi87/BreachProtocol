using NUnit.Framework;
using UnityEngine;

namespace BreachProtocol.Tests.EditMode
{
    public sealed class P4RuntimePerformanceEditModeTests
    {
        [Test]
        public void 静态合批关闭原渲染器并保留碰撞体()
        {
            GameObject root = new GameObject("P4静态合批测试");
            try
            {
                Material material = WorldFactory.Material(new Color(0.3f, 0.4f, 0.5f), 0.2f, 0.3f);
                GameObject first = WorldFactory.Cube("甲", root.transform, Vector3.zero, Vector3.one, material);
                GameObject second = WorldFactory.Cube("乙", root.transform, new Vector3(2f, 0f, 0f),
                    Vector3.one, material);

                int combined = StaticGeometryBatcher.Batch(root.transform, out int batchCount);

                Assert.That(combined, Is.EqualTo(2));
                Assert.That(batchCount, Is.EqualTo(1));
                Assert.That(first.GetComponent<MeshRenderer>().enabled, Is.False);
                Assert.That(second.GetComponent<MeshRenderer>().enabled, Is.False);
                Assert.That(first.GetComponent<BoxCollider>().enabled, Is.True);
                Assert.That(second.GetComponent<BoxCollider>().enabled, Is.True);
                Assert.That(root.GetComponent<StaticGeometryBatchOwner>(), Is.Not.Null);
                Assert.That(root.GetComponentsInChildren<MeshRenderer>().Length, Is.EqualTo(3));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
