using UnityEngine;

namespace Eco
{
    [System.Serializable]
    public class SoundBank
    {
        public Sound sound;
        [Range(0, 1)] public float gain = 0.7f;
        public AudioClip[] clips;
    }

    /// Todos os números de design em um só lugar. Edite em Assets/_Eco/EcoConfig.asset.
    [CreateAssetMenu(menuName = "ECO/Config")]
    public class EcoConfig : ScriptableObject
    {
        [Header("Jogador")]
        public float playerHealth = 6;
        public float playerSpeed = 7.5f;
        public float acceleration = 75f;
        public float dashSpeed = 24f;
        public float dashTime = 0.16f;
        public float dashCooldown = 0.55f;
        public float fireInterval = 0.13f;
        public float bulletSpeed = 30f;
        public float hitInvulnerability = 0.8f;
        public float healPerRoom = 1f;

        [Header("Inimigos")]
        public float chaserHealth = 4;
        public float chaserSpeed = 5.2f;
        public float sentinelHealth = 5;
        public float sentinelSpeed = 3.2f;
        public float mortarHealth = 6;
        public float mortarSpeed = 2.2f;
        public float hostileBulletSpeed = 12f;
        [Tooltip("Quantos inimigos podem atacar ao mesmo tempo")]
        public int attackTokens = 2;


        [Header("Eco")]
        public float echoHealth = 45;
        public float echoSpeed = 6.5f;
        public float echoBulletSpeed = 16f;
        [Tooltip("Atraso para reagir a um tiro. Menor = mais difícil")]
        public float echoReaction = 0.2f;
        [Tooltip("Tempo de aviso antes de cada rajada")]
        public float echoTelegraph = 0.4f;

        [Tooltip("Quantas vezes resistir a um ataque até quebrar o hábito")]
        public int beatsToBreakHabit = 2;
        public float staggerTime = 1.8f;
        public float staggerDamage = 2f;
        [Tooltip("Duração do escudo que devolve tiros")]
        public float mirrorTime = 1.5f;

        [Header("Estação")]
        [Range(1, 6)] public int combatRooms = 3;
        public int baseEnemies = 3;
        public int enemiesPerRoom = 2;

        [Header("Impacto")]
        public float hitStop = 0.05f;
        public float shakeOnHurt = 0.6f;
        public float shakeOnKill = 0.25f;
        public float shakeOnFire = 0.04f;

        [Header("Som")]
        [Range(0, 1)] public float effectsVolume = 0.8f;
        [Range(0, 1)] public float musicVolume = 0.5f;

        [Tooltip("Sons gravados. Um som sem banco usa a versão sintetizada")]
        public SoundBank[] sounds = new SoundBank[0];

        [Header("Modelos")]
        public Texture2D studioRobot;
        public Texture2D studioName;
        public ModelSpec playerModel;
        public ModelSpec echoModel;
        public ModelSpec chaserModel;
        public ModelSpec sentinelModel;
        public ModelSpec mortarModel;
        [Tooltip("Desligado, mostra a cabeça original do modelo")]
        public bool closedHelmet = true;

        [Header("Peças da estação")]
        public Mesh[] floorPieces;
        public Mesh[] wallPieces;
        public Mesh[] coverPieces;

        [Header("Materiais")]
        public Material stationFloor;
        public Material stationWall;
        public Material stationCover;
        public Material floor;
        public Material floorAlt;
        public Material wall;
        public Material prop;
        public Material dark;
        public Material gate;
        public Material player;
        public Material accent;
        public Material hostile;
        public Material hostileBody;
        public Material echo;
        public Material echoBody;
        public Material flash;
        public Material telegraph;
        public Material echoGlass;
        public Material particle;

        public float DashDistance => dashSpeed * dashTime;
    }
}