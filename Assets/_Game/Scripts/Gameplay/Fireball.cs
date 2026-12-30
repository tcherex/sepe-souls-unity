using UnityEngine;

namespace Tcherex.SepeSouls
{
    /// <summary>Bola de fogo do Boitatá: voa em arco e explode no chão. Tem uma Light 2D pequena.</summary>
    public sealed class Fireball : MonoBehaviour
    {
        public Vector2 velocity;
        public float gravity = BossTuning.FireballGravity;
        public bool Alive { get; private set; } = true;
        float _life;

        public float Radius => U.Px(12);

        public void Tick(float dt)
        {
            if (!Alive) return;
            _life += dt;
            velocity.y -= gravity * dt;
            transform.position += (Vector3)(velocity * dt);
            transform.Rotate(0, 0, 540f * dt);
            if (transform.position.y <= World.GroundTop + U.Px(10) || _life > 4f) Explode();
        }

        public void Explode()
        {
            if (!Alive) return;
            Alive = false;
            GameDirector.I?.OnFireballExploded(this);
            Destroy(gameObject);
        }
    }
}
