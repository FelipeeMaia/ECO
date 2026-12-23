using UnityEngine;

namespace Eco
{
    /// Corpo animado de um Actor. As animações são escolhidas pelo que ele está fazendo.
    public class CharacterView : MonoBehaviour
    {
        const float AttackMemory = 0.35f;
        static readonly int Idle = Animator.StringToHash("Idle");
        static readonly int Run = Animator.StringToHash("Run");
        static readonly int RunShoot = Animator.StringToHash("RunShoot");
        static readonly int Attack = Animator.StringToHash("Attack");
        static readonly int Death = Animator.StringToHash("Death");
        static readonly int Rate = Animator.StringToHash("Rate");

        Actor actor;
        ModelSpec spec;
        Animator animator;
        ArmAim arm;
        Transform head;
        bool harvested;
        EcoConfig config;
        Renderer[] renderers;
        Material[] materials;
        int state, shots;
        float lift;
        bool dead;

        /// Chamar antes de Actor.Initialize, que guarda os materiais do visual.
        public static void Attach(Actor actor, ModelSpec spec, EcoConfig config, bool covered, bool harvested = false)
        {
            GameObject body = Instantiate(spec.prefab, actor.visual);
            body.transform.localPosition = Vector3.zero;
            body.transform.localRotation = Quaternion.identity;
            body.transform.localScale = Vector3.one * spec.scale;
            foreach (Renderer r in body.GetComponentsInChildren<Renderer>()) r.sharedMaterial = spec.suit;

            CharacterView view = body.AddComponent<CharacterView>();
            view.actor = actor;
            view.spec = spec;
            view.config = config;
            view.harvested = harvested;
            view.lift = spec.idleLift;
            view.animator = body.GetComponent<Animator>();
            view.animator.runtimeAnimatorController = spec.motion;
            view.animator.applyRootMotion = false;
            if (covered) view.CoverHead();
            if (spec.aims)
            {
                view.arm = new ArmAim(body.transform);
                actor.Muzzle = () => view.arm.Tip(actor);
            }
            else if (spec.barrels != null && spec.barrels.Length > 0) actor.Muzzle = view.NextBarrel;
            view.renderers = body.GetComponentsInChildren<Renderer>();
            view.materials = System.Array.ConvertAll(view.renderers, r => r.sharedMaterial);
            actor.Grounded = true;
            actor.Died += view.OnDied;
        }

        Vector3 NextBarrel()
        {
            Vector3 barrel = spec.barrels[shots++ % spec.barrels.Length] * spec.scale;
            return actor.Position + Quaternion.LookRotation(actor.Facing) * barrel;
        }

        void CoverHead()
        {
            head = Find(transform, "Head");
            float size = spec.coverSize;
            Part(Vector3.zero, Vector3.one, spec.shell);
            Part(new Vector3(0, 0.125f, 0.165f), new Vector3(0.8f, 0.7f, 0.78f), spec.glow);

            void Part(Vector3 offset, Vector3 shape, Material material)
            {
                GameObject part = Shapes.Make(PrimitiveType.Sphere, transform, spec.coverCenter + offset * size, shape * size, material);
                part.transform.SetParent(head.parent, true);
            }
        }

        public static Transform Find(Transform root, string bone)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>())
                if (t.name == bone) return t;
            return null;
        }

        void Update()
        {
            if (dead)
            {
                SetLift(spec.deathLift, 10);
                return;
            }
            Vector3 velocity = actor.Velocity;
            bool moving = velocity.magnitude > 0.6f || actor.Dashing;
            bool attacking = Time.time - actor.LastFireTime < AttackMemory;
            if (spec.aims) Play(!moving ? Idle : attacking ? RunShoot : Run, 0.1f);
            else Play(attacking ? Attack : moving ? Run : Idle, 0.1f);

            // Recuando de frente para o alvo, a corrida toca ao contrário.
            float direction = Vector3.Dot(velocity, actor.Facing) < -0.3f * velocity.magnitude ? -1 : 1;
            animator.SetFloat(Rate, direction * Mathf.Clamp(velocity.magnitude / spec.stride, 0.6f, 1.6f));
            SetLift(moving ? spec.runLift : spec.idleLift, 12);
        }

        void LateUpdate()
        {
            // As animações escrevem nos ossos, por isso todo quadro.
            if (head) head.localScale = Vector3.one * 0.001f;
            if (!dead && arm != null) arm.Apply(actor, spec.scale);
        }

        void SetLift(float target, float speed)
        {
            lift = Mathf.Lerp(lift, target, 1 - Mathf.Exp(-speed * Time.deltaTime));
            Vector3 p = transform.localPosition;
            p.y = lift * spec.scale;
            transform.localPosition = p;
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
            if (harvested) Corpse.Begin(gameObject, spec, config);
        }
    }
}
