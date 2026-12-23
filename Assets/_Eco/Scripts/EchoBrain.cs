using System.Collections;
using UnityEngine;

namespace Eco
{
    /// Luta com os hábitos do jogador (imita) e atira onde ele costuma esquivar (antecipa).
    public class EchoBrain : EnemyBrain
    {
        PlayerProfile memory;
        float reactAt = -1;
        Vector3 threat;

        public bool Expecting { get; private set; }
        public DodgeSide ExpectedDodge => memory.FavoriteDodge;
        bool Enraged => actor.Health < actor.maxHealth * 0.5f;

        public void Remember(PlayerProfile profile)
        {
            memory = profile;
            orbit = memory.StrafeBias < 0 ? -1 : 1;
        }

        protected override void Think()
        {
            React();
            if (!attacking) actor.Do(new AimCommand(ToTarget));

            float range = Mathf.Clamp(memory.PreferredDistance, 4.5f, 11f);
            float circling = Mathf.Lerp(0.5f, 1f, Mathf.Abs(memory.StrafeBias));
            Vector3 desired = KeepRange(HasLineOfSight() ? range : 3f, circling);
            MoveToward(attacking ? desired * 0.45f : desired);

            // Quem alterna de lado encontra um Eco que alterna; quem repete encontra um que repete.
            if (Random.value < Time.deltaTime * 0.5f * (1 - Mathf.Abs(memory.StrafeBias))) orbit = -orbit;

            if (!attacking && Time.time > nextAttack && HasLineOfSight()) StartCoroutine(Attack());
        }

        void React()
        {
            if (reactAt < 0)
            {
                if (actor.DashReady && Bullets.Instance.Incoming(actor, 0.3f, out threat)
                    && Random.value < Time.deltaTime * (Enraged ? 5f : 3f))
                    reactAt = Time.time + config.echoReaction;
                return;
            }
            if (Time.time < reactAt) return;
            reactAt = -1;
            Vector3 direction = PlayerProfile.Direction(memory.SampleDodge(), -threat);
            if (Physics.SphereCast(actor.Position + Vector3.up, 0.45f, direction, out _, config.DashDistance * 0.7f, Actor.WallMask))
                direction = -direction;
            actor.Do(new DashCommand(direction));
        }

        IEnumerator Attack()
        {
            attacking = true;
            Expecting = Random.value < Mathf.Clamp(memory.Predictability + 0.15f, 0.3f, 0.85f);
            float telegraph = config.echoTelegraph * (Enraged ? 0.75f : 1f);

            for (float t = 0; t < telegraph; t += Time.deltaTime)
            {
                Vector3 direction = Expecting ? InterceptDirection() : ToTarget.normalized;
                actor.Do(new AimCommand(direction));
                ShowLine(direction, Expecting ? 0.16f : 0.06f);
                yield return null;
            }
            HideLine();

            int shots = Enraged ? 6 : 4;
            // Quem atira sem parar recebe rajadas cerradas; quem é paciente recebe tiros espaçados.
            float gap = Mathf.Lerp(0.18f, 0.08f, memory.FireUptime);
            for (int i = 0; i < shots; i++)
            {
                bool intercept = Expecting && i % 2 == 0;
                Vector3 direction = intercept ? InterceptDirection() : LeadDirection();
                actor.Do(new AimCommand(direction));
                actor.Shoot(actor.Facing);
                Sfx.Play(Sound.HostileShoot, 0.4f);
                yield return new WaitForSeconds(gap);
            }

            if (Enraged)
            {
                for (int i = -3; i <= 3; i++)
                    actor.Shoot(Quaternion.Euler(0, i * 14, 0) * ToTarget.normalized);
                Sfx.Play(Sound.Boom, 0.3f);
            }

            Expecting = false;
            nextAttack = Time.time + Random.Range(0.6f, 1.2f) * (Enraged ? 0.75f : 1f);
            attacking = false;
        }

        Vector3 InterceptDirection()
        {
            Vector3 dodge = PlayerProfile.Direction(memory.FavoriteDodge, -ToTarget);
            return Actor.Flat(target.Position + dodge * config.DashDistance - actor.Position).normalized;
        }

        Vector3 LeadDirection()
        {
            float time = ToTarget.magnitude / actor.bulletSpeed;
            return (ToTarget + target.Velocity * (time * 0.7f)).normalized;
        }
    }
}