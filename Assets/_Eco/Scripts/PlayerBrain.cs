using UnityEngine;
using UnityEngine.InputSystem;

namespace Eco
{
    /// Traduz teclado, mouse e gamepad em comandos e registra os hábitos do jogador.
    public class PlayerBrain : MonoBehaviour
    {
        public PlayerProfile Profile { get; } = new PlayerProfile();
        public Vector3 AimOffset { get; private set; }

        Actor actor;
        EcoConfig config;
        Camera view;
        InputAction move, aim, fire, dash;
        float lastShot;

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

        void OnDestroy()
        {
            move?.Dispose();
            aim?.Dispose();
            fire?.Dispose();
            dash?.Dispose();
        }

        void Update()
        {
            if (GameLoop.Instance.State != RunState.Running || GameLoop.Instance.Paused) return;

            Vector2 m = move.ReadValue<Vector2>();
            var direction = new Vector3(m.x, 0, m.y);
            actor.Do(new MoveCommand(direction));
            actor.Do(new AimCommand(ReadAim()));
            if (dash.WasPressedThisFrame()) actor.Do(new DashCommand(direction));
            if (fire.IsPressed()) actor.Do(new FireCommand());

            if (actor.LastFireTime > lastShot)
            {
                lastShot = actor.LastFireTime;
                Sfx.Play(Sound.Shoot, 0.3f);
                Fx.Instance.Shake(config.shakeOnFire);
            }

            if (NearestThreat(out Vector3 toThreat))
                Profile.Sample(toThreat, actor.Velocity, fire.IsPressed(), Time.deltaTime);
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
            if (NearestThreat(out Vector3 toThreat)) Profile.AddDodge(toThreat, direction);
        }

        void OnDamaged(Actor a)
        {
            Sfx.Play(Sound.Hurt, 0.9f);
            Fx.Instance.Shake(config.shakeOnHurt);
            Fx.Instance.HitStop(config.hitStop * 1.6f);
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