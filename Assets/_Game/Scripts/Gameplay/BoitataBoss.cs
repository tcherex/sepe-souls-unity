using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Tcherex.SepeSouls
{
    public enum BossMode { Dormant, Intro, Idle, Telegraph, ChargePrep, Charge, Spit, Recover, Enrage, Dying, Dead }

    /// <summary>
    /// Boitatá, a serpente de fogo, em versão enxuta para o piloto: investida rasteira e cuspe de fogo
    /// em arco, duas fases e janela de punição depois de cada ataque. A cabeça carrega uma Light 2D forte
    /// com sombras, então as colunas da arena projetam sombras que se mexem com ele.
    /// </summary>
    public sealed class BoitataBoss : MonoBehaviour
    {
        public SpriteRenderer head;
        public SpriteRenderer[] segments;
        public Light2D headLight;
        public Flicker headFlicker;
        public SpriteRenderer warnLine;
        public Fireball fireballTemplate;
        public Sprite headSprite, headSprite2, segSprite, segSprite2;

        public float Hp { get; private set; } = BossTuning.Hp;
        public BossMode Mode { get; private set; } = BossMode.Dormant;
        public int Phase => BossRules.Phase(Hp, BossTuning.Hp);
        public bool Active => Mode != BossMode.Dormant && Mode != BossMode.Dead;
        public bool Vulnerable => Mode != BossMode.Dormant && Mode != BossMode.Intro && Mode != BossMode.Dying && Mode != BossMode.Dead;
        public bool Defeated => Mode == BossMode.Dead || Mode == BossMode.Dying;

        readonly List<Vector2> _trail = new List<Vector2>();
        readonly List<(Vector2 c, float r)> _circles = new List<(Vector2, float)>();
        float _t, _hurtFlash, _attackT;
        int _side = 1, _facing = -1, _spitLeft, _enraged;
        bool _nextIsCharge = true;
        BossMode _queued;
        Vector2 _chargeTarget;
        float _baseLightIntensity = 1.6f;

        static float ArenaMid => (World.ArenaLeft + World.ArenaRight) * 0.5f;
        Vector2 Pos { get => transform.position; set => transform.position = new Vector3(value.x, value.y, transform.position.z); }

        void Awake() => ResetBoss();

        public void ResetBoss()
        {
            Hp = BossTuning.Hp;
            Mode = BossMode.Dormant;
            _enraged = 0;
            _t = 0;
            Pos = new Vector2(World.ArenaRight - 6f, -4f);
            _trail.Clear();
            SetVisible(false);
            if (warnLine != null) warnLine.enabled = false;
            if (headFlicker != null) headFlicker.enabled = true;
            ApplySprites();
        }

        void SetVisible(bool v)
        {
            head.enabled = v;
            foreach (var s in segments) s.enabled = v;
            headLight.enabled = v;
            foreach (var s in segments) s.color = Color.white;
            head.color = Color.white;
        }

        void ApplySprites()
        {
            head.sprite = _enraged > 0 ? headSprite2 : headSprite;
            foreach (var s in segments) s.sprite = _enraged > 0 ? segSprite2 : segSprite;
            if (headFlicker != null)
            {
                headFlicker.baseIntensity = _enraged > 0 ? 2.2f : _baseLightIntensity;
                headFlicker.baseRadius = _enraged > 0 ? 13f : 11f;
            }
        }

        public void Awaken()
        {
            if (Mode != BossMode.Dormant) return;
            SetVisible(true);
            Pos = new Vector2(World.ArenaRight - 6f, -4f);
            _trail.Clear();
            SetMode(BossMode.Intro);
            Sfx.Play("roar", 0.7f);
            GameDirector.I?.Shake(FxTuning.ShakeStrong, BossTuning.IntroTime * 0.6f);
        }

        void SetMode(BossMode m)
        {
            Mode = m;
            _t = 0f;
            _attackT = 0f;
        }

        float Mul => BossTuning.SpeedMul[Phase];

        public void Tick(float dt, PlayerController player)
        {
            if (Mode == BossMode.Dormant || Mode == BossMode.Dead) return;
            _t += dt;
            if (_hurtFlash > 0f) _hurtFlash -= dt;
            Vector2 pp = player.transform.position;

            switch (Mode)
            {
                case BossMode.Intro:
                {
                    var target = new Vector2(World.ArenaRight - 6f, BossTuning.IdleY);
                    float k = Mathf.Clamp01(_t / BossTuning.IntroTime);
                    Pos = Vector2.Lerp(new Vector2(target.x, -4f), target, 1f - (1f - k) * (1f - k));
                    _facing = -1;
                    if (k >= 1f) SetMode(BossMode.Idle);
                    break;
                }
                case BossMode.Idle:
                {
                    _side = Pos.x >= pp.x ? 1 : -1;
                    float tx = Mathf.Clamp(pp.x + _side * BossTuning.IdleDistance, World.ArenaLeft + 2f, World.ArenaRight - 2f);
                    var target = new Vector2(tx, BossTuning.IdleY + Mathf.Sin(Time.time * 2f) * 0.3f);
                    Pos = Vector2.MoveTowards(Pos, target, BossTuning.MoveSpeed * Mul * dt);
                    _facing = pp.x < Pos.x ? -1 : 1;
                    if (_t >= BossTuning.IdleTime[Phase])
                    {
                        _queued = _nextIsCharge ? BossMode.ChargePrep : BossMode.Spit;
                        _nextIsCharge = Random.value < (_queued == BossMode.ChargePrep ? 0.3f : 0.7f);
                        SetMode(BossMode.Telegraph);
                    }
                    break;
                }
                case BossMode.Telegraph:
                    _facing = pp.x < Pos.x ? -1 : 1;
                    if (_t >= BossTuning.TelegraphTime[Phase])
                    {
                        if (_queued == BossMode.ChargePrep)
                        {
                            _side = pp.x < ArenaMid ? 1 : -1;
                            _chargeTarget = new Vector2(_side > 0 ? World.ArenaRight - 1.5f : World.ArenaLeft + 1.5f, BossTuning.ChargeY);
                        }
                        else
                        {
                            _spitLeft = BossTuning.SpitCount[Phase];
                        }
                        SetMode(_queued);
                    }
                    break;
                case BossMode.ChargePrep:
                {
                    Pos = Vector2.MoveTowards(Pos, _chargeTarget, BossTuning.MoveSpeed * 2.2f * Mul * dt);
                    _facing = -_side;
                    bool arrived = (Pos - _chargeTarget).sqrMagnitude < 0.01f;
                    if (arrived) _attackT += dt;
                    if (warnLine != null)
                    {
                        warnLine.enabled = arrived && Mathf.FloorToInt(_attackT / 0.12f) % 2 == 0;
                        warnLine.transform.position = new Vector3(ArenaMid, World.GroundTop + U.Px(3), 0f);
                    }
                    if (arrived && _attackT >= BossTuning.ChargePrep / Mul)
                    {
                        if (warnLine != null) warnLine.enabled = false;
                        _chargeTarget = new Vector2(_side > 0 ? World.ArenaLeft + 1.5f : World.ArenaRight - 1.5f, BossTuning.ChargeY);
                        Sfx.Play("charge", 0.6f);
                        SetMode(BossMode.Charge);
                    }
                    break;
                }
                case BossMode.Charge:
                    Pos = Vector2.MoveTowards(Pos, _chargeTarget, BossTuning.ChargeSpeed * Mul * dt);
                    _facing = -_side;
                    if (Mathf.FloorToInt(_t / 0.05f) % 3 == 0) GameDirector.I?.Shake(FxTuning.ShakeLight, 0.05f);
                    if ((Pos - _chargeTarget).sqrMagnitude < 0.01f) SetMode(BossMode.Recover);
                    break;
                case BossMode.Spit:
                {
                    float tx = Mathf.Clamp(pp.x + _side * 5f, World.ArenaLeft + 2f, World.ArenaRight - 2f);
                    var target = new Vector2(tx, BossTuning.SpitY);
                    bool arrived = (Pos - target).sqrMagnitude < 0.25f;
                    Pos = Vector2.MoveTowards(Pos, target, BossTuning.MoveSpeed * 1.4f * Mul * dt);
                    _facing = pp.x < Pos.x ? -1 : 1;
                    if (arrived || _t > 1.2f)
                    {
                        _attackT -= dt;
                        if (_attackT <= 0f && _spitLeft > 0)
                        {
                            SpitAt(pp);
                            _spitLeft--;
                            _attackT = BossTuning.SpitInterval[Phase];
                        }
                        if (_spitLeft <= 0 && _attackT <= 0f) SetMode(BossMode.Recover);
                    }
                    break;
                }
                case BossMode.Recover:
                {
                    var target = new Vector2(Mathf.Clamp(Pos.x, World.ArenaLeft + 2f, World.ArenaRight - 2f), BossTuning.RecoverY);
                    Pos = Vector2.MoveTowards(Pos, target, BossTuning.MoveSpeed * 0.6f * dt);
                    if (_t >= BossTuning.RecoverTime[Phase]) SetMode(BossMode.Idle);
                    break;
                }
                case BossMode.Enrage:
                    Pos += new Vector2(Mathf.Sin(_t * 60f) * 0.02f, 0f);
                    if (_t >= BossTuning.EnrageTime) SetMode(BossMode.Idle);
                    break;
                case BossMode.Dying:
                {
                    float k = Mathf.Clamp01(_t / BossTuning.DeathTime);
                    Pos += Vector2.down * dt * 1.2f;
                    for (int i = 0; i < segments.Length; i++)
                    {
                        float local = Mathf.Clamp01(k * 1.6f - i * 0.04f);
                        segments[i].color = new Color(1f, 1f, 1f, 1f - local);
                        segments[i].transform.localScale = Vector3.one * SegScale(i) * (1f + local * 0.6f);
                    }
                    head.color = new Color(1f, 1f, 1f, 1f - k);
                    headLight.intensity = Mathf.Lerp(2.5f, 0f, k);
                    if (headFlicker != null) headFlicker.enabled = false;
                    if (Mathf.FloorToInt(_t / 0.3f) != Mathf.FloorToInt((_t - dt) / 0.3f) && k < 0.8f)
                    {
                        Sfx.Play("boom", 0.4f);
                        GameDirector.I?.Shake(FxTuning.ShakeLight, 0.12f);
                    }
                    if (k >= 1f)
                    {
                        SetVisible(false);
                        Mode = BossMode.Dead;
                        GameDirector.I?.OnBossDefeated();
                    }
                    break;
                }
            }

            UpdateBody(dt);
        }

        void SpitAt(Vector2 playerPos)
        {
            if (fireballTemplate == null) return;
            var mouth = (Vector2)head.transform.position + new Vector2(_facing * U.Px(50), -U.Px(6));
            float targetX = playerPos.x + Random.Range(-BossTuning.SpitSpread, BossTuning.SpitSpread);
            float T = BossTuning.SpitFlightTime;
            float g = BossTuning.FireballGravity;
            float vx = (targetX - mouth.x) / T;
            float vy = (World.GroundTop - mouth.y + 0.5f * g * T * T) / T;
            var fb = Instantiate(fireballTemplate, mouth, Quaternion.identity);
            fb.gameObject.SetActive(true);
            fb.velocity = new Vector2(vx, vy);
            GameDirector.I?.RegisterFireball(fb);
            Sfx.Play("spit", 0.5f);
        }

        static float SegScale(int i) => Mathf.Lerp(0.85f, 0.32f, i / 13f);

        void UpdateBody(float dt)
        {
            Vector2 hp = Pos;
            if (_trail.Count == 0 || (hp - _trail[0]).sqrMagnitude > 0.0025f) _trail.Insert(0, hp);
            float needed = (segments.Length + 2) * BossTuning.SegmentSpacing;
            // corta o rastro que não é mais necessário
            float acc = 0f;
            for (int i = 1; i < _trail.Count; i++)
            {
                acc += Vector2.Distance(_trail[i - 1], _trail[i]);
                if (acc > needed + 1f)
                {
                    if (i + 1 < _trail.Count) _trail.RemoveRange(i + 1, _trail.Count - (i + 1));
                    break;
                }
            }

            for (int s = 0; s < segments.Length; s++)
            {
                float want = (s + 1) * BossTuning.SegmentSpacing;
                Vector2 p = PointAlongTrail(want, hp);
                float wob = Mathf.Sin(Time.time * 6f - s * 0.6f) * U.Px(4);
                var tr = segments[s].transform;
                tr.position = new Vector3(p.x, p.y + wob, transform.position.z + 0.01f * (s + 1));
                if (Mode != BossMode.Dying) tr.localScale = Vector3.one * SegScale(s);
            }

            head.flipX = _facing < 0;
            head.transform.localPosition = Vector3.zero;
            Color hc = Color.white;
            if (Mode == BossMode.Telegraph && Mathf.FloorToInt(_t / (BossTuning.TelegraphTime[Phase] / 6f)) % 2 == 0)
                hc = Pal.Perigo.ToColor();
            if (_hurtFlash > 0f) hc = new Color(1f, 0.55f, 0.45f);
            if (Mode != BossMode.Dying) head.color = hc;
            float punch = _hurtFlash > 0f ? 1f + _hurtFlash * 1.5f : 1f;
            head.transform.localScale = new Vector3(punch, punch, 1f);
            headLight.transform.position = head.transform.position + new Vector3(0f, U.Px(10), 0f);
        }

        Vector2 PointAlongTrail(float distance, Vector2 fallbackStart)
        {
            if (_trail.Count < 2) return fallbackStart + new Vector2(-_facing * distance, 0f);
            float acc = 0f;
            for (int i = 1; i < _trail.Count; i++)
            {
                float d = Vector2.Distance(_trail[i - 1], _trail[i]);
                if (acc + d >= distance)
                    return Vector2.Lerp(_trail[i - 1], _trail[i], (distance - acc) / Mathf.Max(0.0001f, d));
                acc += d;
            }
            var last = _trail[_trail.Count - 1];
            var dir = (_trail[_trail.Count - 1] - _trail[_trail.Count - 2]).normalized;
            if (dir == Vector2.zero) dir = new Vector2(-_facing, 0f);
            return last + dir * (distance - acc);
        }

        /// <summary>Círculos que recebem golpe: cabeça + 5 primeiros segmentos.</summary>
        public List<(Vector2 c, float r)> HitCircles()
        {
            _circles.Clear();
            _circles.Add(((Vector2)head.transform.position, BossTuning.HeadRadius * 0.9f));
            for (int i = 0; i < Mathf.Min(5, segments.Length); i++)
                _circles.Add(((Vector2)segments[i].transform.position, U.Px(38) * SegScale(i)));
            return _circles;
        }

        public bool DealsContactDamage => Mode == BossMode.Charge;

        /// <summary>Retorna true se o golpe acertou.</summary>
        public bool Hurt(float dmg)
        {
            if (!Vulnerable) return false;
            Hp = Mathf.Max(0f, Hp - dmg);
            _hurtFlash = FxTuning.HitFlash;
            if (Hp <= 0f)
            {
                if (warnLine != null) warnLine.enabled = false;
                SetMode(BossMode.Dying);
                Sfx.Play("roar", 0.8f);
                return true;
            }
            if (Phase == 1 && _enraged == 0)
            {
                _enraged = 1;
                ApplySprites();
                if (warnLine != null) warnLine.enabled = false;
                SetMode(BossMode.Enrage);
                Sfx.Play("roar", 0.8f);
                GameDirector.I?.Shake(FxTuning.ShakeStrong, BossTuning.EnrageTime * 0.7f);
            }
            return true;
        }
    }
}
