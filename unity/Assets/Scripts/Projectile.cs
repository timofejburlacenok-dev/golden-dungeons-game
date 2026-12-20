using System.Collections.Generic;
using UnityEngine;

namespace GoldenDungeons
{
    /// <summary>Стрелы игрока и магические сгустки врагов.</summary>
    public class Projectile : MonoBehaviour
    {
        Team team;
        Vector3 velocity;
        float damage, knock, life = 3f, radius = 0.3f;
        bool pierce;
        Color color;
        readonly HashSet<Health> already = new HashSet<Health>();

        public static Projectile Spawn(Vector3 pos, Vector3 dir, float speed, float damage, Team team, Color color,
            bool arrow, bool pierce = false, float knock = 3f)
        {
            dir.y = 0f;
            dir.Normalize();
            var go = new GameObject(arrow ? "Arrow" : "Bolt");
            go.transform.SetParent(Fx.Root, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation(dir);
            var p = go.AddComponent<Projectile>();
            p.team = team;
            p.velocity = dir * speed;
            p.damage = damage;
            p.pierce = pierce;
            p.knock = knock;
            p.color = color;

            if (arrow)
            {
                Art.Box(go.transform, Vector3.zero, new Vector3(0.06f, 0.06f, 0.75f), Art.Lit(color, 0.3f, 0.4f, pierce ? 1.5f : 0f));
                Art.Box(go.transform, new Vector3(0f, 0f, 0.42f), new Vector3(0.12f, 0.12f, 0.16f), Art.Lit(new Color(0.75f, 0.75f, 0.8f), 0.8f, 0.6f), new Vector3(0f, 0f, 45f));
                Art.Box(go.transform, new Vector3(0f, 0f, -0.33f), new Vector3(0.18f, 0.02f, 0.14f), Art.Lit(Color.white));
                p.radius = 0.35f;
            }
            else
            {
                Art.Ball(go.transform, Vector3.zero, Vector3.one * 0.42f, Art.Lit(color, 0f, 0f, 2.5f));
                Art.Ball(go.transform, Vector3.zero, Vector3.one * 0.22f, Art.Lit(Color.white, 0f, 0f, 2f));
                p.radius = 0.3f;
                p.life = 4f;
            }
            return p;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            transform.position += velocity * dt;
            life -= dt;
            if (team != Team.Player) transform.Rotate(0f, 0f, 400f * dt);

            var dun = GameManager.Dun;
            if (life <= 0f || dun == null || !dun.IsWalkWorld(transform.position))
            {
                Fx.Burst(transform.position, color, 5, 3f, 0.1f, 1f);
                Destroy(gameObject);
                return;
            }

            var all = Health.All;
            for (int i = all.Count - 1; i >= 0; i--)
            {
                if (i >= all.Count) continue;
                var h = all[i];
                if (h == null || h.dead || h.team == team) continue;
                if (team == Team.Enemy && h.team == Team.Neutral) continue;
                if (already.Contains(h)) continue;
                Vector3 d = h.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude > radius + h.hitRadius) continue;
                if (!h.Damage(damage, transform.position - velocity.normalized, knock)) continue;
                already.Add(h);
                Sfx.Play("hit", 0.5f, 0.2f);
                Fx.Burst(transform.position, color, 4, 3f, 0.1f, 1f);
                if (!pierce)
                {
                    Destroy(gameObject);
                    return;
                }
            }
        }
    }
}
