using System.Collections.Generic;
using UnityEngine;

namespace GoldenDungeons
{
    public struct Theme
    {
        public string name;
        public Color floorA, floorB, wallA, wallB, banner, fog, torch;
    }

    /// <summary>Удаляет сгенерированные меши вместе с уровнем.</summary>
    public class MeshCleanup : MonoBehaviour
    {
        public readonly List<Mesh> meshes = new List<Mesh>();
        void OnDestroy() { foreach (var m in meshes) if (m != null) Destroy(m); }
    }

    /// <summary>Превращает сетку Dungeon в 3D-уровень и расставляет содержимое.</summary>
    public static class LevelBuilder
    {
        static readonly Theme[] Themes =
        {
            new Theme { name = "Забытые катакомбы", floorA = new Color(0.36f, 0.36f, 0.4f), floorB = new Color(0.3f, 0.3f, 0.34f),
                wallA = new Color(0.25f, 0.25f, 0.3f), wallB = new Color(0.21f, 0.21f, 0.26f), banner = new Color(0.2f, 0.3f, 0.6f),
                fog = new Color(0.03f, 0.03f, 0.05f), torch = new Color(1f, 0.6f, 0.25f) },
            new Theme { name = "Песчаные залы", floorA = new Color(0.62f, 0.52f, 0.36f), floorB = new Color(0.55f, 0.45f, 0.3f),
                wallA = new Color(0.5f, 0.4f, 0.26f), wallB = new Color(0.44f, 0.35f, 0.22f), banner = new Color(0.6f, 0.15f, 0.1f),
                fog = new Color(0.07f, 0.05f, 0.03f), torch = new Color(1f, 0.7f, 0.35f) },
            new Theme { name = "Мшистые глубины", floorA = new Color(0.3f, 0.38f, 0.28f), floorB = new Color(0.24f, 0.32f, 0.22f),
                wallA = new Color(0.22f, 0.3f, 0.22f), wallB = new Color(0.18f, 0.25f, 0.18f), banner = new Color(0.25f, 0.5f, 0.2f),
                fog = new Color(0.02f, 0.05f, 0.03f), torch = new Color(0.7f, 1f, 0.5f) },
            new Theme { name = "Багровая кузня", floorA = new Color(0.38f, 0.22f, 0.2f), floorB = new Color(0.3f, 0.16f, 0.15f),
                wallA = new Color(0.26f, 0.14f, 0.13f), wallB = new Color(0.2f, 0.1f, 0.1f), banner = new Color(0.1f, 0.1f, 0.1f),
                fog = new Color(0.08f, 0.02f, 0.02f), torch = new Color(1f, 0.4f, 0.15f) },
            new Theme { name = "Тронный зал Золотого Короля", floorA = new Color(0.16f, 0.14f, 0.13f), floorB = new Color(0.5f, 0.38f, 0.12f),
                wallA = new Color(0.12f, 0.11f, 0.1f), wallB = new Color(0.18f, 0.15f, 0.1f), banner = new Color(0.55f, 0.08f, 0.1f),
                fog = new Color(0.05f, 0.04f, 0.02f), torch = new Color(1f, 0.8f, 0.3f) },
        };

        public static Theme GetTheme(int floor) => Themes[(floor - 1) % Themes.Length];

        public static string FloorName(int floor)
        {
            if (floor <= Themes.Length) return Themes[floor - 1].name;
            return $"Бездна {floor - Themes.Length} · {GetTheme(floor).name}";
        }

