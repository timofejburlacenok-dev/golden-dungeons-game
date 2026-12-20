using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace GoldenDungeons
{
    public enum EnemyType { Ghoul, Archer, Brute, Spark, Guardian, King }

    public class Enemy : Actor
    {
        public static readonly List<Enemy> All = new List<Enemy>();

        public EnemyType type;
        public bool isBoss;
        public string displayName;
        public int xpReward, goldReward, roomIndex;
        public bool noReward;

        float speed, dmg, attackRange, attackCd, windup;
        enum State { Chase, Windup, Recover }
        State state = State.Chase;
        float stateT, cdT, wanderT, moveFrac, walkPhase, lean, leanTarget, hunch, armBase, hoverY, seed;
        bool aggro, busy, armsUp;
        int pattern = -1, strafeSign = 1;
        Vector3 home, wanderTarget;
        Color mainColor;
        Transform legL, legR, armL, armR, torso, orb;

        static Dungeon Dun => GameManager.Dun;

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public static Enemy Spawn(EnemyType t, Vector3 pos, int floor, Transform parent, int room)
        {
            var go = new GameObject(t.ToString());
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, 0f, pos.z);
            go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            go.AddComponent<CharacterController>();
            var h = go.AddComponent<Health>();
            h.team = Team.Enemy;
            var e = go.AddComponent<Enemy>();
            e.roomIndex = room;
            e.Setup(t, floor);
            return e;
        }

        void Setup(EnemyType t, int floor)
        {
            type = t;
            home = transform.position;
            seed = Random.value * 10f;
            float hpMul = 1f + 0.4f * (floor - 1);
            float dmgMul = 1f + 0.22f * (floor - 1);
            float hp, radius, height;
            switch (t)
            {
                case EnemyType.Archer:
                    hp = 26f; dmg = 8f; speed = 3.2f; attackRange = 11f; attackCd = 2.2f; windup = 0.6f; xpReward = 12; goldReward = 3;
                    radius = 0.35f; height = 1.7f; displayName = "Тёмный лучник"; mainColor = new Color(0.35f, 0.15f, 0.45f);
                    BuildHumanoid(1.05f, mainColor, new Color(0.12f, 0.08f, 0.16f), new Color(1f, 0.3f, 0.9f), new Color(0.2f, 0.1f, 0.25f), false);
                    Art.Box(torso, new Vector3(0f, -0.15f, 0f), new Vector3(0.5f, 0.55f, 0.4f), Art.Lit(mainColor));
                    orb = Art.Ball(armR, new Vector3(0f, -0.62f, 0.12f), Vector3.one * 0.22f, Art.Lit(new Color(1f, 0.3f, 0.9f), 0f, 0.5f, 3f));
                    break;
                case EnemyType.Brute:
                    hp = 150f; dmg = 22f; speed = 2.5f; attackRange = 3f; attackCd = 2.6f; windup = 1f; xpReward = 30; goldReward = 6;
                    radius = 0.8f; height = 2.4f; displayName = "Громила"; mainColor = new Color(0.5f, 0.3f, 0.25f); knockResist = 0.6f;
                    BuildHumanoid(1.5f, mainColor, new Color(0.55f, 0.45f, 0.35f), new Color(1f, 0.2f, 0.1f), new Color(0.25f, 0.18f, 0.15f), true);
                    Art.Box(armL, new Vector3(0f, -0.72f, 0f), Vector3.one * 0.32f, Art.Lit(new Color(0.4f, 0.4f, 0.45f), 0.6f, 0.4f));
                    Art.Box(armR, new Vector3(0f, -0.72f, 0f), Vector3.one * 0.32f, Art.Lit(new Color(0.4f, 0.4f, 0.45f), 0.6f, 0.4f));
                    Art.Box(torso, new Vector3(-0.32f, 0.62f, 0f), new Vector3(0.22f, 0.22f, 0.22f), Art.Lit(new Color(0.6f, 0.6f, 0.65f), 0.7f, 0.5f), new Vector3(0f, 0f, 45f));
                    Art.Box(torso, new Vector3(0.32f, 0.62f, 0f), new Vector3(0.22f, 0.22f, 0.22f), Art.Lit(new Color(0.6f, 0.6f, 0.65f), 0.7f, 0.5f), new Vector3(0f, 0f, 45f));
                    break;
                case EnemyType.Spark:
                    hp = 14f; dmg = 20f; speed = 5.8f; attackRange = 2.2f; attackCd = 1f; windup = 0.75f; xpReward = 8; goldReward = 1;
                    radius = 0.35f; height = 1f; displayName = "Искра"; mainColor = new Color(1f, 0.5f, 0.1f);
                    BuildSpark();
                    break;
                case EnemyType.Guardian:
                    hp = 700f; dmg = 18f; speed = 3f; attackRange = 3f; attackCd = 1.4f; windup = 1f; xpReward = 150; goldReward = 30;
                    radius = 1.1f; height = 3.2f; displayName = "Золотой Страж"; mainColor = new Color(0.36f, 0.34f, 0.33f);
                    isBoss = true; knockResist = 0.9f;
                    BuildHumanoid(2f, mainColor, new Color(0.3f, 0.28f, 0.27f), Art.Gold, new Color(0.25f, 0.24f, 0.23f), false);
                    var g = Art.Lit(Art.Gold, 0.85f, 0.6f, 0.3f);
                    Art.Box(torso, new Vector3(0f, 0.05f, 0f), new Vector3(0.6f, 0.1f, 0.38f), g);
                    Art.Box(torso, new Vector3(0f, 0.38f, 0.18f), new Vector3(0.2f, 0.2f, 0.04f), g, new Vector3(0f, 0f, 45f));
                    Art.Box(torso, new Vector3(-0.15f, 1.06f, 0f), new Vector3(0.06f, 0.18f, 0.06f), g);
                    Art.Box(torso, new Vector3(0.15f, 1.06f, 0f), new Vector3(0.06f, 0.18f, 0.06f), g);
                    Art.Box(armL, new Vector3(0f, -0.62f, 0f), Vector3.one * 0.26f, g);
                    Art.Box(armR, new Vector3(0f, -0.62f, 0f), Vector3.one * 0.26f, g);
                    Art.AddLight(transform, new Vector3(0f, 4f, 0f), Art.Gold, 9f, 1.2f);
                    break;
                case EnemyType.King:
                    hp = 1600f; dmg = 20f; speed = 2.6f; attackRange = 3f; attackCd = 1.2f; windup = 0.8f; xpReward = 400; goldReward = 80;
                    radius = 0.9f; height = 3.6f; displayName = "Золотой Король"; mainColor = new Color(0.12f, 0.1f, 0.1f);
                    isBoss = true; knockResist = 0.95f;
                    BuildKing();
                    break;
                default:
                    hp = 38f; dmg = 9f; speed = 3.6f; attackRange = 1.7f; attackCd = 1.1f; windup = 0.45f; xpReward = 10; goldReward = 2;
                    radius = 0.4f; height = 1.6f; displayName = "Гуль"; mainColor = new Color(0.36f, 0.42f, 0.32f);
                    BuildHumanoid(1f, mainColor, new Color(0.45f, 0.52f, 0.4f), new Color(0.9f, 1f, 0.3f), new Color(0.2f, 0.22f, 0.2f), true);
                    break;
            }
            SetupController(radius, height);
            health.max = health.current = hp * hpMul;
            health.hitRadius = radius;
            dmg *= dmgMul;
            health.Died += OnDied;
            health.Damaged += (a, s) => { Flash(); if (!aggro && !isBoss) Alert(false); };
            CacheRenderers();
        }

        // ---------- Модели ----------

        void BuildHumanoid(float scale, Color bodyC, Color headC, Color eyeC, Color legC, bool hunched)
        {
            var bm = Art.Lit(bodyC);
            var hm = Art.Lit(headC);
            var em = Art.Lit(eyeC, 0f, 0.5f, 3f);
            var lm = Art.Lit(legC);
            model = Art.Pivot(transform, Vector3.zero, "Model");
            model.localScale = Vector3.one * scale;
            legL = Art.Pivot(model, new Vector3(-0.15f, 0.5f, 0f), "LegL");
            Art.Box(legL, new Vector3(0f, -0.25f, 0f), new Vector3(0.22f, 0.5f, 0.24f), lm);
            legR = Art.Pivot(model, new Vector3(0.15f, 0.5f, 0f), "LegR");
            Art.Box(legR, new Vector3(0f, -0.25f, 0f), new Vector3(0.22f, 0.5f, 0.24f), lm);
            torso = Art.Pivot(model, new Vector3(0f, 0.5f, 0f), "Torso");
            hunch = hunched ? 18f : 0f;
            Art.Box(torso, new Vector3(0f, 0.32f, 0f), new Vector3(0.56f, 0.62f, 0.34f), bm);
            float hz = hunched ? 0.1f : 0f;
            Art.Box(torso, new Vector3(0f, 0.84f, hz), new Vector3(0.42f, 0.42f, 0.42f), hm);
            Art.Box(torso, new Vector3(-0.1f, 0.87f, hz + 0.215f), new Vector3(0.09f, 0.06f, 0.02f), em);
            Art.Box(torso, new Vector3(0.1f, 0.87f, hz + 0.215f), new Vector3(0.09f, 0.06f, 0.02f), em);
            armBase = hunched ? -25f : 0f;
            float armLen = hunched ? 0.68f : 0.55f;
            armL = Art.Pivot(torso, new Vector3(-0.37f, 0.58f, 0f), "ArmL");
            Art.Box(armL, new Vector3(0f, -armLen * 0.5f, 0f), new Vector3(0.17f, armLen, 0.17f), bm);
            armR = Art.Pivot(torso, new Vector3(0.37f, 0.58f, 0f), "ArmR");
            Art.Box(armR, new Vector3(0f, -armLen * 0.5f, 0f), new Vector3(0.17f, armLen, 0.17f), bm);
        }

        void BuildSpark()
        {
            model = Art.Pivot(transform, new Vector3(0f, 0.6f, 0f), "Model");
            hoverY = 0.6f;
            Art.Ball(model, Vector3.zero, Vector3.one * 0.55f, Art.Lit(mainColor, 0f, 0.5f, 2.5f));
            Art.Ball(model, Vector3.zero, Vector3.one * 0.3f, Art.Lit(new Color(1f, 0.95f, 0.6f), 0f, 0.5f, 3f));
            var spike = Art.Lit(new Color(0.3f, 0.15f, 0.05f));
            Vector3[] dirs = { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
            foreach (var d in dirs) Art.Box(model, d * 0.32f, Vector3.one * 0.12f, spike, new Vector3(45f, 45f, 0f));
        }

        void BuildKing()
        {
            var robe = Art.Lit(mainColor);
            var gold = Art.Lit(Art.Gold, 0.9f, 0.7f, 0.4f);
            var skin = Art.Lit(new Color(0.85f, 0.75f, 0.55f), 0.6f, 0.6f, 0.15f);
            model = Art.Pivot(transform, new Vector3(0f, 0.2f, 0f), "Model");
            hoverY = 0.2f;
            model.localScale = Vector3.one * 2.1f;
            torso = Art.Pivot(model, new Vector3(0f, 0f, 0f), "Torso");
            Art.Box(torso, new Vector3(0f, 0.4f, 0f), new Vector3(0.7f, 0.8f, 0.5f), robe);
            Art.Box(torso, new Vector3(0f, 0.4f, 0.26f), new Vector3(0.12f, 0.8f, 0.02f), gold);
            Art.Box(torso, new Vector3(0f, 0.02f, 0f), new Vector3(0.74f, 0.08f, 0.54f), gold);
            Art.Box(torso, new Vector3(0f, 0.95f, 0f), new Vector3(0.62f, 0.4f, 0.4f), robe);
            Art.Box(torso, new Vector3(0f, 0.85f, -0.24f), new Vector3(0.7f, 1f, 0.04f), Art.Lit(new Color(0.6f, 0.08f, 0.1f)));
            Art.Box(torso, new Vector3(0f, 1.35f, 0f), new Vector3(0.38f, 0.38f, 0.38f), skin);
            var eye = Art.Lit(new Color(1f, 0.95f, 0.7f), 0f, 0.5f, 4f);
            Art.Box(torso, new Vector3(-0.09f, 1.37f, 0.195f), new Vector3(0.08f, 0.05f, 0.02f), eye);
            Art.Box(torso, new Vector3(0.09f, 1.37f, 0.195f), new Vector3(0.08f, 0.05f, 0.02f), eye);
            Art.Box(torso, new Vector3(0f, 1.58f, 0f), new Vector3(0.44f, 0.1f, 0.44f), gold);
            for (int i = 0; i < 5; i++)
            {
                float a = i / 5f * Mathf.PI * 2f;
                Art.Box(torso, new Vector3(Mathf.Cos(a) * 0.18f, 1.7f, Mathf.Sin(a) * 0.18f), new Vector3(0.07f, 0.16f, 0.07f), gold);
            }
            armL = Art.Pivot(torso, new Vector3(-0.42f, 1.05f, 0f), "ArmL");
            Art.Box(armL, new Vector3(0f, -0.3f, 0f), new Vector3(0.2f, 0.6f, 0.2f), robe);
            armR = Art.Pivot(torso, new Vector3(0.42f, 1.05f, 0f), "ArmR");
            Art.Box(armR, new Vector3(0f, -0.3f, 0f), new Vector3(0.2f, 0.6f, 0.2f), robe);
            Art.Box(armR, new Vector3(0f, -0.6f, 0.3f), new Vector3(0.06f, 0.06f, 0.9f), gold);
            orb = Art.Ball(armR, new Vector3(0f, -0.6f, 0.8f), Vector3.one * 0.2f, Art.Lit(Art.Gold, 0f, 0.8f, 3f));
            Art.AddLight(transform, new Vector3(0f, 4.5f, 0f), Art.Gold, 10f, 1.6f);
        }

        // ---------- ИИ ----------

        public void ActivateBoss()
        {
            aggro = true;
            cdT = 1.2f;
        }

        public void Alert(bool exclaim = true)
        {
            if (aggro) return;
            aggro = true;
            if (exclaim) HUD.Popup(transform.position + Vector3.up * (cc.height + 0.5f), "!", new Color(1f, 0.85f, 0.2f), 1.3f);
            foreach (var e in All)
                if (e != this && !e.isBoss && !e.aggro && FlatDist(e.transform.position, transform.position) < 9f) e.aggro = true;
        }

        void Update()
        {
            var gm = GameManager.I;
            if (gm == null || gm.state != GameState.Playing || health.dead || Dun == null) return;
            float dt = Time.deltaTime;
            cdT -= dt;
            stateT -= dt;
            moveFrac = 0f;

            var p = Player.I;
            bool playerOk = p != null && !p.health.dead;
            Vector3 to = Vector3.zero;
            float dist = 999f;
            if (playerOk)
            {
                to = p.transform.position - transform.position;
                to.y = 0f;
                dist = to.magnitude;
            }

            if (!aggro && playerOk && !isBoss)
                if (dist < 4f || (dist < 13f && Dun.LineOfSight(transform.position, p.transform.position))) Alert();

            if (!aggro || !playerOk)
            {
                if (isBoss) Motor(Vector3.zero); else Wander(dt);
            }
            else
            {
                switch (type)
                {
                    case EnemyType.Archer: ArcherAI(to, dist); break;
                    case EnemyType.Brute: BruteAI(to, dist); break;
                    case EnemyType.Spark: SparkAI(to, dist); break;
                    case EnemyType.Guardian: GuardianAI(to, dist); break;
                    case EnemyType.King: KingAI(to, dist); break;
                    default: MeleeAI(to, dist); break;
                }
            }
            AnimateBody(dt);
        }

        void Wander(float dt)
        {
            wanderT -= dt;
            if (wanderT <= 0f)
            {
                wanderT = Random.Range(2f, 4.5f);
                Vector3 c = home + new Vector3(Random.Range(-3f, 3f), 0f, Random.Range(-3f, 3f));
                wanderTarget = Dun.IsWalkWorld(c) ? c : transform.position;
            }
            Vector3 d = wanderTarget - transform.position;
            d.y = 0f;
            if (d.magnitude > 0.3f)
            {
                Motor(d.normalized * speed * 0.35f);
                Face(d);
                moveFrac = 0.35f;
            }
            else Motor(Vector3.zero);
        }

        void Face(Vector3 dir)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), 540f * Time.deltaTime);
        }

        void FaceNow(Vector3 dir)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(dir);
        }

        Vector3 Separation()
        {
            Vector3 s = Vector3.zero;
            foreach (var e in All)
            {
                if (e == this || e.health.dead) continue;
                Vector3 d = transform.position - e.transform.position;
                d.y = 0f;
                float min = cc.radius + e.cc.radius + 0.3f;
                float m = d.magnitude;
                if (m < min && m > 0.001f) s += d / m * (1f - m / min);
            }
            return s;
        }

        void ChaseMove(Vector3 to, float dist, float spd)
        {
            Vector3 dir;
            Vector3 pp = Player.I.transform.position;
            if (dist < 2.5f || Dun.LineOfSight(transform.position, pp, cc.radius * 0.9f)) dir = to.normalized;
            else
            {
                dir = Dun.FlowDirection(transform.position);
                if (dir == Vector3.zero) dir = to.normalized;
            }
            Motor(dir * spd + Separation() * 2.5f);
            Face(dir);
            moveFrac = 1f;
        }

        void MeleeAI(Vector3 to, float dist)
        {
            switch (state)
            {
                case State.Chase:
                    if (dist <= attackRange && cdT <= 0f) { state = State.Windup; stateT = windup; FaceNow(to); leanTarget = -20f; }
                    else ChaseMove(to, dist, speed);
                    break;
                case State.Windup:
                    Motor(Vector3.zero);
                    Face(to);
                    leanTarget = -20f;
                    if (stateT <= 0f)
                    {
                        Vector3 f = transform.forward;
                        Combat.Hit(transform.position + f * 0.5f, attackRange * 0.8f, dmg, Team.Enemy, 6f, f, 110f);
                        knock += f * 6f;
                        Sfx.Play("swing", 0.5f, 0.2f);
                        state = State.Recover;
                        stateT = 0.5f;
                        cdT = attackCd;
                        leanTarget = 25f;
                    }
                    break;
                default:
                    Motor(Vector3.zero);
                    if (stateT <= 0f) state = State.Chase;
                    break;
            }
        }

        void ArcherAI(Vector3 to, float dist)
        {
            var p = Player.I;
            switch (state)
            {
                case State.Chase:
                    bool los = Dun.LineOfSight(transform.position, p.transform.position, 0.2f);
                    if (!los || dist > 10f) { ChaseMove(to, dist, speed); break; }
                    Vector3 side = Vector3.Cross(Vector3.up, to.normalized) * strafeSign;
                    Vector3 dir = dist < 5f ? -to.normalized : side * 0.6f;
                    if (!Dun.IsWalkWorld(transform.position + dir.normalized * 1.2f))
                    {
                        strafeSign = -strafeSign;
                        dir = Vector3.Cross(Vector3.up, to.normalized) * strafeSign * 0.6f;
                    }
                    Motor(dir * speed * 0.8f + Separation() * 2.5f);
                    Face(to);
                    moveFrac = 0.6f;
                    if (cdT <= 0f) { state = State.Windup; stateT = windup; }
                    break;
                case State.Windup:
                    Motor(Vector3.zero);
                    Face(to);
                    if (orb != null) orb.localScale = Vector3.one * Mathf.Lerp(0.4f, 0.22f, stateT / windup);
                    if (stateT <= 0f)
                    {
                        Vector3 target = p.transform.position + p.Velocity * 0.25f;
                        Vector3 aim = target - transform.position;
                        Projectile.Spawn(transform.position + Vector3.up * 1.2f + transform.forward * 0.5f, aim, 12f, dmg, Team.Enemy,
                            new Color(1f, 0.3f, 0.9f), false);
                        Sfx.Play("zap", 0.6f);
                        if (orb != null) orb.localScale = Vector3.one * 0.22f;
                        state = State.Recover;
                        stateT = 0.35f;
                        cdT = attackCd + Random.Range(0f, 0.6f);
                    }
                    break;
                default:
                    Motor(Vector3.zero);
                    if (stateT <= 0f) state = State.Chase;
                    break;
            }
        }

        void BruteAI(Vector3 to, float dist)
        {
            switch (state)
            {
                case State.Chase:
                    if (dist <= attackRange && cdT <= 0f)
                    {
                        state = State.Windup;
                        stateT = windup;
                        FaceNow(to);
                        armsUp = true;
                        Vector3 c = transform.position + transform.forward * 1.6f;
                        float d = dmg;
                        Telegraph.Create(c, 2.6f, windup * 0.95f, () =>
                        {
                            Combat.Hit(c, 2.6f, d, Team.Enemy, 13f);
                            Fx.Ring(c, 3f, new Color(0.8f, 0.6f, 0.4f));
                            Fx.Burst(c + Vector3.up * 0.2f, new Color(0.5f, 0.45f, 0.4f), 10, 5f, 0.18f);
                            CameraRig.Shake(0.25f);
                            Sfx.Play("boom", 0.7f);
                        }, this);
                    }
                    else ChaseMove(to, dist, speed);
                    break;
                case State.Windup:
                    Motor(Vector3.zero);
                    if (stateT <= 0f) { state = State.Recover; stateT = 0.9f; cdT = attackCd; armsUp = false; leanTarget = 30f; }
                    break;
                default:
                    Motor(Vector3.zero);
                    if (stateT <= 0f) state = State.Chase;
                    break;
            }
        }

        void SparkAI(Vector3 to, float dist)
        {
            if (state == State.Chase)
            {
                if (dist < attackRange)
                {
                    state = State.Windup;
                    stateT = windup;
                    Telegraph.Create(transform.position, 2.6f, windup, Explode, this);
                }
                else ChaseMove(to, dist, speed);
            }
            else
            {
                Motor(Vector3.zero);
                model.localScale = Vector3.one * (1f + Mathf.Abs(Mathf.Sin(Time.time * 25f)) * 0.35f);
            }
        }

        void Explode()
        {
            if (health.dead) return;
            Vector3 c = transform.position;
            Combat.Hit(c, 2.6f, dmg, Team.Enemy, 12f);
            Fx.Burst(c + Vector3.up * 0.5f, mainColor, 20, 8f, 0.2f, 2f);
            Fx.Ring(c, 3f, mainColor);
            Sfx.Play("boom", 0.8f);
            CameraRig.Shake(0.2f);
            noReward = true;
            health.Kill();
        }

        // ---------- Боссы ----------

        bool Enraged => health.Fraction < 0.5f;

        void GuardianAI(Vector3 to, float dist)
        {
            if (busy) return;
            if (cdT <= 0f)
            {
                pattern = (pattern + 1) % 4;
                if (pattern == 0 || pattern == 2) StartCoroutine(GSlam());
                else if (pattern == 1) StartCoroutine(GSpin());
                else StartCoroutine(Summon(false));
                return;
            }
            if (dist > 2.8f) ChaseMove(to, dist, speed * (Enraged ? 1.25f : 1f));
            else { Motor(Vector3.zero); Face(to); }
        }

        IEnumerator GSlam()
        {
            busy = true;
            var p = Player.I;
            FaceNow(p.transform.position - transform.position);
            Vector3 c = transform.position + transform.forward * 2.6f;
            float w = Enraged ? 0.75f : 1f;
            float d = dmg * 1.4f;
            armsUp = true;
            Telegraph.Create(c, 4f, w, () =>
            {
                Combat.Hit(c, 4f, d, Team.Enemy, 15f);
                Fx.Ring(c, 4.5f, Art.Gold);
                Fx.Burst(c + Vector3.up * 0.3f, new Color(0.5f, 0.45f, 0.4f), 18, 7f, 0.22f);
                CameraRig.Shake(0.35f);
                Sfx.Play("boom");
            }, this);
            float t = 0f;
            while (t < w) { t += Time.deltaTime; Motor(Vector3.zero); yield return null; }
            armsUp = false;
            leanTarget = 30f;
            t = 0f;
            while (t < 0.7f) { t += Time.deltaTime; Motor(Vector3.zero); yield return null; }
            busy = false;
            cdT = Enraged ? 0.8f : 1.4f;
        }

        IEnumerator GSpin()
        {
            busy = true;
            Sfx.Play("magic", 0.7f);
            float t = 0f, tick = 0f, dur = Enraged ? 3.5f : 3f;
            while (t < dur)
            {
                float dt = Time.deltaTime;
                t += dt;
                tick -= dt;
                var p = Player.I;
                if (p == null || p.health.dead) break;
                Vector3 to = p.transform.position - transform.position;
                to.y = 0f;
                ChaseMove(to, to.magnitude, speed * 1.35f);
                model.Rotate(0f, 900f * dt, 0f);
                if (tick <= 0f)
                {
                    tick = 0.3f;
                    Combat.Hit(transform.position, 3f, dmg * 0.45f, Team.Enemy, 7f);
                    Fx.Ring(transform.position, 3f, Art.Gold, 0.25f);
                    Sfx.Play("swing", 0.5f, 0.2f);
                }
                yield return null;
            }
            model.localRotation = Quaternion.identity;
            busy = false;
            cdT = Enraged ? 0.9f : 1.5f;
        }

        IEnumerator Summon(bool sparks)
        {
            busy = true;
            leanTarget = -25f;
            armsUp = true;
            Fx.Ring(transform.position, 5f, Art.Gold, 0.6f);
            Sfx.Play("magic");
            float t = 0f;
            while (t < 0.8f) { t += Time.deltaTime; Motor(Vector3.zero); yield return null; }
            armsUp = false;
            int floor = GameManager.I.floor;
            int n = Enraged ? 4 : 3;
            if (All.Count < 22)
            {
                for (int i = 0; i < n; i++)
                {
                    Vector3 pos = transform.position + Quaternion.Euler(0f, i * 360f / n + Random.Range(-20f, 20f), 0f) * Vector3.forward * 3f;
                    if (!Dun.IsWalkWorld(pos)) pos = transform.position + Random.insideUnitSphere.normalized * 1.5f;
                    if (!Dun.IsWalkWorld(pos)) continue;
                    var kind = sparks ? (i % 2 == 0 ? EnemyType.Spark : EnemyType.Ghoul) : (Enraged && i == 0 ? EnemyType.Spark : EnemyType.Ghoul);
                    var e = Spawn(kind, pos, floor, transform.parent, roomIndex);
                    e.xpReward /= 2;
                    e.goldReward = 0;
                    e.Alert(false);
                    Fx.Burst(pos + Vector3.up, Art.Gold, 10, 4f, 0.14f, 1.5f);
                }
            }
            t = 0f;
            while (t < 0.6f) { t += Time.deltaTime; Motor(Vector3.zero); yield return null; }
            busy = false;
            cdT = Enraged ? 1f : 1.6f;
        }

        void KingAI(Vector3 to, float dist)
        {
            if (busy) return;
            if (cdT <= 0f)
            {
                pattern = (pattern + 1) % 6;
                switch (pattern)
                {
                    case 0: case 3: StartCoroutine(KRadial()); break;
                    case 1: case 5: StartCoroutine(KChain()); break;
                    case 2: StartCoroutine(KTeleport()); break;
                    default: StartCoroutine(Summon(true)); break;
                }
                return;
            }
            if (dist > 6f) ChaseMove(to, dist, speed);
            else if (dist < 4f) { Motor(-to.normalized * speed * 0.6f + Separation()); Face(to); moveFrac = 0.5f; }
            else { Motor(Vector3.zero); Face(to); }
        }

        IEnumerator KRadial()
        {
            busy = true;
            leanTarget = -15f;
            armsUp = true;
            float t = 0f;
            while (t < 0.5f) { t += Time.deltaTime; Motor(Vector3.zero); yield return null; }
            int waves = Enraged ? 4 : 3;
            for (int w = 0; w < waves; w++)
            {
                const int n = 16;
                float off = w * 11.25f;
                for (int i = 0; i < n; i++)
                {
                    Vector3 dir = Quaternion.Euler(0f, off + i * 360f / n, 0f) * Vector3.forward;
                    Projectile.Spawn(transform.position + Vector3.up * 1.5f + dir * 1.1f, dir, 8.5f, dmg * 0.6f, Team.Enemy, new Color(1f, 0.65f, 0.15f), false);
                }
                Sfx.Play("zap", 0.7f);
                t = 0f;
                while (t < 0.45f) { t += Time.deltaTime; Motor(Vector3.zero); yield return null; }
            }
            armsUp = false;
            busy = false;
            cdT = Enraged ? 0.8f : 1.3f;
        }

        IEnumerator KChain()
        {
            busy = true;
            var p = Player.I;
            Vector3 dir = p.transform.position - transform.position;
            dir.y = 0f;
            dir.Normalize();
            FaceNow(dir);
            int count = Enraged ? 6 : 5;
            float d = dmg * 1.2f;
            for (int k = 0; k < count; k++)
            {
                Vector3 c = transform.position + dir * (2.5f + 2.4f * k);
                if (!Dun.IsWalkWorld(c)) break;
                Telegraph.Create(c, 2.1f, 0.7f + 0.15f * k, () =>
                {
                    Combat.Hit(c, 2.1f, d, Team.Enemy, 10f);
                    Fx.Burst(c + Vector3.up * 0.3f, Art.Gold, 10, 6f, 0.16f, 2f);
                    Fx.Ring(c, 2.4f, Art.Gold, 0.3f);
                    CameraRig.Shake(0.15f);
                    Sfx.Play("boom", 0.5f);
                }, this);
                float t0 = 0f;
                while (t0 < 0.12f) { t0 += Time.deltaTime; Motor(Vector3.zero); yield return null; }
            }
            float t = 0f;
            while (t < 1.4f) { t += Time.deltaTime; Motor(Vector3.zero); yield return null; }
            busy = false;
            cdT = Enraged ? 0.7f : 1.2f;
        }

        IEnumerator KTeleport()
        {
            busy = true;
            Sfx.Play("magic");
            Fx.Burst(transform.position + Vector3.up * 2f, Art.Gold, 24, 6f, 0.18f, 2f);
            model.gameObject.SetActive(false);
            health.invulnerable = true;
            float t = 0f;
            while (t < 0.6f) { t += Time.deltaTime; yield return null; }
            var dun = Dun;
            var p = Player.I;
            var rand = new System.Random(Random.Range(0, int.MaxValue));
            Vector3 best = transform.position;
            float bestScore = -1f;
            for (int i = 0; i < 12; i++)
            {
                var r = dun.rooms[roomIndex];
                var tile = new Vector2Int(rand.Next(r.x + 1, r.xMax - 1), rand.Next(r.y + 1, r.yMax - 1));
                if (!dun.IsWalk(tile.x, tile.y)) continue;
                Vector3 c = dun.ToWorld(tile);
                float score = p != null ? FlatDist(c, p.transform.position) : 0f;
                if (score > 6f && score < 14f && score > bestScore) { bestScore = score; best = c; }
            }
            Teleport(best);
            model.gameObject.SetActive(true);
            health.invulnerable = false;
            CacheRenderers();
            Fx.Burst(transform.position + Vector3.up * 2f, Art.Gold, 24, 6f, 0.18f, 2f);
            Fx.Ring(transform.position, 3f, Art.Gold);
            t = 0f;
            while (t < 0.4f) { t += Time.deltaTime; Motor(Vector3.zero); yield return null; }
            busy = false;
            cdT = 0.5f;
        }

        // ---------- Анимация и смерть ----------

        void AnimateBody(float dt)
        {
            lean = Mathf.Lerp(lean, leanTarget, 1f - Mathf.Exp(-10f * dt));
            leanTarget = Mathf.Lerp(leanTarget, 0f, 1f - Mathf.Exp(-3f * dt));
            if (type == EnemyType.Spark || type == EnemyType.King)
                model.localPosition = new Vector3(0f, hoverY + Mathf.Sin(Time.time * 3f + seed) * 0.12f, 0f);
            float s = 0f;
            if (legL != null)
            {
                walkPhase += dt * moveFrac * 10f;
                s = Mathf.Sin(walkPhase) * 35f * moveFrac;
                legL.localRotation = Quaternion.Euler(s, 0f, 0f);
                legR.localRotation = Quaternion.Euler(-s, 0f, 0f);
            }
            if (armL != null)
            {
                float k = 1f - Mathf.Exp(-14f * dt);
                Quaternion l = Quaternion.Euler(armsUp ? -160f : armBase - s * 0.6f, 0f, 0f);
                Quaternion r = Quaternion.Euler(armsUp ? -160f : armBase + s * 0.6f, 0f, 0f);
                armL.localRotation = Quaternion.Slerp(armL.localRotation, l, k);
                armR.localRotation = Quaternion.Slerp(armR.localRotation, r, k);
            }
            if (torso != null) torso.localRotation = Quaternion.Euler(hunch + lean, 0f, 0f);
        }

        void OnDied()
        {
            StopAllCoroutines();
            All.Remove(this);
            cc.enabled = false;
            if (!noReward && GameManager.I != null) GameManager.I.OnEnemyKilled(this);
            Fx.Burst(transform.position + Vector3.up * cc.height * 0.5f, mainColor, isBoss ? 40 : 14, isBoss ? 9f : 5f, isBoss ? 0.3f : 0.18f);
            Sfx.Play("death", 0.6f);
            StartCoroutine(DieAnim());
        }

        IEnumerator DieAnim()
        {
            float t = 0f;
            Vector3 s = transform.localScale;
            while (t < 0.35f)
            {
                t += Time.deltaTime;
                transform.localScale = s * (1f - t / 0.35f);
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
