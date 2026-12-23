using UnityEngine;
using UnityEngine.InputSystem;

namespace Eco
{
    /// Traduz teclado, mouse e gamepad em comandos e registra os hábitos do jogador.
    public class PlayerBrain : MonoBehaviour
    {
        public PlayerProfile Profile { get; } = new PlayerProfile();
        /// Só a luta contra o Eco; é daqui que ele reaprende.
        public PlayerProfile EchoFight { get; private set; }
        public Vector3 AimOffset { get; private set; }

        Actor actor;
        EcoConfig config;
        Camera view;
        InputAction move, aim, fire, dash;
        float lastShot;
        float hurtWatch;
        Vector3 hurtFrom, hurtAt;

        public void Initialize(Actor a, EcoConfig cfg)
        {
            actor = a;
            config = cfg;
            view = Camera.main;
            actor.Dashed += OnDashed;
            actor.Damaged += OnDamaged;

            move = new InputAction("Move", InputActionType.Value, "<Gamepad>/leftStick");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            aim = new InputAction("Aim", InputActionType.Value, "<Gamepad>/rightStick");
            fire = new InputAction("Fire", InputActionType.Button, "<Mouse>/leftButton");
            fire.AddBinding("<Gamepad>/rightTrigger");
            dash = new InputAction("Dash", InputActionType.Button, "<Keyboard>/space");
            dash.AddBinding("<Mouse>/rightButton");
            dash.AddBinding("<Gamepad>/leftTrigger");
            dash.AddBinding("<Gamepad>/buttonSouth");
            move.Enable();
            aim.Enable();
            fire.Enable();
            dash.Enable();
        }

        public bool SkipPressed => dash.WasPressedThisFrame();

        public void BeginEchoFight() => EchoFight = new PlayerProfile();

        void OnDestroy()
        {
            move?.Dispose();
            aim?.Dispose();
            fire?.Dispose();
            dash?.Dispose();
        }

        void Update()
        {
            GameLoop game = GameLoop.Instance;
            if (game.State != RunState.Running || game.Paused || game.Cinematic) return;

            Vector2 m = move.ReadValue<Vector2>();
            var direction = new Vector3(m.x, 0, m.y);
            actor.Do(new MoveCommand(direction));
            actor.Do(new AimCommand(ReadAim()));
            if (dash.WasPressedThisFrame()) actor.Do(new DashCommand(direction));
            bool firing = fire.IsPressed() && !SoundButton.Hovered;
            if (firing) actor.Do(new FireCommand());

            if (actor.LastFireTime > lastShot)
            {
                lastShot = actor.LastFireTime;
                Sfx.Play(Sound.Shoot, 0.5f);
                Fx.Instance.Shake(config.shakeOnFire);
            }

            if (NearestThreat(out Vector3 toThreat))
            {
                Vector3 eye = actor.Position + Vector3.up;
                bool covered = Physics.Raycast(eye, toThreat.normalized, toThreat.magnitude, Actor.WallMask);
                Profile.Sample(toThreat, actor.Velocity, firing, covered, Time.deltaTime);
                EchoFight?.Sample(toThreat, actor.Velocity, firing, covered, Time.deltaTime);
            }
            WatchHurtResponse();
        }

        /// Para onde o jogador vai logo depois de apanhar?
        void WatchHurtResponse()
        {
            if (hurtWatch <= 0) return;
            hurtWatch -= Time.deltaTime;
            if (hurtWatch > 0) return;
            Vector3 moved = Actor.Flat(actor.Position - hurtAt);
            bool retreated = Vector3.Dot(moved, -hurtFrom) > 1.5f;
            Profile.AddHurtResponse(retreated);
            EchoFight?.AddHurtResponse(retreated);
        }

        Vector3 ReadAim()
        {
            Vector2 stick = aim.ReadValue<Vector2>();
            if (stick.sqrMagnitude > 0.1f)
            {
                AimOffset = new Vector3(stick.x, 0, stick.y) * 8;
                return AimOffset;
            }
            if (Mouse.current == null || (Gamepad.current != null && Gamepad.current.lastUpdateTime > Mouse.current.lastUpdateTime))
                return Vector3.zero;

            Ray ray = view.ScreenPointToRay(Mouse.current.position.ReadValue());
            if (new Plane(Vector3.up, Vector3.up).Raycast(ray, out float enter))
                AimOffset = Actor.Flat(ray.GetPoint(enter) - actor.Position);
            return AimOffset;
        }

        void OnDashed(Vector3 direction)
        {
            if (!NearestThreat(out Vector3 toThreat)) return;
            Profile.AddDodge(toThreat, direction);
            EchoFight?.AddDodge(toThreat, direction);
            bool inTime = Bullets.Instance.Incoming(actor, 0.7f, out _);
            if (!inTime && EnemyBrain.Telegraphing == 0) return;
            Profile.AddDodgeTiming(!inTime);
            EchoFight?.AddDodgeTiming(!inTime);
        }

        void OnDamaged(Actor a)
        {
            Sfx.Play(Sound.Hurt, 0.9f);
            Fx.Instance.Shake(config.shakeOnHurt);
            Fx.Instance.HitStop(config.hitStop * 1.6f);
            if (hurtWatch > 0 || !NearestThreat(out Vector3 toThreat)) return;
            hurtWatch = 0.8f;
            hurtFrom = toThreat.normalized;
            hurtAt = actor.Position;
        }

        bool NearestThreat(out Vector3 toThreat)
        {
            toThreat = Vector3.zero;
            float best = float.MaxValue;
            foreach (Actor a in Actor.All)
            {
                if (a.team == actor.team || a.Dead) continue;
                Vector3 to = Actor.Flat(a.Position - actor.Position);
                if (to.sqrMagnitude >= best) continue;
                best = to.sqrMagnitude;
                toThreat = to;
            }
            return best < float.MaxValue;
        }
    }
}