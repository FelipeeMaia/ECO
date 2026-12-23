using UnityEngine;

namespace Eco
{
    /// Monta os Actors e cria primitivas simples para efeitos e avisos.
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

        static Actor Base(string name, Vector3 position, Transform parent, EcoConfig c, float bodyRadius = 0.45f)
        {
            var go = new GameObject(name) { layer = Actor.Layer };
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var body = go.AddComponent<CharacterController>();
            body.center = Vector3.up;
            body.height = 1.8f;
            body.radius = bodyRadius;
            body.skinWidth = 0.04f;
            body.stepOffset = 0;
            var visual = new GameObject("Visual").transform;
            visual.SetParent(go.transform, false);
            Actor a = go.AddComponent<Actor>();
            a.visual = visual;
            a.bodyRadius = bodyRadius;
            a.team = Team.Hostile;
            a.color = Palette.Hostile;
            a.bulletMaterial = c.hostile;
            a.bulletSpeed = c.hostileBulletSpeed;
            return a;
        }

        public static Actor Player(Vector3 position, Transform parent, EcoConfig c)
        {
            Actor a = Base("Player", position, parent, c);
            CharacterView.Attach(a, c.playerModel, c, c.closedHelmet);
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
            CharacterView.Attach(a, c.echoModel, c, c.closedHelmet);
            a.color = Palette.Echo;
            a.bulletMaterial = c.echo;
            a.maxHealth = c.echoHealth;
            a.speed = c.echoSpeed;
            a.bulletSpeed = c.echoBulletSpeed;
            a.radius = 0.5f;
            a.Initialize(c);
            return a;
        }

        static Actor Hostile(string name, Vector3 position, Transform parent, EcoConfig c, ModelSpec model, float health, float speed, float bodyRadius)
        {
            Actor a = Base(name, position, parent, c, bodyRadius);
            CharacterView.Attach(a, model, c, true, harvested: true);
            a.maxHealth = health;
            a.speed = speed;
            a.radius = bodyRadius + 0.05f;
            a.Initialize(c);
            return a;
        }

        public static Actor Chaser(Vector3 position, Transform parent, EcoConfig c) =>
            Hostile("Perseguidor", position, parent, c, c.chaserModel, c.chaserHealth, c.chaserSpeed, 0.7f);

        public static Actor Sentinel(Vector3 position, Transform parent, EcoConfig c) =>
            Hostile("Sentinela", position, parent, c, c.sentinelModel, c.sentinelHealth, c.sentinelSpeed, 0.8f);

        public static Actor Mortar(Vector3 position, Transform parent, EcoConfig c) =>
            Hostile("Morteiro", position, parent, c, c.mortarModel, c.mortarHealth, c.mortarSpeed, 0.95f);
    }
}