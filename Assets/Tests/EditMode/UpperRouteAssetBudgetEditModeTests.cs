using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BreachProtocol.Tests.EditMode
{
    public sealed class UpperRouteAssetBudgetEditModeTests
    {
        [Test]
        public void 高层路线护栏与支撑塔保持低面数预算()
        {
            Assert.That(TriangleCount("Assets/Resources/Models/upper_route_rail.fbx"),
                Is.InRange(1, 100), "护栏超出远景模块面数预算");
            Assert.That(TriangleCount("Assets/Resources/Models/upper_route_pier.fbx"),
                Is.InRange(1, 60), "支撑塔超出远景模块面数预算");
        }

        private static int TriangleCount(string assetPath)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            Assert.That(prefab, Is.Not.Null, "找不到模型资产：" + assetPath);

            MeshFilter[] filters = prefab.GetComponentsInChildren<MeshFilter>(true);
            Assert.That(filters.Length, Is.GreaterThan(0), "模型没有可计数的网格：" + assetPath);

            int triangles = 0;
            for (int i = 0; i < filters.Length; i++)
            {
                Mesh mesh = filters[i].sharedMesh;
                if (mesh != null)
                    triangles += mesh.triangles.Length / 3;
            }
            return triangles;
        }
    }
}
