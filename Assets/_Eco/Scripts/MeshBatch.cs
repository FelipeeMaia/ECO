using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Eco
{
    /// Junta muitas peças do kit em uma única malha: uma sala inteira custa poucas chamadas de desenho.
    public class MeshBatch
    {
        readonly List<CombineInstance> parts = new List<CombineInstance>();

        public void Add(Mesh mesh, Vector3 position, float yaw, Vector3 scale)
        {
            Matrix4x4 matrix = Matrix4x4.TRS(position, Quaternion.Euler(0, yaw, 0), scale);
            for (int i = 0; i < mesh.subMeshCount; i++)
                parts.Add(new CombineInstance { mesh = mesh, subMeshIndex = i, transform = matrix });
        }

        public void Build(string name, Transform root, Material material)
        {
            if (parts.Count == 0) return;
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(parts.ToArray(), true, true);
            mesh.UploadMeshData(true);
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            go.AddComponent<OwnedMesh>().mesh = mesh;
            parts.Clear();
        }
    }
}