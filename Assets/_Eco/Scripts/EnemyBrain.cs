using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Eco
{
    /// Limita quantos inimigos atacam juntos: a pressão fica legível em vez de caótica.
    public static class AttackDirector
    {
        static readonly HashSet<EnemyBrain> active = new HashSet<EnemyBrain>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset() { active.Clear(); EnemyBrain.ResetTelegraphs(); }

        public static bool TryAcquire(EnemyBrain brain, int limit) => active.Count < limit && active.Add(brain);
        public static void Release(EnemyBrain brain) => active.Remove(brain);
    }

    public abstract class EnemyBrain : MonoBehaviour
    {
        protected Actor actor;
        protected Actor target;
        protected EcoConfig config;
        protected bool attacking;
        protected float nextAttack;
        protected float orbit;
        PooledShape line;

        /// Quantos avisos de ataque estão na tela agora.
        public static int Telegraphing { get; private set; }
        protected virtual Material TelegraphMaterial => config.telegraph;

        static readonly Vector3[] directions = BuildDirections();

        protected Vector3 ToTarget => Actor.Flat(target.Position - actor.Position);

        public virtual void Initialize(Actor self, Actor player, EcoConfig cfg)
        {
            actor = self;
            target = player;
            config = cfg;
            orbit = Random.value < 0.5f ? -1 : 1;
            nextAttack = Time.time + Random.Range(0.6f, 1.4f);
        }

        protected virtual void OnDestroy()
        {
            AttackDirector.Release(this);
            HideLine();
        }

        void Update()
        {
            if (!target || target.Dead || GameLoop.Instance.State != RunState.Running)
            {
                StopAllCoroutines();
                HideLine();
                return;
            }
            Think();
        }

        protected abstract void Think();

        /// Aproxima ou afasta até a distância desejada enquanto circula o alvo.
        protected Vector3 KeepRange(float distance, float orbitWeight)
        {
            Vector3 to = ToTarget;
            Vector3 radial = to.normalized * Mathf.Clamp((to.magnitude - distance) * 0.6f, -1, 1);
            return radial + Vector3.Cross(Vector3.up, to.normalized) * (orbit * orbitWeight);
        }

        /// Context steering: a direção livre que mais se parece com a desejada.
        protected void MoveToward(Vector3 desired)
        {
            foreach (Actor other in Actor.All)
            {
                if (other == actor || other.team != actor.team) continue;
                Vector3 away = Actor.Flat(actor.Position - other.Position);
                float gap = away.magnitude;
                if (gap > 0.01f && gap < 2.6f) desired += away / gap * (2.6f - gap);
            }
            if (desired.sqrMagnitude < 0.02f) return;

            float strength = Mathf.Min(1, desired.magnitude);
            Vector3 best = Vector3.zero;
            float bestScore = float.MinValue;
            foreach (Vector3 d in directions)
            {
                float score = Vector3.Dot(d, desired.normalized);
                if (Physics.SphereCast(actor.Position + Vector3.up, actor.bodyRadius, d, out RaycastHit hit, 2.2f, Actor.WallMask))
                    score -= 1.6f * (1 - hit.distance / 2.2f);
                score += 0.15f * Vector3.Dot(d, actor.Velocity.normalized);
                if (score <= bestScore) continue;
                bestScore = score;
                best = d;
            }
            actor.Do(new MoveCommand(best * strength));
        }

        protected bool HasLineOfSight() =>
            !Physics.Linecast(actor.Position + Vector3.up, target.Position + Vector3.up, Actor.WallMask);

        protected void ShowLine(Vector3 direction, float width = 0.06f)
        {
            if (!line)
            {
                line = Fx.Instance.Line(TelegraphMaterial);
                Telegraphing++;
            }
            Fx.PlaceLine(line.transform, actor.Position, direction, width);
        }

        protected void HideLine()
        {
            if (ReferenceEquals(line, null)) return;
            if (line) line.Release();
            line = null;
            Telegraphing--;
        }

        internal static void ResetTelegraphs() => Telegraphing = 0;

        static Vector3[] BuildDirections()
        {
            var result = new Vector3[16];
            for (int i = 0; i < result.Length; i++) result[i] = Quaternion.Euler(0, i * 22.5f, 0) * Vector3.forward;
            return result;
        }
    }

    /// Cerca pelo flanco e dá um bote curto e avisado.
    public class ChaserBrain : EnemyBrain
    {
        protected override void Think()
        {
            if (attacking) return;
            actor.Do(new AimCommand(ToTarget));
            float distance = ToTarget.magnitude;
            MoveToward(KeepRange(2.5f, distance > 5 ? 0.35f : 0.7f));
            if (distance < 4.2f && Time.time > nextAttack && HasLineOfSight() && AttackDirector.TryAcquire(this, config.attackTokens))
                StartCoroutine(Lunge());
        }

        IEnumerator Lunge()
        {
            attacking = true;
            Vector3 direction = ToTarget.normalized;
            for (float t = 0; t < 0.42f; t += Time.deltaTime)
            {
                if (t < 0.28f) direction = ToTarget.normalized;
                actor.Do(new AimCommand(direction));
                ShowLine(direction, 0.5f);
                yield return null;
            }
            HideLine();
            actor.NotifyAttack();
            actor.Do(new DashCommand(direction));
            bool connected = false;
            while (actor.Dashing)
            {
                if (!connected && ToTarget.magnitude < 1.4f) connected = target.Hurt(1, direction * 10);
                yield return null;
            }
            yield return new WaitForSeconds(0.55f);
            nextAttack = Time.time + Random.Range(0.9f, 1.8f);
            attacking = false;
            AttackDirector.Release(this);
        }
    }

    /// Mantém distância, circula e dispara rajadas de três tiros.
    public class SentinelBrain : EnemyBrain
    {
        protected override void Think()
        {
            if (attacking) return;
            actor.Do(new AimCommand(ToTarget));
            bool visible = HasLineOfSight();
            MoveToward(KeepRange(visible ? 8.5f : 4f, 0.8f));
            if (Random.value < Time.deltaTime * 0.3f) orbit = -orbit;
            if (visible && Time.time > nextAttack && AttackDirector.TryAcquire(this, config.attackTokens))
                StartCoroutine(Volley());
        }

        IEnumerator Volley()
        {
            attacking = true;
            for (float t = 0; t < 0.5f; t += Time.deltaTime)
            {
                actor.Do(new AimCommand(ToTarget));
                ShowLine(actor.Facing);
                yield return null;
            }
            HideLine();
            for (int i = 0; i < 3; i++)
            {
                Vector3 lead = ToTarget + target.Velocity * (ToTarget.magnitude / actor.bulletSpeed * 0.5f);
                actor.Do(new AimCommand(lead));
                actor.Shoot(actor.Facing);
                Sfx.Play(Sound.HostileShoot, 0.4f);
                yield return new WaitForSeconds(0.14f);
            }
            nextAttack = Time.time + Random.Range(1.4f, 2.4f);
            attacking = false;
            AttackDirector.Release(this);
        }
    }

    /// Fica longe e bombardeia onde o jogador vai estar.
    public class MortarBrain : EnemyBrain
    {
        const float BlastRadius = 2.1f;
        const float FlightTime = 1f;

        protected override void Think()
        {
            actor.Do(new AimCommand(ToTarget));
            MoveToward(KeepRange(11f, 0.3f));
            if (Time.time < nextAttack) return;
            nextAttack = Time.time + Random.Range(2.2f, 3.2f);
            actor.NotifyAttack();
            StartCoroutine(Bombard());
        }

        IEnumerator Bombard()
        {
            Vector3 point = GameLoop.Instance.station.ClampToRoom(target.Position + target.Velocity * (FlightTime * 0.55f), BlastRadius);
            Fx.Instance.Disc(point, BlastRadius, FlightTime);
            Sfx.Play(Sound.HostileShoot, 0.35f);
            yield return new WaitForSeconds(FlightTime);
            Fx.Instance.Burst(point + Vector3.up * 0.3f, Palette.Hostile, 26, 8f);
            Fx.Instance.Shake(0.2f);
            Sfx.Play(Sound.Boom, 0.6f);
            Vector3 to = Actor.Flat(target.Position - point);
            if (to.magnitude < BlastRadius) target.Hurt(1, to.normalized * 8);
        }
    }
}