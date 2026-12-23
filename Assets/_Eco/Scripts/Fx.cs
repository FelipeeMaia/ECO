using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

namespace Eco
{
    /// Único dono de partículas, tremor, hit-stop e avisos no chão.
    public class Fx : MonoBehaviour
    {
        public static Fx Instance { get; private set; }

        [SerializeField] CinemachineImpulseSource impulse;
        EcoConfig config;
        ParticleSystem particles;
        Coroutine hitStop;

        void Awake() => Instance = this;

        public void Initialize(EcoConfig cfg)
        {
            config = cfg;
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
            GameObject edge = Shapes.Make(PrimitiveType.Cylinder, transform, position, new Vector3(d, 0.01f, d), material);
            GameObject fill = Shapes.Make(PrimitiveType.Cylinder, transform, position + Vector3.up * 0.03f, Vector3.zero, material);
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                float k = t / duration * d;
                fill.transform.localScale = new Vector3(k, 0.01f, k);
                yield return null;
            }
            Destroy(edge);
            Destroy(fill);
        }

        /// Linha de mira presa a quem atira. Destruir quando a rajada sair.
        public Transform Line(Material material)
        {
            GameObject go = Shapes.Make(PrimitiveType.Cube, transform, Vector3.zero, Vector3.zero, material);
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        public static void PlaceLine(Transform line, Vector3 from, Vector3 direction, float width)
        {
            from.y = 1;
            float length = Physics.Raycast(from, direction, out RaycastHit hit, 30, Actor.WallMask) ? hit.distance : 30;
            line.SetPositionAndRotation(from + direction * (length * 0.5f), Quaternion.LookRotation(direction));
            line.localScale = new Vector3(width, 0.03f, length);
        }
    }
}