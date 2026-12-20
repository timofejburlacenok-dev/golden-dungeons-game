using System.Collections.Generic;
using UnityEngine;

namespace GoldenDungeons
{
    /// <summary>Весь интерфейс на IMGUI: полоски, панель умений, миникарта, меню, всплывающие цифры.</summary>
    public class HUD : MonoBehaviour
    {
        struct PopupData { public Vector3 pos; public string text; public Color color; public float t, size; }

        static readonly List<PopupData> popups = new List<PopupData>();
        static string bannerTitle, bannerSub;
        static float bannerT;

        public static void Popup(Vector3 pos, string text, Color color, float size = 1f)
        {
            if (popups.Count > 60) popups.RemoveAt(0);
            popups.Add(new PopupData
            {
                pos = pos + new Vector3(Random.Range(-0.3f, 0.3f), 0f, Random.Range(-0.3f, 0.3f)),
                text = text, color = color, size = size
            });
        }

        public static void Banner(string title, string sub)
        {
            bannerTitle = title;
            bannerSub = sub;
            bannerT = 3.5f;
        }

        public static void Clear() { popups.Clear(); }

        GUIStyle sLabel, sRight, sCenter, sSmall, sTitle, sSub, sButton, sSlot, sKey, sPopup, sBanner, sPrompt;
        float scale, vw;
        const float VH = 1080f;
        bool showControls;
        Texture2D texBtn, texBtnHover;

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = popups.Count - 1; i >= 0; i--)
            {
                var p = popups[i];
                p.t += dt;
                if (p.t > 1f) popups.RemoveAt(i);
                else popups[i] = p;
            }
            bannerT -= Time.unscaledDeltaTime;
        }

        static Texture2D MakeTex(Color c)
        {
            var t = new Texture2D(1, 1);
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        void Styles()
        {
            if (sLabel != null) return;
            sLabel = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            sRight = new GUIStyle(sLabel) { alignment = TextAnchor.MiddleRight };
            sCenter = new GUIStyle(sLabel) { alignment = TextAnchor.MiddleCenter };
            sSmall = new GUIStyle(sLabel) { fontSize = 18 };
            sTitle = new GUIStyle(sCenter) { fontSize = 110 };
            sSub = new GUIStyle(sCenter) { fontSize = 32, fontStyle = FontStyle.Italic };
            sSlot = new GUIStyle(sCenter) { fontSize = 15, wordWrap = true };
            sKey = new GUIStyle(sCenter) { fontSize = 16 };
            sPopup = new GUIStyle(sCenter) { fontSize = 24 };
            sBanner = new GUIStyle(sCenter) { fontSize = 64 };
            sPrompt = new GUIStyle(sCenter) { fontSize = 21, wordWrap = true };
            texBtn = MakeTex(new Color(0.22f, 0.15f, 0.06f, 0.92f));
            texBtnHover = MakeTex(new Color(0.45f, 0.32f, 0.08f, 0.95f));
            sButton = new GUIStyle(GUI.skin.button) { fontSize = 28, fontStyle = FontStyle.Bold };
            sButton.normal.background = texBtn;
            sButton.hover.background = texBtnHover;
            sButton.active.background = texBtnHover;
            sButton.normal.textColor = new Color(1f, 0.88f, 0.55f);
            sButton.hover.textColor = Color.white;
            sButton.active.textColor = Color.white;
        }

        void Text(Rect r, string s, GUIStyle st, Color c)
        {
            var old = st.normal.textColor;
            st.normal.textColor = new Color(0f, 0f, 0f, c.a * 0.85f);
            GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), s, st);
            st.normal.textColor = c;
            GUI.Label(r, s, st);
            st.normal.textColor = old;
        }

        static void Fill(Rect r, Color c)
        {
            var o = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = o;
        }

        static void Bar(Rect r, float frac, Color fill, Color bg)
        {
            Fill(r, bg);
            Fill(new Rect(r.x + 2f, r.y + 2f, (r.width - 4f) * Mathf.Clamp01(frac), r.height - 4f), fill);
        }

        static void Frame(Rect r, Color c, float w = 2f)
        {
            Fill(new Rect(r.x, r.y, r.width, w), c);
            Fill(new Rect(r.x, r.yMax - w, r.width, w), c);
            Fill(new Rect(r.x, r.y, w, r.height), c);
            Fill(new Rect(r.xMax - w, r.y, w, r.height), c);
        }

        void OnGUI()
        {
            var gm = GameManager.I;
            if (gm == null) return;
            Styles();
            scale = Screen.height / VH;
            vw = Screen.width / scale;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));

            switch (gm.state)
            {
                case GameState.Title: DrawTitle(gm); break;
                case GameState.Playing: DrawWorldUI(); DrawHUD(gm); break;
                case GameState.Paused: DrawHUD(gm); DrawPause(gm); break;
                case GameState.Dead: DrawHUD(gm); DrawEnd(gm, false); break;
                case GameState.Victory: DrawEnd(gm, true); break;
            }
            DrawBanner();
        }

        // ---------- Игровой HUD ----------

        void DrawWorldUI()
        {
            var cam = Camera.main;
            if (cam == null) return;
            foreach (var e in Enemy.All)
            {
                if (e == null || e.isBoss || e.health.dead || e.health.current >= e.health.max) continue;
                Vector3 sp = cam.WorldToScreenPoint(e.transform.position + Vector3.up * (e.cc.height + 0.4f));
                if (sp.z < 0f) continue;
                float gx = sp.x / scale, gy = (Screen.height - sp.y) / scale;
                Bar(new Rect(gx - 30f, gy, 60f, 8f), e.health.Fraction, new Color(0.9f, 0.2f, 0.15f), new Color(0f, 0f, 0f, 0.7f));
            }
            foreach (var p in popups)
            {
                Vector3 sp = cam.WorldToScreenPoint(p.pos + Vector3.up * p.t * 1.4f);
                if (sp.z < 0f) continue;
                float gx = sp.x / scale, gy = (Screen.height - sp.y) / scale;
                sPopup.fontSize = Mathf.RoundToInt(24f * p.size * (1f + 0.3f * Mathf.Max(0f, 0.15f - p.t) / 0.15f));
                Color c = p.color;
                c.a = Mathf.Clamp01((1f - p.t) * 2f);
                Text(new Rect(gx - 200f, gy - 25f, 400f, 50f), p.text, sPopup, c);
            }
        }

        void DrawHUD(GameManager gm)
        {
            var p = Player.I;
            if (p == null) return;

            // Левая верхняя панель
            Fill(new Rect(14f, 14f, 400f, 152f), new Color(0f, 0f, 0f, 0.45f));
            Bar(new Rect(24f, 24f, 380f, 32f), p.health.Fraction, new Color(0.85f, 0.15f, 0.15f), new Color(0.15f, 0.02f, 0.02f, 0.9f));
            Text(new Rect(24f, 24f, 380f, 32f), $"Здоровье {Mathf.CeilToInt(p.health.current)} / {Mathf.CeilToInt(p.health.max)}", sCenter, Color.white);
            Bar(new Rect(24f, 62f, 380f, 14f), p.xp / p.XpToNext, Art.Gold, new Color(0.1f, 0.08f, 0.02f, 0.9f));
            Text(new Rect(24f, 80f, 380f, 28f), $"Уровень {p.level}", sLabel, Art.Gold);
            Text(new Rect(24f, 80f, 380f, 28f), $"Золото: {p.gold}", sRight, Art.Gold);
            Text(new Rect(24f, 108f, 380f, 28f), $"Этаж {gm.floor} — {LevelBuilder.FloorName(gm.floor)}", sSmall, Color.white);
            Text(new Rect(24f, 134f, 380f, 26f), $"Убито врагов: {p.kills}", sSmall, new Color(0.8f, 0.8f, 0.8f));

            // Снаряжение (левый нижний угол)
            Text(new Rect(22f, VH - 92f, 700f, 26f), $"Оружие: {p.weapon.Name} · урон {p.weapon.Damage * p.Power:0}", sSmall, Loot.RarityColor(p.weapon.rarity));
            Text(new Rect(22f, VH - 66f, 700f, 26f), $"Броня: {p.armor.name} · защита {p.armor.reduction * 100f:0}%", sSmall, Loot.RarityColor(p.armor.rarity));

            DrawActionBar(p);

            // Босс
            var b = gm.activeBoss;
            if (b != null && !b.health.dead)
            {
                float w = 760f;
                Rect r = new Rect((vw - w) * 0.5f, 52f, w, 28f);
                Text(new Rect(r.x, 16f, w, 34f), b.displayName, sCenter, Art.Gold);
                Bar(r, b.health.Fraction, new Color(0.85f, 0.55f, 0.1f), new Color(0.1f, 0.05f, 0f, 0.9f));
                Frame(r, Art.DarkGold);
            }

            // Подсказка взаимодействия
            if (!string.IsNullOrEmpty(p.prompt))
            {
                Rect r = new Rect(vw * 0.5f - 480f, VH - 255f, 960f, 72f);
                Fill(r, new Color(0f, 0f, 0f, 0.6f));
                Frame(r, p.promptColor * 0.8f);
                Text(r, p.prompt, sPrompt, p.promptColor);
            }

            // Миникарта / большая карта
            if (GameInput.MapHeld && gm.state == GameState.Playing) DrawMap(gm, new Vector2(vw * 0.5f, VH * 0.5f), 640f, 0.9f);
            else DrawMap(gm, new Vector2(vw - 170f, 170f), 210f, 0.85f);
        }

        void DrawActionBar(Player p)
        {
            string[] keys = { "ЛКМ", "ПКМ", "1", "2", "3", "Q", "Пробел" };
            string[] names =
            {
                Loot.KindName(p.weapon.kind), $"Лук\n{p.arrows}", "Солнечный взрыв", "Тотем исцеления", "Веер стрел", "Зелье", "Кувырок"
            };
            float[] cd =
            {
                0f, 0f, p.artCd[0] / Player.ArtMax[0], p.artCd[1] / Player.ArtMax[1], p.artCd[2] / Player.ArtMax[2],
                p.potionCd / Player.PotionMax, p.dodgeCd / Player.DodgeMax
            };
            float[] secs = { 0f, 0f, p.artCd[0], p.artCd[1], p.artCd[2], p.potionCd, 0f };
            Color[] tint =
            {
                Loot.RarityColor(p.weapon.rarity), new Color(0.8f, 0.65f, 0.45f), Art.Gold, new Color(0.45f, 1f, 0.45f),
                Art.Gold, new Color(1f, 0.3f, 0.3f), new Color(0.7f, 0.8f, 1f)
            };
            const float size = 86f, gap = 10f;
            float total = keys.Length * size + (keys.Length - 1) * gap;
            float x0 = (vw - total) * 0.5f, y = VH - size - 44f;
            for (int i = 0; i < keys.Length; i++)
            {
                Rect r = new Rect(x0 + i * (size + gap), y, size, size);
                Fill(r, new Color(0.05f, 0.04f, 0.03f, 0.8f));
                Fill(new Rect(r.x, r.y, r.width, 6f), tint[i]);
                Frame(r, new Color(0.5f, 0.38f, 0.12f, 0.9f));
                Text(new Rect(r.x + 3f, r.y + 8f, r.width - 6f, r.height - 10f), names[i], sSlot, Color.white);
                float c = Mathf.Clamp01(cd[i]);
                if (c > 0f)
                {
                    Fill(new Rect(r.x, r.y + r.height * (1f - c), r.width, r.height * c), new Color(0f, 0f, 0f, 0.65f));
                    if (secs[i] > 0.05f) Text(r, Mathf.CeilToInt(secs[i]).ToString(), sCenter, new Color(1f, 1f, 1f, 0.9f));
                }
                if (i == 1 && p.arrows == 0) Fill(r, new Color(0.4f, 0f, 0f, 0.4f));
                Text(new Rect(r.x, r.yMax + 2f, size, 22f), keys[i], sKey, new Color(0.85f, 0.8f, 0.7f));
            }
            if (p.charging)
            {
                Rect r = new Rect(x0 + size + gap, y - 16f, size, 10f);
                Bar(r, p.charge, p.charge >= 0.98f ? Art.Gold : Color.white, new Color(0f, 0f, 0f, 0.7f));
            }
        }

        void DrawMap(GameManager gm, Vector2 center, float size, float alpha)
        {
            var tex = gm.minimap;
            var d = gm.dungeon;
            if (tex == null || d == null || Player.I == null) return;
            Matrix4x4 baseM = GUI.matrix;
            GUI.matrix = baseM * Matrix4x4.TRS(center, Quaternion.Euler(0f, 0f, -45f), Vector3.one);
            Rect r = new Rect(-size * 0.5f, -size * 0.5f, size, size);
            Fill(r, new Color(0f, 0f, 0f, 0.45f * alpha));
            var o = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(r, tex);
            GUI.color = o;

            Vector2 ToMap(Vector3 w) => new Vector2(r.x + w.x / (d.W * Dungeon.Tile) * size, r.y + (1f - w.z / (d.H * Dungeon.Tile)) * size);

            var bc = d.Center(d.bossRoom);
            if (d.explored[bc.x, bc.y])
            {
                Vector2 bp = ToMap(d.ToWorld(bc));
                Fill(new Rect(bp.x - 5f, bp.y - 5f, 10f, 10f), gm.portalOpen ? new Color(1f, 0.9f, 0.4f) : new Color(0.9f, 0.2f, 0.1f));
            }
            Vector2 pp = ToMap(Player.I.transform.position);
            Fill(new Rect(pp.x - 4f, pp.y - 4f, 8f, 8f), Color.white);
            GUI.matrix = baseM;
        }

        // ---------- Меню ----------

        bool Button(Rect r, string text) => GUI.Button(r, text, sButton);

        void DrawTitle(GameManager gm)
        {
            Fill(new Rect(0f, 0f, vw, VH), new Color(0f, 0f, 0f, 0.35f));
            float pulse = 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 2f);
            Text(new Rect(0f, 140f, vw, 150f), "GOLDEN DUNGEONS", sTitle, Art.Gold * pulse + new Color(0f, 0f, 0f, 1f - pulse));
            Text(new Rect(0f, 285f, vw, 50f), "Подземелья Золотого Короля", sSub, new Color(1f, 0.9f, 0.7f));
            float bx = vw * 0.5f - 190f, by = 420f;
            if (Button(new Rect(bx, by, 380f, 66f), "Начать поход")) gm.StartRun();
            if (Button(new Rect(bx, by + 84f, 380f, 66f), showControls ? "Скрыть управление" : "Управление")) showControls = !showControls;
            if (Button(new Rect(bx, by + 168f, 380f, 66f), "Выход")) gm.Quit();
            if (gm.bestFloor > 0) Text(new Rect(0f, by + 260f, vw, 34f), $"Рекорд: этаж {gm.bestFloor}", sCenter, new Color(0.85f, 0.85f, 0.85f));
            if (showControls) DrawControls(new Rect(vw * 0.5f + 230f, 380f, 560f, 420f));
            Text(new Rect(0f, VH - 50f, vw, 30f), "Победите стража каждого этажа и свергните Золотого Короля на 5-м этаже", sCenter, new Color(0.75f, 0.7f, 0.6f));
        }

        void DrawControls(Rect r)
        {
            Fill(r, new Color(0f, 0f, 0f, 0.7f));
            Frame(r, Art.DarkGold);
            string text =
                "WASD — движение\n" +
                "ЛКМ (держать) — атака, серия из 3 ударов\n" +
                "ПКМ (держать/отпустить) — лук\n" +
                "Пробел / Shift — кувырок (неуязвимость)\n" +
                "1 / 2 / 3 — артефакты\n" +
                "Q — зелье лечения\n" +
                "E — сундук / предмет / алтарь\n" +
                "Tab или M — карта\n" +
                "Esc — пауза";
            var st = new GUIStyle(sSmall) { alignment = TextAnchor.UpperLeft, wordWrap = true, fontSize = 22 };
            Text(new Rect(r.x + 24f, r.y + 20f, r.width - 48f, r.height - 40f), text, st, new Color(1f, 0.92f, 0.75f));
        }

        void DrawPause(GameManager gm)
        {
            Fill(new Rect(0f, 0f, vw, VH), new Color(0f, 0f, 0f, 0.6f));
            Text(new Rect(0f, 200f, vw, 100f), "ПАУЗА", sBanner, Art.Gold);
            float bx = vw * 0.5f - 190f, by = 360f;
            if (Button(new Rect(bx, by, 380f, 66f), "Продолжить")) gm.Resume();
            if (Button(new Rect(bx, by + 84f, 380f, 66f), "Начать заново")) gm.StartRun();
            if (Button(new Rect(bx, by + 168f, 380f, 66f), "Главное меню")) gm.GoToTitle();
            DrawControls(new Rect(vw * 0.5f - 280f, by + 270f, 560f, 330f));
        }

        void DrawEnd(GameManager gm, bool victory)
        {
            Fill(new Rect(0f, 0f, vw, VH), new Color(0f, 0f, 0f, victory ? 0.55f : 0.65f));
            var p = Player.I;
            Text(new Rect(0f, 170f, vw, 110f), victory ? "ПОБЕДА!" : "ВЫ ПАЛИ...", sBanner, victory ? Art.Gold : new Color(0.9f, 0.25f, 0.2f));
            Text(new Rect(0f, 270f, vw, 50f), victory ? "Золотой Король повержен, его сокровищница — ваша" : "Подземелья забрали ещё одного героя", sSub, Color.white);
            if (p != null)
            {
                int m = Mathf.FloorToInt(gm.runTime / 60f), s = Mathf.FloorToInt(gm.runTime % 60f);
                string stats = $"Этаж: {gm.floor}    Уровень: {p.level}    Убито: {p.kills}    Золото: {p.gold}    Время: {m:00}:{s:00}";
                Text(new Rect(0f, 340f, vw, 40f), stats, sCenter, new Color(1f, 0.9f, 0.7f));
            }
            float bx = vw * 0.5f - 190f, by = 430f;
            if (victory)
            {
                if (Button(new Rect(bx, by, 380f, 66f), "Бесконечный режим")) gm.ContinueEndless();
                if (Button(new Rect(bx, by + 84f, 380f, 66f), "Новый поход")) gm.StartRun();
                if (Button(new Rect(bx, by + 168f, 380f, 66f), "Главное меню")) gm.GoToTitle();
            }
            else
            {
                if (Button(new Rect(bx, by, 380f, 66f), "Попробовать снова")) gm.StartRun();
                if (Button(new Rect(bx, by + 84f, 380f, 66f), "Главное меню")) gm.GoToTitle();
            }
        }

        void DrawBanner()
        {
            if (bannerT <= 0f || string.IsNullOrEmpty(bannerTitle)) return;
            float a = Mathf.Clamp01(bannerT) * Mathf.Clamp01((3.5f - bannerT) * 4f);
            Text(new Rect(0f, 230f, vw, 90f), bannerTitle, sBanner, new Color(Art.Gold.r, Art.Gold.g, Art.Gold.b, a));
            if (!string.IsNullOrEmpty(bannerSub))
                Text(new Rect(0f, 315f, vw, 50f), bannerSub, sSub, new Color(1f, 0.95f, 0.85f, a));
        }
    }
}
