using System;
using System.Collections.Generic;
using UnityEngine;

namespace Eco
{
    public enum Team { Player, Hostile }

    [DefaultExecutionOrder(10)]
    [RequireComponent(typeof(CharacterController))]
    public class Actor : MonoBehaviour
    {
        public static readonly List<Actor> All = new List<Actor>();
        public const int Layer = 2;
        public const int WallMask = 1 << 0;

        public Team team;
        public float maxHealth = 1;
        public float speed = 5;
        public float radius = 0.5f;
        public float bodyRadius = 0.45f;
        public float fireInterval = 0.2f;
        public float bulletSpeed = 12;
        public float hitInvulnerability;
        public Material bulletMaterial;
        public Color color;
        public Transform visual;

        public float Health { get; private set; }
        public Vector3 Velocity { get; private set; }
        public Vector3 Facing { get; private set; } = Vector3.forward;
        public bool Dashing => dashLeft > 0;
        public bool DashReady => Time.time >= nextDash;
        public bool Dead { get; private set; }
        public float LastFireTime { get; private set; } = -99;
        public Vector3 Position => transform.position;
        /// Devolve tiros em vez de levar dano.
        public bool Reflecting { get; set; }
        /// Tem pernas animadas: nada de flutuar nem inclinar o corpo para dentro do chão.
        public bool Grounded { get; set; }
        public int Reflected { get; set; }
        public float DamageMultiplier { get; set; } = 1;

        /// Ponta da arma no mundo. Sem modelo armado, o tiro sai da frente do corpo.
        public Func<Vector3> Muzzle { get; set; }

        public event Action<Vector3> Dashed;
        public event Action<Actor> Damaged;
        public event Action<Actor> Died;

