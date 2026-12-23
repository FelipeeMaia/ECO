using UnityEngine;

namespace Eco
{
    /// Astronauta animado de um Actor. Jogador e Eco usam o mesmo corpo, com cores opostas.
    public class CharacterView : MonoBehaviour
    {
        const float Height = 2.2f;
        const float FiringMemory = 0.25f;
        static readonly int Idle = Animator.StringToHash("Idle");
        static readonly int Run = Animator.StringToHash("Run");
        static readonly int RunShoot = Animator.StringToHash("RunShoot");
        static readonly int Death = Animator.StringToHash("Death");
        static readonly int Rate = Animator.StringToHash("Rate");

        Actor actor;
        Animator animator;
        Transform head;
        Renderer[] renderers;
        Material[] materials;
        int state;
        bool dead;

        /// Chamar antes de Actor.Initialize, que guarda os materiais do visual.
        public static void Attach(Actor actor, EcoConfig config, Material suit, Material shell, Material glow)
        {
            GameObject body = Instantiate(config.astronaut, actor.visual);
            body.transform.localPosition = Vector3.zero;
            body.transform.localRotation = Quaternion.identity;
            foreach (Renderer r in body.GetComponentsInChildren<Renderer>()) r.sharedMaterial = suit;
            float height = body.GetComponentInChildren<SkinnedMeshRenderer>().bounds.size.y;
            body.transform.localScale *= Height / height;

            CharacterView view = body.AddComponent<CharacterView>();
            view.actor = actor;
            view.animator = body.GetComponent<Animator>();
            view.animator.runtimeAnimatorController = config.astronautMotion;
            view.animator.applyRootMotion = false;
            if (config.closedHelmet) view.CloseHelmet(shell, glow);
            view.renderers = body.GetComponentsInChildren<Renderer>();
            view.materials = System.Array.ConvertAll(view.renderers, r => r.sharedMaterial);
            actor.Died += view.OnDied;
        }

        void CloseHelmet(Material shell, Material glow)
        {
            foreach (Transform t in GetComponentsInChildren<Transform>())
                if (t.name == "Head") head = t;
            Vector3 center = actor.visual.InverseTransformPoint(head.position) + new Vector3(0, 0.06f, 0.02f);
            Transform neck = head.parent;
            Part(PrimitiveType.Sphere, center, new Vector3(0.8f, 0.78f, 0.8f), shell);
            Part(PrimitiveType.Sphere, center + new Vector3(0, 0.1f, 0.13f), new Vector3(0.64f, 0.56f, 0.62f), glow);

            void Part(PrimitiveType type, Vector3 position, Vector3 scale, Material material)
            {
                GameObject part = Shapes.Make(type, actor.visual, position, scale, material);
                part.transform.SetParent(neck, true);
            }
        }

        void Update()
        {
            if (dead) return;
            Vector3 velocity = actor.Velocity;
            bool moving = velocity.magnitude > 0.6f || actor.Dashing;
            bool firing = Time.time - actor.LastFireTime < FiringMemory;
            Play(!moving ? Idle : firing ? RunShoot : Run, 0.1f);

            // Recuando de frente para o alvo, a corrida toca ao contrário.
            float direction = Vector3.Dot(velocity, actor.Facing) < -0.3f * velocity.magnitude ? -1 : 1;
            animator.SetFloat(Rate, direction * Mathf.Clamp(velocity.magnitude / 6f, 0.6f, 1.4f));
        }

        void LateUpdate()
        {
            // As animações escrevem na escala do osso, por isso todo quadro.
            if (head) head.localScale = Vector3.one * 0.001f;
        }

        void Play(int next, float blend)
        {
            if (state == next) return;
            state = next;
            animator.CrossFadeInFixedTime(next, blend);
        }

        /// O Actor some na hora; o corpo fica e cai.
        void OnDied(Actor a)
        {
            dead = true;
            transform.SetParent(null, true);
            for (int i = 0; i < renderers.Length; i++) renderers[i].sharedMaterial = materials[i];
            Play(Death, 0.05f);
        }
    }
}