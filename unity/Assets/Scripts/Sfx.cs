using System.Collections.Generic;
using UnityEngine;

namespace GoldenDungeons
{
    /// <summary>
    /// Процедурные звуки: генерируются при старте, аудиофайлы не нужны.
    /// </summary>
    public static class Sfx
    {
        public static float Volume = 0.55f;
        const int Rate = 22050;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static AudioSource[] pool;
        static int next;

        delegate float Synth(float t);

        public static void Init(GameObject host)
        {
            pool = new AudioSource[12];
            for (int i = 0; i < pool.Length; i++)
            {
                pool[i] = host.AddComponent<AudioSource>();
                pool[i].playOnAwake = false;
                pool[i].spatialBlend = 0f;
            }
            if (clips.Count > 0 && clips.TryGetValue("hit", out var existing) && existing != null) return;
            clips.Clear();
            var rng = new System.Random(7);
            float Noise() => (float)(rng.NextDouble() * 2.0 - 1.0);

            float lp = 0f;
            Add("swing", 0.18f, t => { lp += (Noise() - lp) * 0.3f; return lp * Mathf.Sin(Mathf.PI * t / 0.18f) * 0.8f; });

            float ph = 0f;
            Add("hit", 0.16f, t =>
            {
                ph += (140f - t * 500f) / Rate;
                return Mathf.Sin(ph * Mathf.PI * 2f) * Mathf.Exp(-t * 22f) * 0.9f + Noise() * Mathf.Exp(-t * 45f) * 0.45f;
            });

            float ph2 = 0f;
            Add("hurt", 0.25f, t =>
            {
                ph2 += (230f - t * 420f) / Rate;
                float saw = (ph2 % 1f) * 2f - 1f;
                return saw * Mathf.Exp(-t * 9f) * 0.4f;
            });

            Add("coin", 0.2f, t =>
            {
                float f = t < 0.06f ? 988f : 1319f;
                return Mathf.Sign(Mathf.Sin(t * f * Mathf.PI * 2f)) * 0.16f * Mathf.Exp(-t * 11f);
            });

            float ph3 = 0f;
            Add("bow", 0.16f, t =>
            {
                ph3 += (750f - t * 3000f) / Rate;
                return Mathf.Sin(ph3 * Mathf.PI * 2f) * Mathf.Exp(-t * 18f) * 0.5f + Noise() * Mathf.Exp(-t * 60f) * 0.2f;
            });

            float lp2 = 0f;
            Add("boom", 0.7f, t =>
            {
                lp2 += (Noise() - lp2) * 0.07f;
                return lp2 * Mathf.Exp(-t * 5f) * 2.4f + Mathf.Sin(t * 55f * Mathf.PI * 2f) * Mathf.Exp(-t * 7f) * 0.6f;
            });

            float[] notes = { 523f, 659f, 784f, 1047f };
            Add("level", 0.62f, t =>
            {
                int n = Mathf.Min(3, (int)(t / 0.13f));
                float lt = t - n * 0.13f;
                return Mathf.Sign(Mathf.Sin(t * notes[n] * Mathf.PI * 2f)) * 0.13f * Mathf.Exp(-lt * 6f);
            });

            float ph4 = 0f;
            Add("magic", 0.45f, t =>
            {
                ph4 += (320f + t * 1900f + Mathf.Sin(t * 60f) * 40f) / Rate;
                return Mathf.Sin(ph4 * Mathf.PI * 2f) * 0.3f * (1f - t / 0.45f);
            });

            Add("chest", 0.6f, t =>
            {
                float a = Mathf.Sin(t * 1568f * Mathf.PI * 2f) * Mathf.Exp(-t * 6f) * 0.25f;
                float b = t > 0.1f ? Mathf.Sin(t * 2093f * Mathf.PI * 2f) * Mathf.Exp(-(t - 0.1f) * 5f) * 0.2f : 0f;
                return a + b + Noise() * Mathf.Exp(-t * 40f) * 0.2f;
            });

            float ph5 = 0f;
            Add("death", 0.4f, t =>
            {
                ph5 += (320f - t * 560f) / Rate;
                return ((ph5 % 1f) * 2f - 1f) * Mathf.Exp(-t * 5f) * 0.28f;
            });

            Add("portal", 1.1f, t =>
            {
                float s = Mathf.Sin(t * 220f * 6.283f) + Mathf.Sin(t * 330f * 6.283f) * 0.7f + Mathf.Sin(t * 440f * 6.283f) * 0.5f;
                return s * 0.12f * (0.6f + 0.4f * Mathf.Sin(t * 18f)) * Mathf.Min(1f, (1.1f - t) * 3f) * Mathf.Min(1f, t * 10f);
            });

            float lp3 = 0f;
            Add("dodge", 0.16f, t => { lp3 += (Noise() - lp3) * 0.55f; return lp3 * Mathf.Sin(Mathf.PI * t / 0.16f) * 0.45f; });

            float ph6 = 0f;
            Add("zap", 0.16f, t =>
            {
                ph6 += (950f - t * 3800f) / Rate;
                return Mathf.Sign(Mathf.Sin(ph6 * Mathf.PI * 2f)) * 0.12f * Mathf.Exp(-t * 12f);
            });

            Add("break", 0.22f, t => Noise() * Mathf.Exp(-t * 18f) * (0.5f + 0.5f * Mathf.Sign(Mathf.Sin(t * 90f))) * 0.6f);

            Add("equip", 0.25f, t =>
            {
                float f = t < 0.08f ? 440f : 660f;
                return Mathf.Sin(t * f * Mathf.PI * 2f) * 0.3f * Mathf.Exp(-t * 8f) + Noise() * Mathf.Exp(-t * 50f) * 0.15f;
            });
        }

        static void Add(string name, float dur, Synth f)
        {
            int n = Mathf.CeilToInt(dur * Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(f(i / (float)Rate), -1f, 1f);
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            clips[name] = clip;
        }

        public static void Play(string name, float volume = 1f, float pitchVariance = 0.08f)
        {
            if (pool == null || !clips.TryGetValue(name, out var clip)) return;
            var s = pool[next];
            next = (next + 1) % pool.Length;
            s.pitch = 1f + Random.Range(-pitchVariance, pitchVariance);
            s.PlayOneShot(clip, volume * Volume);
        }
    }
}
