using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Tcherex.SepeSouls
{
    /// <summary>Barreira de fogo que fecha a arena do Boitatá atrás do jogador.</summary>
    public sealed class FireBarrier : MonoBehaviour
    {
        public Collider2D blocker;
        public SpriteRenderer[] flames;
        public Light2D glow;
        public ParticleSystem embers;
        public bool Closed { get; private set; }
        float _t;

        void Awake() => Open();

        public void Close()
        {
            Closed = true;
            Set(true);
            Sfx.Play("ignite", 0.6f);
        }

        public void Open()
        {
            Closed = false;
            Set(false);
        }

        void Set(bool on)
        {
            if (blocker != null) blocker.enabled = on;
            foreach (var f in flames) f.enabled = on;
            if (glow != null) glow.enabled = on;
            if (embers != null) { if (on) embers.Play(); else embers.Stop(); }
        }

        void Update()
        {
            if (!Closed) return;
            _t += Time.deltaTime;
            for (int i = 0; i < flames.Length; i++)
            {
                float k = Mathf.Sin(_t * (9f + i * 3f) + i) * 0.5f + 0.5f;
                flames[i].color = new Color(1f, 1f, 1f, 0.75f + 0.25f * k);
                flames[i].transform.localScale = new Vector3(1f + 0.05f * k, 1f + 0.08f * (1f - k), 1f);
            }
        }
    }
}
