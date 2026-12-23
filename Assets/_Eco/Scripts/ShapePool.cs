using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Eco
{
    /// Uma primitiva emprestada do ShapePool. Devolver com Release, nunca com Destroy.
    public class PooledShape : MonoBehaviour
    {
        public PrimitiveType Type { get; private set; }
        public Renderer Renderer { get; private set; }
        ShapePool pool;

        public void Bind(ShapePool owner, PrimitiveType type)
        {
            pool = owner;
            Type = type;
            Renderer = GetComponent<Renderer>();
        }

        public void Release() => pool.Return(this);
    }

    /// Reaproveita as primitivas dos efeitos: peças, avisos no chão, linhas de mira, escudo e anéis.
    public class ShapePool
    {
        readonly Transform home;
        readonly Dictionary<PrimitiveType, Stack<PooledShape>> free = new Dictionary<PrimitiveType, Stack<PooledShape>>();

        public ShapePool(Transform parent)
        {
            home = new GameObject("Pool de efeitos").transform;
            home.SetParent(parent, false);
        }

        /// Cria com antecedência, para o primeiro combate não engasgar.
        public void Prewarm(PrimitiveType type, int count)
        {
            Stack<PooledShape> stack = Free(type);
            while (stack.Count < count) stack.Push(Create(type));
        }

        public PooledShape Get(PrimitiveType type, Vector3 position, Vector3 scale, Material material, Quaternion rotation = default, Transform parent = null, bool shadows = true)
        {
            Stack<PooledShape> stack = Free(type);
            PooledShape shape = stack.Count > 0 ? stack.Pop() : Create(type);
            Transform t = shape.transform;
            if (parent) t.SetParent(parent, false);
            t.localPosition = position;
            t.localRotation = rotation == default ? Quaternion.identity : rotation;
            t.localScale = scale;
            shape.Renderer.sharedMaterial = material;
            shape.Renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            shape.gameObject.SetActive(true);
            return shape;
        }

        /// Solta do dono atual sem sair do lugar, para o objeto sobreviver a ele.
        public void Detach(PooledShape shape) => shape.transform.SetParent(home, true);

        public void Return(PooledShape shape)
        {
            if (!shape || !shape.gameObject.activeSelf) return;
            shape.gameObject.SetActive(false);
            if (shape.transform.parent != home) shape.transform.SetParent(home, false);
            Free(shape.Type).Push(shape);
        }

        Stack<PooledShape> Free(PrimitiveType type)
        {
            if (!free.TryGetValue(type, out Stack<PooledShape> stack)) free[type] = stack = new Stack<PooledShape>();
            return stack;
        }

        PooledShape Create(PrimitiveType type)
        {
            GameObject go = Shapes.Make(type, home, Vector3.zero, Vector3.one, null);
            go.name = type.ToString();
            go.SetActive(false);
            PooledShape shape = go.AddComponent<PooledShape>();
            shape.Bind(this, type);
            return shape;
        }
    }
}