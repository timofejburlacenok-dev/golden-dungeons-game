using System.Collections.Generic;
using UnityEngine;

namespace GoldenDungeons
{
    public class Player : Actor
    {
        public static Player I;

        public WeaponData weapon;
        public ArmorData armor;
        public int level = 1, gold, arrows = 24, kills;
        public float xp;

        public float potionCd;
        public const float PotionMax = 18f;
        public readonly float[] artCd = new float[3];
        public static readonly float[] ArtMax = { 9f, 22f, 11f };
        public static readonly string[] ArtNames = { "Солнечный взрыв", "Тотем исцеления", "Веер стрел" };
        public float dodgeCd;
        public const float DodgeMax = 0.9f;
        const float DodgeTime = 0.32f;

        public string prompt;
        public Color promptColor = Color.white;
        public float charge;
        public bool charging;
        public Vector3 Velocity { get; private set; }

        public float XpToNext => 40f + level * 35f;
        public float Power => 1f + 0.08f * (level - 1);
        public float MaxHp => 100f + armor.hp + 12f * (level - 1);
        public float MoveSpeed => 6f * (1f + armor.speed);

        Transform legL, legR, armL, armR, weaponPivot, bow, reticle;
        readonly List<Renderer> armorParts = new List<Renderer>();
        Material reticleMat, shadowMat;

        float attackTimer, swingT, swingDur, comboWindow;
        int combo;
        bool swinging, hitDone, noArrowWarned;
        Quaternion swingFrom, swingTo;
        static readonly Quaternion IdleRot = Quaternion.Euler(-55f, 15f, 0f);
        float dodgeT;
        Vector3 dodgeDir, face = Vector3.forward;
        float walkPhase;
        const float ModelY = 0.85f;

        public static Player Create(Vector3 pos)
        {
            var go = new GameObject("Player");
            go.transform.position = pos;
            go.AddComponent<CharacterController>();
            var h = go.AddComponent<Health>();
            h.team = Team.Player;
            h.hitRadius = 0.45f;
            var p = go.AddComponent<Player>();
            p.Init();
            return p;
        }

        void Init()
        {
            I = this;
            SetupController(0.4f, 1.7f);
            weapon = Loot.StarterWeapon();
            armor = Loot.StarterArmor();
            health.max = MaxHp;
            health.current = health.max;
            health.armor = armor.reduction;
            health.Damaged += OnDamaged;
            health.Died += OnDied;
            BuildModel();
        }

