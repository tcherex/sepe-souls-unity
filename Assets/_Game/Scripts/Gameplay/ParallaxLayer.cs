using UnityEngine;

namespace Tcherex.SepeSouls
{
    /// <summary>
    /// Camada de fundo que se repete na horizontal e anda mais devagar que a câmera.
    /// factor 0 = parada no mundo; 1 = presa à tela. drift = deslocamento próprio (névoa).
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class ParallaxLayer : MonoBehaviour
    {
        public Transform cam;
        [Range(0f, 1.5f)] public float factor = 0.3f;
        [Tooltip("Unidades por segundo")] public float drift;
        public float tileWidth = 40f;

        float _offset;

        void LateUpdate()
        {
            if (cam == null) return;
            _offset += drift * Time.deltaTime;
            float scroll = cam.position.x * factor + _offset;
            float wrapped = Mathf.Repeat(scroll, tileWidth);
            var p = transform.position;
            p.x = cam.position.x - wrapped;
            transform.position = p;
        }
    }
}
