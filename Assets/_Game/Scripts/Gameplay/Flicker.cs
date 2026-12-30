using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Tcherex.SepeSouls
{
    /// <summary>Faz uma Light 2D tremeluzir como fogo (intensidade e raio com ruído).</summary>
    [RequireComponent(typeof(Light2D))]
    public sealed class Flicker : MonoBehaviour
    {
        public float baseIntensity = 1.2f;
        public float intensityJitter = 0.25f;
        public float baseRadius = 8f;
        public float radiusJitter = 0.5f;
        public float speed = 6f;

        Light2D _light;
        float _seed;

        void Awake()
        {
            _light = GetComponent<Light2D>();
            _seed = Random.value * 100f;
        }

        void Update()
        {
            float t = Time.time * speed + _seed;
            float n = Mathf.PerlinNoise(t, _seed) - 0.5f;
            float n2 = Mathf.PerlinNoise(_seed, t * 1.7f) - 0.5f;
            _light.intensity = Mathf.Max(0f, baseIntensity + n * 2f * intensityJitter);
            _light.pointLightOuterRadius = Mathf.Max(0.1f, baseRadius + n2 * 2f * radiusJitter);
        }
    }
}
