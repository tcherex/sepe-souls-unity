using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tcherex.SepeSouls
{
    public enum PlayerState { Move, Attack, Roll, Heal, Hurt, Dead, Frozen }

    [Serializable]
    public struct PlayerSprites
    {
        public Sprite idle, idle2, run1, run2, jump, att1, att2, att3, heal, hurt, roll;
    }

    /// <summary>
    /// O Andarilho: poncho ocre, chapéu de aba larga e facão. Porte direto do Player.ts da versão web:
    /// pulo com coyote time e buffer, combo de 3 golpes, esquiva com invencibilidade, frasco de cura e fôlego.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public sealed class PlayerController : MonoBehaviour
    {
        public SpriteRenderer visual;
        public SpriteRenderer slash;
        public PlayerSprites sprites;

        public readonly Health Health = new Health(PlayerTuning.MaxHp);
        public readonly StaminaPool Stamina = new StaminaPool(PlayerTuning.MaxStamina, PlayerTuning.StaminaRegen, PlayerTuning.StaminaRegenDelay);
        public readonly FlaskPouch Flasks = new FlaskPouch(PlayerTuning.Flasks);

        public PlayerState State { get; private set; } = PlayerState.Move;
        public int Facing { get; private set; } = 1;
        public int Combo { get; private set; }
        public bool IsDead => State == PlayerState.Dead;
        /// <summary>Definido pelo diretor quando há algo interagível por perto.</summary>
        public bool NearInteract { get; set; }
        public event Action OnInteract;
        public event Action OnHealed;

        Rigidbody2D _rb;
        BoxCollider2D _col;
        float _t, _animT, _iframes, _coyote, _jumpBuffer, _attackBuffer, _frozenFor, _deathSpin;
        bool _comboQueued, _healed, _grounded;
        int _rollDir = 1;
        readonly HashSet<object> _hitThisSwing = new HashSet<object>();
        readonly RaycastHit2D[] _hits = new RaycastHit2D[4];
        ContactFilter2D _solidFilter;

        void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _col = GetComponent<BoxCollider2D>();
            _rb.gravityScale = World.Gravity / Mathf.Abs(Physics2D.gravity.y);
            _rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _col.sharedMaterial = new PhysicsMaterial2D("SemAtrito") { friction = 0f, bounciness = 0f };
            _solidFilter = new ContactFilter2D { useTriggers = false };
            _solidFilter.SetLayerMask(Physics2D.AllLayers);
        }

        // ------------------------------------------------------------ consultas do diretor

        public bool AttackActive => State == PlayerState.Attack && ComboRules.IsActive(Combo, _t);
        public float AttackDamage => PlayerTuning.AttackDamage[Combo];
        public bool IsHeavyHit => Combo == 2;
        public bool HasHit(object target) => _hitThisSwing.Contains(target);
        public void MarkHit(object target) => _hitThisSwing.Add(target);

        public Rect AttackHitbox
        {
            get
            {
                float range = PlayerTuning.AttackRange * (Combo == 2 ? 1.15f : 1f);
                float h = PlayerTuning.AttackHeight;
                float cy = transform.position.y + U.Px(34);
                float x = Facing > 0 ? transform.position.x - U.Px(6) : transform.position.x - range + U.Px(6);
                return new Rect(x, cy - h / 2f, range, h);
            }
        }

        public Rect BodyRect
        {
            get
            {
                var b = _col.bounds;
                return new Rect(b.min.x, b.min.y, b.size.x, b.size.y);
            }
        }

        public Vector2 Center => BodyRect.center;

        // ------------------------------------------------------------ ciclo

        void FixedUpdate()
        {
            _grounded = CheckGround();
            var v = _rb.GetVelocity();
            if (v.y < -U.Px(1200)) _rb.SetVelocity(new Vector2(v.x, -U.Px(1200)));
        }

        bool CheckGround()
        {
            int n = _col.Cast(Vector2.down, _solidFilter, _hits, 0.06f);
            for (int i = 0; i < n; i++)
                if (_hits[i].normal.y > 0.6f) return true;
            return false;
        }

        public void Tick(float dt, bool inputEnabled)
        {
            bool ground = _grounded;
            _t += dt;
            _animT += dt;
            if (_iframes > 0f) _iframes -= dt;
            Stamina.Tick(dt, State != PlayerState.Roll && State != PlayerState.Attack);

            float moveX = inputEnabled ? GameInput.MoveX : 0f;
            bool jumpPressed = inputEnabled && GameInput.JumpPressed;
            bool jumpHeld = inputEnabled && GameInput.JumpHeld;
            bool actionPressed = inputEnabled && GameInput.ActionPressed;
            bool dodgePressed = inputEnabled && GameInput.DodgePressed;
            bool healPressed = inputEnabled && GameInput.HealPressed;

            _coyote = ground ? PlayerTuning.Coyote : _coyote - dt;
            _jumpBuffer = jumpPressed ? PlayerTuning.JumpBuffer : _jumpBuffer - dt;
            _attackBuffer = actionPressed ? PlayerTuning.AttackBuffer : _attackBuffer - dt;

            var vel = _rb.GetVelocity();
            int dir = moveX > 0 ? 1 : moveX < 0 ? -1 : 0;

            switch (State)
            {
                case PlayerState.Move:
                {
                    vel.x = dir * PlayerTuning.Speed * (ground ? 1f : PlayerTuning.AirControl);
                    if (dir != 0) Facing = dir;
                    if (_jumpBuffer > 0f && _coyote > 0f)
                    {
                        vel.y = PlayerTuning.JumpVelocity;
                        _jumpBuffer = 0f;
                        _coyote = 0f;
                    }
                    if (!jumpHeld && vel.y > PlayerTuning.JumpCutMinUpSpeed) vel.y *= PlayerTuning.JumpCutFactor;
                    _rb.SetVelocity(vel);

                    if (_attackBuffer > 0f && NearInteract && ground && OnInteract != null)
                    {
                        _attackBuffer = 0f;
                        OnInteract();
                    }
                    else if (_attackBuffer > 0f && Stamina.HasAny) StartAttack(0);
                    else if (dodgePressed && Stamina.HasAny) StartRoll(dir != 0 ? dir : Facing);
                    else if (healPressed && Flasks.Charges > 0 && ground) StartHeal();

                    if (State == PlayerState.Move)
                    {
                        if (!ground) SetSprite(sprites.jump);
                        else if (dir != 0) SetSprite(Mathf.FloorToInt(_animT / 0.12f) % 2 == 0 ? sprites.run1 : sprites.run2);
                        else SetSprite(Mathf.FloorToInt(_animT / 0.45f) % 2 == 0 ? sprites.idle : sprites.idle2);
                    }
                    break;
                }
                case PlayerState.Attack:
                {
                    int i = Combo;
                    if (ground)
                    {
                        vel.x = _t < PlayerTuning.AttackLungeTime ? Facing * PlayerTuning.AttackLunge[i] : 0f;
                        _rb.SetVelocity(vel);
                    }
                    if (_attackBuffer > 0f && _t > PlayerTuning.ComboInputFrom)
                    {
                        _comboQueued = true;
                        _attackBuffer = 0f;
                    }
                    UpdateSlash();
                    if (_t > PlayerTuning.RollCancelFrom && dodgePressed && Stamina.HasAny)
                    {
                        StartRoll(dir != 0 ? dir : Facing);
                        break;
                    }
                    if (_t >= PlayerTuning.AttackDuration[i])
                    {
                        if (ComboRules.CanChain(i, _comboQueued, Stamina.HasAny)) StartAttack(i + 1);
                        else ToMove();
                    }
                    break;
                }
                case PlayerState.Roll:
                {
                    float k = 1f - _t / PlayerTuning.RollDuration * 0.45f;
                    vel.x = _rollDir * PlayerTuning.RollSpeed * k;
                    _rb.SetVelocity(vel);
                    if (_t >= PlayerTuning.RollDuration) ToMove();
                    break;
                }
                case PlayerState.Heal:
                    vel.x = 0f;
                    _rb.SetVelocity(vel);
                    if (!_healed && _t >= PlayerTuning.HealApplyAt)
                    {
                        _healed = true;
                        Health.Heal(PlayerTuning.FlaskHeal);
                        Sfx.Play("heal");
                        OnHealed?.Invoke();
                    }
                    if (_t >= PlayerTuning.HealDuration) ToMove();
                    break;
                case PlayerState.Hurt:
                    vel.x *= Mathf.Pow(0.9f, dt * 60f);
                    _rb.SetVelocity(vel);
                    if (_t >= PlayerTuning.HurtDuration) ToMove();
                    break;
                case PlayerState.Frozen:
                    vel.x = 0f;
                    _rb.SetVelocity(vel);
                    SetSprite(sprites.idle);
                    if (_frozenFor > 0f && _t >= _frozenFor) ToMove();
                    break;
                case PlayerState.Dead:
                    vel.x = 0f;
                    _rb.SetVelocity(vel);
                    _deathSpin = Mathf.MoveTowards(_deathSpin, 90f, dt * 90f / 0.42f);
                    visual.transform.localRotation = Quaternion.Euler(0, 0, _deathSpin * Facing);
                    break;
            }

            if (State != PlayerState.Attack && slash != null) slash.enabled = false;
            if (State != PlayerState.Roll && State != PlayerState.Dead) visual.transform.localRotation = Quaternion.identity;
            visual.flipX = Facing < 0;
            bool blink = _iframes > 0f && State != PlayerState.Dead && State != PlayerState.Roll;
            var c = visual.color;
            c.a = blink && Mathf.FloorToInt(_iframes / 0.07f) % 2 == 0 ? 0.35f : 1f;
            visual.color = c;
        }

        void SetSprite(Sprite s)
        {
            if (s != null && visual.sprite != s) visual.sprite = s;
        }

        void ToMove()
        {
            State = PlayerState.Move;
            _t = 0f;
        }

        void StartAttack(int i)
        {
            State = PlayerState.Attack;
            Combo = i;
            _t = 0f;
            _comboQueued = false;
            _attackBuffer = 0f;
            _hitThisSwing.Clear();
            Stamina.TrySpend(PlayerTuning.AttackCost);
            SetSprite(i == 0 ? sprites.att1 : i == 1 ? sprites.att2 : sprites.att3);
            Sfx.Play("swing", 0.45f);
        }

        void UpdateSlash()
        {
            if (slash == null) return;
            float a = PlayerTuning.AttackActiveFrom[Combo], b = PlayerTuning.AttackActiveTo[Combo] + 0.06f;
            if (_t < a || _t > b) { slash.enabled = false; return; }
            float k = (_t - a) / (b - a);
            float[] angles = { 0f, 28f, -24f };
            float[] scales = { 1f, 1f, 1.25f };
            slash.enabled = true;
            slash.transform.localPosition = new Vector3(Facing * U.Px(26), U.Px(34), 0f);
            slash.flipX = Facing < 0;
            slash.transform.localRotation = Quaternion.Euler(0, 0, angles[Combo] * Facing);
            slash.transform.localScale = Vector3.one * scales[Combo];
            var c = slash.color; c.a = 1f - k; slash.color = c;
        }

        void StartRoll(int dir)
        {
            State = PlayerState.Roll;
            _t = 0f;
            _rollDir = dir;
            Facing = dir;
            Stamina.TrySpend(PlayerTuning.RollCost);
            SetSprite(sprites.roll);
            Sfx.Play("dodge", 0.4f);
        }

        void StartHeal()
        {
            if (!Flasks.TryUse()) return;
            State = PlayerState.Heal;
            _t = 0f;
            _healed = false;
            SetSprite(sprites.heal);
        }

        public void Freeze(float seconds)
        {
            State = PlayerState.Frozen;
            _frozenFor = seconds;
            _t = 0f;
        }

        /// <summary>Retorna true se o golpe acertou (não estava invencível).</summary>
        public bool TakeDamage(float amount, float fromX)
        {
            if (State == PlayerState.Dead || _iframes > 0f) return false;
            if (State == PlayerState.Roll && _t < PlayerTuning.RollIFrames) return false;
            _iframes = PlayerTuning.HurtIFrames;
            if (Health.Damage(amount))
            {
                Kill();
                return true;
            }
            State = PlayerState.Hurt;
            _t = 0f;
            float away = Mathf.Sign(transform.position.x - fromX);
            if (Mathf.Approximately(transform.position.x, fromX)) away = -Facing;
            _rb.SetVelocity(new Vector2(away * PlayerTuning.HurtKnockback, PlayerTuning.HurtKnockUp));
            SetSprite(sprites.hurt);
            Sfx.Play("hurt", 0.55f);
            return true;
        }

        public void Kill()
        {
            Health.Kill();
            State = PlayerState.Dead;
            _t = 0f;
            _deathSpin = 0f;
            SetSprite(sprites.hurt);
            if (slash != null) slash.enabled = false;
            Sfx.Play("death", 0.5f);
        }

        public void RestoreAll()
        {
            Health.Restore();
            Stamina.Refill();
            Flasks.Refill();
        }

        public void Respawn(Vector2 position)
        {
            RestoreAll();
            transform.position = position;
            _rb.SetVelocity(Vector2.zero);
            visual.transform.localRotation = Quaternion.identity;
            var c = visual.color; c.a = 1f; visual.color = c;
            _iframes = 0f;
            State = PlayerState.Move;
            _t = 0f;
            Facing = 1;
            SetSprite(sprites.idle);
        }
    }
}
