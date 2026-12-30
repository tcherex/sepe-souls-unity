using NUnit.Framework;

namespace Tcherex.SepeSouls.Tests
{
    public class RulesTests
    {
        [Test]
        public void Stamina_GastaTravaERecarrega()
        {
            var s = new StaminaPool(100f, 55f, 0.55f);
            Assert.IsTrue(s.TrySpend(24f));
            Assert.AreEqual(76f, s.Current, 1e-4);
            s.Tick(0.5f, true); // ainda no atraso
            Assert.AreEqual(76f, s.Current, 1e-4);
            s.Tick(0.1f, true); // termina o atraso
            s.Tick(1f, true);
            Assert.AreEqual(100f, s.Current, 1e-4);
        }

        [Test]
        public void Stamina_NaoFicaNegativa_EPedeAlgumFolego()
        {
            var s = new StaminaPool(100f, 55f, 0.55f);
            for (int i = 0; i < 10; i++) s.TrySpend(14f);
            Assert.AreEqual(0f, s.Current);
            Assert.IsFalse(s.TrySpend(14f));
        }

        [Test]
        public void Stamina_NaoRecarregaDuranteAtaque()
        {
            var s = new StaminaPool(100f, 55f, 0f);
            s.TrySpend(50f);
            s.Tick(1f, false);
            Assert.AreEqual(50f, s.Current, 1e-4);
        }

        [Test]
        public void Vida_DanoCuraEMorte()
        {
            var h = new Health(100f);
            Assert.IsFalse(h.Damage(60f));
            h.Heal(45f);
            Assert.AreEqual(85f, h.Current, 1e-4);
            Assert.IsTrue(h.Damage(200f));
            h.Heal(50f);
            Assert.AreEqual(0f, h.Current, "morto não cura");
        }

        [Test]
        public void Frascos_TresCargasERecarga()
        {
            var f = new FlaskPouch(3);
            Assert.IsTrue(f.TryUse()); Assert.IsTrue(f.TryUse()); Assert.IsTrue(f.TryUse());
            Assert.IsFalse(f.TryUse());
            Assert.AreEqual(3, f.Used);
            f.Refill();
            Assert.AreEqual(3, f.Charges);
        }

        [Test]
        public void Alma_RenasceNoPontoMaisLonge()
        {
            var spawn = GhostTuning.Spawns[0];
            var p = RespawnRules.PickGhostPoint(spawn, spawn.MinX, GhostTuning.SafeRespawnDist);
            Assert.AreEqual(spawn.MaxX, p.Value, 1e-4);
        }

        [Test]
        public void Alma_EsperaSeOJogadorEstaPerto()
        {
            var spawn = new GhostTuning.Spawn(10f, 9f, 11f);
            Assert.IsNull(RespawnRules.PickGhostPoint(spawn, 10f, 5f));
        }

        [Test]
        public void Combo_JanelaAtivaEEncadeamento()
        {
            Assert.IsFalse(ComboRules.IsActive(0, 0.05f));
            Assert.IsTrue(ComboRules.IsActive(0, 0.1f));
            Assert.IsTrue(ComboRules.IsActive(2, 0.2f));
            Assert.IsTrue(ComboRules.CanChain(1, true, true));
            Assert.IsFalse(ComboRules.CanChain(2, true, true), "o terceiro golpe fecha o combo");
            Assert.IsFalse(ComboRules.CanChain(0, true, false));
        }

        [Test]
        public void Boitata_SegundaFaseNaMetadeDaVida()
        {
            Assert.AreEqual(0, BossRules.Phase(BossTuning.Hp, BossTuning.Hp));
            Assert.AreEqual(1, BossRules.Phase(BossTuning.Hp * 0.5f, BossTuning.Hp));
        }

        [Test]
        public void Conversao_PixelsEChao()
        {
            Assert.AreEqual(1f, U.Px(32f), 1e-5);
            Assert.AreEqual(0f, U.WebY(640f), 1e-5);
            Assert.AreEqual(2f, U.WebY(576f), 1e-5);
            Assert.AreEqual(120f, World.Width, 1e-4);
        }

        [Test]
        public void Pulo_AlturaParecidaComAVersaoWeb()
        {
            // v² / 2g em px: 640² / 3000 ≈ 136 px
            float h = PlayerTuning.JumpVelocity * PlayerTuning.JumpVelocity / (2f * World.Gravity);
            Assert.AreEqual(136.5f / 32f, h, 0.05f);
        }
    }
}
