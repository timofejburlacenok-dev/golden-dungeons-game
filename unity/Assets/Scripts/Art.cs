using System.Collections.Generic;
using UnityEngine;

namespace GoldenDungeons
{
    /// <summary>
    /// Вся графика игры собирается из примитивов в коде — ассеты не нужны.
    /// </summary>
    public static class Art
    {
        public static Mesh Cube, Sphere, Cylinder;
        public static readonly Color Gold = new Color(1f, 0.76f, 0.18f);
        public static readonly Color DarkGold = new Color(0.62f, 0.43f, 0.08f);

        static Shader litShader, unlitShader;
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
        static bool ready;

        public static void Init()
        {
            if (ready) return;
            ready = true;
            Cube = GrabMesh(PrimitiveType.Cube);
            Sphere = GrabMesh(PrimitiveType.Sphere);
            Cylinder = GrabMesh(PrimitiveType.Cylinder);

            litShader = Shader.Find("Standard");
            if (litShader == null) litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (litShader == null)
            {
                var m = Resources.Load<Material>("GD_Standard");
                if (m != null) litShader = m.shader;
            }
            unlitShader = Shader.Find("Sprites/Default");
            if (unlitShader == null)
            {
                var m = Resources.Load<Material>("GD_Unlit");
                if (m != null) unlitShader = m.shader;
            }
            if (unlitShader == null) unlitShader = litShader;
        }

        static Mesh GrabMesh(PrimitiveType t)
        {
            var g = GameObject.CreatePrimitive(t);
            var mesh = g.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(g);
            return mesh;
        }

        /// <summary>Освещаемый материал (кэшируется).</summary>
        public static Material Lit(Color c, float metallic = 0f, float smooth = 0.15f, float emission = 0f)
        {
            string key = $"{c.r:F3}|{c.g:F3}|{c.b:F3}|{c.a:F2}|{metallic:F2}|{smooth:F2}|{emission:F2}";
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(litShader);
            SetColor(m, c);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (emission > 0f && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * emission);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            cache[key] = m;
            return m;
        }

        /// <summary>Неосвещаемый полупрозрачный материал. Вызывающий владеет им (можно менять альфу).</summary>
        public static Material Unlit(Color c)
        {
            var m = new Material(unlitShader);
            SetColor(m, c);
            return m;
        }

        public static void SetColor(Material m, Color c)
        {
            if (m.HasProperty("_Color")) m.color = c;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        }

        public static Transform Part(Transform parent, Mesh mesh, Vector3 pos, Vector3 scale, Material mat, Vector3 euler = default)
        {
            var g = new GameObject(mesh != null ? mesh.name : "Part");
            var t = g.transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            t.localRotation = Quaternion.Euler(euler);
            t.localScale = scale;
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            return t;
        }

        public static Transform Box(Transform parent, Vector3 pos, Vector3 scale, Material mat, Vector3 euler = default)
            => Part(parent, Cube, pos, scale, mat, euler);

        public static Transform Ball(Transform parent, Vector3 pos, Vector3 scale, Material mat)
            => Part(parent, Sphere, pos, scale, mat);

        public static Transform Pivot(Transform parent, Vector3 pos, string name = "Pivot")
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }

        public static Light AddLight(Transform parent, Vector3 pos, Color c, float range, float intensity)
        {
            var t = Pivot(parent, pos, "Light");
            var l = t.gameObject.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            return l;
        }
    }
}