        void BuildModel()
        {
            model = Art.Pivot(transform, new Vector3(0f, ModelY, 0f), "Model");
            float o = -ModelY;
            var skin = Art.Lit(new Color(0.95f, 0.76f, 0.6f));
            var dark = Art.Lit(new Color(0.22f, 0.18f, 0.16f));
            var gold = Art.Lit(Art.Gold, 0.85f, 0.65f, 0.15f);
            var capeM = Art.Lit(new Color(0.62f, 0.1f, 0.12f));
            var armorM = ArmorMaterial();

            legL = Art.Pivot(model, new Vector3(-0.15f, 0.5f + o, 0f), "LegL");
            Art.Box(legL, new Vector3(0f, -0.25f, 0f), new Vector3(0.22f, 0.5f, 0.24f), dark);
            legR = Art.Pivot(model, new Vector3(0.15f, 0.5f + o, 0f), "LegR");
            Art.Box(legR, new Vector3(0f, -0.25f, 0f), new Vector3(0.22f, 0.5f, 0.24f), dark);

            armorParts.Add(Art.Box(model, new Vector3(0f, 0.82f + o, 0f), new Vector3(0.6f, 0.62f, 0.36f), armorM).GetComponent<Renderer>());
            Art.Box(model, new Vector3(0f, 0.55f + o, 0f), new Vector3(0.63f, 0.1f, 0.38f), gold);
            Art.Box(model, new Vector3(0f, 0.85f + o, -0.22f), new Vector3(0.56f, 0.8f, 0.05f), capeM);

            Art.Box(model, new Vector3(0f, 1.36f + o, 0f), new Vector3(0.42f, 0.42f, 0.42f), skin);
            Art.Box(model, new Vector3(-0.1f, 1.38f + o, 0.215f), new Vector3(0.07f, 0.07f, 0.02f), dark);
            Art.Box(model, new Vector3(0.1f, 1.38f + o, 0.215f), new Vector3(0.07f, 0.07f, 0.02f), dark);
            Art.Box(model, new Vector3(0f, 1.56f + o, 0f), new Vector3(0.48f, 0.16f, 0.48f), gold);
            Art.Box(model, new Vector3(0f, 1.42f + o, -0.08f), new Vector3(0.48f, 0.3f, 0.34f), gold);
            Art.Box(model, new Vector3(0f, 1.7f + o, -0.02f), new Vector3(0.08f, 0.16f, 0.4f), capeM);

            armL = Art.Pivot(model, new Vector3(-0.4f, 1.08f + o, 0f), "ArmL");
            armorParts.Add(Art.Box(armL, new Vector3(0f, -0.24f, 0f), new Vector3(0.18f, 0.5f, 0.2f), armorM).GetComponent<Renderer>());
            Art.Box(armL, new Vector3(0f, -0.52f, 0f), new Vector3(0.16f, 0.12f, 0.16f), skin);
            armR = Art.Pivot(model, new Vector3(0.4f, 1.08f + o, 0f), "ArmR");
            armorParts.Add(Art.Box(armR, new Vector3(0f, -0.24f, 0f), new Vector3(0.18f, 0.5f, 0.2f), armorM).GetComponent<Renderer>());
            Art.Box(armR, new Vector3(0f, -0.52f, 0f), new Vector3(0.16f, 0.12f, 0.16f), skin);
            Art.Box(model, new Vector3(-0.42f, 1.13f + o, 0f), new Vector3(0.28f, 0.14f, 0.3f), gold);
            Art.Box(model, new Vector3(0.42f, 1.13f + o, 0f), new Vector3(0.28f, 0.14f, 0.3f), gold);

            weaponPivot = Art.Pivot(model, new Vector3(0.45f, 0.6f + o, 0.15f), "Weapon");
            weaponPivot.localRotation = IdleRot;
            GearModels.BuildWeapon(weaponPivot, weapon.kind, weapon.rarity);

            bow = Art.Pivot(model, new Vector3(-0.3f, 0.95f + o, 0.45f), "Bow");
            var bowWood = Art.Lit(new Color(0.45f, 0.28f, 0.12f));
            Art.Box(bow, Vector3.zero, new Vector3(0.06f, 0.6f, 0.06f), bowWood);
            Art.Box(bow, new Vector3(0f, 0.42f, -0.08f), new Vector3(0.06f, 0.3f, 0.06f), bowWood, new Vector3(-30f, 0f, 0f));
            Art.Box(bow, new Vector3(0f, -0.42f, -0.08f), new Vector3(0.06f, 0.3f, 0.06f), bowWood, new Vector3(30f, 0f, 0f));
            Art.Box(bow, new Vector3(0f, 0f, -0.2f), new Vector3(0.015f, 1.1f, 0.015f), Art.Lit(Color.white));
            bow.gameObject.SetActive(false);

            shadowMat = Art.Unlit(new Color(0f, 0f, 0f, 0.35f));
            Art.Part(transform, Art.Cylinder, new Vector3(0f, 0.04f, 0f), new Vector3(0.9f, 0.005f, 0.9f), shadowMat);
            Art.AddLight(transform, new Vector3(0f, 3.5f, 0f), new Color(1f, 0.85f, 0.65f), 12f, 1.3f);

            reticleMat = Art.Unlit(new Color(1f, 0.8f, 0.3f, 0.45f));
            reticle = Art.Part(null, Art.Cylinder, Vector3.zero, new Vector3(0.6f, 0.005f, 0.6f), reticleMat);
            reticle.name = "Reticle";
            CacheRenderers();
        }

