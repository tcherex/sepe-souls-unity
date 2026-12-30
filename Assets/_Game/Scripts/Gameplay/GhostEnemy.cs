using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Tcherex.SepeSouls
{
    public enum GhostMode { Patrol, Chase, Windup, Lunge, Recover, Stun, Dead }

    /// <summary>
    /// Alma penada: patrulha, persegue, avisa (olhos vermelhos e corpo piscando) e investe.
    /// Porte do Ghost.ts. Ela mesma brilha: tem uma Light 2D ciano que ilumina as ruínas ao redor.
    /// </summary>
    public sealed class GhostEnemy : MonoBehaviour
    {
        public SpriteRenderer body;
        public Light2D glow;
        public Sprite idle, idle2, wind, att;
        public float spawnX, minX, maxX;

        public float Hp { get; private set; } = GhostTuning.Hp;
        public GhostMode Mode { get; private set; } = GhostMode.Patrol;
        public bool Alive => Mode != GhostMode.Dead;
        public bool IsAttacking => Mode == GhostMode.Lunge;

        float _t, _life, _vx, _baseY, _dieT, _glowBase;
        int _dir = 1;
        bool _pendingRespawn;
        static readonly Color Danger = Pal.Perigo.ToColor();

        GhostTuning.Spawn Spawn => new GhostTuning.Spawn(spawnX, minX, maxX);

        void Awake()
        {
            _baseY = World.GroundTop + GhostTuning.HoverAboveGround;
            _life = Random.value * 1f;
            if (glow != null) _glowBase = glow.intensity;
        }

        public Rect HurtRect
        {
            get
            {
                var p = transform.position;
                return new Rect(p.x - U.Px(13), p.y - U.Px(24), U.Px(26), U.Px(46));
            }
        }

        public void Tick(float dt, PlayerController player)
        {
            if (Mode == GhostMode.Dead)
            {
                if (_dieT < 0.38f)
                {
                    _dieT += dt;
                    float k = Mathf.Clamp01(_dieT / 0.38f);
                    transform.localScale = new Vector3(1f + 0.6f * k * k, 1f - 0.6f * k * k, 1f);
                    SetAlpha(0.85f * (1f - k));
                    if (glow != null) glow.intensity = _glowBase * (1f - k);
                    if (k >= 1f) body.enabled = false;
                }
                if (_pendingRespawn) ResetAwayFrom(player.transform.position.x);
                return;
            }
            _t += dt;
            _life += dt;
            var pp = player.transform.position;
            float dx = pp.x - transform.position.x;
            float adx = Mathf.Abs(dx);
            float ady = Mathf.Abs(pp.y + U.Px(30) - transform.position.y);
            bool sees = !player.IsDead && adx < GhostTuning.DetectX && ady < GhostTuning.DetectY;
            Sprite frame = Mathf.FloorToInt(_life / 0.3f) % 2 == 0 ? idle : idle2;
            Color tint = Color.white;

            switch (Mode)
            {
                case GhostMode.Patrol:
                    _vx = _dir * GhostTuning.PatrolSpeed;
                    if (transform.position.x <= minX) _dir = 1;
                    if (transform.position.x >= maxX) _dir = -1;
                    if (sees) SetMode(GhostMode.Chase);
                    break;
                case GhostMode.Chase:
                    _dir = dx > 0 ? 1 : dx < 0 ? -1 : _dir;
                    _vx = _dir * GhostTuning.ChaseSpeed;
                    if (adx < GhostTuning.AttackRangeX && ady < GhostTuning.AttackRangeY) SetMode(GhostMode.Windup);
                    else if (!sees && adx > GhostTuning.DetectX * 1.3f) SetMode(GhostMode.Patrol);
                    if (player.IsDead) SetMode(GhostMode.Patrol);
                    break;
                case GhostMode.Windup:
                    _vx = -_dir * U.Px(20);
                    frame = wind;
                    if (Mathf.FloorToInt(_t / 0.09f) % 2 == 0) tint = Danger;
                    if (_t >= GhostTuning.Windup)
                    {
                        _dir = dx > 0 ? 1 : dx < 0 ? -1 : _dir;
                        SetMode(GhostMode.Lunge);
                        Sfx.Play("ghost", 0.4f);
                    }
                    break;
                case GhostMode.Lunge:
                    frame = att;
                    _vx = _dir * GhostTuning.LungeSpeed;
                    if (_t >= GhostTuning.LungeDuration) SetMode(GhostMode.Recover);
                    break;
                case GhostMode.Recover:
                    _vx *= Mathf.Pow(0.85f, dt * 60f);
                    if (_t >= GhostTuning.Recover) SetMode(GhostMode.Chase);
                    break;
                case GhostMode.Stun:
                    _vx *= Mathf.Pow(0.86f, dt * 60f);
                    if (_t >= GhostTuning.HitStun) SetMode(GhostMode.Chase);
                    break;
            }

            var p = transform.position;
            p.x = Mathf.Clamp(p.x + _vx * dt, minX - U.Px(80), maxX + U.Px(80));
            p.y = _baseY + Mathf.Sin(_life / 0.32f) * U.Px(6);
            transform.position = p;
            if (frame != null && body.sprite != frame) body.sprite = frame;
            body.flipX = _dir < 0;
            tint.a = 0.85f;
            body.color = tint;
            if (glow != null)
            {
                glow.transform.localPosition = new Vector3(_dir * U.Px(4), U.Px(10), 0f);
                glow.color = Mode == GhostMode.Windup || Mode == GhostMode.Lunge
                    ? Color.Lerp(Pal.Espectro.ToColor(), Danger, 0.6f)
                    : Pal.Espectro.ToColor();
            }
        }

        void SetMode(GhostMode m)
        {
            Mode = m;
            _t = 0f;
        }

        void SetAlpha(float a)
        {
            var c = body.color; c.a = a; body.color = c;
        }

        /// <summary>Retorna true se morreu com o golpe.</summary>
        public bool Hurt(float dmg, float fromX, bool heavy)
        {
            if (Mode == GhostMode.Dead) return false;
            Hp -= dmg;
            if (Hp <= 0f)
            {
                Die();
                return true;
            }
            if (Mode != GhostMode.Lunge || heavy)
            {
                SetMode(GhostMode.Stun);
                _vx = Mathf.Sign(transform.position.x - fromX) * GhostTuning.Knockback * (heavy ? 1.6f : 1f);
            }
            return false;
        }

        void Die()
        {
            Mode = GhostMode.Dead;
            _dieT = 0f;
            Sfx.Play("ghostdie", 0.5f);
        }

        /// <summary>
        /// Renasce no ponto de patrulha mais distante do jogador. Se nenhum estiver a pelo menos
        /// SafeRespawnDist, fica invisível e tenta de novo a cada quadro até o jogador se afastar.
        /// </summary>
        public void ResetAwayFrom(float avoidX)
        {
            var point = RespawnRules.PickGhostPoint(Spawn, avoidX, GhostTuning.SafeRespawnDist);
            if (point.HasValue)
            {
                _pendingRespawn = false;
                Hp = GhostTuning.Hp;
                Mode = GhostMode.Patrol;
                _t = 0f;
                _vx = 0f;
                _dieT = 0f;
                transform.position = new Vector3(point.Value, _baseY, transform.position.z);
                transform.localScale = Vector3.one;
                body.enabled = true;
                body.color = new Color(1, 1, 1, 0.85f);
                if (glow != null) glow.intensity = _glowBase;
                return;
            }
            Mode = GhostMode.Dead;
            _dieT = 1f;
            body.enabled = false;
            if (glow != null) glow.intensity = 0f;
            _pendingRespawn = true;
        }
    }
}
