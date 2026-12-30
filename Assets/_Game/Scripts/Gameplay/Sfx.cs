using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tcherex.SepeSouls
{
    /// <summary>
    /// Sons sintetizados na hora, como na versão web (lá era Web Audio). Nenhum arquivo de áudio externo.
    /// </summary>
    public sealed class Sfx : MonoBehaviour
    {
        static Sfx _i;
        const int Rate = 44100;
        readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        AudioSource _src;
        AudioSource _loop;
        System.Random _rnd = new System.Random(7);

        void Awake()
        {
            _i = this;
            _src = gameObject.AddComponent<AudioSource>();
            _src.playOnAwake = false;
            _loop = gameObject.AddComponent<AudioSource>();
            _loop.playOnAwake = false;
            _loop.loop = true;
            _loop.volume = 0f;
            _loop.clip = Make("crackle", 2f, (t, n) => n * 0.25f * (0.4f + 0.6f * Mathf.PerlinNoise(t * 9f, 0.3f)) * (n > 0.92f || n < -0.92f ? 2.5f : 0.6f));
            _loop.Play();
        }

        public static void Play(string name, float volume = 0.6f)
        {
            if (_i == null) return;
            var clip = _i.Get(name);
            if (clip != null) _i._src.PlayOneShot(clip, volume);
        }

        /// <summary>Estalo de fogo contínuo; volume conforme a distância do fogão aceso.</summary>
        public static void SetFireLoop(float volume)
        {
            if (_i != null) _i._loop.volume = Mathf.MoveTowards(_i._loop.volume, volume, Time.unscaledDeltaTime * 2f);
        }

        AudioClip Get(string name)
        {
            if (_clips.TryGetValue(name, out var c)) return c;
            switch (name)
            {
                case "swing": return Make(name, 0.14f, (t, n) => n * Env(t, 0.01f, 0.14f) * 0.6f * Mathf.Lerp(1f, 0.2f, t / 0.14f));
                case "hit": return Make(name, 0.16f, (t, n) => (Sq(t, 110f - t * 300f) * 0.5f + n * 0.5f) * Env(t, 0.002f, 0.16f));
                case "heavy": return Make(name, 0.24f, (t, n) => (Sq(t, 80f - t * 160f) * 0.6f + n * 0.5f) * Env(t, 0.002f, 0.24f));
                case "hurt": return Make(name, 0.22f, (t, n) => Saw(t, 220f - t * 500f) * 0.5f * Env(t, 0.005f, 0.22f));
                case "dodge": return Make(name, 0.2f, (t, n) => n * 0.5f * Mathf.Sin(Mathf.PI * t / 0.2f));
                case "heal": return Make(name, 0.5f, (t, n) => Mathf.Sin(2 * Mathf.PI * (440f + t * 500f) * t) * 0.35f * Env(t, 0.03f, 0.5f));
                case "ignite": return Make(name, 0.7f, (t, n) => (n * 0.6f * Env(t, 0.02f, 0.7f)) + Mathf.Sin(2 * Mathf.PI * 70f * t) * 0.3f * Env(t, 0.05f, 0.7f));
                case "rest": return Make(name, 0.9f, (t, n) => (Mathf.Sin(2 * Mathf.PI * 330f * t) + Mathf.Sin(2 * Mathf.PI * 495f * t)) * 0.2f * Env(t, 0.1f, 0.9f));
                case "ghost": return Make(name, 0.35f, (t, n) => Mathf.Sin(2 * Mathf.PI * (520f - t * 600f) * t + Mathf.Sin(t * 60f) * 2f) * 0.25f * Env(t, 0.02f, 0.35f));
                case "ghostdie": return Make(name, 0.5f, (t, n) => (Mathf.Sin(2 * Mathf.PI * (700f - t * 1100f) * t) * 0.3f + n * 0.15f) * Env(t, 0.01f, 0.5f));
                case "roar": return Make(name, 1.1f, (t, n) => (Saw(t, 60f + Mathf.Sin(t * 20f) * 8f) * 0.5f + n * 0.35f) * Env(t, 0.08f, 1.1f));
                case "spit": return Make(name, 0.25f, (t, n) => (n * 0.5f + Sq(t, 160f - t * 300f) * 0.25f) * Env(t, 0.005f, 0.25f));
                case "boom": return Make(name, 0.45f, (t, n) => (n * 0.7f + Mathf.Sin(2 * Mathf.PI * 50f * t) * 0.5f) * Env(t, 0.002f, 0.45f));
                case "charge": return Make(name, 0.6f, (t, n) => (n * 0.5f + Saw(t, 90f + t * 120f) * 0.3f) * Env(t, 0.05f, 0.6f));
                case "death": return Make(name, 1.0f, (t, n) => Saw(t, 160f - t * 120f) * 0.35f * Env(t, 0.01f, 1.0f));
                case "victory": return Make(name, 1.6f, (t, n) =>
                    (Mathf.Sin(2 * Mathf.PI * 262f * t) + Mathf.Sin(2 * Mathf.PI * 330f * t) * (t > 0.25f ? 1 : 0) + Mathf.Sin(2 * Mathf.PI * 392f * t) * (t > 0.5f ? 1 : 0)) * 0.18f * Env(t, 0.02f, 1.6f));
            }
            return null;
        }

        AudioClip Make(string name, float seconds, Func<float, float, float> fn)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float noise = (float)(_rnd.NextDouble() * 2.0 - 1.0);
                data[i] = Mathf.Clamp(fn(t, noise), -1f, 1f);
            }
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            _clips[name] = clip;
            return clip;
        }

        static float Env(float t, float attack, float length) =>
            t < attack ? t / attack : Mathf.Clamp01(1f - (t - attack) / Mathf.Max(0.0001f, length - attack));
        static float Sq(float t, float f) => Mathf.Sign(Mathf.Sin(2 * Mathf.PI * f * t));
        static float Saw(float t, float f) => 2f * (t * f - Mathf.Floor(0.5f + t * f));
    }
}
