using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Eco
{
    public enum RoomKind { Start, Combat, Echo }

    public class Room
    {
        public RoomKind kind;
        public int index;
        public Vector3 center;
        public readonly List<Transform> gates = new List<Transform>();
        public bool entered;
        public bool cleared;
    }

    /// Gera a estação a partir de uma semente: um caminho de salas com cobertura simétrica.
    public class Station : MonoBehaviour
    {
        const float HalfX = 13, HalfZ = 9, Corridor = 5, DoorHalf = 2, GateOpen = -0.95f, GateClosed = 0.35f, WallHeight = 1.15f, Thickness = 1;
        static readonly Vector2Int[] steps = { Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down };

        public readonly List<Room> rooms = new List<Room>();
        public int Seed { get; private set; }
        public Room Current { get; private set; }

        EcoConfig config;
        System.Random random;

        public void Build(EcoConfig cfg, int seed)
        {
            config = cfg;
            Seed = seed;
            random = new System.Random(seed);
            List<Vector2Int> path = Walk(cfg.combatRooms + 2);

            for (int i = 0; i < path.Count; i++)
            {
                var room = new Room
                {
                    index = i,
                    kind = i == 0 ? RoomKind.Start : i == path.Count - 1 ? RoomKind.Echo : RoomKind.Combat,
                    center = new Vector3(path[i].x * (HalfX * 2 + Corridor), 0, path[i].y * (HalfZ * 2 + Corridor))
                };
                rooms.Add(room);
                Vector2Int? previous = i > 0 ? path[i - 1] - path[i] : (Vector2Int?)null;
                Vector2Int? following = i < path.Count - 1 ? path[i + 1] - path[i] : (Vector2Int?)null;
                BuildRoom(room, previous, following);
                if (following.HasValue) BuildCorridor(room.center, following.Value);
            }
            Current = rooms[0];
            rooms[0].entered = rooms[0].cleared = true;
        }

        /// Caminho aleatório sem cruzamentos; recomeça se ficar encurralado.
        List<Vector2Int> Walk(int length)
        {
            while (true)
            {
                var path = new List<Vector2Int> { Vector2Int.zero };
                while (path.Count < length)
                {
                    var options = new List<Vector2Int>();
                    foreach (Vector2Int s in steps)
                        if (!path.Contains(path[path.Count - 1] + s)) options.Add(path[path.Count - 1] + s);
                    if (options.Count == 0) break;
                    path.Add(options[random.Next(options.Count)]);
                }
                if (path.Count == length) return path;
            }
        }

        void BuildRoom(Room room, Vector2Int? a, Vector2Int? b)
        {
            Transform root = new GameObject($"Sala {room.index} ({room.kind})").transform;
            root.SetParent(transform, false);
            root.position = room.center;
            Floor(root, Vector3.zero, new Vector3(HalfX * 2 + Thickness * 2, 0.2f, HalfZ * 2 + Thickness * 2));

            for (int x = 0; x < 6; x++)
                for (int z = x % 2; z < 4; z += 2)
                    Shapes.Make(PrimitiveType.Cube, root,
                        new Vector3((x + 0.5f) * HalfX / 3 - HalfX, -0.09f, (z + 0.5f) * HalfZ / 2 - HalfZ),
                        new Vector3(HalfX / 3 - 0.08f, 0.2f, HalfZ / 2 - 0.08f), config.floorAlt);

            foreach (Vector2Int side in steps)
            {
                bool door = side == a || side == b;
                bool horizontal = side.x != 0;
                float half = horizontal ? HalfZ : HalfX;
                Vector3 along = horizontal ? Vector3.forward : Vector3.right;
                Vector3 origin = new Vector3(side.x * (HalfX + Thickness * 0.5f), 0, side.y * (HalfZ + Thickness * 0.5f));
                if (!door)
                {
                    Wall(root, origin, along, half * 2 + Thickness * 2);
                    continue;
                }
                float segment = half + Thickness - DoorHalf;
                Wall(root, origin + along * (DoorHalf + segment * 0.5f), along, segment);
                Wall(root, origin - along * (DoorHalf + segment * 0.5f), along, segment);
                room.gates.Add(Gate(root, origin, along));
            }
            if (room.kind != RoomKind.Start) Furnish(root, room.kind);
        }

        /// A cruz central fica sempre livre, então toda porta alcança toda porta.
        void Furnish(Transform root, RoomKind kind)
        {
            int blocks = kind == RoomKind.Echo ? 1 : 1 + random.Next(2);
            bool mirror = random.Next(2) == 0;
            for (int i = 0; i < blocks; i++)
            {
                float x = blocks == 1 ? Range(5f, 8.5f) : i == 0 ? Range(4.5f, 5.5f) : Range(9f, 10f);
                float z = Range(4f, 5.5f);
                float sizeX = Range(1.2f, 2.4f), sizeZ = Range(1.2f, 2.2f), height = Range(1.1f, 1.25f);
                for (int q = 0; q < 4; q++)
                {
                    if (!mirror && i == 1 && q % 2 == 1) continue;
                    var position = new Vector3(q < 2 ? x : -x, height * 0.5f, q % 2 == 0 ? z : -z);
                    Block(root, position, new Vector3(sizeX, height, sizeZ), config.prop);
                    Shapes.Make(PrimitiveType.Cube, root, position + Vector3.up * (height * 0.5f), new Vector3(sizeX * 0.8f, 0.08f, sizeZ * 0.8f), config.dark);
                }
            }
        }

        void BuildCorridor(Vector3 from, Vector2Int side)
        {
            bool horizontal = side.x != 0;
            Vector3 forward = new Vector3(side.x, 0, side.y);
            Vector3 along = horizontal ? Vector3.forward : Vector3.right;
            float length = Corridor - Thickness * 2;
            Vector3 center = from + forward * ((horizontal ? HalfX : HalfZ) + Corridor * 0.5f);
            Transform root = new GameObject("Corredor").transform;
            root.SetParent(transform, false);
            root.position = center;
            float width = DoorHalf * 2 + Thickness * 2;
            Floor(root, Vector3.zero, horizontal ? new Vector3(length, 0.2f, width) : new Vector3(width, 0.2f, length));
            Wall(root, along * (DoorHalf + Thickness * 0.5f), forward, length);
            Wall(root, -along * (DoorHalf + Thickness * 0.5f), forward, length);
        }

        void Floor(Transform root, Vector3 position, Vector3 size) =>
            Shapes.Make(PrimitiveType.Cube, root, position + Vector3.down * 0.1f, size, config.floor);

        void Wall(Transform root, Vector3 position, Vector3 along, float length)
        {
            Vector3 size = Mathf.Abs(along.x) > 0.5f ? new Vector3(length, WallHeight, Thickness) : new Vector3(Thickness, WallHeight, length);
            Block(root, position + Vector3.up * (WallHeight * 0.5f), size, config.wall);
            Vector3 trim = size + new Vector3(0.12f, 0, 0.12f);
            trim.y = 0.22f;
            Shapes.Make(PrimitiveType.Cube, root, position + Vector3.up * 0.11f, trim, config.dark);
        }

        /// Baixo para não esconder ninguém, mas com colisor alto para barrar tiros e visão.
        static void Block(Transform root, Vector3 position, Vector3 size, Material material)
        {
            GameObject go = Shapes.Make(PrimitiveType.Cube, root, position, size, material, default, true);
            var box = go.GetComponent<BoxCollider>();
            float height = 2.4f / size.y;
            box.size = new Vector3(1, height, 1);
            box.center = new Vector3(0, (height - 1) * 0.5f, 0);
        }

        Transform Gate(Transform root, Vector3 position, Vector3 along)
        {
            Vector3 size = Mathf.Abs(along.x) > 0.5f ? new Vector3(DoorHalf * 2, 1.6f, 0.4f) : new Vector3(0.4f, 1.6f, DoorHalf * 2);
            GameObject gate = Shapes.Make(PrimitiveType.Cube, root, position + Vector3.up * GateOpen, size, config.gate, default, true);
            gate.GetComponent<Collider>().enabled = false;
            return gate.transform;
        }

        public bool Contains(Room room, Vector3 p, float margin)
        {
            Vector3 d = p - room.center;
            return Mathf.Abs(d.x) < HalfX - margin && Mathf.Abs(d.z) < HalfZ - margin;
        }

        /// Traz um ponto de impacto para dentro da sala atual.
        public Vector3 ClampToRoom(Vector3 p, float blastRadius)
        {
            float margin = Mathf.Max(0.5f, blastRadius - 0.9f);
            Vector3 c = Current.center;
            p.x = Mathf.Clamp(p.x, c.x - HalfX + margin, c.x + HalfX - margin);
            p.z = Mathf.Clamp(p.z, c.z - HalfZ + margin, c.z + HalfZ - margin);
            return p;
        }

        /// Sala nova em que o jogador acabou de entrar, ou null.
        public Room Track(Vector3 player)
        {
            foreach (Room room in rooms)
            {
                if (room.entered || !Contains(room, player, 1f)) continue;
                room.entered = true;
                Current = room;
                return room;
            }
            return null;
        }

        public void SetGates(Room room, bool closed)
        {
            Sfx.Play(closed ? Sound.Lock : Sound.Unlock, 0.7f);
            foreach (Transform gate in room.gates)
            {
                gate.GetComponent<Collider>().enabled = closed;
                StartCoroutine(MoveGate(gate, closed ? GateClosed : GateOpen));
            }
        }

        static IEnumerator MoveGate(Transform gate, float to)
        {
            Vector3 p = gate.localPosition;
            float from = p.y;
            for (float t = 0; t < 1; t += Time.deltaTime / 0.25f)
            {
                p.y = Mathf.Lerp(from, to, 1 - Mathf.Pow(1 - t, 3));
                gate.localPosition = p;
                yield return null;
            }
            p.y = to;
            gate.localPosition = p;
        }

        public Vector3 SpawnPoint(Room room, Vector3 player)
        {
            Vector3 best = room.center;
            float bestDistance = -1;
            for (int i = 0; i < 40; i++)
            {
                Vector3 p = room.center + new Vector3(Range(-HalfX + 2, HalfX - 2), 0, Range(-HalfZ + 2, HalfZ - 2));
                if (Physics.CheckSphere(p + Vector3.up, 0.9f, Actor.WallMask)) continue;
                float distance = (p - player).magnitude;
                if (distance > 7) return p;
                if (distance <= bestDistance) continue;
                bestDistance = distance;
                best = p;
            }
            return best;
        }

        float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
    }
}