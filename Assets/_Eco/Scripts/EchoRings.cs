using System.Collections.Generic;
using UnityEngine;

namespace Eco
{
    /// Um anel de luz por hábito em volta do Eco. Acende no ataque, racha na primeira resistência
    /// e se estilhaça quando o hábito quebra.
    public class EchoRings : MonoBehaviour
    {
        const int Segments = 18;

        class Ring
        {
            public EchoBrain.Read read;
            public Transform pivot;
            public readonly List<PooledShape> parts = new List<PooledShape>();
            public Quaternion tilt;
            public float speed, glow, spin;
            public int shown;
            public Material material;
        }

        readonly List<Ring> rings = new List<Ring>();
        EchoBrain brain;
        EcoConfig config;
        int version = -1;

        public void Initialize(EchoBrain echo, EcoConfig cfg)
        {
            brain = echo;
            config = cfg;
            // Os segmentos são emprestados do pool: devolve antes de o corpo ser destruído.
            GetComponent<Actor>().Died += _ => ReturnAll();
        }

        void ReturnAll()
        {
            foreach (Ring ring in rings)
                foreach (PooledShape part in ring.parts) part.Release();
            rings.Clear();
            enabled = false;
        }

        void Update()
        {
            if (version != brain.ReadsVersion) Rebuild();
            for (int i = rings.Count - 1; i >= 0; i--) Tick(rings[i], Time.deltaTime);
        }

        void Rebuild()
        {
            version = brain.ReadsVersion;
            foreach (Ring ring in rings) Shatter(ring);
            rings.Clear();
            for (int i = 0; i < brain.reads.Count; i++) rings.Add(Create(brain.reads[i], i));
        }

        Ring Create(EchoBrain.Read read, int index)
        {
            var ring = new Ring { read = read, speed = (index % 2 == 0 ? 1 : -1) * (55 + index * 12), shown = read.beaten };
            ring.pivot = new GameObject("Anel " + read.habit).transform;
            ring.pivot.SetParent(transform, false);
            ring.pivot.localPosition = Vector3.up * 1.05f;
            ring.tilt = Quaternion.Euler(0, index * 120, 0) * Quaternion.Euler(24, 0, 0);
            float radius = 1.2f + index * 0.27f;
            float length = 2 * Mathf.PI * radius / Segments * 0.86f;
            for (int i = 0; i < Segments; i++)
            {
                float angle = i * 360f / Segments;
                Vector3 position = Quaternion.Euler(0, angle, 0) * Vector3.forward * radius;
                ring.parts.Add(Fx.Instance.Pool.Get(PrimitiveType.Cube, position, new Vector3(length, 0.05f, 0.05f),
                    config.echoGlass, Quaternion.Euler(0, angle, 0), ring.pivot, false));
            }
            ring.material = config.echoGlass;
            return ring;
        }

        void Tick(Ring ring, float dt)
        {
            bool active = brain.Active == ring.read;
            ring.glow = Mathf.MoveTowards(ring.glow, active ? 1 : 0, dt * 6);
            ring.spin += ring.speed * (1 + ring.glow * 3) * dt;
            ring.pivot.rotation = ring.tilt * Quaternion.Euler(0, ring.spin, 0);
            ring.pivot.localScale = Vector3.one * (1 + ring.glow * 0.1f);

            Material material = active ? config.echo : ring.read.beaten > 0 ? config.accent : config.echoGlass;
            foreach (PooledShape part in ring.parts)
            {
                if (material != ring.material) part.Renderer.sharedMaterial = material;
                Vector3 size = part.transform.localScale;
                size.y = size.z = Mathf.Lerp(0.05f, 0.13f, ring.glow);
                part.transform.localScale = size;
            }
            ring.material = material;

            if (ring.read.broken)
            {
                Shatter(ring);
                rings.Remove(ring);
            }
            else if (ring.shown < ring.read.beaten)
            {
                ring.shown = ring.read.beaten;
                Crack(ring);
            }
        }

        /// Solta um terço dos pedaços, espalhados, para o anel parecer rachado.
        void Crack(Ring ring)
        {
            for (int i = ring.parts.Count - 1; i >= 0; i--)
                if (i % 3 == 0) Release(ring, i, 4);
        }

        void Shatter(Ring ring)
        {
            for (int i = ring.parts.Count - 1; i >= 0; i--) Release(ring, i, 8);
            ring.pivot.gameObject.SetActive(false);
        }

        void Release(Ring ring, int index, float speed)
        {
            PooledShape part = ring.parts[index];
            ring.parts.RemoveAt(index);
            Vector3 away = (part.transform.position - transform.position).normalized;
            part.Renderer.sharedMaterial = config.accent;
            Fx.Instance.Scatter(part, (away + Random.insideUnitSphere * 0.5f) * speed);
        }
    }
}