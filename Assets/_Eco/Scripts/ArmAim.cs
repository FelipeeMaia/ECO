using UnityEngine;

namespace Eco
{
    /// Aponta o braço direito e a arma para a mira, parado ou correndo, com recuo a cada tiro.
    /// Perto da parede, recolhe o cotovelo e levanta o cano para a arma não atravessar.
    public class ArmAim
    {
        const float RecoilTime = 0.12f;
        const float WallGap = 0.12f;
        const float BarrelLength = 1f;

        // No modelo, o cano aponta para -Y e o topo da arma para +Z.
        static readonly Quaternion BarrelToForward = Quaternion.Inverse(Quaternion.LookRotation(Vector3.down, Vector3.forward));
        static readonly Vector3 ReadyArm = new Vector3(0.1f, -0.45f, 0.75f);
        static readonly Vector3 TuckedArm = new Vector3(0.25f, -0.75f, -0.55f);

        // Centro da boca do cano, no espaço da arma.
        static readonly Vector3 BarrelTip = new Vector3(0, -0.00995f, 0.00412f);

        readonly Transform upper, lower, hand, weapon;
        readonly float upperLength, lowerLength;
        float tuck;
        Vector3 localTip;

        public ArmAim(Transform body)
        {
            upper = CharacterView.Find(body, "UpperArm.R");
            lower = CharacterView.Find(body, "LowerArm.R");
            hand = CharacterView.Find(body, "Middle1.R");
            weapon = CharacterView.Find(body, "Pistol");
            upperLength = Vector3.Distance(upper.position, lower.position);
            lowerLength = Vector3.Distance(lower.position, hand.position);
        }

        public void Apply(Actor actor, float scale)
        {
            Vector3 forward = actor.AimFrom(upper.position);
            Quaternion facing = Quaternion.LookRotation(forward);
            Vector3 origin = upper.position;
            origin.y = 1;

            float barrel = BarrelLength * scale;
            float full = Reach(0, barrel);
            float free = Physics.SphereCast(origin - forward * 0.2f, 0.1f, forward, out RaycastHit hit, full + 0.5f, Actor.WallMask)
                ? hit.distance - 0.1f - WallGap
                : full;
            float needed = 0;
            while (needed < 1 && Reach(needed, barrel) > free) needed += 0.05f;
            tuck = Mathf.MoveTowards(tuck, needed, Time.deltaTime * (needed > tuck ? 25 : 6));

            float recoil = Mathf.Clamp01(1 - (Time.time - actor.LastFireTime) / RecoilTime);
            float pitch = Pitch(tuck) + recoil * 14;
            Vector3 upperDirection = facing * Vector3.Slerp(ReadyArm, TuckedArm, Mathf.Max(ArmBlend(tuck), recoil * 0.25f)).normalized;
            Vector3 aim = Quaternion.AngleAxis(-pitch, facing * Vector3.right) * forward;

            Point(upper, lower, upperDirection);
            Point(lower, hand, aim);
            weapon.rotation = Quaternion.LookRotation(aim, Quaternion.AngleAxis(-pitch, facing * Vector3.right) * Vector3.up) * BarrelToForward;
            localTip = Quaternion.Inverse(Quaternion.LookRotation(actor.Facing)) * (weapon.TransformPoint(BarrelTip) - actor.Position);
        }

        /// Ponta do cano já girada para a mira deste quadro.
        public Vector3 Tip(Actor actor) => actor.Position + Quaternion.LookRotation(actor.Facing) * localTip;

        static float ArmBlend(float t) => Mathf.Clamp01(t * 2);
        static float Pitch(float t) => Mathf.Clamp01(t * 2 - 1) * 84;

        /// Quanto a ponta da arma avança a partir do ombro.
        float Reach(float t, float barrel)
        {
            float arm = Vector3.Slerp(ReadyArm, TuckedArm, ArmBlend(t)).normalized.z * upperLength;
            return arm + (lowerLength + barrel) * Mathf.Cos(Pitch(t) * Mathf.Deg2Rad);
        }

        static void Point(Transform bone, Transform child, Vector3 direction) =>
            bone.rotation = Quaternion.FromToRotation(child.position - bone.position, direction) * bone.rotation;
    }
}