        EcoConfig config;
        CharacterController body;
        Renderer[] renderers;
        Material[] baseMaterials;
        Vector3 move;
        Vector3 dashDirection;
        Vector3 knockback;
        float aimDistance = 8;
        float dashLeft, nextDash, nextFire, invulnerableUntil, flashUntil, bobPhase;
        bool flashing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        public void Initialize(EcoConfig cfg)
        {
            config = cfg;
            Health = maxHealth;
            body = GetComponent<CharacterController>();
            renderers = visual.GetComponentsInChildren<Renderer>();
            baseMaterials = Array.ConvertAll(renderers, r => r.sharedMaterial);
            bobPhase = UnityEngine.Random.value * 6f;
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public void Do<T>(T command) where T : struct, ICommand
        {
            if (!Dead) command.Execute(this);
        }

        internal void SetMove(Vector3 direction) => move = Vector3.ClampMagnitude(Flat(direction), 1);

        /// Direção de um ponto do corpo até o alvo da mira.
        public Vector3 AimFrom(Vector3 point) =>
            Flat(Position + Facing * Mathf.Max(aimDistance, 3f) - point).normalized;

        internal void SetFacing(Vector3 direction)
        {
            direction = Flat(direction);
            if (direction.sqrMagnitude < 0.001f) return;
            Facing = direction.normalized;
            // Direções unitárias não dizem a que distância está o alvo.
            if (direction.magnitude > 1.5f) aimDistance = direction.magnitude;
        }

        /// Ataques sem projétil também contam para a animação.
        public void NotifyAttack() => LastFireTime = Time.time;

        internal void TryFire()
        {
            if (Time.time < nextFire || Dashing) return;
            nextFire = Time.time + fireInterval;
            Shoot(Facing);
        }

        public void Shoot(Vector3 direction)
        {
            if (Dead) return;
            LastFireTime = Time.time;
            Vector3 muzzle = Position + Vector3.up + direction * (radius + 0.4f);
            float alignment = Vector3.Dot(direction, Facing);
            if (Muzzle != null && alignment > 0.5f)
            {
                muzzle = Muzzle();
                muzzle.y = Mathf.Clamp(muzzle.y, 0.9f, 1.3f);
                // O cano fica ao lado do corpo: o tiro reto converge para o ponto mirado.
                if (alignment > 0.999f) direction = AimFrom(muzzle);
            }
            Bullets.Instance.Spawn(this, muzzle, direction);
        }

        internal void TryDash(Vector3 direction)
        {
            if (DashReady && !Dashing) StartDash(direction);
        }

        /// Dash sem recarga, para ataques encadeados do Eco.
        public void StartDash(Vector3 direction)
        {
            if (Dead) return;
            direction = Flat(direction);
            if (direction.sqrMagnitude < 0.01f) direction = Facing;
            dashDirection = direction.normalized;
            dashLeft = config.dashTime;
            nextDash = Time.time + config.dashCooldown;
            Fx.Instance.Burst(Position + Vector3.up * 0.6f, color, 10, 3f);
            Sfx.Play(Sound.Dash, team == Team.Player ? 0.62f : 0.43f);
            Dashed?.Invoke(dashDirection);
        }

        public void Heal(float amount) => Health = Mathf.Min(maxHealth, Health + amount);

        /// Retorna false quando o golpe é ignorado (esquiva ou invulnerabilidade).
        public bool Hurt(float amount, Vector3 push)
        {
            if (Dead || Dashing || Time.time < invulnerableUntil) return false;
            Health -= amount * DamageMultiplier;
            invulnerableUntil = Time.time + hitInvulnerability;
            knockback += Flat(push);
            flashUntil = Time.time + 0.07f;
            Damaged?.Invoke(this);
            if (Health <= 0) Die();
            return true;
        }

        void Die()
        {
            Dead = true;
            Fx.Instance.Burst(Position + Vector3.up, color, 36, 9f);
            Fx.Instance.Shake(config.shakeOnKill);
            Fx.Instance.HitStop(config.hitStop);
            Sfx.Play(Sound.Kill, 0.6f);
            Died?.Invoke(this);
            Destroy(gameObject);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0) return;

            Velocity = Vector3.MoveTowards(Velocity, move * speed, config.acceleration * dt);
            Vector3 step = Velocity + knockback;
            if (Dashing)
            {
                dashLeft -= dt;
                step = dashDirection * config.dashSpeed;
                Fx.Instance.Burst(Position + Vector3.up * 0.9f, color, 1, 0.3f);
            }
            knockback = Vector3.Lerp(knockback, Vector3.zero, 1 - Mathf.Exp(-12 * dt));
            body.Move(step * dt);
            Vector3 p = transform.position;
            p.y = 0;
            transform.position = p;
            move = Vector3.zero;

            Animate(dt);
        }

        void Animate(float dt)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(Facing), 1 - Mathf.Exp(-25 * dt));
            Vector3 lean = transform.InverseTransformDirection(Dashing ? dashDirection * 2.2f : Velocity / Mathf.Max(speed, 0.1f));
            float tilt = Grounded ? 5 : 12;
            visual.localRotation = Quaternion.Slerp(visual.localRotation, Quaternion.Euler(lean.z * tilt, 0, -lean.x * tilt), 1 - Mathf.Exp(-14 * dt));
            if (!Grounded) visual.localPosition = Vector3.up * (Mathf.Sin(Time.time * 3 + bobPhase) * 0.05f);
            Vector3 stretch = Dashing ? new Vector3(0.8f, 0.8f, 1.35f) : Vector3.one;
            visual.localScale = Vector3.Lerp(visual.localScale, stretch, 1 - Mathf.Exp(-20 * dt));

            bool blink = team == Team.Player && Time.time < invulnerableUntil && Mathf.Repeat(Time.time, 0.16f) < 0.08f;
            SetFlash(Time.time < flashUntil || blink);
        }

        void SetFlash(bool on)
        {
            if (on == flashing) return;
            flashing = on;
            for (int i = 0; i < renderers.Length; i++)
                renderers[i].sharedMaterial = on ? config.flash : baseMaterials[i];
        }

        public static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
    }
}