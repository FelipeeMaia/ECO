using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Eco
{
    /// Cada ataque especial explora um hábito e deixa de funcionar quando o jogador o abandona.
    /// Com metade da vida, o Eco troca os hábitos antigos pelos que viu nesta luta.
    public class EchoBrain : EnemyBrain
    {
        public enum Tone { Echo, Good, Bad }

        /// Um hábito que o Eco está explorando.
        public class Read : HabitInfo
        {
            public int beaten;
            public bool broken;

            public Read(PlayerProfile p, Habit h) : base(p, h) { }
        }

        public readonly List<Read> reads = new List<Read>();
        /// Muda quando a lista inteira é trocada.
        public int ReadsVersion { get; private set; }
        /// Hábito explorado pelo ataque atual.
        public Read Active { get; private set; }
        public event Action<string, Tone> Announced;

        PlayerProfile memory;
        PlayerProfile thisFight;
        DodgePredictor predictor;
        PooledShape shield;
        float reactAt = -1;
        Vector3 threat;
        bool useHabit = true, relearned, staggered, rushing, fighting, caught;
        int nextRead, hits;

        bool Enraged => actor.Health < actor.maxHealth * 0.5f;
        float Telegraph => config.echoTelegraph * (Enraged ? 0.8f : 1f);
        protected override Material TelegraphMaterial => config.echoGlass;

        public void Remember(PlayerProfile past, PlayerProfile fight)
        {
            memory = past;
            thisFight = fight;
            predictor = new DodgePredictor(past);
            orbit = memory.StrafeBias < 0 ? -1 : 1;
            ReadHabits(past);
        }

        public override void Initialize(Actor self, Actor player, EcoConfig cfg)
        {
            base.Initialize(self, player, cfg);
            target.Dashed += OnTargetDashed;
            target.Damaged += OnTargetHurt;
            // O escudo é emprestado do pool: devolve antes de o corpo ser destruído.
            actor.Died += _ => LowerShield();
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (!target) return;
            target.Dashed -= OnTargetDashed;
            target.Damaged -= OnTargetHurt;
        }

        void OnTargetDashed(Vector3 direction) => predictor.Observe(PlayerProfile.Classify(-ToTarget, direction));
        void OnTargetHurt(Actor a)
        {
            hits++;
            if (Active != null && Active.habit != Habit.TriggerHappy) Catch();
        }

        /// O hábito funcionou contra o jogador: avisa na hora, uma vez por ataque.
        void Catch()
        {
            if (caught) return;
            caught = true;
            Announced?.Invoke("PREVISÍVEL", Tone.Bad);
            Sfx.Play(Sound.Caught, 0.7f);
        }

        void ReadHabits(PlayerProfile profile)
        {
            List<Habit> found = Habits.Strongest(profile, 3);
            if (found.Count == 0 && reads.Count > 0) return;
            reads.Clear();
            nextRead = 0;
            foreach (Habit h in found) reads.Add(new Read(profile, h));
            ReadsVersion++;
        }

        /// Termina a apresentação e começa a luta.
        public void BeginFight()
        {
            fighting = true;
            nextAttack = Time.time + 0.8f;
        }

        /// Na apresentação, o Eco repete o gesto do hábito que está sendo mostrado.
        public void Demonstrate(HabitInfo info)
        {
            Vector3 toward = ToTarget.normalized;
            Vector3 side = Vector3.Cross(Vector3.up, toward);
            switch (info.habit)
            {
                case Habit.DodgeSide: actor.StartDash(Quaternion.Euler(0, info.turn, 0) * toward); break;
                case Habit.Circling: actor.StartDash(info.mirrored ? -side : side); break;
                case Habit.RetreatWhenHurt:
                case Habit.FarRange: actor.StartDash(-toward); break;
                case Habit.CloseRange: actor.StartDash(toward); break;
                default: Fx.Instance.Burst(actor.Position + Vector3.up, Palette.Echo, 24, 6); break;
            }
        }

        protected override void Think()
        {
            if (!fighting)
            {
                actor.Do(new AimCommand(ToTarget));
                return;
            }
            if (staggered) return;
            React();
            if (rushing) return;
            if (!attacking) actor.Do(new AimCommand(ToTarget));

            float range = Mathf.Clamp(memory.PreferredDistance, 4.5f, 11f);
            Vector3 desired = KeepRange(HasLineOfSight() ? range : 3f, Mathf.Lerp(0.5f, 1f, Mathf.Abs(memory.StrafeBias)));
            MoveToward(attacking ? desired * 0.45f : desired);
            if (Random.value < Time.deltaTime * 0.5f * (1 - Mathf.Abs(memory.StrafeBias))) orbit = -orbit;

            if (!attacking && Time.time > nextAttack) StartCoroutine(Attack());
        }

        void React()
        {
            if (actor.Reflecting) return;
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
            if (Enraged && !relearned) yield return Relearn();

            Read read = useHabit ? NextRead() : null;
            useHabit = !useHabit;
            if (read == null)
            {
                if (HasLineOfSight()) yield return Volley();
            }
            else
            {
                hits = 0;
                caught = false;
                actor.Reflected = 0;
                Active = read;
                Announced?.Invoke("VOCÊ " + read.phrase.ToUpperInvariant(), Tone.Echo);
                yield return Exploit(read.habit);
                yield return new WaitForSeconds(0.5f);
                bool resisted = read.habit == Habit.TriggerHappy ? actor.Reflected <= 2 : hits == 0;
                if (!resisted) Catch();
                Active = null;
                if (resisted) yield return Resist(read);
            }
            nextAttack = Time.time + Random.Range(0.5f, 1f) * (Enraged ? 0.75f : 1f);
            attacking = false;
        }

        IEnumerator Resist(Read read)
        {
            read.beaten++;
            if (read.beaten < config.beatsToBreakHabit)
            {
                Announced?.Invoke($"RESISTIU  {read.beaten}/{config.beatsToBreakHabit}", Tone.Good);
                Sfx.Play(Sound.Resist, 0.8f);
                yield break;
            }
            read.broken = true;
            Announced?.Invoke("HÁBITO QUEBRADO", Tone.Good);
            yield return Stagger();
        }

        Read NextRead()
        {
            for (int i = 0; i < reads.Count; i++)
            {
                Read r = reads[nextRead++ % reads.Count];
                if (!r.broken) return r;
            }
            return null;
        }

        IEnumerator Exploit(Habit habit)
        {
            switch (habit)
            {
                case Habit.DodgeSide: return Intercept();
                case Habit.EarlyDodge: return Feint();
                case Habit.RetreatWhenHurt: return CloseRetreat();
                case Habit.Cover: return Flush();
                case Habit.Circling: return Sweep();
                case Habit.FarRange: return Rush();
                case Habit.CloseRange: return Nova();
                default: return Mirror();
            }
        }

        /// Reaprende: os hábitos antigos somem e entram os desta luta.
        IEnumerator Relearn()
        {
            relearned = true;
            Announced?.Invoke("O ECO ESTÁ REAPRENDENDO", Tone.Echo);
            Sfx.Play(Sound.Echo, 0.9f);
            shield = MakeShield();
            actor.Reflecting = true;
            yield return new WaitForSeconds(1.2f);
            LowerShield();
            memory = thisFight;
            ReadHabits(thisFight);
            useHabit = true;
            Fx.Instance.Burst(actor.Position + Vector3.up, Palette.Echo, 40, 9);
            Fx.Instance.Shake(0.4f);
        }

        IEnumerator Stagger()
        {
            staggered = true;
            actor.DamageMultiplier = config.staggerDamage;
            Sfx.Play(Sound.Unlock, 0.9f);
            Fx.Instance.Shake(0.4f);
            for (float t = 0; t < config.staggerTime; t += Time.deltaTime)
            {
                actor.Do(new AimCommand(Quaternion.Euler(0, 240 * Time.deltaTime, 0) * actor.Facing));
                if (Random.value < Time.deltaTime * 25) Fx.Instance.Burst(actor.Position + Vector3.up * 1.6f, Palette.Accent, 1, 3);
                yield return null;
            }
            actor.DamageMultiplier = 1;
            staggered = false;
        }

        IEnumerator Aim(float seconds, Func<Vector3> direction, float width)
        {
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                Vector3 d = direction();
                actor.Do(new AimCommand(d));
                ShowLine(d, width);
                yield return null;
            }
            HideLine();
        }

        void FireAt(Vector3 direction)
        {
            actor.Do(new AimCommand(direction));
            actor.Shoot(actor.Facing);
            Sfx.Play(Sound.HostileShoot, 0.4f);
        }

        IEnumerator Volley()
        {
            yield return Aim(Telegraph, () => ToTarget.normalized, 0.06f);
            float gap = Mathf.Lerp(0.18f, 0.08f, memory.FireUptime);
            for (int i = 0; i < (Enraged ? 6 : 4); i++)
            {
                FireAt(LeadDirection());
                yield return new WaitForSeconds(gap);
            }
            if (!Enraged) yield break;
            for (int i = -3; i <= 3; i++) actor.Shoot(Quaternion.Euler(0, i * 14, 0) * ToTarget.normalized);
        }

        // Quebra: variar a esquiva sem ritmo, ou não esquivar.
        IEnumerator Intercept()
        {
            yield return Aim(Telegraph, InterceptDirection, 0.16f);
            for (int i = 0; i < 6; i++)
            {
                FireAt(i % 2 == 0 ? InterceptDirection() : LeadDirection());
                yield return new WaitForSeconds(0.1f);
            }
        }

        // Quebra: esperar o tiro de verdade para esquivar.
        IEnumerator Feint()
        {
            yield return Aim(Telegraph, () => ToTarget.normalized, 0.12f);
            Sfx.Play(Sound.Dash, 0.3f);
            for (float t = 0; t < 0.5f && !target.Dashing; t += Time.deltaTime) yield return null;
            while (target.Dashing) yield return null;
            for (int i = 0; i < 4; i++)
            {
                FireAt(LeadDirection());
                yield return new WaitForSeconds(0.07f);
            }
        }

        // Quebra: avançar em vez de recuar.
        IEnumerator CloseRetreat()
        {
            Vector3 away = ToTarget.normalized;
            Vector3 side = Vector3.Cross(Vector3.up, away);
            for (int i = -1; i <= 1; i++)
                StartCoroutine(Blast(target.Position + away * 3.4f + side * (i * 3f), 1.7f, 1.1f));
            yield return Aim(Telegraph * 0.8f, () => ToTarget.normalized, 0.06f);
            for (int i = 0; i < 4; i++)
            {
                FireAt(LeadDirection());
                yield return new WaitForSeconds(0.13f);
            }
            yield return new WaitForSeconds(0.4f);
        }

        // Quebra: sair de trás da cobertura e continuar andando.
        IEnumerator Flush()
        {
            for (int i = 0; i < 4; i++)
            {
                StartCoroutine(Blast(target.Position + target.Velocity * 0.2f, 1.8f, 0.8f));
                yield return new WaitForSeconds(0.4f);
            }
            yield return new WaitForSeconds(0.5f);
        }

        // Quebra: inverter o sentido do giro.
        IEnumerator Sweep()
        {
            float sign = memory.StrafeBias < 0 ? -1 : 1;
            Vector3 side = Vector3.Cross(Vector3.up, -ToTarget.normalized) * sign;
            Vector3 Direction(float reach) => Actor.Flat(target.Position + side * reach - actor.Position).normalized;
            yield return Aim(Telegraph, () => Direction(1.5f), 0.12f);
            for (int i = 0; i < 9; i++)
            {
                FireAt(Direction(i * 0.8f));
                yield return new WaitForSeconds(0.06f);
            }
        }

        // Quebra: encurtar a distância ou esquivar pelo lado do bote.
        IEnumerator Rush()
        {
            yield return Aim(Telegraph, () => ToTarget.normalized, 0.5f);
            rushing = true;
            for (int i = 0; i < 3 && ToTarget.magnitude > 3.5f; i++)
            {
                actor.StartDash(ToTarget);
                while (actor.Dashing) yield return null;
                yield return new WaitForSeconds(0.06f);
            }
            rushing = false;
            yield return Aim(0.22f, () => ToTarget.normalized, 0.12f);
            for (int i = -2; i <= 2; i++) actor.Shoot(Quaternion.Euler(0, i * 11, 0) * ToTarget.normalized);
            Sfx.Play(Sound.Boom, 0.4f);
        }

        // Quebra: abrir distância.
        IEnumerator Nova()
        {
            rushing = true;
            StartCoroutine(Blast(actor.Position, 4f, 0.8f));
            yield return new WaitForSeconds(0.8f);
            rushing = false;
            for (int i = 0; i < 14; i++) actor.Shoot(Quaternion.Euler(0, i * 360f / 14, 0) * actor.Facing);
        }

        // Quebra: soltar o gatilho.
        IEnumerator Mirror()
        {
            shield = MakeShield();
            Sfx.Play(Sound.Shield, 0.9f);
            yield return new WaitForSeconds(config.echoTelegraph * 0.75f);
            actor.Reflecting = true;
            actor.Reflected = 0;
            yield return new WaitForSeconds(config.mirrorTime);
            LowerShield();
        }

        PooledShape MakeShield()
        {
            LowerShield();
            return Fx.Instance.Pool.Get(PrimitiveType.Sphere, Vector3.up, Vector3.one * 2.6f, config.echoGlass, parent: transform);
        }

        void LowerShield()
        {
            actor.Reflecting = false;
            if (shield) shield.Release();
            shield = null;
        }

        IEnumerator Blast(Vector3 point, float radius, float delay)
        {
            point = GameLoop.Instance.station.ClampToRoom(point, radius);
            Fx.Instance.Disc(point, radius, delay, config.echoGlass);
            yield return new WaitForSeconds(delay);
            Fx.Instance.Burst(point + Vector3.up * 0.3f, Palette.Echo, 24, 8);
            Sfx.Play(Sound.Boom, 0.4f);
            if (!target) yield break;
            Vector3 to = Actor.Flat(target.Position - point);
            if (to.magnitude < radius) target.Hurt(1, to.normalized * 8);
        }

        Vector3 InterceptDirection()
        {
            Vector3 dodge = PlayerProfile.Direction(predictor.Predict(), -ToTarget);
            return Actor.Flat(target.Position + dodge * config.DashDistance - actor.Position).normalized;
        }

        Vector3 LeadDirection()
        {
            float time = ToTarget.magnitude / actor.bulletSpeed;
            return (ToTarget + target.Velocity * (time * 0.7f)).normalized;
        }
    }
}