        Material ArmorMaterial() =>
            Art.Lit(armor.color, armor.rarity == Rarity.Common ? 0.2f : 0.8f, armor.rarity == Rarity.Common ? 0.2f : 0.6f, armor.rarity == Rarity.Golden ? 0.2f : 0f);

        void Update()
        {
            var gm = GameManager.I;
            bool active = gm != null && gm.state == GameState.Playing && !health.dead;
            if (reticle != null) reticle.gameObject.SetActive(active);
            if (!active) return;
            float dt = Time.deltaTime;

            attackTimer -= dt; comboWindow -= dt; dodgeCd -= dt; potionCd -= dt;
            for (int i = 0; i < 3; i++) artCd[i] -= dt;

            // Прицел: точка под курсором на высоте груди.
            var cam = Camera.main;
            Vector3 aimDir = face;
            Vector3 move = Vector3.zero;
            if (cam != null)
            {
                Ray ray = cam.ScreenPointToRay(GameInput.MousePosition);
                var plane = new Plane(Vector3.up, new Vector3(0f, 0.9f, 0f));
                if (plane.Raycast(ray, out float e))
                {
                    Vector3 hit = ray.GetPoint(e);
                    Vector3 d = hit - transform.position;
                    d.y = 0f;
                    if (d.sqrMagnitude > 0.01f) aimDir = d.normalized;
                    reticle.position = new Vector3(hit.x, 0.065f, hit.z);
                }
                Vector2 inp = GameInput.Move;
                Vector3 f = cam.transform.forward; f.y = 0f; f.Normalize();
                Vector3 r = cam.transform.right; r.y = 0f; r.Normalize();
                move = Vector3.ClampMagnitude(r * inp.x + f * inp.y, 1f);
            }

            if (dodgeT > 0f) { DodgeUpdate(dt); return; }
            if (GameInput.DodgeDown && dodgeCd <= 0f)
            {
                StartDodge(move.sqrMagnitude > 0.01f ? move.normalized : face);
                return;
            }

            // Лук: удерживать ПКМ — натяжение, отпустить — выстрел.
            if (GameInput.AimHeld && !swinging)
            {
                if (arrows > 0)
                {
                    charging = true;
                    charge = Mathf.Min(1f, charge + dt * 1.4f);
                    face = aimDir;
                }
                else if (!noArrowWarned)
                {
                    noArrowWarned = true;
                    HUD.Popup(transform.position + Vector3.up * 2.4f, "Нет стрел!", new Color(1f, 0.5f, 0.4f), 0.9f);
                }
            }
            else
            {
                if (charging) FireArrow(aimDir);
                charging = false;
                charge = 0f;
                noArrowWarned = false;
            }
            bow.gameObject.SetActive(charging);

            if (GameInput.AttackHeld && !charging && attackTimer <= 0f) StartSwing(aimDir);
            if (swinging) SwingUpdate(dt);
            else weaponPivot.localRotation = Quaternion.Slerp(weaponPivot.localRotation, IdleRot, 1f - Mathf.Exp(-12f * dt));

            for (int i = 0; i < 3; i++) if (GameInput.ArtifactDown(i)) UseArtifact(i, aimDir);
            if (GameInput.PotionDown) DrinkPotion();
            Interactions();

            float spd = MoveSpeed * (swinging ? 0.55f : 1f) * (charging ? 0.45f : 1f);
            Velocity = move * spd;
            Motor(Velocity);
            if (charging) face = aimDir;
            else if (!swinging && move.sqrMagnitude > 0.01f) face = move.normalized;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(face), 1080f * dt);
            Animate(move.magnitude, dt);
        }

        // ---------- Кувырок ----------

        void StartDodge(Vector3 dir)
        {
            dodgeDir = dir;
            dodgeT = DodgeTime;
            dodgeCd = DodgeMax;
            health.invulnerable = true;
            swinging = false;
            charging = false;
            charge = 0f;
            bow.gameObject.SetActive(false);
            face = dir;
            transform.rotation = Quaternion.LookRotation(dir);
            SetEnemyCollision(false);
            Sfx.Play("dodge", 0.8f);
            Fx.Burst(transform.position + Vector3.up * 0.2f, new Color(0.6f, 0.55f, 0.5f), 5, 2.5f, 0.12f);
        }

