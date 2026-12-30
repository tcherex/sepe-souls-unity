using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Tcherex.SepeSouls
{
    /// <summary>
    /// Fogão de chão: o checkpoint. Apagado, só as brasas brilham. Aceso, a chama ilumina as ruínas
    /// e as colunas projetam sombra. Descansar recupera tudo e vira o ponto de retorno.
    /// </summary>
    public sealed class FogaoCheckpoint : MonoBehaviour
    {
        public Light2D fireLight;
        public Flicker flicker;
        public SpriteRenderer flame;
        public ParticleSystem embers;
        public ParticleSystem smoke;

        public bool Lit { get; private set; }
        float _flameT;

        public Vector2 RespawnPoint => new Vector2(transform.position.x - U.Px(60), World.GroundTop + 0.05f);

        void Awake() => SetLit(false, true);

        public void SetLit(bool lit, bool instant = false)
        {
            Lit = lit;
            if (flame != null) flame.enabled = lit;
            if (flicker != null)
            {
                flicker.baseIntensity = lit ? 1.5f : 0.45f;
                flicker.baseRadius = lit ? 11f : 2.2f;
                flicker.intensityJitter = lit ? 0.3f : 0.12f;
            }
            if (fireLight != null) fireLight.shadowsEnabled = lit;
            if (embers != null) { if (lit) embers.Play(); else embers.Stop(); }
            if (smoke != null) { if (lit) smoke.Play(); else smoke.Stop(); }
        }

        void Update()
        {
            if (flame == null || !flame.enabled) return;
            _flameT += Time.deltaTime;
            float sx = 1f + Mathf.Sin(_flameT * 13f) * 0.06f + (Mathf.PerlinNoise(_flameT * 7f, 0f) - 0.5f) * 0.12f;
            float sy = 1f + Mathf.Sin(_flameT * 9f + 1f) * 0.08f + (Mathf.PerlinNoise(0f, _flameT * 6f) - 0.5f) * 0.18f;
            flame.transform.localScale = new Vector3(sx, sy, 1f);
        }
    }
}
