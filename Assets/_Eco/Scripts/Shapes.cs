using UnityEngine;

namespace Eco
{
    /// Corpos provisórios feitos de primitivas. Trocar por prefabs quando houver arte.
    public static class Shapes
    {
        public static GameObject Make(PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Material material, Vector3 euler = default, bool solid = false)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            if (!solid)
            {
                Collider c = go.GetComponent<Collider>();
                c.enabled = false;
                Object.Destroy(c);
            }
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.Euler(euler);
            if (material) go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }

        static Actor Base(string name, Vector3 position, Transform parent, EcoConfig c)
        {
            var go = new GameObject(name) { layer = Actor.Layer };
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var body = go.AddComponent<CharacterController>();
            body.center = Vector3.up;
            body.height = 1.8f;
            body.radius = 0.45f;
            body.skinWidth = 0.04f;
            body.stepOffset = 0;
            var visual = new GameObject("Visual").transform;
            visual.SetParent(go.transform, false);
            Actor a = go.AddComponent<Actor>();
            a.visual = visual;
            a.team = Team.Hostile;
            a.color = Palette.Hostile;
            a.bulletMaterial = c.hostile;
            a.bulletSpeed = c.hostileBulletSpeed;
            return a;
        }

        static void Humanoid(Transform v, Material body, Material glow, Material dark)
        {
            Make(PrimitiveType.Capsule, v, new Vector3(0, 0.95f, 0), new Vector3(0.8f, 0.55f, 0.6f), body);
            Make(PrimitiveType.Sphere, v, new Vector3(0, 1.7f, 0.05f), Vector3.one * 0.55f, body);
            Make(PrimitiveType.Cube, v, new Vector3(0, 1.74f, 0.27f), new Vector3(0.42f, 0.14f, 0.14f), glow);
            Make(PrimitiveType.Cube, v, new Vector3(0, 1.1f, -0.36f), new Vector3(0.5f, 0.6f, 0.26f), dark);
            Make(PrimitiveType.Cube, v, new Vector3(0, 1.25f, -0.5f), new Vector3(0.12f, 0.4f, 0.06f), glow);
            Make(PrimitiveType.Cube, v, new Vector3(0.42f, 1.0f, 0.45f), new Vector3(0.18f, 0.22f, 0.9f), dark);
            Make(PrimitiveType.Capsule, v, new Vector3(-0.2f, 0.35f, 0), new Vector3(0.24f, 0.36f, 0.24f), dark);
            Make(PrimitiveType.Capsule, v, new Vector3(0.2f, 0.35f, 0), new Vector3(0.24f, 0.36f, 0.24f), dark);
        }

        public static Actor Player(Vector3 position, Transform parent, EcoConfig c)
        {
            Actor a = Base("Player", position, parent, c);
            Humanoid(a.visual, c.player, c.accent, c.dark);
            a.team = Team.Player;
            a.color = Palette.Accent;
            a.bulletMaterial = c.accent;
            a.maxHealth = c.playerHealth;
            a.speed = c.playerSpeed;
            a.fireInterval = c.fireInterval;
            a.bulletSpeed = c.bulletSpeed;
            a.hitInvulnerability = c.hitInvulnerability;
            a.radius = 0.4f;
            a.Initialize(c);
            return a;
        }

        public static Actor Echo(Vector3 position, Transform parent, EcoConfig c)
        {
            Actor a = Base("Eco", position, parent, c);
            Humanoid(a.visual, c.echoBody, c.echo, c.dark);
            a.color = Palette.Echo;
            a.bulletMaterial = c.echo;
            a.maxHealth = c.echoHealth;
            a.speed = c.echoSpeed;
            a.bulletSpeed = c.echoBulletSpeed;
            a.radius = 0.5f;
            a.Initialize(c);
            return a;
        }

        public static Actor Chaser(Vector3 position, Transform parent, EcoConfig c)
        {
            Actor a = Base("Perseguidor", position, parent, c);
            Make(PrimitiveType.Cube, a.visual, new Vector3(0, 0.8f, 0), new Vector3(0.75f, 0.75f, 0.75f), c.hostileBody, new Vector3(45, 0, 45));
            Make(PrimitiveType.Cube, a.visual, new Vector3(0, 0.85f, 0.45f), new Vector3(0.5f, 0.12f, 0.2f), c.hostile);
            Make(PrimitiveType.Cube, a.visual, new Vector3(-0.55f, 0.7f, 0.35f), new Vector3(0.14f, 0.14f, 1.1f), c.dark, new Vector3(0, 14, 0));
            Make(PrimitiveType.Cube, a.visual, new Vector3(0.55f, 0.7f, 0.35f), new Vector3(0.14f, 0.14f, 1.1f), c.dark, new Vector3(0, -14, 0));
            a.maxHealth = c.chaserHealth;
            a.speed = c.chaserSpeed;
            a.radius = 0.6f;
            a.Initialize(c);
            return a;
        }

        public static Actor Sentinel(Vector3 position, Transform parent, EcoConfig c)
        {
            Actor a = Base("Sentinela", position, parent, c);
            Make(PrimitiveType.Cylinder, a.visual, new Vector3(0, 0.9f, 0), new Vector3(0.65f, 0.75f, 0.65f), c.hostileBody);
            Make(PrimitiveType.Sphere, a.visual, new Vector3(0, 1.75f, 0), Vector3.one * 0.6f, c.dark);
            Make(PrimitiveType.Sphere, a.visual, new Vector3(0, 1.78f, 0.22f), Vector3.one * 0.3f, c.hostile);
            Make(PrimitiveType.Cube, a.visual, new Vector3(0, 1.1f, 0.65f), new Vector3(0.2f, 0.2f, 1.1f), c.dark);
            a.maxHealth = c.sentinelHealth;
            a.speed = c.sentinelSpeed;
            a.Initialize(c);
            return a;
        }

        public static Actor Mortar(Vector3 position, Transform parent, EcoConfig c)
        {
            Actor a = Base("Morteiro", position, parent, c);
            Make(PrimitiveType.Sphere, a.visual, new Vector3(0, 0.65f, 0), new Vector3(1.3f, 0.95f, 1.3f), c.hostileBody);
            Make(PrimitiveType.Cylinder, a.visual, new Vector3(0, 1.25f, 0.1f), new Vector3(0.5f, 0.45f, 0.5f), c.dark, new Vector3(20, 0, 0));
            Make(PrimitiveType.Cylinder, a.visual, new Vector3(0, 1.65f, 0.25f), new Vector3(0.34f, 0.06f, 0.34f), c.hostile, new Vector3(20, 0, 0));
            a.maxHealth = c.mortarHealth;
            a.speed = c.mortarSpeed;
            a.radius = 0.7f;
            a.Initialize(c);
            return a;
        }
    }
}