using UnityEngine;

namespace Eco
{
    /// Aparência de um Actor: modelo, animações, cores e a cúpula que cobre a cabeça.
    [System.Serializable]
    public class ModelSpec
    {
        public GameObject prefab;
        public RuntimeAnimatorController motion;
        public Material suit;
        public Material shell;
        public Material glow;
        public float scale = 1;
        [Tooltip("O braço direito aponta a arma para onde o Actor mira")]
        public bool aims;
        [Tooltip("Canos presos ao corpo (unidades do modelo). Os tiros alternam entre eles")]
        public Vector3[] barrels;
        [Tooltip("Velocidade em que a animação de corrida toca no ritmo original")]
        public float stride = 6;

        [Header("Cúpula (unidades do modelo)")]
        public Vector3 coverCenter;
        public float coverSize = 1;

        [Header("Correção de altura por animação")]
        public float idleLift;
        public float runLift;
        public float deathLift;
    }
}