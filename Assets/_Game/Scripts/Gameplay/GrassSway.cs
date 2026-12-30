using UnityEngine;

namespace Tcherex.SepeSouls
{
    /// <summary>Capim balançando no vento (±3°, como na versão web).</summary>
    public sealed class GrassSway : MonoBehaviour
    {
        public float amplitude = 3f;
        public float period = 4f;
        public float phase;

        void Update()
        {
            float a = Mathf.Sin((Time.time + phase) * Mathf.PI * 2f / period) * amplitude;
            transform.localRotation = Quaternion.Euler(0f, 0f, a);
        }
    }
}
