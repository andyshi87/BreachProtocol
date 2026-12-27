using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BreachProtocol
{
    /// <summary>把场地根节点下同材质、同空间区块的静态装饰合成网格，原对象和碰撞体继续保留。</summary>
    public static class StaticGeometryBatcher
    {
        private const float ChunkSize = 14f;
        private const int VertexBudget = 60000;

        private struct GroupKey : IEquatable<GroupKey>
        {
            public int Material;
            public int Layer;
            public int ChunkX;
            public int ChunkZ;
            public int SortingLayer;
            public int SortingOrder;
            public int Flags;
            public uint RenderingLayerMask;

            public bool Equals(GroupKey other)
            {
                return Material == other.Material && Layer == other.Layer && ChunkX == other.ChunkX &&
                       ChunkZ == other.ChunkZ && SortingLayer == other.SortingLayer &&
                       SortingOrder == other.SortingOrder && Flags == other.Flags &&
                       RenderingLayerMask == other.RenderingLayerMask;
            }

            public override bool Equals(object obj)
            {
                return obj is GroupKey other && Equals(other);
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    int hash = Material;
                    hash = hash * 397 ^ Layer;
                    hash = hash * 397 ^ ChunkX;
                    hash = hash * 397 ^ ChunkZ;
                    hash = hash * 397 ^ SortingLayer;
                    hash = hash * 397 ^ SortingOrder;
                    hash = hash * 397 ^ Flags;
                    hash = hash * 397 ^ (int)RenderingLayerMask;
                    return hash;
                }
            }
        }

        private sealed class BatchGroup
        {
            public Material Material;
            public int Layer;
            public int VertexCount;
            public ShadowCastingMode Shadows;
            public bool ReceiveShadows;
            public LightProbeUsage LightProbes;
            public ReflectionProbeUsage ReflectionProbes;
            public MotionVectorGenerationMode MotionVectors;
            public bool Occlusion;
            public uint RenderingLayerMask;
            public int SortingLayer;
            public int SortingOrder;
            public readonly List<CombineInstance> Instances = new List<CombineInstance>(32);
            public readonly List<MeshRenderer> Sources = new List<MeshRenderer>(32);
        }

        public static int Batch(Transform root, out int batchCount)
        {
            batchCount = 0;
            if (!root)
                return 0;

            MeshRenderer[] renderers = root.GetComponentsInChildren<MeshRenderer>(true);
            Dictionary<GroupKey, List<BatchGroup>> groups = new Dictionary<GroupKey, List<BatchGroup>>();
            for (int i = 0; i < renderers.Length; i++)
            {
                MeshRenderer renderer = renderers[i];
                if (!IsCandidate(root, renderer, out MeshFilter filter, out Mesh mesh, out Material material))
                    continue;

                Vector3 center = root.InverseTransformPoint(renderer.bounds.center);
                GroupKey key = BuildKey(renderer, material, center);
                if (!groups.TryGetValue(key, out List<BatchGroup> buckets))
                {
                    buckets = new List<BatchGroup>(2);
                    groups.Add(key, buckets);
                }

                BatchGroup bucket = null;
                for (int b = 0; b < buckets.Count; b++)
                {
                    if (buckets[b].VertexCount + mesh.vertexCount <= VertexBudget)
                    {
                        bucket = buckets[b];
                        break;
                    }
                }
                if (bucket == null)
                {
                    bucket = CreateGroup(renderer, material);
                    buckets.Add(bucket);
                }
                bucket.Instances.Add(new CombineInstance
                {
                    mesh = mesh,
                    transform = root.worldToLocalMatrix * filter.transform.localToWorldMatrix
                });
                bucket.Sources.Add(renderer);
                bucket.VertexCount += mesh.vertexCount;
            }

            List<Mesh> createdMeshes = new List<Mesh>();
            int combinedRenderers = 0;
            foreach (KeyValuePair<GroupKey, List<BatchGroup>> pair in groups)
            {
                for (int i = 0; i < pair.Value.Count; i++)
                {
                    BatchGroup group = pair.Value[i];
                    if (group.Instances.Count < 2)
                        continue;
                    Mesh combined = new Mesh
                    {
                        name = "静态合批_" + group.Material.name + "_" + batchCount,
                        indexFormat = group.VertexCount > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16
                    };
                    try
                    {
                        combined.CombineMeshes(group.Instances.ToArray(), true, true, false);
                    }
                    catch (Exception exception)
                    {
                        Debug.LogWarning("静态网格合批失败，保留原渲染器：" + exception.Message);
                        UnityEngine.Object.Destroy(combined);
                        continue;
                    }
                    if (combined.vertexCount == 0)
                    {
                        UnityEngine.Object.Destroy(combined);
                        continue;
                    }

                    GameObject batchObject = new GameObject("静态合批_" + batchCount + "_" + group.Material.name);
                    batchObject.layer = group.Layer;
                    batchObject.isStatic = true;
                    batchObject.transform.SetParent(root, false);
                    MeshFilter combinedFilter = batchObject.AddComponent<MeshFilter>();
                    combinedFilter.sharedMesh = combined;
                    MeshRenderer combinedRenderer = batchObject.AddComponent<MeshRenderer>();
                    ApplyRendererSettings(combinedRenderer, group);
                    for (int c = 0; c < group.Sources.Count; c++)
                        group.Sources[c].enabled = false;
                    createdMeshes.Add(combined);
                    combinedRenderers += group.Sources.Count;
                    batchCount++;
                }
            }

            if (createdMeshes.Count > 0)
            {
                StaticGeometryBatchOwner owner = root.gameObject.AddComponent<StaticGeometryBatchOwner>();
                owner.SetMeshes(createdMeshes);
            }
            return combinedRenderers;
        }

        private static bool IsCandidate(Transform root, MeshRenderer renderer, out MeshFilter filter,
            out Mesh mesh, out Material material)
        {
            filter = null;
            mesh = null;
            material = null;
            if (!renderer || !renderer.enabled || !renderer.gameObject.activeInHierarchy)
                return false;
            filter = renderer.GetComponent<MeshFilter>();
            if (!filter || !filter.sharedMesh)
                return false;
            mesh = filter.sharedMesh;
            if (mesh.subMeshCount != 1 || mesh.vertexCount <= 0)
                return false;
            Material[] materials = renderer.sharedMaterials;
            if (materials.Length != 1 || !materials[0] || materials[0].renderQueue >= (int)RenderQueue.GeometryLast)
                return false;
            material = materials[0];
            if (renderer.probeAnchor || renderer.lightmapIndex != -1 ||
                renderer.GetComponentInParent<LODGroup>() ||
                renderer.GetComponentInParent<Animator>() ||
                renderer.GetComponentInParent<Animation>() ||
                renderer.GetComponentInParent<Rigidbody>() ||
                renderer.GetComponentInParent<CharacterController>())
                return false;

            Component[] components = renderer.GetComponents<Component>();
            for (int i = 0; i < components.Length; i++)
            {
                Component component = components[i];
                if (component is Transform || component is MeshFilter || component is MeshRenderer ||
                    component is Collider)
                    continue;
                return false;
            }
            return renderer.transform.IsChildOf(root);
        }

        private static GroupKey BuildKey(MeshRenderer renderer, Material material, Vector3 center)
        {
            int flags = (int)renderer.shadowCastingMode |
                        (renderer.receiveShadows ? 1 << 4 : 0) |
                        ((int)renderer.lightProbeUsage << 5) |
                        ((int)renderer.reflectionProbeUsage << 8) |
                        ((int)renderer.motionVectorGenerationMode << 12) |
                        (renderer.allowOcclusionWhenDynamic ? 1 << 15 : 0);
            return new GroupKey
            {
                Material = material.GetInstanceID(),
                Layer = renderer.gameObject.layer,
                ChunkX = Mathf.FloorToInt(center.x / ChunkSize),
                ChunkZ = Mathf.FloorToInt(center.z / ChunkSize),
                SortingLayer = renderer.sortingLayerID,
                SortingOrder = renderer.sortingOrder,
                Flags = flags,
                RenderingLayerMask = renderer.renderingLayerMask
            };
        }

        private static BatchGroup CreateGroup(MeshRenderer renderer, Material material)
        {
            return new BatchGroup
            {
                Material = material,
                Layer = renderer.gameObject.layer,
                Shadows = renderer.shadowCastingMode,
                ReceiveShadows = renderer.receiveShadows,
                LightProbes = renderer.lightProbeUsage,
                ReflectionProbes = renderer.reflectionProbeUsage,
                MotionVectors = renderer.motionVectorGenerationMode,
                Occlusion = renderer.allowOcclusionWhenDynamic,
                RenderingLayerMask = renderer.renderingLayerMask,
                SortingLayer = renderer.sortingLayerID,
                SortingOrder = renderer.sortingOrder
            };
        }

        private static void ApplyRendererSettings(MeshRenderer target, BatchGroup source)
        {
            target.sharedMaterial = source.Material;
            target.shadowCastingMode = source.Shadows;
            target.receiveShadows = source.ReceiveShadows;
            target.lightProbeUsage = source.LightProbes;
            target.reflectionProbeUsage = source.ReflectionProbes;
            target.motionVectorGenerationMode = source.MotionVectors;
            target.allowOcclusionWhenDynamic = source.Occlusion;
            target.renderingLayerMask = source.RenderingLayerMask;
            target.sortingLayerID = source.SortingLayer;
            target.sortingOrder = source.SortingOrder;
        }
    }
}
