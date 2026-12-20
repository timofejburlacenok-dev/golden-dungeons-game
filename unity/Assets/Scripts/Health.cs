using System.Collections.Generic;
using UnityEngine;

namespace GoldenDungeons
{
    public enum Team { Player, Enemy, Neutral }

    public class Health : MonoBehaviour
    {
        public static readonly List<Health> All = new List<Health>();

        public Team team;
        public float max = 10f, current = 10f;
        [Range(0f, 0.9f)] public float armor;
        public float hitRadius = 0.5f;
        public bool invulnerable, dead;
        public float invulnUntil;
        public Actor actor;

        public System.Action<float, Vector3> Damaged;
        public System.Action Died;

        public float Fraction => max > 0f ? current / max : 0f;

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public bool Damage(float amount, Vector3 source, float knockback = 0f, bool crit = false)
        {
            if (dead || invulnerable || Time.time < invulnUntil) return false;
            float final = amount * (1f - armor);
            current -= final;

            if (knockback > 0f && actor != null)
            {
                Vector3 dir = transform.position - source;
                dir.y = 0f;
                if (dir.sqrMagnitude < 0.001f) dir = -transform.forward;
                actor.Knockback(dir.normalized, knockback);
            }

            if (team != Team.Neutral)
            {
                Vector3 p = transform.position + Vector3.up * (actor != null && actor.cc != null ? actor.cc.height + 0.3f : 1.5f);
                if (team == Team.Player) HUD.Popup(p, Mathf.CeilToInt(final).ToString(), new Color(1f, 0.3f, 0.25f), 1.1f);
                else if (crit) HUD.Popup(p, Mathf.RoundToInt(final) + "!", Art.Gold, 1.5f);
                else HUD.Popup(p, Mathf.RoundToInt(final).ToString(), Color.white, 1f);
            }

            Damaged?.Invoke(final, source);
            if (current <= 0f) Kill();
            return true;
        }

        public void Kill()
        {
            if (dead) return;
            current = 0f;
            dead = true;
            Died?.Invoke();
        }

        public void Heal(float amount, bool popup = true)
        {
            if (dead || amount <= 0f) return;
            float before = current;
            current = Mathf.Min(max, current + amount);
            float healed = current - before;
            if (popup && healed >= 1f)
                HUD.Popup(transform.position + Vector3.up * 2.2f, "+" + Mathf.RoundToInt(healed), new Color(0.4f, 1f, 0.4f), 1f);
        }
    }

    public static class Combat
    {
        /// <summary>Удар по области (круг или сектор). Возвращает число попаданий.</summary>
        public static int Hit(Vector3 center, float radius, float damage, Team attacker, float knockback,
            Vector3 dir = default, float arcDeg = 360f, bool crit = false, System.Action<Health> onHit = null)
        {
            var snapshot = Health.All.ToArray();
            int hits = 0;
            foreach (var h in snapshot)
            {
                if (h == null || h.dead || h.team == attacker) continue;
                if (attacker == Team.Enemy && h.team == Team.Neutral) continue;
                Vector3 to = h.transform.position - center;
                to.y = 0f;
                float d = to.magnitude;
                if (d > radius + h.hitRadius) continue;
                if (arcDeg < 360f && d > 0.4f && Vector3.Angle(dir, to) > arcDeg * 0.5f) continue;
                if (h.Damage(damage, center, knockback, crit))
                {
                    hits++;
                    onHit?.Invoke(h);
                }
            }
            return hits;
        }
    }
}
