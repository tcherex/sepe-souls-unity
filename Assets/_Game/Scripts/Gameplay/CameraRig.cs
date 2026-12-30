using UnityEngine;

namespace Tcherex.SepeSouls
{
    /// <summary>Câmera que segue o andarilho na horizontal, presa aos limites da área, com tremor de tela.</summary>
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(-50)] // move antes das camadas de parallax
    public sealed class CameraRig : MonoBehaviour
    {
        public Transform target;
        [Tooltip("Suavização por quadro a 60 fps (0.12 na versão web).")]
        public float lerp = 0.12f;
        public float minX = 0f;
        public float maxX = 120f;

        Camera _cam;
        float _shakeTime, _shakeDur, _shakeAmp;
        Vector3 _base;

        void Awake()
        {
            _cam = GetComponent<Camera>();
            _base = transform.position;
        }

        public void SnapToTarget()
        {
            if (target == null) return;
            _base.x = ClampX(target.position.x);
            transform.position = _base;
        }

        public void Shake(float amplitude, float duration)
        {
            if (GameSettings.ReduceShake) return;
            if (amplitude >= _shakeAmp || _shakeTime <= 0f)
            {
                _shakeAmp = amplitude; _shakeDur = duration; _shakeTime = duration;
            }
        }

        float ClampX(float x)
        {
            float half = _cam.orthographicSize * _cam.aspect;
            return Mathf.Clamp(x, minX + half, Mathf.Max(minX + half, maxX - half));
        }

        void LateUpdate()
        {
            if (target != null)
            {
                float k = 1f - Mathf.Pow(1f - lerp, Time.unscaledDeltaTime * 60f);
                _base.x = Mathf.Lerp(_base.x, ClampX(target.position.x), k);
            }
            Vector3 p = _base;
            if (_shakeTime > 0f)
            {
                _shakeTime -= Time.unscaledDeltaTime;
                float a = _shakeAmp * Mathf.Clamp01(_shakeTime / Mathf.Max(0.0001f, _shakeDur));
                p += (Vector3)(Random.insideUnitCircle * a);
            }
            // Arredonda para a grade de 2 px da arte (1/16 de unidade) para o pixel não "nadar".
            const float grid = 1f / 16f;
            p.x = Mathf.Round(p.x / grid) * grid;
            p.y = Mathf.Round(p.y / grid) * grid;
            transform.position = p;
        }
    }
}
