using NUnit.Framework;
using BreachProtocol.Core;
using UnityEditor;
using UnityEngine;

namespace BreachProtocol.Tests.EditMode
{
    public sealed class P3OriginalArtEditModeTests
    {
        [Test]
        public void 原创近战兵与首领低模满足面数材质骨骼和动画导入配置()
        {
            string[] animatedRigged =
            {
                "Assets/Resources/Models/enemy_melee.fbx",
                "Assets/Resources/Models/enemy_melee_flame.fbx",
                "Assets/Resources/Models/enemy_melee_frost.fbx",
                "Assets/Resources/Models/enemy_melee_shock.fbx",
                "Assets/Resources/Models/enemy_rifleman.fbx",
                "Assets/Resources/Models/enemy_rifleman_lod1.fbx",
                "Assets/Resources/Models/enemy_heavy.fbx",
                "Assets/Resources/Models/enemy_heavy_lod1.fbx",
                "Assets/Resources/Models/boss_breacher.fbx",
                "Assets/Resources/Models/boss_molten_overlord.fbx",
                "Assets/Resources/Models/boss_breacher_lod1.fbx",
                "Assets/Resources/Models/boss_molten_overlord_lod1.fbx",
                "Assets/Resources/Models/boss_standard.fbx",
                "Assets/Resources/Models/boss_standard_lod1.fbx",
                "Assets/Resources/Models/boss_storm_marshal_lod1.fbx",
                "Assets/Resources/Models/boss_eclipse_warden_lod1.fbx"
            };
            foreach (string path in animatedRigged)
                AssertRiggedModel(path, true);

            string[] staticFarMelee =
            {
                "Assets/Resources/Models/enemy_melee_flame_lod1.fbx",
                "Assets/Resources/Models/enemy_melee_frost_lod1.fbx",
                "Assets/Resources/Models/enemy_melee_shock_lod1.fbx"
            };
            foreach (string path in staticFarMelee)
                AssertRiggedModel(path, false);
        }

        [Test]
        public void 星蚀双环使用低模静态网格并保留材质分件()
        {
            AssertStaticModel("Assets/Resources/Models/eclipse_halo_outer.fbx", 2500, 4000, 3);
            AssertStaticModel("Assets/Resources/Models/eclipse_halo_inner.fbx", 800, 2000, 2);
        }

        [Test]
        public void 近战识别环与三套元素预警使用低模静态网格并保留材质分件()
        {
            AssertStaticModel("Assets/Resources/Models/melee_recognition_ring.fbx", 350, 650, 2);
            AssertStaticModel("Assets/Resources/Models/melee_warning_flame.fbx", 600, 1100, 2);
            AssertStaticModel("Assets/Resources/Models/melee_warning_frost.fbx", 600, 1100, 2);
            AssertStaticModel("Assets/Resources/Models/melee_warning_shock.fbx", 600, 1100, 2);
        }

        [Test]
        public void 元素近战兵默认表与数据资产使用各自半角()
        {
            (EnemyKind kind, string assetPath, float halfAngle, float range)[] cases =
            {
                (EnemyKind.FlameRaider, "Assets/BreachProtocolData/Enemies/FlameRaider.asset", 62f, 2.9f),
                (EnemyKind.FrostBruiser, "Assets/BreachProtocolData/Enemies/FrostBruiser.asset", 85f, 3.4f),
                (EnemyKind.ShockStalker, "Assets/BreachProtocolData/Enemies/ShockStalker.asset", 70f, 2.75f)
            };
            EnemySpec[] defaults = DefaultCatalog.Enemies();
            foreach (var item in cases)
            {
                EnemySpec spec = null;
                for (int i = 0; i < defaults.Length; i++)
                    if (defaults[i].Kind == item.kind)
                        spec = defaults[i];
                Assert.That(spec, Is.Not.Null, item.kind + " 缺少默认配置");
                Assert.That(spec.MeleeHalfAngle, Is.EqualTo(item.halfAngle).Within(0.001f));
                Assert.That(spec.MeleeRange, Is.EqualTo(item.range).Within(0.001f));
                EnemyData asset = AssetDatabase.LoadAssetAtPath<EnemyData>(item.assetPath);
                Assert.That(asset, Is.Not.Null, item.assetPath + " 未加载");
                EnemySpec dataSpec = asset.ToSpec();
                Assert.That(dataSpec.MeleeHalfAngle, Is.EqualTo(item.halfAngle).Within(0.001f));
                Assert.That(dataSpec.MeleeRange, Is.EqualTo(item.range).Within(0.001f));
                Assert.That(dataSpec.PreferredMaxRange, Is.EqualTo(item.range).Within(0.001f));
            }
        }

