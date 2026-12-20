using UnityEngine;

namespace GoldenDungeons
{
    /// <summary>Общая основа игрока и врагов: движение, отбрасывание, вспышка при ударе.</summary>
    [RequireComponent(typeof(CharacterController))]
    public abstract class Actor : MonoBehaviour
    {
        [HideInInspector] public CharacterController cc;
        [HideInInspector] public Health health;
        [HideInInspector] public Transform model;
        public float knockResist;

        protected Vector3 knock;
        float vy;
        Renderer[] rends;
        Material[][] originals;
        float flashT;

        protected virtual void Awake()
        {
            cc = GetComponent<CharacterController>();
            health = GetComponent<Health>();
            if (health != null) health.actor = this;
        }

        public void SetupController(float radius, float height)
        {
            cc.radius = radius;
            cc.height = height;
            cc.center = new Vector3(0f, height * 0.5f, 0f);
            cc.stepOffset = 0.3f;
            cc.skinWidth = 0.05f;
            cc.slopeLimit = 45f;
            cc.minMoveDistance = 0f;
        }

        public void Teleport(Vector3 pos)
        {
            bool was = cc.enabled;
            cc.enabled = false;
            transform.position = pos;
            cc.enabled = was;
            knock = Vector3.zero;
        }

        protected void Motor(Vector3 horizontal)
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || !cc.enabled) return;
            knock *= Mathf.Exp(-9f * dt);
            if (cc.isGrounded && vy < 0f) vy = -2f;
            else vy -= 25f * dt;
            Vector3 v = horizontal + knock;
            v.y = vy;
            cc.Move(v * dt);
        }

        public virtual void Knockback(Vector3 dir, float force)
        {
            dir.y = 0f;
            knock += dir.normalized * force * (1f - knockResist);
        }

        public void CacheRenderers()
        {
            if (model == null) return;
            if (flashT > 0f && rends != null)
            {
                for (int i = 0; i < rends.Length; i++)
                    if (rends[i] != null) rends[i].sharedMaterials = originals[i];
                flashT = 0f;
            }
            rends = model.GetComponentsInChildren<Renderer>(true);
            originals = new Material[rends.Length][];
            for (int i = 0; i < rends.Length; i++) originals[i] = rends[i].sharedMaterials;
        }

        public void Flash()
        {
            if (rends == null) return;
            if (flashT <= 0f)
            {
                var white = Art.Lit(Color.white, 0f, 0f, 1.2f);
                foreach (var r in rends)
                {
                    if (r == null) continue;
                    var arr = r.sharedMaterials;
                    for (int k = 0; k < arr.Length; k++) arr[k] = white;
                    r.sharedMaterials = arr;
                }
            }
            flashT = 0.08f;
        }

        protected virtual void LateUpdate()
        {
            if (flashT <= 0f) return;
            flashT -= Time.deltaTime;
            if (flashT > 0f) return;
            for (int i = 0; i < rends.Length; i++)
                if (rends[i] != null) rends[i].sharedMaterials = originals[i];
        }

        protected static float FlatDist(Vector3 a, Vector3 b)
        {
            a.y = 0f; b.y = 0f;
            return Vector3.Distance(a, b);
        }
    }
}
