using System.Collections;
using UnityEngine;

namespace Eco
{
    /// O corpo do inimigo entra em sobrecarga, explode, e as peças viram luz que segue para o Eco.
    public class Corpse : MonoBehaviour
    {
        const float FallTime = 0.35f;

        EcoConfig config;
        ModelSpec spec;
        Room room;

        public static void Begin(GameObject body, ModelSpec spec, EcoConfig config)
        {
            Corpse corpse = body.AddComponent<Corpse>();
            corpse.config = config;
            corpse.spec = spec;
            // Fixa a sala agora: o jogador pode cruzar a porta antes da explosão.
            corpse.room = GameLoop.Instance.station.Current;
            corpse.StartCoroutine(corpse.Explode());
        }

        IEnumerator Explode()
        {
            Renderer visor = System.Array.Find(GetComponentsInChildren<Renderer>(), r => r.sharedMaterial == spec.glow);
            yield return new WaitForSeconds(FallTime);
            for (float gap = 0.13f; gap > 0.035f; gap *= 0.72f)
            {
                visor.sharedMaterial = config.echo;
                yield return new WaitForSeconds(gap);
                visor.sharedMaterial = spec.glow;
                yield return new WaitForSeconds(gap);
            }
            Vector3 center = transform.position + Vector3.up * 0.6f;
            Fx fx = Fx.Instance;
            fx.Burst(center, Palette.Echo, 22, 8);
            fx.Burst(center, Palette.Hostile, 22, 6);
            fx.Shake(0.18f);
            Sfx.Play(Sound.Boom, 0.45f);
            fx.Debris(center, spec.suit, 9, spec.scale, room);
            fx.Debris(center, spec.shell, 5, spec.scale, room);
            Destroy(gameObject);
        }
    }
}