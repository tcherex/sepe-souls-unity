using System;

namespace Tcherex.SepeSouls
{
    /// <summary>Fôlego: gastar trava a recarga por um instante; depois volta aos poucos.</summary>
    public sealed class StaminaPool
    {
        public float Max { get; }
        public float Current { get; private set; }
        public float RegenPerSecond { get; }
        public float RegenDelay { get; }
        float _delay;

        public StaminaPool(float max, float regenPerSecond, float regenDelay)
        {
            Max = max; Current = max; RegenPerSecond = regenPerSecond; RegenDelay = regenDelay;
        }

        public bool HasAny => Current > 0f;
        public float Fraction => Max <= 0 ? 0 : Current / Max;

        /// <summary>Como na versão web: basta ter algum fôlego para agir; o valor nunca fica negativo.</summary>
        public bool TrySpend(float amount)
        {
            if (Current <= 0f) return false;
            Current = Math.Max(0f, Current - amount);
            _delay = RegenDelay;
            return true;
        }

        /// <param name="canRegen">falso enquanto ataca ou esquiva</param>
        public void Tick(float dt, bool canRegen)
        {
            if (_delay > 0f) { _delay -= dt; return; }
            if (canRegen) Current = Math.Min(Max, Current + RegenPerSecond * dt);
        }

        public void Refill() { Current = Max; _delay = 0f; }
    }

    public sealed class Health
    {
        public float Max { get; }
        public float Current { get; private set; }
        public Health(float max) { Max = max; Current = max; }
        public bool IsDead => Current <= 0f;
        public float Fraction => Max <= 0 ? 0 : Current / Max;

        /// <returns>true se este dano matou</returns>
        public bool Damage(float amount)
        {
            if (IsDead) return false;
            Current = Math.Max(0f, Current - amount);
            return IsDead;
        }

        public void Heal(float amount) { if (!IsDead) Current = Math.Min(Max, Current + amount); }
        public void Restore() => Current = Max;
        public void Kill() => Current = 0f;
    }

    public sealed class FlaskPouch
    {
        public int Max { get; }
        public int Charges { get; private set; }
        public int Used { get; private set; }
        public FlaskPouch(int max) { Max = max; Charges = max; }

        public bool TryUse()
        {
            if (Charges <= 0) return false;
            Charges--; Used++;
            return true;
        }

        public void Refill() => Charges = Max;
        public void ResetStats() => Used = 0;
    }

    public static class RespawnRules
    {
        /// <summary>
        /// Escolhe, entre o ponto de nascimento e as pontas da patrulha, o mais longe do jogador.
        /// Devolve null se nenhum estiver a pelo menos <paramref name="minDistance"/>: a alma espera.
        /// </summary>
        public static float? PickGhostPoint(GhostTuning.Spawn spawn, float playerX, float minDistance)
        {
            float best = spawn.X;
            foreach (var p in new[] { spawn.MinX, spawn.MaxX })
                if (Math.Abs(p - playerX) > Math.Abs(best - playerX)) best = p;
            return Math.Abs(best - playerX) >= minDistance ? best : (float?)null;
        }
    }

    public static class ComboRules
    {
        public static bool IsActive(int combo, float t) =>
            t >= PlayerTuning.AttackActiveFrom[combo] && t <= PlayerTuning.AttackActiveTo[combo];

        public static bool CanChain(int combo, bool queued, bool hasStamina) =>
            queued && combo < 2 && hasStamina;
    }

    public static class BossRules
    {
        public static int Phase(float hp, float maxHp) => hp / maxHp <= BossTuning.Phase2At ? 1 : 0;
    }
}