        void DodgeUpdate(float dt)
        {
            dodgeT -= dt;
            float k = 1f - Mathf.Clamp01(dodgeT / DodgeTime);
            Motor(dodgeDir * 15f * (1f - 0.5f * k));
            model.localRotation = Quaternion.Euler(360f * k, 0f, 0f);
            if (dodgeT <= 0f)
            {
                model.localRotation = Quaternion.identity;
                health.invulnerable = false;
                SetEnemyCollision(true);
            }
        }

        void SetEnemyCollision(bool on)
        {
            foreach (var e in Enemy.All)
                if (e != null && e.cc != null && e.cc.enabled) Physics.IgnoreCollision(cc, e.cc, !on);
        }

        // ---------- Ближний бой ----------

        void StartSwing(Vector3 dir)
        {
            face = dir;
            transform.rotation = Quaternion.LookRotation(dir);
            combo = comboWindow > 0f ? (combo + 1) % 3 : 0;
            float interval = weapon.interval * (combo == 2 ? 1.25f : 1f);
            attackTimer = interval;
            comboWindow = interval + 0.45f;
            swingDur = Mathf.Clamp(weapon.interval * 0.7f, 0.12f, 0.3f);
            swingT = 0f;
            swinging = true;
            hitDone = false;
            if (combo == 0) { swingFrom = Quaternion.Euler(5f, -85f, 0f); swingTo = Quaternion.Euler(5f, 75f, 0f); }
            else if (combo == 1) { swingFrom = Quaternion.Euler(5f, 85f, 0f); swingTo = Quaternion.Euler(5f, -75f, 0f); }
            else { swingFrom = Quaternion.Euler(-80f, 0f, 0f); swingTo = Quaternion.Euler(50f, 0f, 0f); }
            weaponPivot.localRotation = swingFrom;
            Sfx.Play("swing", 0.7f, 0.15f);
            knock += dir * 3f;
        }

        void SwingUpdate(float dt)
        {
            swingT += dt;
            float k = Mathf.Clamp01(swingT / swingDur);
            float e = 1f - (1f - k) * (1f - k);
            weaponPivot.localRotation = Quaternion.Slerp(swingFrom, swingTo, e);
            if (!hitDone && k >= 0.35f) { hitDone = true; DoMeleeHit(); }
            if (k >= 1f) swinging = false;
        }

        void DoMeleeHit()
        {
            float mult = combo == 2 ? 1.6f : 1f;
            float dmg = weapon.Damage * Power * mult;
            bool crit = Random.value < 0.07f + weapon.crit;
            if (crit) dmg *= 2f;
            Vector3 c = transform.position + face * 0.3f;
            float steal = weapon.lifesteal;
            int hits = Combat.Hit(c, weapon.range, dmg, Team.Player, weapon.knock * mult * (crit ? 1.4f : 1f), face, weapon.arc, crit,
                h => { if (steal > 0f && h.team == Team.Enemy) health.Heal(dmg * steal, false); });
            Fx.Slash(c + Vector3.up * 0.8f, face, weapon.range, weapon.arc, combo == 2 ? Art.Gold : Loot.RarityColor(weapon.rarity));
            if (hits > 0)
            {
                Sfx.Play("hit", 0.8f);
                CameraRig.Shake(crit ? 0.18f : 0.08f);
            }
        }

        void FireArrow(Vector3 dir)
        {
            if (arrows <= 0 || charge < 0.12f) return;
            arrows--;
            bool full = charge >= 0.98f;
            int floor = GameManager.I != null ? GameManager.I.floor : 1;
            float dmg = (7f + 16f * charge) * Power * (1f + 0.12f * (floor - 1));
            Projectile.Spawn(transform.position + Vector3.up * 1.1f + dir * 0.6f, dir, 20f + 14f * charge, dmg, Team.Player,
                full ? Art.Gold : new Color(0.85f, 0.8f, 0.7f), true, full, 4f);
            Sfx.Play("bow");
            face = dir;
        }

