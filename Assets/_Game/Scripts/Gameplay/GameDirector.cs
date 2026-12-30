using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tcherex.SepeSouls
{
    public enum GameState { Title, Playing, Paused, Dead, Won }

    /// <summary>
    /// Orquestra a partida: estados (título, jogo, pausa, queda, vitória), combate, checkpoint,
    /// arena do Boitatá, hitstop e tremor. Faz o papel do GameScene.ts da versão web.
    /// </summary>
    public sealed class GameDirector : MonoBehaviour
    {
        public static GameDirector I { get; private set; }

        public PlayerController player;
        public GhostEnemy[] ghosts;
        public BoitataBoss boss;
        public FogaoCheckpoint fogao;
        public FireBarrier barrier;
        public CameraRig cameraRig;
        public ParticleSystem sparks;
        public ParticleSystem healChips;

        public GameState State { get; private set; } = GameState.Title;
        public bool BossBarVisible { get; private set; }
        public int Deaths { get; private set; }
        public float RunTime => (_endTime > 0f ? _endTime : Time.time) - _startTime;
        public float DeadFor { get; private set; }
        public float DamageFlash { get; private set; }
        public bool ShowFps { get; private set; }
        public bool PromptVisible => player != null && player.NearInteract && State == GameState.Playing;

        readonly List<Fireball> _fireballs = new List<Fireball>();
        float _startTime, _endTime, _wonAt = -1f;
        Coroutine _hitstop;
        static bool s_skipTitle; // reiniciar (R) pula a tela de título

        void Awake()
        {
            I = this;
            Time.timeScale = 1f;
            Application.targetFrameRate = 60;
        }

        void Start()
        {
            player.OnInteract += InteractCheckpoint;
            player.OnHealed += () => Emit(healChips, player.Center + Vector2.up * 0.4f, 10);
            player.Respawn(new Vector2(World.PlayerStartX, World.GroundTop + 0.05f));
            player.Freeze(0f);
            foreach (var g in ghosts) g.ResetAwayFrom(-999f);
            cameraRig.SnapToTarget();
            if (s_skipTitle) { s_skipTitle = false; BeginRun(); }
        }

        void BeginRun()
        {
            State = GameState.Playing;
            _startTime = Time.time;
            _endTime = 0f;
            player.Freeze(0.01f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (DamageFlash > 0f) DamageFlash -= Time.unscaledDeltaTime;

            switch (State)
            {
                case GameState.Title:
                    player.Tick(dt, false);
                    if (GameInput.ConfirmPressed) BeginRun();
                    break;

                case GameState.Paused:
                    if (GameInput.PausePressed) { State = GameState.Playing; Time.timeScale = 1f; }
                    else if (GameInput.TogglePressed) GameSettings.ReduceShake = !GameSettings.ReduceShake;
                    else if (GameInput.RestartPressed) Restart();
                    break;

                case GameState.Playing:
                    if (GameInput.PausePressed) { State = GameState.Paused; Time.timeScale = 0f; break; }
                    if (GameInput.RestartPressed) { Restart(); break; }
                    DebugKeys();
                    TickWorld(dt, true);
                    break;

                case GameState.Dead:
                    TickWorld(dt, false);
                    DeadFor += dt;
                    if (DeadFor > FxTuning.DeathOverlayDelay && (GameInput.ConfirmPressed || DeadFor > FxTuning.DeathAutoRespawn))
                        RespawnAtCheckpoint();
                    if (GameInput.RestartPressed) Restart();
                    break;

                case GameState.Won:
                    TickWorld(dt, false);
                    if (Time.time - _wonAt > 1f && (GameInput.ConfirmPressed || GameInput.RestartPressed)) Restart();
                    break;
            }

            float fireVol = 0f;
            if (fogao.Lit)
                fireVol = Mathf.Clamp01(1f - Mathf.Abs(player.transform.position.x - fogao.transform.position.x) / 14f) * 0.35f;
            Sfx.SetFireLoop(fireVol);
        }

        void TickWorld(float dt, bool input)
        {
            player.Tick(dt, input && State == GameState.Playing);
            foreach (var g in ghosts) g.Tick(dt, player);
            boss.Tick(dt, player);
            for (int i = _fireballs.Count - 1; i >= 0; i--)
            {
                var fb = _fireballs[i];
                if (fb == null || !fb.Alive) { _fireballs.RemoveAt(i); continue; }
                fb.Tick(dt);
                if (fb != null && fb.Alive && CircleOverlapsRect(fb.transform.position, fb.Radius, player.BodyRect))
                {
                    HurtPlayer(BossTuning.FireballDamage, fb.transform.position.x);
                    fb.Explode();
                }
            }
            if (State != GameState.Playing) return;

            // checkpoint
            float dx = Mathf.Abs(player.transform.position.x - fogao.transform.position.x);
            player.NearInteract = dx < PlayerTuning.InteractRange && player.transform.position.y < World.GroundTop + 0.5f;

            // arena
            if (boss.Mode == BossMode.Dormant && !boss.Defeated && player.transform.position.x > World.ArenaTriggerX)
            {
                barrier.Close();
                boss.Awaken();
                BossBarVisible = true;
            }

            Combat();
        }

        void Combat()
        {
            if (player.AttackActive)
            {
                var hit = player.AttackHitbox;
                foreach (var g in ghosts)
                {
                    if (!g.Alive || player.HasHit(g) || !hit.Overlaps(g.HurtRect)) continue;
                    player.MarkHit(g);
                    g.Hurt(player.AttackDamage, player.transform.position.x, player.IsHeavyHit);
                    OnHitLanded(g.HurtRect.center, player.IsHeavyHit);
                }
                if (boss.Vulnerable && !player.HasHit(boss))
                {
                    foreach (var (c, r) in boss.HitCircles())
                    {
                        if (!CircleOverlapsRect(c, r, hit)) continue;
                        player.MarkHit(boss);
                        if (boss.Hurt(player.AttackDamage)) OnHitLanded(ClosestPoint(hit, c), player.IsHeavyHit);
                        break;
                    }
                }
            }

            foreach (var g in ghosts)
                if (g.IsAttacking && g.HurtRect.Overlaps(player.BodyRect))
                    HurtPlayer(GhostTuning.Damage, g.transform.position.x);

            if (boss.DealsContactDamage)
                foreach (var (c, r) in boss.HitCircles())
                    if (CircleOverlapsRect(c, r, player.BodyRect))
                    {
                        HurtPlayer(BossTuning.ChargeDamage, c.x);
                        break;
                    }
        }

        void HurtPlayer(float dmg, float fromX)
        {
            if (State == GameState.Won || State == GameState.Title) return;
            if (!player.TakeDamage(dmg, fromX)) return;
            Shake(FxTuning.ShakeStrong, FxTuning.ShakeStrongTime);
            DamageFlash = 0.18f;
            if (player.IsDead) OnPlayerDied();
        }

        void OnHitLanded(Vector2 at, bool heavy)
        {
            Emit(sparks, at, heavy ? 16 : 9);
            Shake(heavy ? FxTuning.ShakeStrong : FxTuning.ShakeLight, heavy ? FxTuning.ShakeStrongTime : FxTuning.ShakeLightTime);
            Sfx.Play(heavy ? "heavy" : "hit", 0.6f);
            Hitstop(heavy ? FxTuning.HitstopHeavy : FxTuning.Hitstop);
        }

        void InteractCheckpoint()
        {
            bool first = !fogao.Lit;
            fogao.SetLit(true);
            player.RestoreAll();
            player.Freeze(0.6f);
            Emit(healChips, player.Center, 14);
            Sfx.Play(first ? "ignite" : "rest", 0.6f);
            if (!first)
                foreach (var g in ghosts) g.ResetAwayFrom(player.transform.position.x);
        }

        void OnPlayerDied()
        {
            State = GameState.Dead;
            DeadFor = 0f;
            Deaths++;
        }

        void RespawnAtCheckpoint()
        {
            Vector2 at = fogao.Lit ? fogao.RespawnPoint : new Vector2(World.PlayerStartX, World.GroundTop + 0.05f);
            player.Respawn(at);
            foreach (var g in ghosts) g.ResetAwayFrom(at.x);
            boss.ResetBoss();
            barrier.Open();
            BossBarVisible = false;
            ClearFireballs();
            cameraRig.SnapToTarget();
            State = GameState.Playing;
        }

        public void OnBossDefeated()
        {
            barrier.Open();
            BossBarVisible = false;
            ClearFireballs();
            State = GameState.Won;
            _wonAt = Time.time;
            _endTime = Time.time;
            Sfx.Play("victory", 0.6f);
        }

        void Restart()
        {
            Time.timeScale = 1f;
            s_skipTitle = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex >= 0
                ? SceneManager.GetActiveScene().buildIndex
                : 0);
        }

        void DebugKeys()
        {
            if (GameInput.DebugKey(1)) { if (boss.Active) boss.Hurt(99999f); else OnBossDefeated(); }
            if (GameInput.DebugKey(2)) { player.Kill(); OnPlayerDied(); }
            if (GameInput.DebugKey(3))
            {
                if (boss.Active) { boss.ResetBoss(); barrier.Open(); BossBarVisible = false; }
                player.Respawn(new Vector2(U.Px(2620), World.GroundTop + 0.05f));
                cameraRig.SnapToTarget();
            }
            if (GameInput.DebugKey(4)) ShowFps = !ShowFps;
        }

        // ------------------------------------------------------------ serviços

        public void RegisterFireball(Fireball fb) => _fireballs.Add(fb);

        public void OnFireballExploded(Fireball fb)
        {
            Emit(sparks, fb.transform.position, 12);
            Sfx.Play("boom", 0.3f);
            Shake(FxTuning.ShakeLight, FxTuning.ShakeLightTime);
        }

        void ClearFireballs()
        {
            foreach (var fb in _fireballs) if (fb != null) Destroy(fb.gameObject);
            _fireballs.Clear();
        }

        public void Shake(float amp, float dur) => cameraRig.Shake(amp, dur);

        public void Hitstop(float seconds)
        {
            if (_hitstop != null) StopCoroutine(_hitstop);
            _hitstop = StartCoroutine(HitstopRoutine(seconds));
        }

        IEnumerator HitstopRoutine(float seconds)
        {
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(seconds);
            if (State != GameState.Paused) Time.timeScale = 1f;
            _hitstop = null;
        }

        static void Emit(ParticleSystem ps, Vector2 at, int count)
        {
            if (ps == null) return;
            var ep = new ParticleSystem.EmitParams { position = at, applyShapeToPosition = true };
            ps.Emit(ep, count);
        }

        static bool CircleOverlapsRect(Vector2 c, float r, Rect rect)
        {
            var p = ClosestPoint(rect, c);
            return (p - c).sqrMagnitude <= r * r;
        }

        static Vector2 ClosestPoint(Rect rect, Vector2 c) =>
            new Vector2(Mathf.Clamp(c.x, rect.xMin, rect.xMax), Mathf.Clamp(c.y, rect.yMin, rect.yMax));
    }
}