        private static void AssertRiggedModel(string path, bool animated)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.That(prefab, Is.Not.Null, path + " 未导入");
            SkinnedMeshRenderer[] skinned = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            MeshFilter[] filters = prefab.GetComponentsInChildren<MeshFilter>(true);
            if (animated)
                Assert.That(skinned.Length, Is.GreaterThan(0), path + " 缺少蒙皮网格");
            else
                Assert.That(filters.Length, Is.GreaterThan(0), path + " 缺少远景静态网格");
            int triangles = 0;
            int materialSlots = 0;
            Bounds bounds = new Bounds();
            bool hasBounds = false;
            void CheckMesh(Mesh mesh, Renderer renderer)
            {
                Assert.That(mesh, Is.Not.Null, path + " 网格为空");
                Assert.That(renderer, Is.Not.Null, path + " 缺少渲染器");
                triangles += mesh.triangles.Length / 3;
                materialSlots += renderer.sharedMaterials.Length;
                foreach (Material material in renderer.sharedMaterials)
                    Assert.That(material, Is.Not.Null, path + " 存在空材质槽");
                if (!hasBounds)
                {
                    bounds = renderer.bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }
            foreach (SkinnedMeshRenderer renderer in skinned)
                CheckMesh(renderer.sharedMesh, renderer);
            foreach (MeshFilter filter in filters)
                CheckMesh(filter.sharedMesh, filter.GetComponent<Renderer>());
            Assert.That(triangles, Is.InRange(2500, 22000), path + " 三角面超出角色低模预算");
            Assert.That(materialSlots, Is.GreaterThanOrEqualTo(5), path + " 材质分件不足");
            Assert.That(hasBounds, Is.True, path + " 缺少包围盒");
            float largest = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
            Assert.That(largest, Is.InRange(0.5f, 12f), path + " 模型尺寸异常");

            ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
            Assert.That(importer, Is.Not.Null, path + " 缺少模型导入器");
            Assert.That(importer.importAnimation, Is.EqualTo(animated), path + " 动画导入配置不符");
            Assert.That(importer.animationType,
                Is.EqualTo(animated ? ModelImporterAnimationType.Legacy : ModelImporterAnimationType.None),
                path + " 骨骼导入类型不符");
            if (animated)
            {
                int clipCount = 0;
                foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                    if (asset is AnimationClip)
                        clipCount++;
                Assert.That(clipCount, Is.GreaterThanOrEqualTo(4), path + " 缺少四组动作");
            }
        }

        private static void AssertStaticModel(string path, int minimumTriangles, int maximumTriangles,
            int minimumMaterials)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.That(prefab, Is.Not.Null, path + " 未导入");
            MeshFilter[] filters = prefab.GetComponentsInChildren<MeshFilter>(true);
            Assert.That(filters.Length, Is.GreaterThan(0), path + " 缺少静态网格");
            int triangles = 0;
            int materialSlots = 0;
            foreach (MeshFilter filter in filters)
            {
                Mesh mesh = filter.sharedMesh;
                Assert.That(mesh, Is.Not.Null, path + " 网格为空");
                triangles += mesh.triangles.Length / 3;
                Renderer renderer = filter.GetComponent<Renderer>();
                Assert.That(renderer, Is.Not.Null, path + " 缺少渲染器");
                materialSlots += renderer.sharedMaterials.Length;
            }
            Assert.That(triangles, Is.InRange(minimumTriangles, maximumTriangles), path + " 三角面超出预算");
            Assert.That(materialSlots, Is.GreaterThanOrEqualTo(minimumMaterials), path + " 材质分件不足");
            ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
            Assert.That(importer, Is.Not.Null, path + " 缺少模型导入器");
            Assert.That(importer.importAnimation, Is.False, path + " 星蚀环不应导入动画");
        }
    }
}
