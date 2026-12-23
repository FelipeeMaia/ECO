namespace Eco
{
    /// Prevê a próxima esquiva a partir da anterior, com esquecimento rápido.
    /// Trocar de lado engana por uma ou duas esquivas; alternar em ritmo fixo também é aprendido.
    public class DodgePredictor
    {
        const float Forget = 0.6f;
        const float SeedWeight = 1.5f;

        readonly float[,] after = new float[4, 4];
        readonly float[] overall = new float[4];
        int last = -1;

        public DodgePredictor(PlayerProfile memory)
        {
            for (int i = 0; i < 4; i++)
                overall[i] = SeedWeight * (memory.dodges[i] + 0.25f) / (memory.DodgeCount + 1f);
        }

        public void Observe(DodgeSide side)
        {
            int next = (int)side;
            for (int i = 0; i < 4; i++)
            {
                overall[i] *= Forget;
                if (last >= 0) after[last, i] *= Forget;
            }
            overall[next]++;
            if (last >= 0) after[last, next]++;
            last = next;
        }

        public DodgeSide Predict()
        {
            int best = 0;
            for (int i = 1; i < 4; i++) if (Score(i) > Score(best)) best = i;
            return (DodgeSide)best;
        }

        public float Confidence
        {
            get
            {
                float total = 0;
                for (int i = 0; i < 4; i++) total += Score(i);
                return total > 0 ? Score((int)Predict()) / total : 0;
            }
        }

        float Score(int side) => overall[side] + (last >= 0 ? after[last, side] * 2f : 0);
    }
}