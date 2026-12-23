using UnityEngine;

namespace Eco
{
    /// Libera a malha gerada junto com o objeto, para não vazar memória a cada reinício.
    public class OwnedMesh : MonoBehaviour
    {
        public Mesh mesh;

        void OnDestroy() => Destroy(mesh);
    }
}