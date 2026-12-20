using System.Collections.Generic;
using UnityEngine;

namespace GoldenDungeons
{
    /// <summary>
    /// Процедурное подземелье на сетке: комнаты, коридоры, стены,
    /// поле путей (BFS от игрока) для ИИ врагов и проверка прямой видимости.
    /// </summary>
    public class Dungeon
    {
        public const float Tile = 2f;
        public readonly int W, H;
        public readonly bool[,] walk, wall, explored;
        public readonly int[,] room;
        public readonly List<RectInt> rooms = new List<RectInt>();
        public int startRoom, bossRoom;

        readonly int[,] dist;
        readonly System.Random rng;
        readonly Queue<Vector2Int> queue = new Queue<Vector2Int>();
        readonly HashSet<Vector2Int> used = new HashSet<Vector2Int>();
        Vector2Int flowTarget = new Vector2Int(-999, -999);

        static readonly Vector2Int[] Dirs8 =
        {
            new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1),
            new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1)
        };

        public Dungeon(int w, int h, int roomCount, int seed)
        {
            W = w; H = h;
            walk = new bool[w, h];
            wall = new bool[w, h];
            explored = new bool[w, h];
            room = new int[w, h];
            dist = new int[w, h];
            rng = new System.Random(seed);
            for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++) { room[x, y] = -1; dist[x, y] = int.MaxValue; }
            Generate(roomCount);
        }

        int R(int min, int maxExclusive) => rng.Next(min, Mathf.Max(min + 1, maxExclusive));

        void Generate(int roomCount)
        {
            const int bs = 12;
            rooms.Add(new RectInt(R(3, W - bs - 3), R(3, H - bs - 3), bs, bs));
            bossRoom = 0;

            int tries = 0;
            while (rooms.Count < roomCount && tries++ < 800)
            {
                int rw = R(5, 11), rh = R(5, 11);
                var r = new RectInt(R(2, W - rw - 2), R(2, H - rh - 2), rw, rh);
                bool ok = true;
                foreach (var o in rooms)
                {
                    var inflated = new RectInt(o.x - 3, o.y - 3, o.width + 6, o.height + 6);
                    if (inflated.Overlaps(r)) { ok = false; break; }
                }
                if (ok) rooms.Add(r);
            }

            // Стартовая комната — самая далёкая от логова босса.
            float best = -1f;
            startRoom = rooms.Count > 1 ? 1 : 0;
            for (int i = 1; i < rooms.Count; i++)
            {
                float d = (Center(i) - Center(bossRoom)).sqrMagnitude;
                if (d > best) { best = d; startRoom = i; }
            }

            for (int i = 0; i < rooms.Count; i++)
            {
                var r = rooms[i];
                for (int x = r.x; x < r.xMax; x++)
                    for (int y = r.y; y < r.yMax; y++) { walk[x, y] = true; room[x, y] = i; }
            }

            // Колонны в больших залах (до коридоров, чтобы коридоры могли их прорезать).
            for (int i = 0; i < rooms.Count; i++)
            {
                if (i == startRoom) continue;
                var r = rooms[i];
                if (r.width < 8 || r.height < 8) continue;
                walk[r.x + 2, r.y + 2] = false;
                walk[r.xMax - 3, r.y + 2] = false;
                walk[r.x + 2, r.yMax - 3] = false;
                walk[r.xMax - 3, r.yMax - 3] = false;
            }

            // Минимальное остовное дерево (Прим) + пара дополнительных петель.
            var connected = new List<int> { 0 };
            var remaining = new List<int>();
            for (int i = 1; i < rooms.Count; i++) remaining.Add(i);
            while (remaining.Count > 0)
            {
                int ba = 0, bb = 0;
                float bd = float.MaxValue;
                foreach (int a in connected)
                    foreach (int b in remaining)
                    {
                        float d = (Center(a) - Center(b)).sqrMagnitude;
                        if (d < bd) { bd = d; ba = a; bb = b; }
                    }
                Corridor(Center(ba), Center(bb));
                connected.Add(bb);
                remaining.Remove(bb);
            }
            for (int k = 0; k < 2 && rooms.Count > 3; k++)
            {
                int a = rng.Next(rooms.Count), b = rng.Next(rooms.Count);
                if (a != b && (Center(a) - Center(b)).magnitude < 26f) Corridor(Center(a), Center(b));
            }

            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                {
                    if (walk[x, y]) continue;
                    foreach (var d in Dirs8)
                        if (IsWalk(x + d.x, y + d.y)) { wall[x, y] = true; break; }
                }
        }

        void Corridor(Vector2Int a, Vector2Int b)
        {
            var corner = rng.Next(2) == 0 ? new Vector2Int(b.x, a.y) : new Vector2Int(a.x, b.y);
            CarveLine(a, corner);
            CarveLine(corner, b);
        }

        void CarveLine(Vector2Int a, Vector2Int b)
        {
            int x0 = Mathf.Min(a.x, b.x), x1 = Mathf.Max(a.x, b.x);
            int y0 = Mathf.Min(a.y, b.y), y1 = Mathf.Max(a.y, b.y);
            for (int x = x0; x <= x1 + 1; x++)
                for (int y = y0; y <= y1 + 1; y++)
                    if (x >= 1 && y >= 1 && x < W - 1 && y < H - 1) walk[x, y] = true;
        }

        public Vector2Int Center(int r) => new Vector2Int(rooms[r].x + rooms[r].width / 2, rooms[r].y + rooms[r].height / 2);
        public Vector3 ToWorld(Vector2Int t) => new Vector3(t.x * Tile + Tile * 0.5f, 0f, t.y * Tile + Tile * 0.5f);
        public Vector2Int ToTile(Vector3 p) => new Vector2Int(Mathf.FloorToInt(p.x / Tile), Mathf.FloorToInt(p.z / Tile));
        public bool IsWalk(int x, int y) => x >= 0 && y >= 0 && x < W && y < H && walk[x, y];
        public bool IsWalkWorld(Vector3 p) { var t = ToTile(p); return IsWalk(t.x, t.y); }

        public int RoomAt(Vector3 p)
        {
            var t = ToTile(p);
            if (t.x < 0 || t.y < 0 || t.x >= W || t.y >= H) return -1;
            return room[t.x, t.y];
        }

        /// <summary>Случайная свободная клетка комнаты (не повторяется).</summary>
        public bool RandomTileInRoom(int r, int margin, System.Random rand, out Vector2Int tile)
        {
            var rr = rooms[r];
            for (int i = 0; i < 40; i++)
            {
                int x = rand.Next(rr.x + margin, Mathf.Max(rr.x + margin + 1, rr.xMax - margin));
                int y = rand.Next(rr.y + margin, Mathf.Max(rr.y + margin + 1, rr.yMax - margin));
                var t = new Vector2Int(x, y);
                if (!IsWalk(x, y) || used.Contains(t)) continue;
                used.Add(t);
                tile = t;
                return true;
            }
            tile = Center(r);
            return false;
        }

        public void Reserve(Vector2Int t) { used.Add(t); }

        // ---------- Поле путей ----------

        bool CanStep(Vector2Int c, Vector2Int d)
        {
            if (!IsWalk(c.x + d.x, c.y + d.y)) return false;
            if (d.x != 0 && d.y != 0) return IsWalk(c.x + d.x, c.y) && IsWalk(c.x, c.y + d.y);
            return true;
        }

        public void UpdateFlow(Vector2Int target)
        {
            if (target == flowTarget) return;
            flowTarget = target;
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++) dist[x, y] = int.MaxValue;
            if (!IsWalk(target.x, target.y)) return;
            dist[target.x, target.y] = 0;
            queue.Clear();
            queue.Enqueue(target);
            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                int nd = dist[c.x, c.y] + 1;
                foreach (var d in Dirs8)
                {
                    if (!CanStep(c, d)) continue;
                    var n = c + d;
                    if (dist[n.x, n.y] > nd) { dist[n.x, n.y] = nd; queue.Enqueue(n); }
                }
            }
        }

        public Vector3 FlowDirection(Vector3 from)
        {
            var t = ToTile(from);
            Vector2Int best = t;
            int bestD = IsWalk(t.x, t.y) ? dist[t.x, t.y] : int.MaxValue;
            foreach (var d in Dirs8)
            {
                var n = t + d;
                if (!IsWalk(n.x, n.y)) continue;
                if (IsWalk(t.x, t.y) && !CanStep(t, d)) continue;
                if (dist[n.x, n.y] < bestD) { bestD = dist[n.x, n.y]; best = n; }
            }
            if (best == t) return Vector3.zero;
            Vector3 dir = ToWorld(best) - from;
            dir.y = 0f;
            return dir.normalized;
        }

        // ---------- Видимость ----------

        public bool LineOfSight(Vector3 a, Vector3 b, float radius = 0f)
        {
            if (!Ray(a, b)) return false;
            if (radius <= 0f) return true;
            Vector3 d = b - a;
            d.y = 0f;
            if (d.sqrMagnitude < 0.01f) return true;
            Vector3 perp = new Vector3(-d.z, 0f, d.x).normalized * radius;
            return Ray(a + perp, b + perp) && Ray(a - perp, b - perp);
        }

        bool Ray(Vector3 a, Vector3 b)
        {
            Vector3 d = b - a;
            d.y = 0f;
            int steps = Mathf.Max(1, Mathf.CeilToInt(d.magnitude / 0.5f));
            for (int i = 0; i <= steps; i++)
                if (!IsWalkWorld(a + d * (i / (float)steps))) return false;
            return true;
        }
    }
}
