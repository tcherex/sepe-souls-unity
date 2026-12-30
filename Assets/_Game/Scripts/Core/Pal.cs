namespace Tcherex.SepeSouls
{
    /// <summary>Paleta do sepe-souls (mesma do guia de estilo da versão web). Valores 0xRRGGBB.</summary>
    public static class Pal
    {
        public const uint Noite = 0x0d1220;
        public const uint Nevoa = 0x24324a;
        public const uint NevoaFunda = 0x1a2436;
        public const uint Ardosia = 0x3b4658;
        public const uint Pedra = 0x7a4f3a;
        public const uint PedraLinha = 0x5e3b2b;
        public const uint Ferrugem = 0xa4482a;
        public const uint Ocre = 0xc88a3c;
        public const uint OcreSombra = 0x8f6a2e;
        public const uint Osso = 0xe6d6b8;
        public const uint OssoSombra = 0xb5a184;
        public const uint Musgo = 0x2f3a2a;
        public const uint Brasa = 0xff7a1a;
        public const uint Chama = 0xffd27a;
        public const uint Espectro = 0x7fb8c9;
        public const uint EspectroClaro = 0xbfe0e8;
        public const uint Perigo = 0xe23b2e;
        public const uint Olho = 0xfff6d0;
        public const uint Couro = 0x4a3226;
        public const uint Calca = 0x2a2c3a;
        public const uint Branco = 0xffffff;
        public const uint Preto = 0x000000;

        public static float R(uint c) => ((c >> 16) & 0xff) / 255f;
        public static float G(uint c) => ((c >> 8) & 0xff) / 255f;
        public static float B(uint c) => (c & 0xff) / 255f;
    }
}
