using UnityEngine;

namespace Tcherex.SepeSouls
{
    /// <summary>Pequenas diferenças de API entre versões da Unity ficam aqui.</summary>
    public static class Compat
    {
        public static Vector2 GetVelocity(this Rigidbody2D rb)
        {
#if UNITY_6000_0_OR_NEWER
            return rb.linearVelocity;
#else
            return rb.velocity;
#endif
        }

        public static void SetVelocity(this Rigidbody2D rb, Vector2 v)
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = v;
#else
            rb.velocity = v;
#endif
        }

        public static Color ToColor(this uint rgb, float a = 1f) => new Color(Pal.R(rgb), Pal.G(rgb), Pal.B(rgb), a);
    }
}