        // ---------- Артефакты и зелье ----------

        void UseArtifact(int i, Vector3 aimDir)
        {
            if (artCd[i] > 0f) return;
            artCd[i] = ArtMax[i];
            Vector3 p = transform.position;
            int floor = GameManager.I != null ? GameManager.I.floor : 1;
            switch (i)
            {
                case 0:
                    Combat.Hit(p, 5f, weapon.Damage * Power * 2.2f + 10f, Team.Player, 14f);
                    Fx.Ring(p, 5.5f, Art.Gold, 0.45f);
                    Fx.Burst(p + Vector3.up, Art.Gold, 24, 9f, 0.18f, 2f);
                    CameraRig.Shake(0.3f);
                    Sfx.Play("boom");
                    break;
                case 1:
                    HealTotem.Spawn(p + aimDir * 1.2f);
                    Sfx.Play("magic");
                    break;
                case 2:
                    float dmg = 10f * Power * (1f + 0.12f * (floor - 1));
                    for (int k = -3; k <= 3; k++)
                    {
                        Vector3 dir = Quaternion.Euler(0f, k * 9f, 0f) * aimDir;
                        Projectile.Spawn(p + Vector3.up * 1.1f + dir * 0.6f, dir, 26f, dmg, Team.Player, Art.Gold, true, false, 5f);
                    }
                    Sfx.Play("bow");
                    break;
            }
        }

        void DrinkPotion()
        {
            if (potionCd > 0f) return;
            if (health.current >= health.max - 0.5f)
            {
                HUD.Popup(transform.position + Vector3.up * 2.4f, "Здоровье полное", new Color(0.8f, 0.8f, 0.8f), 0.8f);
                return;
            }
            potionCd = PotionMax;
            health.Heal(health.max * 0.5f);
            Fx.Burst(transform.position + Vector3.up, new Color(0.4f, 1f, 0.4f), 14, 4f, 0.12f, 1.5f);
            Sfx.Play("magic", 0.8f);
        }

        // ---------- Взаимодействие ----------

        void Interactions()
        {
            prompt = null;
            Vector3 p = transform.position;

            GearPickup gear = null;
            float best = 1.7f;
            foreach (var g in GearPickup.All)
            {
                float d = FlatDist(p, g.transform.position);
                if (d < best) { best = d; gear = g; }
            }
            Chest chest = null;
            float bestC = 2.3f;
            foreach (var c in Chest.All)
            {
                if (c.opened) continue;
                float d = FlatDist(p, c.transform.position);
                if (d < bestC) { bestC = d; chest = c; }
            }
            var shrine = Shrine.Current != null && FlatDist(p, Shrine.Current.transform.position) < 2.6f ? Shrine.Current : null;

            if (gear != null)
            {
                prompt = GearPrompt(gear);
                promptColor = Loot.RarityColor(gear.Rarity);
                if (GameInput.InteractDown) Equip(gear);
            }
            else if (chest != null)
            {
                prompt = chest.golden ? "[E] Открыть золотой сундук" : "[E] Открыть сундук";
                promptColor = Art.Gold;
                if (GameInput.InteractDown) chest.Open();
            }
            else if (shrine != null)
            {
                prompt = $"[E] Алтарь заточки: +10% урона оружию — {Shrine.Cost(this)} золота";
                promptColor = Art.Gold;
                if (GameInput.InteractDown) shrine.Use(this);
            }
        }

