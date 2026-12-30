using System.Linq;
using NUnit.Framework;
using Tcherex.SepeSouls.Art;

namespace Tcherex.SepeSouls.Tests
{
    public class ArtBookTests
    {
        [Test]
        public void ArteSaiSempreIgual()
        {
            var a = ArtBook.All();
            var b = ArtBook.All();
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++)
                CollectionAssert.AreEqual(a[i].Image.ToRgba32BottomUp(), b[i].Image.ToRgba32BottomUp(), a[i].Name);
        }

        [Test]
        public void TodasAsPecasTemConteudoENomesUnicos()
        {
            var all = ArtBook.All();
            Assert.AreEqual(all.Count, all.Select(p => p.Name).Distinct().Count());
            foreach (var p in all)
            {
                var bytes = p.Image.ToRgba32BottomUp();
                bool anyAlpha = false;
                for (int i = 3; i < bytes.Length; i += 4) if (bytes[i] > 0) { anyAlpha = true; break; }
                Assert.IsTrue(anyAlpha, p.Name + " está vazio");
            }
        }

        [Test]
        public void QuadrosDoJogadorTemONormalMapDoMesmoTamanho()
        {
            foreach (var p in ArtBook.All().Where(x => x.Name.StartsWith("p_")))
            {
                Assert.AreEqual(48, p.Image.Width, p.Name);
                Assert.AreEqual(64, p.Image.Height, p.Name);
                Assert.IsNotNull(p.Normal, p.Name);
                Assert.AreEqual(p.Image.Width, p.Normal.Width);
            }
        }

        [Test]
        public void SpritesQueSeRepetemSaoMarcadosComoTiled()
        {
            var names = ArtBook.All().Where(p => p.Tiled).Select(p => p.Name).ToList();
            CollectionAssert.IsSubsetOf(new[] { "ground", "block0", "hills", "fog", "farruins", "fore", "firewall" }, names);
        }
    }
}
