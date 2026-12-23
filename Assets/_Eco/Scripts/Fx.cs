using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

namespace Eco
{
    /// Único dono de partículas, tremor, hit-stop e avisos no chão.
    public class Fx : MonoBehaviour
    {
        public static Fx Instance { get; private set; }
        public ShapePool Pool { get; private set; }

        [SerializeField] CinemachineImpulseSource impulse;
        EcoConfig config;
        ParticleSystem particles;
        Coroutine hitStop;

        void Awake() => Instance = this;

        public void Initialize(EcoConfig cfg)
        {
            config = cfg;
            Pool = new ShapePool(transform);
            Pool.Prewarm(PrimitiveType.Cube, 72);
            Pool.Prewarm(PrimitiveType.Cylinder, 12);
            Pool.Prewarm(PrimitiveType.Sphere, 1);
            var go = new GameObject("Particles");
            go.transform.SetParent(transform, false);
            particles = go.AddComponent<ParticleSystem>();
            particles.Stop();
            var main = particles.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 1200;
            main.playOnAwake = false;
            main.loop = false;
            main.gravityModifier = 1.2f;
            var emission = particles.emission;
            emission.enabled = false;
            var shape = particles.shape;
            shape.enabled = false;
            var size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 1, 1, 0));
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = cfg.particle;
        }

        public void Burst(Vector3 position, Color color, int count, float speed)
        {
            var p = new ParticleSystem.EmitParams { startColor = color };
            for (int i = 0; i < count; i++)
            {
                Vector3 v = Random.onUnitSphere * (speed * Random.Range(0.4f, 1f));
                v.y = Mathf.Abs(v.y);
                p.position = position;
                p.velocity = v;
                p.startSize = Random.Range(0.1f, 0.26f);
                p.startLifetime = Random.Range(0.2f, 0.5f);
                particles.Emit(p, 1);
            }
        }

        /// Solta um pedaço existente, que voa, encolhe e some.
        public void Scatter(PooledShape shape, Vector3 velocity)
        {
            Pool.Detach(shape);
            StartCoroutine(Fly(shape, velocity));
        }

        static IEnumerator Fly(PooledShape shape, Vector3 velocity)
        {
            Transform part = shape.transform;
            Vector3 size = part.localScale;
            const float life = 0.7f;
            for (float t = 0; t < life; t += Time.deltaTime)
            {
                velocity.y -= 9 * Time.deltaTime;
                part.position += velocity * Time.deltaTime;
                part.Rotate(velocity * (90 * Time.deltaTime), Space.World);
                part.localScale = size * (1 - t / life);
                yield return null;
            }
            shape.Release();
        }

        /// Peças que voam, quicam, viram luz e são sugadas pela porta de saída da sala.
        public void Debris(Vector3 position, Material material, int count, float size, Room room)
        {
            for (int i = 0; i < count; i++) StartCoroutine(Tumble(position, material, size, room));
        }

        IEnumerator Tumble(Vector3 position, Material material, float size, Room room)
        {
            Vector3 shape = new Vector3(Random.Range(0.25f, 0.7f), Random.Range(0.2f, 0.4f), Random.Range(0.25f, 0.6f)) * size;
            PooledShape cube = Pool.Get(PrimitiveType.Cube, position, shape, material, Random.rotation);
            Transform piece = cube.transform;
            Vector3 velocity = Random.onUnitSphere * Random.Range(2.5f, 5.5f);
            velocity.y = Random.Range(3f, 7f);
            Vector3 spin = Random.insideUnitSphere * 700;
            float floor = shape.y * 0.5f;
            float life = Random.Range(0.6f, 0.9f);
            for (float t = 0; t < life; t += Time.deltaTime)
            {
                float dt = Time.deltaTime;
                velocity.y -= 20 * dt;
                Vector3 p = GameLoop.Instance.station.ClampToRoom(piece.position + velocity * dt, 0, room);
                if (p.y < floor)
                {
                    p.y = floor;
                    velocity = new Vector3(velocity.x * 0.55f, -velocity.y * 0.35f, velocity.z * 0.55f);
                    spin *= 0.45f;
                }
                piece.position = p;
                piece.Rotate(spin * dt, Space.World);
                yield return null;
            }
            yield return Absorb(cube, shape, room.exit);
            cube.Release();
        }

        IEnumerator Absorb(PooledShape cube, Vector3 shape, Vector3 destination)
        {
            Transform piece = cube.transform;
            cube.Renderer.sharedMaterial = config.echo;
            Vector3 from = piece.position;
            Vector3 to = destination + Vector3.up * 0.8f;
            Vector3 bend = Vector3.Lerp(from, to, 0.35f) + Random.insideUnitSphere * 2.5f;
            bend.y = Random.Range(1.5f, 3f);
            float duration = 0.45f + Vector3.Distance(from, to) * 0.035f;
            float trail = 0;
            for (float t = 0; t < 1; t += Time.deltaTime / duration)
            {
                float k = t * t;
                piece.position = Vector3.Lerp(Vector3.Lerp(from, bend, k), Vector3.Lerp(bend, to, k), k);
                piece.localScale = Vector3.Lerp(shape, Vector3.one * 0.16f, Mathf.Clamp01(t * 3));
                trail += Time.deltaTime * 40;
                for (; trail > 1; trail--) Burst(piece.position, Palette.Echo, 1, 0.4f);
                yield return null;
            }
            Burst(to, Palette.Echo, 3, 3);
        }

        public void Shake(float force)
        {
            Vector2 d = Random.insideUnitCircle.normalized * force;
            impulse.GenerateImpulse(new Vector3(d.x, 0, d.y));
        }

        public void HitStop(float seconds, float scale = 0.05f)
        {
            if (hitStop != null) StopCoroutine(hitStop);
            hitStop = StartCoroutine(Freeze(seconds, scale));
        }

        IEnumerator Freeze(float seconds, float scale)
        {
            Time.timeScale = scale;
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime) yield return null;
            Time.timeScale = GameLoop.Instance.Paused ? 0 : 1;
            hitStop = null;
        }

        /// Disco no chão que enche até o momento do golpe.
        public void Disc(Vector3 position, float radius, float duration, Material material = null) =>
            StartCoroutine(FillDisc(position, radius, duration, material ? material : config.telegraph));

        IEnumerator FillDisc(Vector3 position, float radius, float duration, Material material)
        {
            position.y = 0.04f;
            float d = radius * 2;
            PooledShape edge = Pool.Get(PrimitiveType.Cylinder, position, new Vector3(d, 0.01f, d), material);
            PooledShape fill = Pool.Get(PrimitiveType.Cylinder, position + Vector3.up * 0.03f, Vector3.zero, material);
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                float k = t / duration * d;
                fill.transform.localScale = new Vector3(k, 0.01f, k);
                yield return null;
            }
            edge.Release();
            fill.Release();
        }

        /// Linha de mira presa a quem atira. Devolver quando a rajada sair.
        public PooledShape Line(Material material) =>
            Pool.Get(PrimitiveType.Cube, Vector3.zero, Vector3.zero, material, shadows: false);

        public static void PlaceLine(Transform line, Vector3 from, Vector3 direction, float width)
        {
            from.y = 1;
            float length = Physics.Raycast(from, direction, out RaycastHit hit, 30, Actor.WallMask) ? hit.distance : 30;
            line.SetPositionAndRotation(from + direction * (length * 0.5f), Quaternion.LookRotation(direction));
            line.localScale = new Vector3(width, 0.03f, length);
        }
    }
}