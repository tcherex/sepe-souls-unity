// Todas as constantes de balanceamento, portadas de src/config/balance.ts do protótipo em Phaser.
// Lá as medidas eram em pixels e milissegundos; aqui viram unidades da Unity (1 u = 32 px) e segundos.
// A conversão fica explícita (Px(...) e Ms(...)) para dar para comparar linha a linha com a versão web.
namespace Tcherex.SepeSouls
{
    public static class U
    {
        public const float PixelsPerUnit = 32f;

        /// <summary>Pixels da versão web para unidades da Unity.</summary>
        public static float Px(float px) => px / PixelsPerUnit;

        /// <summary>Milissegundos para segundos.</summary>
        public static float Ms(float ms) => ms / 1000f;

        /// <summary>Converte um y da versão web (0 no topo, chão em 640) para y da Unity (chão em 0, cresce para cima).</summary>
        public static float WebY(float y) => (World.GroundYWeb - y) / PixelsPerUnit;
    }

    public static class World
    {
        public const float GroundYWeb = 640f;
        public static readonly float Width = U.Px(3840);
        public static readonly float Height = U.Px(720);
        public static readonly float GroundTop = 0f;
        public static readonly float Gravity = U.Px(1500);
        public static readonly float PlayerStartX = U.Px(140);
        public static readonly float CheckpointX = U.Px(2480);
        public static readonly float BossDoorX = U.Px(2720);
        public static readonly float ArenaLeft = U.Px(2760);
        public static readonly float ArenaRight = U.Px(3800);
        public static readonly float ArenaTriggerX = U.Px(2810);
        /// <summary>Metade da altura visível da câmera (720 px de altura, como na versão web).</summary>
        public static readonly float CameraHalfHeight = U.Px(360);
    }

    public static class PlayerTuning
    {
        public const float MaxHp = 100f;
        public const float MaxStamina = 100f;
        public const float StaminaRegen = 55f; // por segundo
        public static readonly float StaminaRegenDelay = U.Ms(550);
        public static readonly float Speed = U.Px(230);
        public const float AirControl = 0.9f;
        public static readonly float JumpVelocity = U.Px(640);
        public const float JumpCutFactor = 0.45f;
        public static readonly float JumpCutMinUpSpeed = U.Px(220);
        public static readonly float Coyote = U.Ms(90);
        public static readonly float JumpBuffer = U.Ms(120);

        // Ataque leve em combo de 3 golpes
        public const float AttackCost = 14f;
        public static readonly float[] AttackDamage = { 12f, 12f, 22f };
        public static readonly float[] AttackDuration = { U.Ms(300), U.Ms(300), U.Ms(420) };
        public static readonly float[] AttackActiveFrom = { U.Ms(70), U.Ms(70), U.Ms(120) };
        public static readonly float[] AttackActiveTo = { U.Ms(170), U.Ms(170), U.Ms(240) };
        public static readonly float[] AttackLunge = { U.Px(90), U.Px(90), U.Px(160) };
        public static readonly float AttackLungeTime = U.Ms(120);
        public static readonly float ComboInputFrom = U.Ms(110);
        public static readonly float AttackRange = U.Px(74);
        public static readonly float AttackHeight = U.Px(76);
        public static readonly float AttackBuffer = U.Ms(180);
        public static readonly float RollCancelFrom = U.Ms(190);

        // Esquiva
        public const float RollCost = 24f;
        public static readonly float RollDuration = U.Ms(320);
        public static readonly float RollIFrames = U.Ms(270);
        public static readonly float RollSpeed = U.Px(430);

        // Frasco de cura
        public const int Flasks = 3;
        public const float FlaskHeal = 45f;
        public static readonly float HealDuration = U.Ms(800);
        public static readonly float HealApplyAt = U.Ms(430);

        // Dano recebido
        public static readonly float HurtDuration = U.Ms(280);
        public static readonly float HurtKnockback = U.Px(260);
        public static readonly float HurtKnockUp = U.Px(220);
        public static readonly float HurtIFrames = U.Ms(750);
        public static readonly float InteractRange = U.Px(70);
    }