        /// <summary>Строит уровень и возвращает стартовую точку игрока.</summary>
        public static Vector3 Build(Dungeon d, int floor, Transform root, System.Random rng)
        {
            var theme = GetTheme(floor);
            var cleanup = root.gameObject.AddComponent<MeshCleanup>();
            float T = Dungeon.Tile;

            // ---------- Пол и стены (объединённые меши) ----------
            var floorA = new List<Matrix4x4>();
            var floorB = new List<Matrix4x4>();
            var floorGold = new List<Matrix4x4>();
            var wallA = new List<Matrix4x4>();
            var wallB = new List<Matrix4x4>();
            var bossRect = d.rooms[d.bossRoom];

            for (int x = 0; x < d.W; x++)
                for (int y = 0; y < d.H; y++)
                {
                    Vector3 c = d.ToWorld(new Vector2Int(x, y));
                    if (d.walk[x, y])
                    {
                        float top = (float)rng.NextDouble() * 0.015f;
                        var m = Matrix4x4.TRS(c + new Vector3(0f, -0.15f + top, 0f), Quaternion.identity, new Vector3(T, 0.3f, T));
                        bool inBoss = d.room[x, y] == d.bossRoom;
                        if (inBoss && ((x - bossRect.x) % 3 == 0 || (y - bossRect.y) % 3 == 0)) floorGold.Add(m);
                        else if (rng.NextDouble() < 0.3) floorB.Add(m);
                        else floorA.Add(m);
                    }
                    else if (d.wall[x, y])
                    {
                        float h = 2.0f + rng.Next(3) * 0.3f;
                        var m = Matrix4x4.TRS(c + new Vector3(0f, h * 0.5f, 0f), Quaternion.identity, new Vector3(T, h, T));
                        (rng.NextDouble() < 0.5 ? wallA : wallB).Add(m);
                    }
                }

            Combine(root, cleanup, "FloorA", floorA, Art.Lit(theme.floorA, 0f, 0.1f), false);
            Combine(root, cleanup, "FloorB", floorB, Art.Lit(theme.floorB, 0f, 0.1f), false);
            Combine(root, cleanup, "FloorGold", floorGold, Art.Lit(Art.DarkGold, 0.6f, 0.5f, 0.1f), false);
            Combine(root, cleanup, "WallA", wallA, Art.Lit(theme.wallA, 0f, 0.05f), true);
            Combine(root, cleanup, "WallB", wallB, Art.Lit(theme.wallB, 0f, 0.05f), true);

            var floorCol = new GameObject("FloorCollider");
            floorCol.transform.SetParent(root, false);
            var bc = floorCol.AddComponent<BoxCollider>();
            bc.center = new Vector3(d.W * T * 0.5f, -0.5f, d.H * T * 0.5f);
            bc.size = new Vector3(d.W * T, 1f, d.H * T);

            // ---------- Декор ----------
            for (int i = 0; i < d.rooms.Count; i++)
            {
                PlaceWallDecor(d, i, root, rng, theme);
                foreach (var t in RoomTiles(d, i))
                    if (rng.NextDouble() < 0.035) Rubble(root, d.ToWorld(t), rng, theme);
            }

            // Груды золота в логове босса.
            for (int k = 0; k < 6; k++)
                if (d.RandomTileInRoom(d.bossRoom, 1, rng, out var gt)) GoldPile(root, d.ToWorld(gt), rng);

            // ---------- Содержимое ----------
            Vector3 start = d.ToWorld(d.Center(d.startRoom));
            d.Reserve(d.Center(d.startRoom));
            d.Reserve(d.Center(d.bossRoom));

            for (int i = 0; i < d.rooms.Count; i++)
            {
                bool isStart = i == d.startRoom, isBoss = i == d.bossRoom;

                int urns = isBoss ? 4 : rng.Next(2, 5);
                for (int k = 0; k < urns; k++)
                    if (d.RandomTileInRoom(i, 0, rng, out var ut)) Breakable.Spawn(d.ToWorld(ut) + Jitter(rng, 0.4f), root, theme.floorB);

                if (isStart)
                {
                    if (floor == 1 && d.RandomTileInRoom(i, 1, rng, out var ct)) Chest.Spawn(d.ToWorld(ct), false, rng.Next(4) * 90f, root);
                    if (floor >= 2) Shrine.Spawn(start + new Vector3(T * 1.5f, 0f, T * 1.5f), root);
                    continue;
                }

                if (isBoss)
                {
                    var bossType = floor % 5 == 0 ? EnemyType.King : EnemyType.Guardian;
                    Enemy.Spawn(bossType, d.ToWorld(d.Center(i)), floor, root, i);
                    continue;
                }

                if (rng.NextDouble() < 0.45 && d.RandomTileInRoom(i, 1, rng, out var cht))
                    Chest.Spawn(d.ToWorld(cht), false, rng.Next(4) * 90f, root);
                if (rng.NextDouble() < 0.3 && d.RandomTileInRoom(i, 1, rng, out var at))
                    Pickup.Spawn(PickupKind.Arrows, d.ToWorld(at), 8, false);

                int count = Mathf.Min(9, 2 + floor / 2 + rng.Next(0, 3));
                for (int k = 0; k < count; k++)
                    if (d.RandomTileInRoom(i, 1, rng, out var et))
                        Enemy.Spawn(PickEnemy(floor, rng), d.ToWorld(et) + Jitter(rng, 0.5f), floor, root, i);
            }
            return start;
        }

        static EnemyType PickEnemy(int floor, System.Random r)
        {
            int roll = r.Next(100);
            if (floor == 1) return roll < 60 ? EnemyType.Ghoul : roll < 85 ? EnemyType.Archer : EnemyType.Spark;
            if (roll < 40) return EnemyType.Ghoul;
            if (roll < 62) return EnemyType.Archer;
            if (roll < 80) return EnemyType.Spark;
            return EnemyType.Brute;
        }

        static Vector3 Jitter(System.Random r, float a) =>
            new Vector3(((float)r.NextDouble() - 0.5f) * 2f * a, 0f, ((float)r.NextDouble() - 0.5f) * 2f * a);

        static IEnumerable<Vector2Int> RoomTiles(Dungeon d, int i)
        {
            var r = d.rooms[i];
            for (int x = r.x; x < r.xMax; x++)
                for (int y = r.y; y < r.yMax; y++)
                    if (d.walk[x, y]) yield return new Vector2Int(x, y);
        }

