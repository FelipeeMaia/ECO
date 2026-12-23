using System.Collections.Generic;
using UnityEngine;

namespace Eco
{
    /// Projéteis em pool, sem Rigidbody: varredura contra paredes e distância contra atores.
    public class Bullets : MonoBehaviour
    {
        public static Bullets Instance { get; private set; }

        class Bullet
        {
            public Transform view;
            public Renderer renderer;
            public Vector3 position, velocity;
            public Team team;
            public Color color;
            public float life;
        }

        const float Radius = 0.14f;
        static readonly Vector3 PlayerSize = new Vector3(0.14f, 0.14f, 0.8f);
        static readonly Vector3 HostileSize = new Vector3(0.36f, 0.36f, 0.6f);
        readonly List<Bullet> live = new List<Bullet>();
        readonly Stack<Bullet> pool = new Stack<Bullet>();

        Transform home;

        void Awake()
        {
            Instance = this;
            home = new GameObject("Pool de tiros").transform;
            home.SetParent(transform, false);
        }

        public void Spawn(Actor owner, Vector3 position, Vector3 direction)
        {
            Vector3 origin = owner.Position + Vector3.up * position.y;
            Vector3 toMuzzle = position - origin;
            Vector3 velocity = direction * owner.bulletSpeed;
            // Varre do corpo até o cano: encostado na parede, o tiro morre nela em vez de nascer do outro lado.
            if (Physics.SphereCast(origin, Radius, toMuzzle.normalized, out RaycastHit wall, toMuzzle.magnitude, Actor.WallMask))
            {
                Fx.Instance.Burst(origin + toMuzzle.normalized * wall.distance, owner.color, 4, 3f);
                return;
            }

            Bullet b = pool.Count > 0 ? pool.Pop() : Create();
            b.position = position;
            b.velocity = velocity;
            b.team = owner.team;
            b.color = owner.color;
            b.life = 2.5f;
            b.renderer.sharedMaterial = owner.bulletMaterial;
            b.view.SetPositionAndRotation(position, Quaternion.LookRotation(velocity));
            b.view.localScale = owner.team == Team.Player ? PlayerSize : HostileSize;
            b.view.gameObject.SetActive(true);
            live.Add(b);
        }

        Bullet Create()
        {
            GameObject go = Shapes.Make(PrimitiveType.Cube, home, Vector3.zero, Vector3.one, null);
            Renderer r = go.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return new Bullet { view = go.transform, renderer = r };
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                Bullet b = live[i];
                b.life -= dt;
                if (b.life <= 0 || Step(b, b.velocity * dt) || b.life <= 0)
                {
                    b.view.gameObject.SetActive(false);
                    live.RemoveAt(i);
                    pool.Push(b);
                }
            }
        }

        bool Step(Bullet b, Vector3 delta)
        {
            float length = delta.magnitude;
            if (length <= 0) return false;
            Vector3 direction = delta / length;

            bool wall = Physics.SphereCast(b.position, Radius, direction, out RaycastHit hit, length, Actor.WallMask);
            if (wall) length = hit.distance;

            for (int i = Actor.All.Count - 1; i >= 0; i--)
            {
                Actor a = Actor.All[i];
                if (a.team == b.team || a.Dead) continue;
                Vector3 to = Actor.Flat(a.Position - b.position);
                float along = Mathf.Clamp(Vector3.Dot(to, direction), 0, length);
                if ((to - direction * along).magnitude > a.radius + Radius) continue;
                if (a.Reflecting)
                {
                    Reflect(b, a, direction);
                    return false;
                }
                if (!a.Hurt(1, direction * 5)) continue;
                Fx.Instance.Burst(b.position + direction * along, b.color, 6, 5f);
                Sfx.Play(Sound.Hit, 0.35f);
                return true;
            }

            b.position += direction * length;
            b.view.position = b.position;
            if (wall) Fx.Instance.Burst(b.position, b.color, 4, 3f);
            return wall;
        }

        void Reflect(Bullet b, Actor by, Vector3 direction)
        {
            by.Reflected++;
            Vector3 back = Quaternion.Euler(0, Random.Range(-7f, 7f), 0) * -direction;
            b.team = by.team;
            b.color = by.color;
            b.velocity = back * by.bulletSpeed;
            b.life = 2.5f;
            b.renderer.sharedMaterial = by.bulletMaterial;
            b.view.rotation = Quaternion.LookRotation(back);
            b.view.localScale = HostileSize;
            Fx.Instance.Burst(b.position, by.color, 4, 4f);
            Sfx.Play(Sound.Hit, 0.25f);
        }

        /// Há um tiro inimigo prestes a acertar este ator?
        public bool Incoming(Actor target, float horizon, out Vector3 direction)
        {
            foreach (Bullet b in live)
            {
                if (b.team == target.team) continue;
                direction = b.velocity.normalized;
                Vector3 to = Actor.Flat(target.Position - b.position);
                float along = Vector3.Dot(to, direction);
                if (along < 0 || along > b.velocity.magnitude * horizon) continue;
                if ((to - direction * along).magnitude < target.radius + 0.4f) return true;
            }
            direction = Vector3.zero;
            return false;
        }

        public void Clear()
        {
            // Só vence o prazo: Clear pode ser chamado por um tiro no meio do próprio Update.
            foreach (Bullet b in live)
            {
                b.life = 0;
                b.view.gameObject.SetActive(false);
            }
        }
    }
}