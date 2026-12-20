using System.Collections.Generic;
using UnityEngine;

namespace GoldenDungeons
{
    /// <summary>Осколок-частица: летит, отскакивает от пола, уменьшается.</summary>
    public class Shard : MonoBehaviour
    {
        public static int Count;
        public Vector3 velocity;
        public float life = 0.6f;
        float maxLife;
        Vector3 baseScale, spin;

        void OnEnable() { Count++; }
        void OnDisable() { Count--; }

        void Start()
        {
            maxLife = Mathf.Max(0.01f, life);
            baseScale = transform.localScale;
            spin = Random.insideUnitSphere * 720f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            velocity.y -= 20f * dt;
            Vector3 p = transform.position + velocity * dt;
            if (p.y < 0.05f)
            {
                p.y = 0.05f;
                velocity.y = -velocity.y * 0.35f;
                velocity.x *= 0.6f;
                velocity.z *= 0.6f;
            }
            transform.position = p;
            transform.Rotate(spin * dt);
            life -= dt;
            transform.localScale = baseScale * Mathf.Clamp01(life / maxLife * 1.5f);
            if (life <= 0f) Destroy(gameObject);
        }
    }

    /// <summary>Расширяющееся и исчезающее кольцо/диск на полу.</summary>
    public class FadeDisc : MonoBehaviour
    {
        public float duration = 0.4f, from = 0.3f, to = 4f;
        public Color color;
        public Material mat;
        float t;