        static void Combine(Transform root, MeshCleanup cleanup, string name, List<Matrix4x4> mats, Material material, bool collider)
        {
            if (mats.Count == 0) return;
            var ci = new CombineInstance[mats.Count];
            for (int i = 0; i < mats.Count; i++) { ci[i].mesh = Art.Cube; ci[i].transform = mats[i]; }
            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.CombineMeshes(ci, true, true);
            mesh.RecalculateBounds();
            cleanup.meshes.Add(mesh);
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        /// <summary>Факелы и знамёна на стенах комнаты.</summary>
        static void PlaceWallDecor(Dungeon d, int roomIndex, Transform root, System.Random rng, Theme theme)
        {
            var spots = new List<(Vector2Int tile, Vector2Int dir)>();
            Vector2Int[] dirs4 = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            foreach (var t in RoomTiles(d, roomIndex))
                foreach (var dir in dirs4)
                {
                    var n = t + dir;
                    if (n.x >= 0 && n.y >= 0 && n.x < d.W && n.y < d.H && d.wall[n.x, n.y] && !d.walk[n.x, n.y])
                        spots.Add((t, dir));
                }
            for (int i = spots.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                var tmp = spots[i]; spots[i] = spots[j]; spots[j] = tmp;
            }

            var r = d.rooms[roomIndex];
            int torches = r.width * r.height > 70 ? 3 : 2;
            int banners = rng.Next(1, 3);
            var placed = new List<Vector2Int>();
            foreach (var s in spots)
            {
                bool far = true;
                foreach (var p in placed) if ((p - s.tile).sqrMagnitude < 9) { far = false; break; }
                if (!far) continue;
                Vector3 dirW = new Vector3(s.dir.x, 0f, s.dir.y);
                Vector3 basePos = d.ToWorld(s.tile) + dirW * (Dungeon.Tile * 0.5f - 0.08f);
                if (torches > 0) { Torch(root, basePos, dirW, theme); torches--; placed.Add(s.tile); }
                else if (banners > 0) { Banner(root, basePos, dirW, theme); banners--; placed.Add(s.tile); }
                else break;
            }
        }

        static void Torch(Transform root, Vector3 wallPos, Vector3 dirToWall, Theme theme)
        {
            var t = Art.Pivot(root, wallPos + Vector3.up * 1.5f, "Torch");
            t.rotation = Quaternion.LookRotation(-dirToWall);
            Art.Box(t, new Vector3(0f, 0f, 0.15f), new Vector3(0.12f, 0.5f, 0.12f), Art.Lit(new Color(0.35f, 0.22f, 0.12f)), new Vector3(30f, 0f, 0f));
            var flame = Art.Box(t, new Vector3(0f, 0.3f, 0.3f), new Vector3(0.22f, 0.3f, 0.22f), Art.Lit(theme.torch, 0f, 0f, 3f));
            var light = Art.AddLight(t, new Vector3(0f, 0.4f, 0.8f), theme.torch, 10f, 1.7f);
            var f = t.gameObject.AddComponent<Flicker>();
            f.lightSource = light;
            f.flame = flame;
        }

        static void Banner(Transform root, Vector3 wallPos, Vector3 dirToWall, Theme theme)
        {
            var t = Art.Pivot(root, wallPos + Vector3.up * 1.2f, "Banner");
            t.rotation = Quaternion.LookRotation(-dirToWall);
            Art.Box(t, Vector3.zero, new Vector3(0.8f, 1.4f, 0.05f), Art.Lit(theme.banner));
            Art.Box(t, new Vector3(0f, 0.1f, 0.03f), new Vector3(0.3f, 0.3f, 0.02f), Art.Lit(Art.Gold, 0.7f, 0.5f, 0.3f), new Vector3(0f, 0f, 45f));
            Art.Box(t, new Vector3(0f, 0.72f, 0.02f), new Vector3(1f, 0.08f, 0.08f), Art.Lit(new Color(0.3f, 0.2f, 0.1f)));
        }

        static void Rubble(Transform root, Vector3 c, System.Random rng, Theme theme)
        {
            var mat = Art.Lit(rng.NextDouble() < 0.5 ? theme.wallA : new Color(0.85f, 0.82f, 0.75f));
            int n = rng.Next(2, 5);
            for (int i = 0; i < n; i++)
            {
                float s = 0.15f + (float)rng.NextDouble() * 0.25f;
                Art.Box(root, c + Jitter(rng, 0.7f) + Vector3.up * s * 0.4f, Vector3.one * s, mat, new Vector3(0f, rng.Next(90), 0f));
            }
        }

        static void GoldPile(Transform root, Vector3 c, System.Random rng)
        {
            var mat = Art.Lit(Art.Gold, 0.8f, 0.6f, 0.35f);
            int n = rng.Next(5, 9);
            for (int i = 0; i < n; i++)
            {
                float s = 0.2f + (float)rng.NextDouble() * 0.2f;
                Art.Box(root, c + Jitter(rng, 0.5f) + Vector3.up * (s * 0.5f + (i > 4 ? 0.25f : 0f)), Vector3.one * s, mat, new Vector3(0f, rng.Next(90), 0f));
            }
        }
    }
}
