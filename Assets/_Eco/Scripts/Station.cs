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
        /// Porta que leva à próxima sala. Na última, o próprio centro.
        public Vector3 exit;
        public readonly List<Transform> gates = new List<Transform>();
        public bool entered;
        public bool cleared;
    }

    /// Gera a estação a partir de uma semente: um caminho de salas com cobertura simétrica.
    public class Station : MonoBehaviour
    {
        const float HalfX = 13, HalfZ = 9, Corridor = 5, DoorHalf = 2, GateOpen = -0.95f, GateClosed = 0.35f, WallHeight = 1.15f, CoverHeight = 1.25f, FloorSurface = 0.3f, Thickness = 1;
        static readonly Vector2Int[] steps = { Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down };

        public readonly List<Room> rooms = new List<Room>();
        public int Seed { get; private set; }
        public Room Current { get; private set; }

        readonly MeshBatch floors = new MeshBatch(), walls = new MeshBatch(), covers = new MeshBatch();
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
                room.exit = room.center;
                if (!following.HasValue) continue;
                room.exit += new Vector3(following.Value.x * (HalfX + Thickness), 0, following.Value.y * (HalfZ + Thickness));
                BuildCorridor(room.center, following.Value);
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
            Transform root = Section($"Sala {room.index} ({room.kind})", room.center);
            Floor(HalfX + Thickness, HalfZ + Thickness);
            foreach (Vector2Int side in steps)
            {
                bool door = side == a || side == b;
                bool horizontal = side.x != 0;
                // Só um dos eixos cobre os cantos: duas paredes no mesmo lugar piscam.
                float corner = horizontal ? 0 : Thickness;
                float half = horizontal ? HalfZ : HalfX;
                Vector3 along = horizontal ? Vector3.forward : Vector3.right;
                Vector3 origin = new Vector3(side.x * (HalfX + Thickness * 0.5f), 0, side.y * (HalfZ + Thickness * 0.5f));
                if (!door)
                {
                    Wall(root, origin, along, (half + corner) * 2);
                    continue;
                }
                float segment = half + corner - DoorHalf;
                Wall(root, origin + along * (DoorHalf + segment * 0.5f), along, segment);
                Wall(root, origin - along * (DoorHalf + segment * 0.5f), along, segment);
                room.gates.Add(Gate(root, origin, along));
            }
            if (room.kind != RoomKind.Start) Furnish(root, room.kind);
            Finish(root);
        }

        void BuildCorridor(Vector3 from, Vector2Int side)
        {
            bool horizontal = side.x != 0;
            Vector3 forward = new Vector3(side.x, 0, side.y);
            Vector3 along = horizontal ? Vector3.forward : Vector3.right;
            float length = Corridor - Thickness * 2;
            float width = DoorHalf + Thickness;
            Transform root = Section("Corredor", from + forward * ((horizontal ? HalfX : HalfZ) + Corridor * 0.5f));
            Floor(horizontal ? length * 0.5f : width, horizontal ? width : length * 0.5f);
            Wall(root, along * (DoorHalf + Thickness * 0.5f), forward, length);
            Wall(root, -along * (DoorHalf + Thickness * 0.5f), forward, length);
            Finish(root);
        }

        Transform Section(string label, Vector3 center)
        {
            Transform root = new GameObject(label).transform;
            root.SetParent(transform, false);
            root.position = center;
            return root;
        }

        void Finish(Transform root)
        {
            floors.Build("Piso", root, config.stationFloor);
            walls.Build("Paredes", root, config.stationWall);
            covers.Build("Cobertura", root, config.stationCover);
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
                Mesh piece = config.coverPieces[random.Next(config.coverPieces.Length)];
                Bounds bounds = piece.bounds;
                float scale = Range(1.8f, 2.3f) / Mathf.Max(bounds.size.x, bounds.size.z);
                float height = Mathf.Min(CoverHeight, bounds.size.y * scale);
                bool turned = random.Next(2) == 0;
                for (int q = 0; q < 4; q++)
                {
                    if (!mirror && i == 1 && q % 2 == 1) continue;
                    var position = new Vector3(q < 2 ? x : -x, 0, q % 2 == 0 ? z : -z);
                    float yaw = (turned ? 90 : 0) + (q % 2 == 0 ? 180 : 0);
                    var size = new Vector3(scale, height / bounds.size.y, scale);
                    Vector3 offset = Quaternion.Euler(0, yaw, 0) * Vector3.Scale(new Vector3(bounds.center.x, bounds.min.y, bounds.center.z), size);
                    covers.Add(piece, position - offset, yaw, size);
                    float sizeX = bounds.size.x * scale, sizeZ = bounds.size.z * scale;
                    Solid(root, position, turned ? new Vector3(sizeZ, 0, sizeX) : new Vector3(sizeX, 0, sizeZ));
                }
            }
        }

        void Floor(float halfX, float halfZ)
        {
            int countX = Mathf.Max(1, Mathf.RoundToInt(halfX)), countZ = Mathf.Max(1, Mathf.RoundToInt(halfZ));
            float sizeX = halfX * 2 / countX, sizeZ = halfZ * 2 / countZ;
            for (int x = 0; x < countX; x++)
                for (int z = 0; z < countZ; z++)
                {
                    Mesh piece = Pick(config.floorPieces, 0.16f);
                    var position = new Vector3((x + 0.5f) * sizeX - halfX, -FloorSurface, (z + 0.5f) * sizeZ - halfZ);
                    floors.Add(piece, position, 0, new Vector3(sizeX, 1, sizeZ));
                }
        }

        void Wall(Transform root, Vector3 position, Vector3 along, float length)
        {
            bool alongX = Mathf.Abs(along.x) > 0.5f;
            int count = Mathf.Max(1, Mathf.RoundToInt(length / 2));
            float width = length / count;
            for (int i = 0; i < count; i++)
            {
                Mesh piece = Pick(config.wallPieces, 0.2f);
                Vector3 p = position + along * ((i + 0.5f) * width - length * 0.5f);
                walls.Add(piece, p, alongX ? 0 : 90, new Vector3(width, WallHeight, Thickness / config.wallPieces[0].bounds.size.z));
            }
            Solid(root, position, alongX ? new Vector3(length, 0, Thickness) : new Vector3(Thickness, 0, length));
        }

        /// A primeira peça é a comum; as outras são detalhe ocasional.
        Mesh Pick(Mesh[] pieces, float detail) =>
            pieces.Length > 1 && random.NextDouble() < detail ? pieces[1 + random.Next(pieces.Length - 1)] : pieces[0];

        /// Colisor mais alto que o visual: nada esconde ninguém, mas tiros e visão são barrados.
        static void Solid(Transform root, Vector3 position, Vector3 footprint)
        {
            var go = new GameObject("Colisor");
            go.transform.SetParent(root, false);
            go.transform.localPosition = position;
            var box = go.AddComponent<BoxCollider>();
            box.size = new Vector3(footprint.x, 2.4f, footprint.z);
            box.center = Vector3.up * 1.2f;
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

        /// Traz um ponto de impacto para dentro da sala (por padrão, a atual).
        public Vector3 ClampToRoom(Vector3 p, float blastRadius, Room room = null)
        {
            float margin = Mathf.Max(0.5f, blastRadius - 0.9f);
            Vector3 c = (room ?? Current).center;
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
                if (Physics.CheckSphere(p + Vector3.up, 1.1f, Actor.WallMask)) continue;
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