    public static class GhostTuning
    {
        public const float Hp = 36f;
        public static readonly float PatrolSpeed = U.Px(55);
        public static readonly float ChaseSpeed = U.Px(120);
        public static readonly float DetectX = U.Px(300);
        public static readonly float DetectY = U.Px(140);
        public static readonly float AttackRangeX = U.Px(86);
        public static readonly float AttackRangeY = U.Px(60);
        public static readonly float Windup = U.Ms(560);
        public static readonly float LungeSpeed = U.Px(400);
        public static readonly float LungeDuration = U.Ms(230);
        public static readonly float Recover = U.Ms(720);
        public const float Damage = 18f;
        public static readonly float HitStun = U.Ms(260);
        public static readonly float Knockback = U.Px(160);
        public static readonly float HoverAboveGround = U.Px(30 + 26);
        public static readonly float SafeRespawnDist = U.Px(300);

        public struct Spawn
        {
            public float X, MinX, MaxX;
            public Spawn(float x, float minX, float maxX) { X = x; MinX = minX; MaxX = maxX; }
        }

        public static readonly Spawn[] Spawns =
        {
            new Spawn(U.Px(900), U.Px(700), U.Px(1150)),
            new Spawn(U.Px(1560), U.Px(1320), U.Px(1800)),
            new Spawn(U.Px(2180), U.Px(1950), U.Px(2380)),
        };
    }

    /// <summary>
    /// Boitatá simplificado para o piloto: investida rasteira e cuspe de fogo em arco,
    /// duas fases. O mergulho/erupção da versão web fica para depois.
    /// </summary>
    public static class BossTuning
    {
        public const float Hp = 420f;
        public const float Phase2At = 0.5f;
        public const int Segments = 14;
        public static readonly float SegmentSpacing = U.Px(30);
        public static readonly float HeadRadius = U.Px(40);
        public const float ContactDamage = 15f;
        public const float ChargeDamage = 24f;
        public const float FireballDamage = 16f;
        public static readonly float IdleY = U.WebY(536);
        public static readonly float IdleDistance = U.Px(230);
        public static readonly float[] IdleTime = { U.Ms(1150), U.Ms(720) };
        public static readonly float[] TelegraphTime = { U.Ms(450), U.Ms(340) };
        public static readonly float[] SpeedMul = { 1f, 1.35f };
        public static readonly float MoveSpeed = U.Px(320);
        public static readonly float IntroTime = U.Ms(1500);
        public static readonly float ChargeY = U.WebY(598);
        public static readonly float ChargeSpeed = U.Px(720);
        public static readonly float ChargePrep = U.Ms(900);
        public static readonly float SpitY = U.WebY(300);
        public static readonly int[] SpitCount = { 3, 5 };
        public static readonly float[] SpitInterval = { U.Ms(200), U.Ms(150) };
        public static readonly float SpitFlightTime = U.Ms(900);
        public static readonly float SpitSpread = U.Px(90);
        public static readonly float FireballGravity = U.Px(900);
        public static readonly float[] RecoverTime = { U.Ms(950), U.Ms(650) };
        public static readonly float RecoverY = U.WebY(566);
        public static readonly float EnrageTime = U.Ms(1100);
        public static readonly float DeathTime = U.Ms(1800);
    }

    public static class FxTuning
    {
        public static readonly float ShakeLight = U.Px(6);
        public static readonly float ShakeStrong = U.Px(14);
        public static readonly float ShakeLightTime = U.Ms(90);
        public static readonly float ShakeStrongTime = U.Ms(180);
        public static readonly float HitFlash = U.Ms(80);
        public static readonly float Hitstop = U.Ms(40);
        public static readonly float HitstopHeavy = U.Ms(60);
        public static readonly float DeathOverlayDelay = U.Ms(900);
        public static readonly float DeathAutoRespawn = U.Ms(3200);
    }
}