        string GearPrompt(GearPickup g)
        {
            if (g.weapon != null)
            {
                var w = g.weapon;
                string extra = w.lifesteal > 0f ? " · вампиризм" : "";
                return $"[E] Взять: {w.Name} ({Loot.RarityName(w.rarity)})\n" +
                       $"Урон {w.Damage * Power:0} (сейчас {weapon.Damage * Power:0}) · ударов/с {1f / w.interval:0.0} (сейчас {1f / weapon.interval:0.0}) · дальность {w.range:0.0}{extra}";
            }
            var a = g.armor;
            string spd = a.speed > 0f ? $" · скорость +{a.speed * 100f:0}%" : "";
            return $"[E] Надеть: {a.name} ({Loot.RarityName(a.rarity)})\n" +
                   $"Здоровье +{a.hp:0} (сейчас +{armor.hp:0}) · защита {a.reduction * 100f:0}% (сейчас {armor.reduction * 100f:0}%){spd}";
        }

        void Equip(GearPickup g)
        {
            Vector3 at = g.transform.position;
            if (g.weapon != null)
            {
                var old = weapon;
                weapon = g.weapon;
                Destroy(g.gameObject);
                GearPickup.All.Remove(g);
                GearPickup.Spawn(at, old, null);
                foreach (Transform child in weaponPivot) Destroy(child.gameObject);
                GearModels.BuildWeapon(weaponPivot, weapon.kind, weapon.rarity);
            }
            else
            {
                var old = armor;
                armor = g.armor;
                Destroy(g.gameObject);
                GearPickup.All.Remove(g);
                GearPickup.Spawn(at, null, old);
                float frac = health.Fraction;
                health.max = MaxHp;
                health.current = Mathf.Max(1f, health.max * frac);
                health.armor = armor.reduction;
                var m = ArmorMaterial();
                foreach (var r in armorParts) if (r != null) r.sharedMaterial = m;
            }
            Sfx.Play("equip");
            HUD.Popup(transform.position + Vector3.up * 2.4f, "Экипировано!", Loot.RarityColor(g.Rarity), 1f);
            Invoke(nameof(CacheRenderers), 0f);
        }

        // ---------- Опыт ----------

        public void AddXp(float amount)
        {
            xp += amount;
            while (xp >= XpToNext)
            {
                xp -= XpToNext;
                level++;
                health.max = MaxHp;
                health.current = health.max;
                HUD.Popup(transform.position + Vector3.up * 2.8f, $"Уровень {level}!", Art.Gold, 1.6f);
                Sfx.Play("level");
                Fx.Burst(transform.position + Vector3.up, Art.Gold, 20, 5f, 0.14f, 2f);
                Fx.Ring(transform.position, 3f, Art.Gold, 0.6f);
            }
        }

        // ---------- Анимация и события ----------

        void Animate(float moveAmt, float dt)
        {
            walkPhase += dt * moveAmt * 11f;
            float s = Mathf.Sin(walkPhase) * 40f * Mathf.Clamp01(moveAmt * 1.5f);
            legL.localRotation = Quaternion.Euler(s, 0f, 0f);
            legR.localRotation = Quaternion.Euler(-s, 0f, 0f);
            armL.localRotation = Quaternion.Euler(charging ? -85f : -s * 0.8f, 0f, 0f);
            armR.localRotation = Quaternion.Euler(swinging ? -70f : s * 0.8f, 0f, 0f);
            model.localPosition = new Vector3(0f, ModelY + Mathf.Abs(Mathf.Sin(walkPhase)) * 0.06f * moveAmt, 0f);
        }

        void OnDamaged(float amount, Vector3 source)
        {
            Flash();
            Sfx.Play("hurt", 0.8f);
            CameraRig.Shake(0.15f);
            health.invulnUntil = Time.time + 0.25f;
        }

        void OnDied()
        {
            Sfx.Play("death");
            Fx.Burst(transform.position + Vector3.up, new Color(0.7f, 0.1f, 0.1f), 18, 5f, 0.15f);
            model.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            model.localPosition = new Vector3(0f, 0.25f, 0f);
            charging = false;
            if (bow != null) bow.gameObject.SetActive(false);
            if (GameManager.I != null) GameManager.I.OnPlayerDied();
        }

        void OnDestroy()
        {
            if (reticle != null) Destroy(reticle.gameObject);
            if (reticleMat != null) Destroy(reticleMat);
            if (shadowMat != null) Destroy(shadowMat);
            if (I == this) I = null;
        }
    }
}