        void Update()
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);
            float r = Mathf.Lerp(from, to, 1f - (1f - k) * (1f - k));
            transform.localScale = new Vector3(r * 2f, 0.01f, r * 2f);
            Color c = color;
            c.a = color.a * (1f - k);
            Art.SetColor(mat, c);
            if (k >= 1f) Destroy(gameObject);
        }

        void OnDestroy() { if (mat != null) Destroy(mat); }
    }

    /// <summary>След удара оружием (дуга).</summary>
    public class SlashFx : MonoBehaviour
    {
        public Material mat;
        public Color color;
        float t;
        const float Dur = 0.16f;

        void Update()
        {
            t += Time.deltaTime;
            float k = t / Dur;
            Color c = color;
            c.a = color.a * (1f - k);
            Art.SetColor(mat, c);
            transform.localScale *= 1f + Time.deltaTime * 1.5f;
            if (k >= 1f) Destroy(gameObject);
        }

        void OnDestroy() { if (mat != null) Destroy(mat); }
    }

    /// <summary>Предупреждающий круг атаки: заполняется, затем срабатывает.</summary>
    public class Telegraph : MonoBehaviour
    {
        float radius, duration, t;
        System.Action onDone;
        Transform inner;
        Material outerMat, innerMat;
        Enemy owner;
        bool hasOwner;

        public static Telegraph Create(Vector3 pos, float radius, float duration, System.Action onDone, Enemy owner = null)
        {
            var go = new GameObject("Telegraph");
            go.transform.SetParent(Fx.Root, false);
            go.transform.position = new Vector3(pos.x, 0f, pos.z);
            var tg = go.AddComponent<Telegraph>();
            tg.radius = radius;
            tg.duration = Mathf.Max(0.05f, duration);
            tg.onDone = onDone;
            tg.owner = owner;
            tg.hasOwner = owner != null;
            tg.outerMat = Art.Unlit(new Color(1f, 0.15f, 0.1f, 0.22f));
            tg.innerMat = Art.Unlit(new Color(1f, 0.25f, 0.1f, 0.45f));
            Art.Part(go.transform, Art.Cylinder, new Vector3(0f, 0.05f, 0f), new Vector3(radius * 2f, 0.005f, radius * 2f), tg.outerMat);
            tg.inner = Art.Part(go.transform, Art.Cylinder, new Vector3(0f, 0.06f, 0f), Vector3.zero, tg.innerMat);
            return tg;
        }

        void Update()
        {
            if (hasOwner && (owner == null || owner.health == null || owner.health.dead))
            {
                Destroy(gameObject);
                return;
            }
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);
            inner.localScale = new Vector3(radius * 2f * k, 0.005f, radius * 2f * k);
            if (t >= duration)
            {
                var cb = onDone;
                onDone = null;
                Destroy(gameObject);
                cb?.Invoke();
            }
        }

        void OnDestroy()
        {
            if (outerMat != null) Destroy(outerMat);
            if (innerMat != null) Destroy(innerMat);
        }
    }

    /// <summary>Мерцание факела.</summary>
    public class Flicker : MonoBehaviour
    {
        public Light lightSource;
        public Transform flame;
        float baseIntensity, seed;
        Vector3 baseScale;

        void Start()
        {
            seed = Random.value * 100f;
            if (lightSource != null) baseIntensity = lightSource.intensity;
            if (flame != null) baseScale = flame.localScale;
        }

        void Update()
        {
            float n = Mathf.PerlinNoise(Time.time * 7f, seed);
            if (lightSource != null) lightSource.intensity = baseIntensity * (0.75f + 0.45f * n);
            if (flame != null) flame.localScale = baseScale * (0.85f + 0.3f * n);
        }
    }

    public static class Fx
    {
        public static Transform Root => GameManager.I != null ? GameManager.I.levelRoot : null;
        static readonly Dictionary<int, Mesh> arcMeshes = new Dictionary<int, Mesh>();

        public static void Burst(Vector3 pos, Color color, int count = 10, float speed = 5f, float size = 0.18f, float emission = 0f)
        {
            if (Shard.Count > 350) count = Mathf.Min(count, 3);
            var mat = Art.Lit(color, 0f, 0.2f, emission);
            for (int i = 0; i < count; i++)
            {
                var t = Art.Part(Root, Art.Cube, pos, Vector3.one * size * Random.Range(0.6f, 1.3f), mat, Random.rotation.eulerAngles);
                var s = t.gameObject.AddComponent<Shard>();
                s.velocity = Random.insideUnitSphere * speed + Vector3.up * speed * 0.7f;
                s.life = Random.Range(0.4f, 0.9f);
            }
        }

        public static void Ring(Vector3 pos, float radius, Color color, float duration = 0.4f)
        {
            var mat = Art.Unlit(new Color(color.r, color.g, color.b, 0.6f));
            var t = Art.Part(Root, Art.Cylinder, new Vector3(pos.x, 0.07f, pos.z), Vector3.zero, mat);
            var d = t.gameObject.AddComponent<FadeDisc>();
            d.mat = mat;
            d.color = new Color(color.r, color.g, color.b, 0.6f);
            d.from = 0.3f;
            d.to = radius;
            d.duration = duration;
        }

        public static void Slash(Vector3 pos, Vector3 forward, float range, float arcDeg, Color color)
        {
            int key = Mathf.Clamp(Mathf.RoundToInt(arcDeg / 10f) * 10, 20, 360);
            if (!arcMeshes.TryGetValue(key, out var mesh) || mesh == null)
            {
                mesh = BuildArc(key);
                arcMeshes[key] = mesh;
            }
            var mat = Art.Unlit(new Color(color.r, color.g, color.b, 0.55f));
            var go = new GameObject("Slash");
            go.transform.SetParent(Root, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation(forward);
            go.transform.localScale = Vector3.one * range;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            var s = go.AddComponent<SlashFx>();
            s.mat = mat;
            s.color = new Color(color.r, color.g, color.b, 0.55f);
        }

        static Mesh BuildArc(int deg)
        {
            const int seg = 18;
            var verts = new Vector3[(seg + 1) * 2];
            var tris = new int[seg * 6];
            for (int i = 0; i <= seg; i++)
            {
                float a = Mathf.Deg2Rad * (-deg * 0.5f + deg * i / (float)seg);
                var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                verts[i * 2] = dir * 0.55f;
                verts[i * 2 + 1] = dir * 1f;
                if (i < seg)
                {
                    int v = i * 2, k = i * 6;
                    tris[k] = v; tris[k + 1] = v + 1; tris[k + 2] = v + 3;
                    tris[k + 3] = v; tris[k + 4] = v + 3; tris[k + 5] = v + 2;
                }
            }
            var m = new Mesh { name = "Arc" + deg, vertices = verts, triangles = tris };
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
