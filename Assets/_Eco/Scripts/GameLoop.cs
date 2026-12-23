using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Eco
{
    public enum RunState { Ready, Running, Won, Lost }

    /// Único dono do estado da partida.
    public class GameLoop : MonoBehaviour
    {
        public static GameLoop Instance { get; private set; }
        static bool skipTitle;

        public EcoConfig config;
        public Station station;
        public Fx fx;
        public Transform cameraTarget;
        [Tooltip("0 = semente aleatória a cada partida")] public int fixedSeed;

        public RunState State { get; private set; } = RunState.Ready;
        public bool Paused { get; private set; }
        public Actor Player { get; private set; }
        public Actor Echo { get; private set; }
        public EchoBrain EchoBrain { get; private set; }
        public PlayerProfile Current => brain.Profile;
        public PlayerProfile Previous { get; private set; }
        public int EnemiesLeft { get; private set; }
        public float RunTime { get; private set; }
        public event Action<RunState> StateChanged;
        public event Action<EchoBrain> EchoArrived;

        PlayerBrain brain;
        InputAction confirm, pause;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => skipTitle = false;

        void Awake()
        {
            Instance = this;
            Time.timeScale = 1;
            AttackDirector.Reset();
            Physics.IgnoreLayerCollision(Actor.Layer, Actor.Layer);
            fx.Initialize(config);
            station.Build(config, fixedSeed != 0 ? fixedSeed : UnityEngine.Random.Range(1, 999999));
            Previous = PlayerProfile.Load();

            Player = Shapes.Player(station.rooms[0].center, transform, config);
            brain = Player.gameObject.AddComponent<PlayerBrain>();
            brain.Initialize(Player, config);
            Player.Died += _ => End(RunState.Lost);

            confirm = new InputAction("Confirm", InputActionType.Button, "<Keyboard>/enter");
            confirm.AddBinding("<Keyboard>/r");
            confirm.AddBinding("<Gamepad>/start");
            pause = new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            pause.AddBinding("<Gamepad>/select");
            confirm.Enable();
            pause.Enable();
        }

        void Start()
        {
            if (skipTitle) StartRun();
        }

        void OnDestroy()
        {
            confirm.Dispose();
            pause.Dispose();
            Time.timeScale = 1;
        }

        void Update()
        {
            if (confirm.WasPressedThisFrame())
            {
                if (State == RunState.Ready) StartRun();
                else if (State != RunState.Running) Restart();
            }
            if (State != RunState.Running) return;
            if (pause.WasPressedThisFrame()) SetPaused(!Paused);
            if (Paused) return;

            RunTime += Time.deltaTime;
            Room room = station.Track(Player.Position);
            if (room != null) StartCoroutine(room.kind == RoomKind.Echo ? EchoFight(room) : Fight(room));
        }

        void LateUpdate()
        {
            if (Player) cameraTarget.position = Player.Position + Vector3.ClampMagnitude(brain.AimOffset * 0.22f, 3f);
        }

        public void StartRun()
        {
            if (State == RunState.Ready) Set(RunState.Running);
        }

        public void Restart()
        {
            skipTitle = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        void SetPaused(bool value)
        {
            Paused = value;
            Time.timeScale = value ? 0 : 1;
        }

        IEnumerator Fight(Room room)
        {
            station.SetGates(room, true);
            int total = config.baseEnemies + (room.index - 1) * config.enemiesPerRoom;
            EnemiesLeft = total;
            int spawned = 0;
            while (spawned < total)
            {
                int wave = Mathf.Min(total - spawned, 4);
                for (int i = 0; i < wave; i++) StartCoroutine(SpawnEnemy(room, spawned++));
                int remaining = total - spawned;
                yield return new WaitUntil(() => EnemiesLeft <= remaining + (remaining > 0 ? 1 : 0));
            }
            yield return new WaitUntil(() => EnemiesLeft <= 0);
            if (State != RunState.Running) yield break;
            room.cleared = true;
            Bullets.Instance.Clear();
            Player.Heal(config.healPerRoom);
            station.SetGates(room, false);
        }

        IEnumerator SpawnEnemy(Room room, int order)
        {
            Vector3 p = station.SpawnPoint(room, Player.Position);
            fx.Disc(p, 0.9f, 0.8f);
            yield return new WaitForSeconds(0.8f);
            if (State != RunState.Running) yield break;

            int kind = (order + room.index) % 3;
            if (room.index == 1 && kind == 2) kind = 0;
            Actor enemy;
            EnemyBrain mind;
            switch (kind)
            {
                case 0:
                    enemy = Shapes.Chaser(p, transform, config);
                    mind = enemy.gameObject.AddComponent<ChaserBrain>();
                    break;
                case 1:
                    enemy = Shapes.Sentinel(p, transform, config);
                    mind = enemy.gameObject.AddComponent<SentinelBrain>();
                    break;
                default:
                    enemy = Shapes.Mortar(p, transform, config);
                    mind = enemy.gameObject.AddComponent<MortarBrain>();
                    break;
            }
            mind.Initialize(enemy, Player, config);
            enemy.Died += _ => EnemiesLeft--;
            fx.Burst(p + Vector3.up, Palette.Hostile, 14, 5);
        }

        IEnumerator EchoFight(Room room)
        {
            station.SetGates(room, true);
            Vector3 p = station.SpawnPoint(room, Player.Position);
            fx.Disc(p, 1.6f, 1.5f, config.echoGlass);
            Sfx.Play(Sound.Echo, 0.9f);
            yield return new WaitForSeconds(1.5f);
            if (State != RunState.Running) yield break;

            Echo = Shapes.Echo(p, transform, config);
            EchoBrain = Echo.gameObject.AddComponent<EchoBrain>();
            brain.BeginEchoFight();
            EchoBrain.Initialize(Echo, Player, config);
            EchoBrain.Remember(Previous ?? Current, brain.EchoFight);
            EchoArrived?.Invoke(EchoBrain);
            fx.Burst(p + Vector3.up, Palette.Echo, 50, 10);
            fx.Shake(0.5f);
            Echo.Died += _ =>
            {
                fx.HitStop(0.5f, 0.15f);
                End(RunState.Won);
            };
        }

        void End(RunState result)
        {
            if (State != RunState.Running) return;
            Current.Save();
            Bullets.Instance.Clear();
            Sfx.Play(result == RunState.Won ? Sound.Win : Sound.Lose, 0.8f);
            Set(result);
        }

        void Set(RunState s)
        {
            State = s;
            StateChanged?.Invoke(s);
        }
    }
}