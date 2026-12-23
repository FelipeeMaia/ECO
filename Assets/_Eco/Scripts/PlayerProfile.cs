using System;
using UnityEngine;

namespace Eco
{
    public enum DodgeSide { Left, Right, Back, Forward }

    /// O que a estação aprendeu sobre o jogador. Direções são relativas à ameaça mais próxima.
    [Serializable]
    public class PlayerProfile
    {
        const string Key = "eco.profile";
        const float MinimumCombatTime = 8f;

        public float combatTime;
        public float distanceTime;
        public float fireTime;
        public float strafeSigned;
        public float strafeTotal;
        public float coverTime;
        public float timedDodges;
        public float earlyDodges;
        public float hurts;
        public float retreats;
        public float[] dodges = new float[4];

        public float DodgeCount => dodges[0] + dodges[1] + dodges[2] + dodges[3];
        public float PreferredDistance => combatTime > 1 ? distanceTime / combatTime : 8f;
        public float FireUptime => combatTime > 1 ? fireTime / combatTime : 0.6f;
        /// -1 circula sempre para a esquerda, +1 sempre para a direita.
        public float StrafeBias => strafeTotal > 1 ? strafeSigned / strafeTotal : 0;
        public bool Reliable => combatTime >= MinimumCombatTime;

        public DodgeSide FavoriteDodge
        {
            get
            {
                int best = 0;
                for (int i = 1; i < 4; i++) if (dodges[i] > dodges[best]) best = i;
                return (DodgeSide)best;
            }
        }

        /// Quão previsível é a esquiva (0 a 1). A suavização evita certeza com poucas amostras.
        public float Predictability => (dodges[(int)FavoriteDodge] + 0.5f) / (DodgeCount + 2f);

        public void Sample(Vector3 toThreat, Vector3 velocity, bool firing, bool covered, float dt)
        {
            combatTime += dt;
            distanceTime += toThreat.magnitude * dt;
            if (firing) fireTime += dt;
            if (covered) coverTime += dt;
            float side = Vector3.Dot(velocity, RightOf(toThreat));
            strafeSigned += side * dt;
            strafeTotal += Mathf.Abs(side) * dt;
        }

        public void AddDodge(Vector3 toThreat, Vector3 direction) => dodges[(int)Classify(toThreat, direction)]++;

        /// Esquivar durante o aviso é cedo; esquivar com o tiro já no ar é a tempo.
        public void AddDodgeTiming(bool early)
        {
            timedDodges++;
            if (early) earlyDodges++;
        }

        public void AddHurtResponse(bool retreated)
        {
            hurts++;
            if (retreated) retreats++;
        }

        public static DodgeSide Classify(Vector3 toThreat, Vector3 direction)
        {
            float side = Vector3.Dot(direction, RightOf(toThreat));
            float front = Vector3.Dot(direction, toThreat.normalized);
            if (Mathf.Abs(side) >= Mathf.Abs(front)) return side < 0 ? DodgeSide.Left : DodgeSide.Right;
            return front < 0 ? DodgeSide.Back : DodgeSide.Forward;
        }

        public static Vector3 Direction(DodgeSide side, Vector3 toThreat)
        {
            Vector3 forward = toThreat.normalized;
            switch (side)
            {
                case DodgeSide.Left: return -RightOf(toThreat);
                case DodgeSide.Right: return RightOf(toThreat);
                case DodgeSide.Back: return -forward;
                default: return forward;
            }
        }

        /// Sorteia uma esquiva com as mesmas proporções do jogador.
        public DodgeSide SampleDodge()
        {
            float roll = UnityEngine.Random.value * (DodgeCount + 2f);
            for (int i = 0; i < 4; i++)
            {
                roll -= dodges[i] + 0.5f;
                if (roll <= 0) return (DodgeSide)i;
            }
            return FavoriteDodge;
        }

        static Vector3 RightOf(Vector3 forward) => Vector3.Cross(Vector3.up, forward).normalized;

        /// O que o Eco usa: a partida atual, mais uma lembrança enfraquecida da anterior.
        public static PlayerProfile Blend(PlayerProfile past, float weight, PlayerProfile now)
        {
            var sum = new PlayerProfile();
            sum.Add(now, 1);
            if (past != null) sum.Add(past, weight);
            return sum;
        }

        void Add(PlayerProfile other, float weight)
        {
            combatTime += other.combatTime * weight;
            distanceTime += other.distanceTime * weight;
            fireTime += other.fireTime * weight;
            strafeSigned += other.strafeSigned * weight;
            strafeTotal += other.strafeTotal * weight;
            coverTime += other.coverTime * weight;
            timedDodges += other.timedDodges * weight;
            earlyDodges += other.earlyDodges * weight;
            hurts += other.hurts * weight;
            retreats += other.retreats * weight;
            for (int i = 0; i < dodges.Length; i++) dodges[i] += other.dodges[i] * weight;
        }

        public static PlayerProfile Load()
        {
            string json = PlayerPrefs.GetString(Key, "");
            return string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<PlayerProfile>(json);
        }

        public void Save()
        {
            if (!Reliable) return;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        public static void Forget() => PlayerPrefs.DeleteKey(Key);

        public string Describe()
        {
            var lines = new System.Text.StringBuilder();
            foreach (Habit h in Habits.Strongest(this, 3)) lines.Append(Habits.Phrase(this, h)).Append('\n');
            return lines.Length > 0 ? lines.ToString().TrimEnd() : "é difícil de ler";
        }

        public string Numbers() =>
            $"distância {PreferredDistance:0.0} m   gatilho {FireUptime:P0}\n" +
            $"esquivas {DodgeCount:0} (cedo {earlyDodges:0} de {timedDodges:0})\n" +
            $"recuos {retreats:0} de {hurts:0}   escondido {(combatTime > 0 ? coverTime / combatTime : 0):P0}";
    }
}