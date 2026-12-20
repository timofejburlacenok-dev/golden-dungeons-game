using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace GoldenDungeons
{
    public enum Rarity { Common, Rare, Golden }
    public enum WeaponKind { Sword, Axe, Daggers, Spear, Hammer }

    public class WeaponData
    {
        public string baseName;
        public WeaponKind kind;
        public Rarity rarity;
        public float damage, interval, range, arc, knock, lifesteal, crit;
        public int upgrades;

        public float Damage => damage * (1f + 0.1f * upgrades);
        public string Name => upgrades > 0 ? $"{baseName} +{upgrades}" : baseName;
    }

    public class ArmorData
    {
        public string name;
        public Rarity rarity;
        public float hp, reduction, speed;
        public Color color;
    }

    public static class Loot
    {
        static readonly string[] KindNames = { "меч", "секира", "кинжалы", "копьё", "молот" };
        static readonly int[] KindGender = { 0, 1, 3, 2, 0 }; // 0 м, 1 ж, 2 ср, 3 мн
        static readonly string[] ArmorNames = { "кольчуга", "латы", "доспех", "кираса", "нагрудник" };
        static readonly int[] ArmorGender = { 1, 3, 0, 1, 0 };

        static readonly string[][][] Prefix =
        {
            new[] { new[] { "Железный", "Железная", "Железное", "Железные" }, new[] { "Старый", "Старая", "Старое", "Старые" }, new[] { "Стальной", "Стальная", "Стальное", "Стальные" } },
            new[] { new[] { "Рунный", "Рунная", "Рунное", "Рунные" }, new[] { "Лунный", "Лунная", "Лунное", "Лунные" }, new[] { "Закалённый", "Закалённая", "Закалённое", "Закалённые" } },
            new[] { new[] { "Золотой", "Золотая", "Золотое", "Золотые" }, new[] { "Солнечный", "Солнечная", "Солнечное", "Солнечные" }, new[] { "Королевский", "Королевская", "Королевское", "Королевские" } },
        };

        public static Color RarityColor(Rarity r) => r == Rarity.Golden ? Art.Gold : r == Rarity.Rare ? new Color(0.35f, 0.75f, 1f) : new Color(0.85f, 0.85f, 0.85f);
        public static string RarityName(Rarity r) => r == Rarity.Golden ? "Золотое" : r == Rarity.Rare ? "Редкое" : "Обычное";
        static float RarityMul(Rarity r) => r == Rarity.Golden ? 1.6f : r == Rarity.Rare ? 1.25f : 1f;

        public static Rarity RollRarity(int floor, float bonus)
        {
            float g = 0.02f + 0.015f * floor + bonus * 0.5f;
            float r = 0.2f + 0.05f * floor + bonus;
            float v = Random.value;
            if (v < g) return Rarity.Golden;
            if (v < g + r) return Rarity.Rare;
            return Rarity.Common;
        }

        static WeaponData Base(WeaponKind k)
        {
            switch (k)
            {
                case WeaponKind.Axe: return new WeaponData { kind = k, damage = 20f, interval = 0.7f, range = 2.5f, arc = 140f, knock = 7f };
                case WeaponKind.Daggers: return new WeaponData { kind = k, damage = 7f, interval = 0.24f, range = 1.9f, arc = 100f, knock = 2f };
                case WeaponKind.Spear: return new WeaponData { kind = k, damage = 13f, interval = 0.5f, range = 3.4f, arc = 55f, knock = 5f };
                case WeaponKind.Hammer: return new WeaponData { kind = k, damage = 28f, interval = 0.95f, range = 2.7f, arc = 180f, knock = 11f };
                default: return new WeaponData { kind = WeaponKind.Sword, damage = 12f, interval = 0.42f, range = 2.3f, arc = 120f, knock = 4f };
            }
        }

        public static string KindName(WeaponKind k) => KindNames[(int)k];

        public static WeaponData StarterWeapon()
        {
            var w = Base(WeaponKind.Sword);
            w.damage = 10f;
            w.baseName = "Старый меч";
            return w;
        }

        public static ArmorData StarterArmor() =>
            new ArmorData { name = "Потёртая куртка", rarity = Rarity.Common, hp = 0f, reduction = 0f, color = new Color(0.45f, 0.32f, 0.22f) };

        public static WeaponData Weapon(int floor, Rarity r)
        {
            var k = (WeaponKind)Random.Range(0, 5);
            var w = Base(k);
            w.rarity = r;
            w.damage *= (1f + 0.2f * (floor - 1)) * RarityMul(r) * Random.Range(0.92f, 1.08f);
            if (r == Rarity.Golden) { w.lifesteal = 0.05f; w.crit = 0.1f; }
            else if (r == Rarity.Rare) w.crit = 0.05f;
            var pf = Prefix[(int)r][Random.Range(0, 3)];
            w.baseName = pf[KindGender[(int)k]] + " " + KindNames[(int)k];
            return w;
        }

        public static ArmorData Armor(int floor, Rarity r)
        {
            int k = Random.Range(0, ArmorNames.Length);
            float scale = 1f + 0.25f * (floor - 1);
            var a = new ArmorData { rarity = r };
            switch (r)
            {
                case Rarity.Golden:
                    a.hp = Random.Range(50f, 70f) * scale; a.reduction = Random.Range(0.2f, 0.28f); a.speed = 0.08f; a.color = Art.Gold; break;
                case Rarity.Rare:
                    a.hp = Random.Range(30f, 45f) * scale; a.reduction = Random.Range(0.12f, 0.18f); a.speed = 0.03f; a.color = new Color(0.3f, 0.5f, 0.8f); break;
                default:
                    a.hp = Random.Range(15f, 25f) * scale; a.reduction = Random.Range(0.05f, 0.1f); a.color = new Color(0.55f, 0.55f, 0.6f); break;
            }
            a.reduction = Mathf.Min(0.6f, a.reduction + 0.01f * floor);
            var pf = Prefix[(int)r][Random.Range(0, 3)];
            a.name = pf[ArmorGender[k]] + " " + ArmorNames[k];
            return a;
        }
    }

    /// <summary>Модели оружия и брони из примитивов.</summary>
    public static class GearModels
    {
        public static Material Metal(Rarity r)
        {
            if (r == Rarity.Golden) return Art.Lit(Art.Gold, 0.85f, 0.7f, 0.35f);
            if (r == Rarity.Rare) return Art.Lit(new Color(0.55f, 0.8f, 1f), 0.8f, 0.7f, 0.25f);
            return Art.Lit(new Color(0.7f, 0.72f, 0.76f), 0.8f, 0.55f);
        }

        /// <summary>Оружие строится вдоль оси +Z от точки хвата.</summary>
        public static void BuildWeapon(Transform p, WeaponKind kind, Rarity r)
        {
            var metal = Metal(r);
            var wood = Art.Lit(new Color(0.4f, 0.26f, 0.14f));
            var trim = r == Rarity.Common ? Art.Lit(new Color(0.35f, 0.3f, 0.25f)) : Art.Lit(Art.Gold, 0.8f, 0.6f, 0.2f);
            switch (kind)
            {
                case WeaponKind.Sword:
                    Art.Box(p, new Vector3(0f, 0f, 0.1f), new Vector3(0.08f, 0.08f, 0.3f), wood);
                    Art.Box(p, new Vector3(0f, 0f, 0.27f), new Vector3(0.42f, 0.08f, 0.08f), trim);
                    Art.Box(p, new Vector3(0f, 0f, 0.85f), new Vector3(0.13f, 0.04f, 1.1f), metal);
                    break;
                case WeaponKind.Axe:
                    Art.Box(p, new Vector3(0f, 0f, 0.55f), new Vector3(0.08f, 0.08f, 1.3f), wood);
                    Art.Box(p, new Vector3(0.2f, 0f, 1.05f), new Vector3(0.45f, 0.06f, 0.42f), metal);
                    Art.Box(p, new Vector3(-0.08f, 0f, 1.05f), new Vector3(0.12f, 0.1f, 0.2f), trim);
                    break;
                case WeaponKind.Daggers:
                    Art.Box(p, new Vector3(0f, 0f, 0.06f), new Vector3(0.07f, 0.07f, 0.2f), wood);
                    Art.Box(p, new Vector3(0f, 0f, 0.18f), new Vector3(0.22f, 0.06f, 0.05f), trim);
                    Art.Box(p, new Vector3(0f, 0f, 0.45f), new Vector3(0.09f, 0.03f, 0.5f), metal);
                    break;
                case WeaponKind.Spear:
                    Art.Box(p, new Vector3(0f, 0f, 0.7f), new Vector3(0.06f, 0.06f, 2.0f), wood);
                    Art.Box(p, new Vector3(0f, 0f, 1.82f), new Vector3(0.18f, 0.04f, 0.18f), metal, new Vector3(0f, 45f, 0f));
                    Art.Box(p, new Vector3(0f, 0f, 1.62f), new Vector3(0.1f, 0.1f, 0.1f), trim);
                    break;
                case WeaponKind.Hammer:
                    Art.Box(p, new Vector3(0f, 0f, 0.5f), new Vector3(0.09f, 0.09f, 1.15f), wood);
                    Art.Box(p, new Vector3(0f, 0f, 1.1f), new Vector3(0.55f, 0.42f, 0.36f), metal);
                    Art.Box(p, new Vector3(0f, 0f, 1.1f), new Vector3(0.6f, 0.1f, 0.4f), trim);
                    break;
            }
        }

        public static void BuildArmor(Transform p, ArmorData a)
        {
            var m = Art.Lit(a.color, a.rarity == Rarity.Common ? 0.3f : 0.8f, 0.5f, a.rarity == Rarity.Golden ? 0.25f : 0f);
            Art.Box(p, Vector3.zero, new Vector3(0.6f, 0.6f, 0.35f), m);
            Art.Box(p, new Vector3(-0.38f, 0.2f, 0f), new Vector3(0.26f, 0.16f, 0.3f), m);
            Art.Box(p, new Vector3(0.38f, 0.2f, 0f), new Vector3(0.26f, 0.16f, 0.3f), m);
            Art.Box(p, new Vector3(0f, -0.26f, 0f), new Vector3(0.62f, 0.1f, 0.37f), GearModels.Metal(a.rarity));
        }
    }

    public enum PickupKind { Gold, Arrows, Heal }

    /// <summary>Подбираемые монеты, стрелы и еда.</summary>
    public class Pickup : MonoBehaviour
    {
        PickupKind kind;
        int amount;
        Vector3 vel;
        float t;
        bool landed;
        Transform vis;

        public static void Spawn(PickupKind k, Vector3 pos, int amount, bool pop = true)
        {
            var go = new GameObject("Pickup_" + k);
            go.transform.SetParent(Fx.Root, false);
            go.transform.position = pos + Vector3.up * (pop ? 0.8f : 0.3f);
            var p = go.AddComponent<Pickup>();
            p.kind = k;
            p.amount = amount;
            p.landed = !pop;
            if (pop) p.vel = new Vector3(Random.Range(-3f, 3f), Random.Range(4f, 6.5f), Random.Range(-3f, 3f));
            p.vis = Art.Pivot(go.transform, Vector3.zero, "Vis");
            switch (k)
            {
                case PickupKind.Gold:
                    Art.Part(p.vis, Art.Cylinder, Vector3.zero, new Vector3(0.32f, 0.035f, 0.32f), Art.Lit(Art.Gold, 0.9f, 0.7f, 0.6f), new Vector3(90f, 0f, 0f));
                    break;
                case PickupKind.Arrows:
                    var wood = Art.Lit(new Color(0.55f, 0.4f, 0.25f));
                    for (int i = -1; i <= 1; i++)
                        Art.Box(p.vis, new Vector3(i * 0.08f, 0f, 0f), new Vector3(0.05f, 0.05f, 0.7f), wood, new Vector3(0f, i * 8f, 0f));
                    Art.Box(p.vis, Vector3.zero, new Vector3(0.28f, 0.1f, 0.1f), Art.Lit(new Color(0.5f, 0.15f, 0.1f)));
                    break;
                case PickupKind.Heal:
                    Art.Ball(p.vis, Vector3.zero, Vector3.one * 0.38f, Art.Lit(new Color(0.9f, 0.15f, 0.15f), 0f, 0.6f, 0.3f));
                    Art.Box(p.vis, new Vector3(0f, 0.22f, 0f), new Vector3(0.05f, 0.12f, 0.05f), Art.Lit(new Color(0.3f, 0.6f, 0.2f)));
                    break;
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            t += dt;
            Vector3 pos = transform.position;
            if (!landed)
            {
                vel.y -= 20f * dt;
                Vector3 next = pos + vel * dt;
                var dun = GameManager.Dun;
                if (dun != null && !dun.IsWalkWorld(next)) { next.x = pos.x; next.z = pos.z; vel.x = vel.z = 0f; }
                if (next.y <= 0.3f && vel.y < 0f) { next.y = 0.3f; landed = true; }
                pos = next;
            }
            vis.localRotation = Quaternion.Euler(0f, t * 140f, 0f);
            vis.localPosition = new Vector3(0f, landed ? Mathf.Sin(t * 4f) * 0.06f : 0f, 0f);

            var gm = GameManager.I;
            var p = Player.I;
            if (gm != null && gm.state == GameState.Playing && p != null && !p.health.dead && t > 0.45f)
            {
                Vector3 target = p.transform.position + Vector3.up * 0.3f;
                Vector3 d = target - pos;
                float flat = new Vector2(d.x, d.z).magnitude;
                if (kind == PickupKind.Gold && flat < 3.5f) pos += d.normalized * Mathf.Min(d.magnitude, 9f * dt);
                if (flat < 0.9f && TryCollect(p)) { Destroy(gameObject); return; }
            }
            transform.position = pos;
        }

        bool TryCollect(Player p)
        {
            Vector3 at = p.transform.position + Vector3.up * 2f;
            switch (kind)
            {
                case PickupKind.Gold:
                    p.gold += amount;
                    Sfx.Play("coin", 0.6f, 0.15f);
                    HUD.Popup(at, "+" + amount, Art.Gold, 0.8f);
                    return true;
                case PickupKind.Arrows:
                    p.arrows += amount;
                    Sfx.Play("equip", 0.5f);
                    HUD.Popup(at, $"+{amount} стрел", new Color(0.9f, 0.85f, 0.7f), 0.8f);
                    return true;
                default:
                    if (p.health.current >= p.health.max) return false;
                    p.health.Heal(p.health.max * 0.25f);
                    Sfx.Play("magic", 0.6f);
                    return true;
            }
        }
    }

    /// <summary>Снаряжение на полу: E — взять/надеть.</summary>
    public class GearPickup : MonoBehaviour
    {
        public static readonly List<GearPickup> All = new List<GearPickup>();
        public WeaponData weapon;
        public ArmorData armor;
        Transform visual;
        float t;
        readonly List<Material> owned = new List<Material>();

        public Rarity Rarity => weapon != null ? weapon.rarity : armor.rarity;

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public static GearPickup Spawn(Vector3 pos, WeaponData w, ArmorData a)
        {
            var go = new GameObject("Gear");
            go.transform.SetParent(Fx.Root, false);
            go.transform.position = new Vector3(pos.x, 0f, pos.z);
            var g = go.AddComponent<GearPickup>();
            g.weapon = w;
            g.armor = a;
            g.visual = Art.Pivot(go.transform, new Vector3(0f, 1f, 0f), "Visual");
            if (w != null)
            {
                var holder = Art.Pivot(g.visual, new Vector3(0f, -0.6f, 0f), "Holder");
                holder.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                GearModels.BuildWeapon(holder, w.kind, w.rarity);
            }
            else GearModels.BuildArmor(g.visual, a);

            Color rc = Loot.RarityColor(g.Rarity);
            var beam = Art.Unlit(new Color(rc.r, rc.g, rc.b, 0.18f));
            var disc = Art.Unlit(new Color(rc.r, rc.g, rc.b, 0.35f));
            g.owned.Add(beam);
            g.owned.Add(disc);
            Art.Part(go.transform, Art.Cylinder, new Vector3(0f, 2f, 0f), new Vector3(0.3f, 2f, 0.3f), beam);
            Art.Part(go.transform, Art.Cylinder, new Vector3(0f, 0.04f, 0f), new Vector3(1.3f, 0.005f, 1.3f), disc);
            if (g.Rarity != Rarity.Common) Art.AddLight(go.transform, new Vector3(0f, 1.5f, 0f), rc, 5f, 1.2f);
            return g;
        }

        void Update()
        {
            t += Time.deltaTime;
            visual.localRotation = Quaternion.Euler(0f, t * 90f, 0f);
            visual.localPosition = new Vector3(0f, 1f + Mathf.Sin(t * 2f) * 0.1f, 0f);
        }

        void OnDestroy() { foreach (var m in owned) if (m != null) Destroy(m); }
    }

    public class Chest : MonoBehaviour
    {
        public static readonly List<Chest> All = new List<Chest>();
        public bool opened, golden;
        Transform lid;

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public static Chest Spawn(Vector3 pos, bool golden, float yaw, Transform parent)
        {
            var go = new GameObject(golden ? "GoldenChest" : "Chest");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, 0f, pos.z);
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var c = go.AddComponent<Chest>();
            c.golden = golden;
            var body = golden ? Art.Lit(Art.Gold, 0.8f, 0.6f, 0.3f) : Art.Lit(new Color(0.45f, 0.28f, 0.14f));
            var trim = golden ? Art.Lit(new Color(0.2f, 0.12f, 0.05f)) : Art.Lit(Art.Gold, 0.8f, 0.5f, 0.15f);
            float s = golden ? 1.35f : 1f;
            var root = Art.Pivot(go.transform, Vector3.zero, "Model");
            root.localScale = Vector3.one * s;
            Art.Box(root, new Vector3(0f, 0.3f, 0f), new Vector3(1f, 0.6f, 0.7f), body);
            Art.Box(root, new Vector3(0f, 0.3f, 0f), new Vector3(1.04f, 0.1f, 0.74f), trim);
            Art.Box(root, new Vector3(-0.4f, 0.3f, 0f), new Vector3(0.08f, 0.62f, 0.74f), trim);
            Art.Box(root, new Vector3(0.4f, 0.3f, 0f), new Vector3(0.08f, 0.62f, 0.74f), trim);
            c.lid = Art.Pivot(root, new Vector3(0f, 0.6f, -0.35f), "Lid");
            Art.Box(c.lid, new Vector3(0f, 0.12f, 0.35f), new Vector3(1f, 0.25f, 0.7f), body);
            Art.Box(c.lid, new Vector3(0f, 0.12f, 0.71f), new Vector3(0.16f, 0.2f, 0.05f), trim);
            if (golden) Art.AddLight(go.transform, new Vector3(0f, 1.5f, 0f), Art.Gold, 6f, 1.5f);
            return c;
        }

        public void Open()
        {
            if (opened) return;
            opened = true;
            Sfx.Play("chest");
            StartCoroutine(OpenAnim());
            int floor = GameManager.I != null ? GameManager.I.floor : 1;
            Vector3 p = transform.position + transform.forward * 0.8f;
            int coins = golden ? 14 : Random.Range(4, 9);
            for (int i = 0; i < coins; i++) Pickup.Spawn(PickupKind.Gold, p, Random.Range(1, 4) + floor);
            if (golden || Random.value < 0.4f) Pickup.Spawn(PickupKind.Arrows, p, Random.Range(6, 12));
            if (golden) Pickup.Spawn(PickupKind.Heal, p, 1);
            Rarity r = golden ? (Random.value < 0.6f ? Rarity.Golden : Rarity.Rare) : Loot.RollRarity(floor, 0.15f);
            GameManager.I.DropGear(p + transform.forward * 1.2f, r);
            Fx.Burst(transform.position + Vector3.up, Art.Gold, 14, 5f, 0.12f, 1.5f);
        }

        IEnumerator OpenAnim()
        {
            float t = 0f;
            while (t < 0.4f)
            {
                t += Time.deltaTime;
                lid.localRotation = Quaternion.Euler(-110f * Mathf.SmoothStep(0f, 1f, t / 0.4f), 0f, 0f);
                yield return null;
            }
        }
    }

    /// <summary>Алтарь заточки: золото → +10% урона оружию.</summary>
    public class Shrine : MonoBehaviour
    {
        public static Shrine Current;
        Transform gem;

        public static int Cost(Player p) => 30 + 25 * p.weapon.upgrades;

        public static Shrine Spawn(Vector3 pos, Transform parent)
        {
            var go = new GameObject("Shrine");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var s = go.AddComponent<Shrine>();
            var stone = Art.Lit(new Color(0.4f, 0.38f, 0.36f));
            var gold = Art.Lit(Art.Gold, 0.85f, 0.65f, 0.3f);
            Art.Box(go.transform, new Vector3(0f, 0.2f, 0f), new Vector3(1.4f, 0.4f, 1.4f), stone);
            Art.Box(go.transform, new Vector3(0f, 0.65f, 0f), new Vector3(0.8f, 0.5f, 0.8f), stone);
            Art.Box(go.transform, new Vector3(0f, 0.95f, 0f), new Vector3(1.1f, 0.15f, 0.6f), gold);
            s.gem = Art.Box(go.transform, new Vector3(0f, 1.7f, 0f), Vector3.one * 0.35f, Art.Lit(new Color(1f, 0.85f, 0.3f), 0f, 0.8f, 2.5f), new Vector3(45f, 0f, 45f));
            Art.AddLight(go.transform, new Vector3(0f, 2f, 0f), Art.Gold, 6f, 1.4f);
            Current = s;
            return s;
        }

        void Update()
        {
            gem.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
            gem.localPosition = new Vector3(0f, 1.7f + Mathf.Sin(Time.time * 2f) * 0.1f, 0f);
        }

        public void Use(Player p)
        {
            int cost = Cost(p);
            if (p.gold < cost)
            {
                HUD.Popup(transform.position + Vector3.up * 2.5f, "Не хватает золота", new Color(1f, 0.5f, 0.4f), 0.9f);
                return;
            }
            p.gold -= cost;
            p.weapon.upgrades++;
            Sfx.Play("level");
            Fx.Burst(gem.position, Art.Gold, 20, 5f, 0.14f, 2f);
            HUD.Popup(transform.position + Vector3.up * 2.5f, $"{p.weapon.Name}!", Art.Gold, 1.2f);
        }

        void OnDestroy() { if (Current == this) Current = null; }
    }

    public class Portal : MonoBehaviour
    {
        Transform ring;
        bool used;
        float t;

        public static void Spawn(Vector3 pos)
        {
            var go = new GameObject("Portal");
            go.transform.SetParent(Fx.Root, false);
            go.transform.position = new Vector3(pos.x, 0f, pos.z);
            var p = go.AddComponent<Portal>();
            p.ring = Art.Pivot(go.transform, new Vector3(0f, 1.6f, 0f), "Ring");
            var gold = Art.Lit(Art.Gold, 0.9f, 0.7f, 1.5f);
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f * Mathf.PI * 2f;
                Art.Box(p.ring, new Vector3(Mathf.Cos(a) * 1.3f, Mathf.Sin(a) * 1.3f, 0f), Vector3.one * 0.3f, gold, new Vector3(0f, 0f, a * Mathf.Rad2Deg));
            }
            Art.Part(p.ring, Art.Cylinder, Vector3.zero, new Vector3(2.3f, 0.02f, 2.3f), Art.Lit(new Color(1f, 0.85f, 0.4f), 0f, 1f, 2f), new Vector3(90f, 0f, 0f));
            Art.AddLight(go.transform, new Vector3(0f, 1.6f, 0f), new Color(1f, 0.8f, 0.4f), 12f, 2.5f);
            Fx.Ring(go.transform.position, 4f, Art.Gold, 0.8f);
            Sfx.Play("portal");
        }

        void Update()
        {
            t += Time.deltaTime;
            ring.localRotation = Quaternion.Euler(0f, t * 40f, Mathf.Sin(t) * 10f);
            var p = Player.I;
            var gm = GameManager.I;
            if (used || p == null || gm == null || gm.state != GameState.Playing) return;
            Vector3 d = p.transform.position - transform.position;
            d.y = 0f;
            if (d.magnitude < 1.6f)
            {
                used = true;
                gm.NextFloor();
            }
        }
    }

    /// <summary>Артефакт «Тотем исцеления».</summary>
    public class HealTotem : MonoBehaviour
    {
        float life = 6f, tick;
        Transform top;
        Material discMat;
        const float Radius = 4f;

        public static void Spawn(Vector3 pos)
        {
            var go = new GameObject("HealTotem");
            go.transform.SetParent(Fx.Root, false);
            go.transform.position = new Vector3(pos.x, 0f, pos.z);
            var h = go.AddComponent<HealTotem>();
            Art.Box(go.transform, new Vector3(0f, 0.15f, 0f), new Vector3(0.7f, 0.3f, 0.7f), Art.Lit(new Color(0.35f, 0.3f, 0.25f)));
            Art.Box(go.transform, new Vector3(0f, 0.8f, 0f), new Vector3(0.3f, 1.2f, 0.3f), Art.Lit(Art.Gold, 0.8f, 0.6f, 0.3f));
            h.top = Art.Box(go.transform, new Vector3(0f, 1.6f, 0f), Vector3.one * 0.4f, Art.Lit(new Color(0.5f, 1f, 0.5f), 0f, 0.5f, 2.5f));
            h.discMat = Art.Unlit(new Color(0.4f, 1f, 0.4f, 0.18f));
            Art.Part(go.transform, Art.Cylinder, new Vector3(0f, 0.05f, 0f), new Vector3(Radius * 2f, 0.005f, Radius * 2f), h.discMat);
            Art.AddLight(go.transform, new Vector3(0f, 2f, 0f), new Color(0.5f, 1f, 0.5f), 7f, 1.5f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            life -= dt;
            tick -= dt;
            top.Rotate(60f * dt, 90f * dt, 0f);
            var p = Player.I;
            if (tick <= 0f && p != null && !p.health.dead)
            {
                tick = 0.5f;
                Vector3 d = p.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude < Radius)
                {
                    p.health.Heal(p.health.max * 0.04f, false);
                    Fx.Burst(p.transform.position + Vector3.up, new Color(0.4f, 1f, 0.4f), 3, 2f, 0.1f, 1.5f);
                }
            }
            if (life <= 0f)
            {
                Fx.Burst(transform.position + Vector3.up, new Color(0.4f, 1f, 0.4f), 12, 4f, 0.12f, 1.5f);
                Destroy(gameObject);
            }
        }

        void OnDestroy() { if (discMat != null) Destroy(discMat); }
    }

    /// <summary>Разбиваемые урны с монетами.</summary>
    public class Breakable : MonoBehaviour
    {
        Color col;

        public static void Spawn(Vector3 pos, Transform parent, Color c)
        {
            var go = new GameObject("Urn");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, 0f, pos.z);
            var h = go.AddComponent<Health>();
            h.team = Team.Neutral;
            h.max = h.current = 1f;
            h.hitRadius = 0.45f;
            var b = go.AddComponent<Breakable>();
            Color clay = Color.Lerp(new Color(0.6f, 0.38f, 0.22f), c, 0.3f);
            b.col = clay;
            var m = Art.Lit(clay);
            Art.Part(go.transform, Art.Cylinder, new Vector3(0f, 0.35f, 0f), new Vector3(0.55f, 0.35f, 0.55f), m);
            Art.Part(go.transform, Art.Cylinder, new Vector3(0f, 0.78f, 0f), new Vector3(0.32f, 0.1f, 0.32f), m);
            Art.Part(go.transform, Art.Cylinder, new Vector3(0f, 0.45f, 0f), new Vector3(0.58f, 0.04f, 0.58f), Art.Lit(Art.DarkGold, 0.6f, 0.4f));
            h.Died += b.Break;
        }

        void Break()
        {
            Fx.Burst(transform.position + Vector3.up * 0.4f, col, 10, 4f, 0.15f);
            Sfx.Play("break", 0.7f);
            int floor = GameManager.I != null ? GameManager.I.floor : 1;
            if (Random.value < 0.6f)
                for (int i = Random.Range(1, 3); i > 0; i--) Pickup.Spawn(PickupKind.Gold, transform.position, Random.Range(1, 3) + floor / 2);
            if (Random.value < 0.12f) Pickup.Spawn(PickupKind.Arrows, transform.position, Random.Range(3, 6));
            if (Random.value < 0.05f) Pickup.Spawn(PickupKind.Heal, transform.position, 1);
            Destroy(gameObject);
        }
    }
}
