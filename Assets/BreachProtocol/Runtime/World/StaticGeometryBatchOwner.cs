using System.Collections.Generic;
using UnityEngine;

namespace BreachProtocol
{
    /// <summary>持有运行时合成网格的生命周期，换区和销毁场地时一并释放。</summary>
    public sealed class StaticGeometryBatchOwner : MonoBehaviour
    {
        private readonly List<Mesh> _meshes = new List<Mesh>();

        public void SetMeshes(List<Mesh> meshes)
        {
            _meshes.Clear();
            for (int i = 0; i < meshes.Count; i++)
                _meshes.Add(meshes[i]);
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _meshes.Count; i++)
                if (_meshes[i])
                    Destroy(_meshes[i]);
            _meshes.Clear();
        }
    }
}
