using System.Collections;
using UnityEngine;

namespace GoldenDungeons
{
    public enum GameState { Title, Playing, Paused, Dead, Victory }

    /// <summary>
    /// Точка входа. Создаётся автоматически при запуске любой сцены,
    /// строит мир, управляет этажами, состояниями и наградами.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager I;
        public static Dungeon Dun => I != null ? I.dungeon : null;
        public const int FinalFloor = 5;

        public GameState state;
        public Dungeon dungeon;
        public Transform levelRoot;
        public int floor = 1, bestFloor;
        public Enemy activeBoss;
        public bool portalOpen, endless;
        public float runTime;
        public Texture2D minimap;

        bool mapDirty, bossEngaged;
        bool[] roomSeen;
        Vector2Int lastPlayerTile = new Vector2Int(-1, -1);
        Theme theme;
        Light sun;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I != null) return;
            new GameObject("Golden Dungeons").AddComponent<GameManager>();
        }

        void Awake()
        {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this;
            Health.All.RemoveAll(h => h == null);
            Art.Init();
            Sfx.Init(gameObject);
            gameObject.AddComponent<HUD>();
            SetupWorld();
            bestFloor = PlayerPrefs.GetInt("gd_best_floor", 0);
            GoToTitle();
        }

        void SetupWorld()
        {
            Application.targetFrameRate = 120;
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) l.enabled = false;

            var cam = Camera.main;
            if (cam == null)
            {
                var cgo = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = cgo.AddComponent<Camera>();
                cgo.AddComponent<AudioListener>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.fieldOfView = 40f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 250f;
            if (cam.GetComponent<CameraRig>() == null) cam.gameObject.AddComponent<CameraRig>();

            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(transform);
            sunGo.transform.rotation = Quaternion.Euler(55f, -35f, 0f);
            sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 0.45f;
            sun.color = new Color(1f, 0.92f, 0.8f);
            sun.shadows = LightShadows.Soft;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.22f, 0.2f, 0.26f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.012f;
            QualitySettings.pixelLightCount = 8;
            QualitySettings.shadowDistance = 70f;
        }

        // ---------- Состояния ----------

        public void GoToTitle()
        {
            Time.timeScale = 1f;
            StopAllCoroutines();
            DestroyPlayer();
            endless = false;
            state = GameState.Title;
            BuildFloor(1, false);
            CameraRig.I.SetOrbit(dungeon.ToWorld(dungeon.Center(dungeon.startRoom)));
        }

        public void StartRun()
        {
            Time.timeScale = 1f;
            StopAllCoroutines();
            DestroyPlayer();
            runTime = 0f;
            endless = false;
            BuildFloor(1, true);
            state = GameState.Playing;
        }

        public void NextFloor()
        {
            floor++;
            SaveBest();
            Sfx.Play("portal");
            BuildFloor(floor, true);
            state = GameState.Playing;
        }

        public void ContinueEndless()
        {
            endless = true;
            Time.timeScale = 1f;
            NextFloor();
        }

        public void Pause()
        {
            if (state != GameState.Playing) return;
            state = GameState.Paused;
            Time.timeScale = 0f;
        }

        public void Resume()
        {
            if (state != GameState.Paused) return;
            state = GameState.Playing;
            Time.timeScale = 1f;
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void DestroyPlayer()
        {
            if (Player.I != null)
            {
                Destroy(Player.I.gameObject);
                Player.I = null;
            }
        }

        void SaveBest()
        {
            if (floor > bestFloor)
            {
                bestFloor = floor;
                PlayerPrefs.SetInt("gd_best_floor", bestFloor);
                PlayerPrefs.Save();
            }
        }

        // ---------- Постройка этажа ----------

        void BuildFloor(int n, bool withPlayer)
        {
            floor = n;
            if (levelRoot != null)
            {
                levelRoot.gameObject.SetActive(false);
                Destroy(levelRoot.gameObject);
            }
            Enemy.All.Clear();
            Chest.All.Clear();
            GearPickup.All.Clear();
            Shrine.Current = null;
            HUD.Clear();
            activeBoss = null;
            portalOpen = false;
            bossEngaged = false;

            levelRoot = new GameObject($"Level {n}").transform;
            int size = Mathf.Min(48 + n * 4, 80);
            int rooms = Mathf.Min(7 + n, 14);
            int seed = Random.Range(0, int.MaxValue);
            dungeon = new Dungeon(size, size, rooms, seed);
            theme = LevelBuilder.GetTheme(n);
            RenderSettings.fogColor = theme.fog;
            if (Camera.main != null) Camera.main.backgroundColor = theme.fog;

            Vector3 start = LevelBuilder.Build(dungeon, n, levelRoot, new System.Random(seed ^ 0x5bd1e995));

            if (minimap != null) Destroy(minimap);
            minimap = new Texture2D(dungeon.W, dungeon.H, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            minimap.SetPixels32(new Color32[dungeon.W * dungeon.H]);
            minimap.Apply();
            roomSeen = new bool[dungeon.rooms.Count];
            lastPlayerTile = new Vector2Int(-1, -1);

            if (withPlayer)
            {
                if (Player.I == null) Player.Create(start);
                else Player.I.Teleport(start);
                CameraRig.I.Follow(Player.I.transform, true);
                HUD.Banner($"Этаж {n}", LevelBuilder.FloorName(n));
            }
        }

        // ---------- Игровой цикл ----------

        void Update()
        {
            if (state == GameState.Playing)
            {
                if (GameInput.PauseDown) { Pause(); return; }
                runTime += Time.deltaTime;
                var p = Player.I;
                if (p != null && !p.health.dead && dungeon != null)
                {
                    Vector2Int t = dungeon.ToTile(p.transform.position);
                    if (t != lastPlayerTile)
                    {
                        lastPlayerTile = t;
                        dungeon.UpdateFlow(t);
                        Explore(t);
                    }
                    if (!bossEngaged && dungeon.RoomAt(p.transform.position) == dungeon.bossRoom)
                    {
                        foreach (var e in Enemy.All)
                        {
                            if (!e.isBoss || e.health.dead) continue;
                            bossEngaged = true;
                            activeBoss = e;
                            e.ActivateBoss();
                            HUD.Banner(e.displayName, e.type == EnemyType.King ? "Повелитель подземелий пробудился!" : "Одолейте стража, чтобы открыть портал");
                            Sfx.Play("portal", 0.8f);
                            break;
                        }
                    }
                }
            }
            else if (state == GameState.Paused && GameInput.PauseDown) Resume();

            if (mapDirty && minimap != null)
            {
                minimap.Apply();
                mapDirty = false;
            }
        }

        void Explore(Vector2Int t)
        {
            const int R = 6;
            for (int dx = -R; dx <= R; dx++)
                for (int dy = -R; dy <= R; dy++)
                    if (dx * dx + dy * dy <= R * R) Reveal(t.x + dx, t.y + dy);
            if (t.x < 0 || t.y < 0 || t.x >= dungeon.W || t.y >= dungeon.H) return;
            int r = dungeon.room[t.x, t.y];
            if (r >= 0 && !roomSeen[r])
            {
                roomSeen[r] = true;
                var rr = dungeon.rooms[r];
                for (int x = rr.x - 1; x <= rr.xMax; x++)
                    for (int y = rr.y - 1; y <= rr.yMax; y++) Reveal(x, y);
            }
        }

        void Reveal(int x, int y)
        {
            if (x < 0 || y < 0 || x >= dungeon.W || y >= dungeon.H || dungeon.explored[x, y]) return;
            dungeon.explored[x, y] = true;
            Color c;
            if (dungeon.walk[x, y])
                c = dungeon.room[x, y] == dungeon.bossRoom ? new Color(0.75f, 0.55f, 0.15f, 0.9f) : new Color(0.62f, 0.58f, 0.5f, 0.85f);
            else if (dungeon.wall[x, y]) c = new Color(0.18f, 0.16f, 0.14f, 0.9f);
            else return;
            minimap.SetPixel(x, y, c);
            mapDirty = true;
        }

        // ---------- События ----------

        public void OnEnemyKilled(Enemy e)
        {
            var p = Player.I;
            if (p == null) return;
            p.kills++;
            p.AddXp(e.xpReward);
            Vector3 pos = e.transform.position;
            int gold = Mathf.RoundToInt(e.goldReward * (1f + 0.25f * (floor - 1)));
            if (gold > 0)
            {
                int coins = Mathf.Clamp(gold / 2, 1, e.isBoss ? 14 : 5);
                for (int i = 0; i < coins; i++) Pickup.Spawn(PickupKind.Gold, pos, Mathf.Max(1, gold / coins));
            }
            if (Random.value < 0.16f) Pickup.Spawn(PickupKind.Arrows, pos, Random.Range(4, 8));
            if (Random.value < 0.07f) Pickup.Spawn(PickupKind.Heal, pos, 1);

            if (e.isBoss)
            {
                var r = e.type == EnemyType.King ? Rarity.Golden : (Random.value < 0.5f ? Rarity.Golden : Rarity.Rare);
                DropGear(pos + Vector3.right * 1.5f, r);
                OnBossKilled(e);
            }
            else if (Random.value < 0.035f) DropGear(pos, Loot.RollRarity(floor, 0f));
        }

        public void DropGear(Vector3 pos, Rarity r)
        {
            if (Random.value < 0.55f) GearPickup.Spawn(pos, Loot.Weapon(floor, r), null);
            else GearPickup.Spawn(pos, null, Loot.Armor(floor, r));
        }

        void OnBossKilled(Enemy e)
        {
            activeBoss = null;
            CameraRig.Shake(0.5f);
            Sfx.Play("level");
            foreach (var other in Enemy.All.ToArray())
                if (other != e && !other.health.dead && other.roomIndex == dungeon.bossRoom) other.health.Kill();

            if (e.type == EnemyType.King && !endless)
            {
                HUD.Banner("Золотой Король повержен!", "");
                StartCoroutine(EndRoutine(true, 2.5f));
                return;
            }
            Vector3 c = dungeon.ToWorld(dungeon.Center(dungeon.bossRoom));
            Portal.Spawn(c);
            portalOpen = true;
            Chest.Spawn(c + new Vector3(0f, 0f, 3.5f), true, 180f, levelRoot);
            HUD.Banner("Страж повержен!", "Портал на следующий этаж открыт");
        }

        public void OnPlayerDied()
        {
            StartCoroutine(EndRoutine(false, 1.8f));
        }

        IEnumerator EndRoutine(bool victory, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            if (state != GameState.Playing && state != GameState.Paused) yield break;
            Time.timeScale = 1f;
            SaveBest();
            state = victory ? GameState.Victory : GameState.Dead;
        }
    }
}
