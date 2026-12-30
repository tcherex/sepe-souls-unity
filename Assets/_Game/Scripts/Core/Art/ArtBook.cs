using System;
using System.Collections.Generic;

namespace Tcherex.SepeSouls.Art
{
    public sealed class ArtPiece
    {
        public string Name;
        public PixelCanvas Image;
        /// <summary>Normal map opcional (vira a textura secundária _NormalMap do sprite).</summary>
        public PixelCanvas Normal;
        /// <summary>Pivô na convenção da Unity: 0..1, a partir do canto inferior esquerdo.</summary>
        public float PivotX = 0.5f, PivotY = 0.5f;
        /// <summary>Textura que se repete (blocos, chão, fundos com parallax).</summary>
        public bool Tiled;
    }

    /// <summary>
    /// Toda a arte do jogo, portada de src/systems/textures.ts da versão web: pixel art em grade de 2 px,
    /// gerada por código e sempre igual. Sem dependência da Unity, para dar para testar e gerar fora do editor.
    /// </summary>
    public static class ArtBook
    {
        public static List<ArtPiece> All()
        {
            var list = new List<ArtPiece>();
            Player(list);
            Ghost(list);
            Boss(list);
            Fx(list);
            Blocks(list);
            Backdrop(list);
            return list;
        }

        static ArtPiece Paint(List<ArtPiece> list, string name, int w, int h, Action<Painter> fn, uint? outline = null,
            float px = 0.5f, float py = 0.5f)
        {
            var c = new PixelCanvas(w, h);
            var p = new Painter();
            fn(p);
            p.Draw(c, outline);
            var piece = new ArtPiece { Name = name, Image = c, PivotX = px, PivotY = py };
            list.Add(piece);
            return piece;
        }

        static ArtPiece Gen(List<ArtPiece> list, string name, int w, int h, Action<PixelCanvas> fn,
            float px = 0.5f, float py = 0.5f)
        {
            var c = new PixelCanvas(w, h);
            fn(c);
            var piece = new ArtPiece { Name = name, Image = c, PivotX = px, PivotY = py };
            list.Add(piece);
            return piece;
        }

        static float S(float v) => Painter.Snap(v);

        // ---------------------------------------------------------------- Jogador

        enum Arm { Down, Forward, Up, Slam, Flask, Back }

        struct Pose
        {
            public float Dy, Lean;
            public float[,] Legs; // [x, bottom]
            public Arm Arm;
        }

        static void DrawPlayer(Painter p, Pose o)
        {
            float lx = o.Lean, dy = o.Dy;
            for (int i = 0; i < 2; i++)
            {
                float x = o.Legs[i, 0], bottom = o.Legs[i, 1];
                p.Rect(x, 44, 6, bottom - 48, Pal.Calca);
                p.Rect(x, bottom - 4, 8, 4, Pal.Couro);
            }
            for (int y = 26; y < 46; y += 2)
            {
                float t = (y - 26) / 20f;
                float half = S(8 + t * 6);
                float cx = 24 + lx;
                bool stripe = y == 38 || y == 40;
                p.Rect(cx - half, y + dy, half * 2, 2, stripe ? Pal.Ferrugem : Pal.Ocre);
                p.Rect(cx - half, y + dy, 4, 2, stripe ? Pal.Ferrugem : Pal.OcreSombra);
            }
            for (int x = 12; x < 36; x += 4) p.Rect(x + lx, 46 + dy, 2, 2, Pal.OcreSombra);
            float ax = lx;
            switch (o.Arm)
            {
                case Arm.Down:
                    p.Rect(30 + ax, 36 + dy, 4, 4, Pal.Osso);
                    p.Rect(30 + ax, 40 + dy, 4, 2, Pal.Ferrugem);
                    p.Rect(32 + ax, 42 + dy, 2, 14, Pal.Osso);
                    break;
                case Arm.Forward:
                    p.Rect(28 + ax, 30 + dy, 8, 4, Pal.Ocre);
                    p.Rect(34 + ax, 30 + dy, 4, 4, Pal.Osso);
                    p.Rect(38 + ax, 28 + dy, 2, 8, Pal.Ferrugem);
                    p.Rect(40 + ax, 30 + dy, 8, 4, Pal.Osso);
                    break;
                case Arm.Up:
                    p.Rect(28 + ax, 24 + dy, 6, 4, Pal.Ocre);
                    p.Rect(32 + ax, 20 + dy, 4, 4, Pal.Osso);
                    for (int i = 0; i < 6; i++) p.Rect(36 + ax + i * 2, 16 + dy - i * 2, 2, 4, Pal.Osso);
                    break;
                case Arm.Slam:
                    p.Rect(28 + ax, 32 + dy, 8, 4, Pal.Ocre);
                    p.Rect(36 + ax, 32 + dy, 4, 4, Pal.Osso);
                    for (int i = 0; i < 5; i++) p.Rect(38 + ax + i * 2, 36 + dy + i * 2, 4, 2, Pal.Osso);
                    break;
                case Arm.Flask:
                    p.Rect(26 + ax, 24 + dy, 6, 6, Pal.Ocre);
                    p.Rect(28 + ax, 18 + dy, 4, 4, Pal.Osso);
                    p.Rect(30 + ax, 12 + dy, 4, 8, Pal.Brasa);
                    p.Rect(30 + ax, 10 + dy, 4, 2, Pal.Couro);
                    break;
                case Arm.Back:
                    p.Rect(10 + ax, 28 + dy, 8, 4, Pal.Ocre);
                    p.Rect(8 + ax, 28 + dy, 4, 4, Pal.Osso);
                    break;
            }
            p.Rect(18 + lx, 22 + dy, 12, 4, Pal.Ferrugem);
            p.Rect(18 + lx, 14 + dy, 12, 8, Pal.Osso);
            p.Rect(18 + lx, 14 + dy, 2, 8, Pal.OssoSombra);
            p.Rect(16 + lx, 14 + dy, 4, 6, Pal.Calca);
            p.Rect(26 + lx, 16 + dy, 2, 2, Pal.Noite);
            p.Rect(10 + lx, 12 + dy, 28, 2, Pal.Couro);
            p.Rect(16 + lx, 4 + dy, 16, 8, Pal.Couro);
            p.Rect(16 + lx, 10 + dy, 16, 2, Pal.Ferrugem);
        }

        static Pose P(float dy, float lean, float l1x, float l1b, float l2x, float l2b, Arm arm) =>
            new Pose { Dy = dy, Lean = lean, Legs = new float[,] { { l1x, l1b }, { l2x, l2b } }, Arm = arm };

        static void Player(List<ArtPiece> list)
        {
            var poses = new (string, Pose)[]
            {
                ("p_idle", P(0, 0, 18, 64, 26, 64, Arm.Down)),
                ("p_idle2", P(2, 0, 18, 64, 26, 64, Arm.Down)),
                ("p_run1", P(0, 2, 12, 62, 30, 64, Arm.Down)),
                ("p_run2", P(2, 2, 20, 64, 24, 60, Arm.Down)),
                ("p_jump", P(0, 0, 16, 56, 28, 58, Arm.Down)),
                ("p_att1", P(0, 4, 14, 64, 28, 64, Arm.Forward)),
                ("p_att2", P(0, 2, 14, 64, 28, 64, Arm.Up)),
                ("p_att3", P(2, 4, 12, 64, 30, 64, Arm.Slam)),
                ("p_heal", P(0, 0, 18, 64, 26, 64, Arm.Flask)),
                ("p_hurt", P(0, -4, 16, 64, 26, 62, Arm.Back)),
            };
            foreach (var (name, pose) in poses)
                WithNormal(Paint(list, name, 48, 64, p => DrawPlayer(p, pose), Pal.Noite, 0.5f, 0f), 2f, 1.6f);

            WithNormal(Paint(list, "p_roll", 48, 64, p =>
            {
                p.Circle(24, 48, 14, Pal.Ocre);
                p.Rect(12, 44, 24, 4, Pal.Ferrugem);
                p.Circle(20, 52, 6, Pal.OcreSombra);
                p.Rect(10, 36, 28, 2, Pal.Couro);
                p.Rect(16, 32, 16, 4, Pal.Couro);
                p.Rect(32, 56, 8, 4, Pal.Couro);
            }, Pal.Noite, 0.5f, 0f), 2f, 1.6f);
        }

        // ---------------------------------------------------------------- Alma penada

        static void DrawGhost(Painter p, string frame)
        {
            const float cx = 18;
            int[] halfs = { 4, 6, 8, 9, 10, 10, 10, 9, 9, 10, 11, 12, 12, 11, 11, 10, 9, 8, 7, 6, 5, 4, 3, 2 };
            double phase = frame == "idle2" ? Math.PI : 0;
            for (int i = 0; i < halfs.Length; i++)
            {
                int h = halfs[i];
                float y = 2 + i * 2;
                float sway = i > 13 ? S((float)Math.Sin(i * 0.8 + phase) * 3) : 0;
                float stretch = frame == "att" && i > 8 ? -2 : 0;
                p.Rect(cx - h + sway + stretch, y, h * 2, 2, Pal.Espectro);
                if (h > 5) p.Rect(cx - h + 4 + sway + stretch, y, h * 2 - 8, 2, Pal.EspectroClaro, 0.55f);
            }
            uint eye = frame == "wind" || frame == "att" ? Pal.Perigo : Pal.Branco;
            p.Rect(cx, 10, 4, 4, eye);
            p.Rect(cx + 6, 10, 4, 4, eye);
            p.Rect(cx + 2, 18, 6, 2, Pal.Nevoa);
            if (frame == "wind")
            {
                p.Rect(cx - 16, 4, 4, 14, Pal.Espectro);
                p.Rect(cx - 18, 2, 4, 4, Pal.EspectroClaro);
            }
            else if (frame == "att")
            {
                p.Rect(cx + 10, 22, 12, 4, Pal.Espectro);
                p.Rect(cx + 20, 20, 2, 2, Pal.EspectroClaro);
                p.Rect(cx + 20, 26, 2, 2, Pal.EspectroClaro);
            }
            else
            {
                p.Rect(cx - 14, 22, 4, 10, Pal.Espectro);
                p.Rect(cx + 10, 22, 4, 10, Pal.Espectro);
            }
        }

        static void Ghost(List<ArtPiece> list)
        {
            foreach (var f in new[] { "idle", "idle2", "wind", "att" })
                Paint(list, "g_" + f, 40, 52, p => DrawGhost(p, f), Pal.Noite);
        }

        // ---------------------------------------------------------------- Boitatá

        static void Boss(List<ArtPiece> list)
        {
            void Head(string key, uint outer, uint body, uint core, uint hot) =>
                Paint(list, key, 112, 96, p =>
                {
                    p.Circle(44, 50, 38, outer);
                    p.Rect(56, 34, 46, 30, outer);
                    p.Rect(60, 62, 40, 8, Pal.Ferrugem);
                    p.Circle(44, 50, 32, body);
                    p.Rect(56, 38, 42, 22, body);
                    p.Circle(42, 52, 20, core);
                    p.Circle(40, 54, 8, hot);
                    p.Rect(60, 44, 36, 8, core);
                    p.Rect(94, 40, 4, 4, Pal.Noite);
                    p.Rect(62, 24, 24, 6, Pal.Ferrugem);
                    p.Circle(72, 36, 10, Pal.Olho);
                    p.Rect(72, 28, 4, 14, Pal.Noite);
                    p.Rect(84, 70, 4, 6, Pal.Osso);
                    p.Rect(94, 70, 4, 6, Pal.Osso);
                }, Pal.Noite, 44f / 112f, 1f - 50f / 96f);
            Head("bt_head", Pal.Ferrugem, Pal.Brasa, Pal.Chama, Pal.Olho);
            Head("bt_head2", Pal.Brasa, Pal.Chama, Pal.Olho, Pal.Branco);

            void Seg(string key, uint a, uint b, uint c, uint d) =>
                Paint(list, key, 96, 96, p =>
                {
                    p.Circle(48, 48, 46, Pal.Chama, 0.16f);
                    p.Circle(48, 48, 40, a);
                    p.Circle(48, 48, 34, b);
                    p.Circle(46, 50, 22, c);
                    p.Circle(44, 52, 9, d);
                });
            Seg("bt_seg", Pal.Ferrugem, Pal.Brasa, Pal.Chama, Pal.Olho);
            Seg("bt_seg2", Pal.Brasa, Pal.Chama, Pal.Olho, Pal.Branco);

            Paint(list, "fireball", 32, 32, p =>
            {
                p.Circle(16, 16, 14, Pal.Brasa, 0.5f);
                p.Circle(16, 16, 11, Pal.Brasa);
                p.Circle(16, 16, 7, Pal.Chama);
                p.Circle(15, 17, 3, Pal.Olho);
            });
        }

        // ---------------------------------------------------------------- FX e HUD

        static void Fx(List<ArtPiece> list)
        {
            Gen(list, "px", 4, 4, g => g.FillRect(0, 0, 4, 4, Pal.Branco));
            Gen(list, "smoke", 24, 24, g =>
            {
                for (int i = 0; i < 3; i++) g.FillCircle(12, 12, 12 - i * 3, Pal.Branco, 0.35f);
            });
            Gen(list, "soft", 64, 64, g =>
            {
                for (int i = 0; i < 16; i++) g.FillCircle(32, 32, 32 * (1 - i / 16f), Pal.Branco, 0.07f);
            });
            Paint(list, "slash", 80, 72, p =>
            {
                const float cx = 14, cy = 36;
                p.Mask(0, 0, 80, 72, Pal.Chama, (x, y) =>
                {
                    float dx = x - cx, dy = y - cy;
                    double d = Math.Sqrt(dx * dx + dy * dy);
                    if (dx < 6) return false;
                    double ang = Math.Abs(Math.Atan2(dy, dx));
                    double inner = 44 + ang * 10;
                    return d > inner && d < 58;
                });
                p.Mask(0, 0, 80, 72, Pal.Olho, (x, y) =>
                {
                    float dx = x - cx, dy = y - cy;
                    double d = Math.Sqrt(dx * dx + dy * dy);
                    if (dx < 14) return false;
                    double ang = Math.Abs(Math.Atan2(dy, dx));
                    return d > 52 + ang * 3 && d < 58;
                });
            });

            void Flask(string key, uint liquid) =>
                Paint(list, key, 20, 24, p =>
                {
                    p.Rect(8, 2, 4, 4, Pal.Couro);
                    p.Rect(6, 6, 8, 4, Pal.Osso);
                    p.Rect(4, 10, 12, 12, liquid);
                    p.Rect(6, 12, 2, 6, Pal.Chama);
                }, Pal.Noite);
            Flask("flask", Pal.Brasa);
            Flask("flask_empty", Pal.Ardosia);
        }

        // ---------------------------------------------------------------- Cenário

        static void Blocks(List<ArtPiece> list)
        {
            for (int v = 0; v < 4; v++)
            {
                var r = new Rng((uint)(100 + v));
                var piece = Paint(list, "block" + v, 64, 64, p =>
                {
                    p.Rect(0, 0, 64, 64, Pal.Pedra);
                    for (int row = 0; row < 4; row++)
                    {
                        float y = row * 16;
                        p.Rect(0, y + 14, 64, 2, Pal.PedraLinha);
                        float off = row % 2 == 0 ? 0 : 16;
                        for (float x = off; x < 64; x += 32) p.Rect(x, y, 2, 14, Pal.PedraLinha);
                    }
                    for (int i = 0; i < 3; i++)
                        p.Rect(r.Next() * 52, r.Next() * 52, 6 + r.Next() * 12, 4 + r.Next() * 8, Pal.Ferrugem, 0.4f);
                    for (int i = 0; i < 4; i++) p.Rect(r.Next() * 60, r.Next() * 60, 4, 2, Pal.Osso, 0.15f);
                    p.Rect(0, 56, 64, 8, Pal.Noite, 0.2f);
                });
                piece.Tiled = true;
                piece.Normal = NormalMapper.FromSprite(piece.Image, 2f, 3f, true, true);
            }

            var rg = new Rng(7);
            var ground = Paint(list, "ground", 64, 80, p =>
            {
                p.Rect(0, 0, 64, 80, Pal.Pedra);
                p.Rect(0, 0, 64, 6, Pal.Couro);
                p.Rect(0, 6, 64, 2, Pal.OcreSombra);
                for (int row = 0; row < 5; row++)
                {
                    float y = 8 + row * 16;
                    p.Rect(0, y + 14, 64, 2, Pal.PedraLinha);
                    float off = row % 2 == 0 ? 8 : 40;
                    p.Rect(off, y, 2, 14, Pal.PedraLinha);
                }
                for (int i = 0; i < 3; i++) p.Rect(rg.Next() * 56, 10 + rg.Next() * 60, 8, 4, Pal.Ferrugem, 0.4f);
                p.Rect(0, 40, 64, 40, Pal.Noite, 0.25f);
                p.Rect(0, 60, 64, 20, Pal.Noite, 0.25f);
            }, null, 0.5f, 1f);
            ground.Tiled = true;
            ground.Normal = NormalMapper.FromSprite(ground.Image, 2f, 3f, true, false);

            Paint(list, "grass", 28, 22, p =>
            {
                var gr = new Rng(3);
                for (int b = 0; b < 8; b++)
                {
                    float x0 = 2 + b * 3;
                    float h = 10 + (float)Math.Floor(gr.Next() * 9);
                    float tilt = gr.Next() < 0.5f ? -1 : 1;
                    uint col = b % 2 == 0 ? Pal.Ocre : Pal.OcreSombra;
                    for (float y = 0; y < h; y += 2)
                        p.Rect(x0 + (float)Math.Floor(y / h * 4) * tilt, 22 - y - 2, 2, 2, col);
                }
            }, null, 0.5f, 0f);

            var column = Paint(list, "column", 56, 260, p =>
            {
                p.Mask(8, 0, 40, 244, Pal.Pedra, (x, y) => y > 16 + Math.Abs(Math.Sin(x * 0.3)) * 10);
                p.Rect(0, 26, 56, 10, Pal.Pedra);
                p.Rect(0, 34, 56, 2, Pal.PedraLinha);
                for (float x = 14; x < 48; x += 8) p.Rect(x, 40, 2, 200, Pal.PedraLinha);
                p.Rect(2, 244, 52, 16, Pal.Pedra);
                p.Rect(2, 244, 52, 2, Pal.PedraLinha);
                p.Rect(30, 120, 10, 14, Pal.Ferrugem, 0.4f);
            }, null, 0.5f, 0f);
            column.Normal = NormalMapper.FromSprite(column.Image, 6f, 2.5f);

            var arch = Paint(list, "arch", 320, 280, p =>
            {
                p.Rect(0, 110, 48, 170, Pal.Pedra);
                p.Rect(272, 140, 48, 140, Pal.Pedra);
                for (float y = 120; y < 280; y += 18)
                {
                    p.Rect(0, y, 48, 2, Pal.PedraLinha);
                    p.Rect(272, y + 8, 48, 2, Pal.PedraLinha);
                }
                bool Broken(float x, float y) => (x > 188 && x < 236) || (x >= 236 && y < 60 + (x - 236) * 0.6f);
                p.Mask(0, 0, 320, 140, Pal.Pedra, (x, y) =>
                {
                    double d = Math.Sqrt((x - 160) * (x - 160) + (y - 136) * (y - 136));
                    if (Broken(x, y)) return false;
                    return d > 112 && d < 138 && y < 136;
                });
                p.Mask(0, 0, 320, 140, Pal.PedraLinha, (x, y) =>
                {
                    double d = Math.Sqrt((x - 160) * (x - 160) + (y - 136) * (y - 136));
                    double a = Math.Atan2(y - 136, x - 160);
                    if (Broken(x, y)) return false;
                    return d > 112 && d < 138 && y < 136 && Math.Abs((a * 180 / Math.PI) % 14) < 1.6;
                });
                p.Rect(120, 30, 14, 10, Pal.Ferrugem, 0.35f);
            }, null, 0.5f, 0f);
            arch.Normal = NormalMapper.FromSprite(arch.Image, 6f, 2.5f);

            var fogao = Paint(list, "fogao", 80, 28, p =>
            {
                p.Circle(16, 18, 10, Pal.Ardosia);
                p.Circle(40, 20, 12, Pal.Ardosia);
                p.Circle(64, 18, 10, Pal.Ardosia);
                p.Rect(10, 10, 10, 2, Pal.Osso, 0.3f);
                p.Rect(34, 10, 12, 2, Pal.Osso, 0.3f);
                p.Rect(58, 10, 10, 2, Pal.Osso, 0.3f);
            }, Pal.Noite, 0.5f, 0f);
            fogao.Normal = NormalMapper.FromSprite(fogao.Image, 4f, 2.5f);

            Paint(list, "coal", 40, 8, p =>
            {
                p.Rect(0, 2, 40, 6, Pal.Couro);
                for (float x = 2; x < 38; x += 6) p.Rect(x, 2, 4, 2, Pal.Ferrugem);
            }, null, 0.5f, 0f);

            Gen(list, "flame", 40, 52, g =>
            {
                g.FillTriangle(2, 52, 38, 52, 20, 0, Pal.Brasa);
                g.FillTriangle(0, 52, 16, 52, 6, 22, Pal.Brasa);
                g.FillTriangle(24, 52, 40, 52, 34, 18, Pal.Brasa);
                g.FillTriangle(8, 52, 32, 52, 20, 14, Pal.Chama);
                g.FillTriangle(14, 52, 26, 52, 20, 30, Pal.Olho);
            }, 0.5f, 0f);

            var wall = Gen(list, "firewall", 64, 128, g =>
            {
                g.FillRect(8, 0, 48, 128, Pal.Brasa, 0.35f);
                for (int k = 0; k < 2; k++)
                {
                    float oy = k * 64;
                    g.FillTriangle(4, oy + 64, 32, oy + 64, 18, oy + 4, Pal.Brasa, 0.9f);
                    g.FillTriangle(30, oy + 64, 60, oy + 64, 46, oy + 10, Pal.Brasa, 0.9f);
                    g.FillTriangle(12, oy + 64, 28, oy + 64, 20, oy + 22, Pal.Chama, 0.95f);
                    g.FillTriangle(36, oy + 64, 54, oy + 64, 46, oy + 28, Pal.Chama, 0.95f);
                    g.FillTriangle(16, oy + 64, 24, oy + 64, 20, oy + 40, Pal.Olho, 0.9f);
                }
            }, 0.5f, 0f);
            wall.Tiled = true;
        }

        static void Backdrop(List<ArtPiece> list)
        {
            Gen(list, "sky", 1280, 720, g =>
            {
                g.VerticalGradient(Pal.Noite, Pal.Nevoa);
                var r = new Rng(11);
                for (int i = 0; i < 70; i++)
                {
                    float a = 0.25f + r.Next() * 0.5f;
                    float x = (float)Math.Floor(r.Next() * 640) * 2;
                    float y = (float)Math.Floor(r.Next() * 200) * 2;
                    g.FillRect(x, y, 2, 2, Pal.Osso, a);
                }
            });

            Gen(list, "moon", 128, 128, g =>
            {
                foreach (var rr in new[] { 62, 52, 42 }) g.FillCircle(64, 64, rr, Pal.Osso, 0.05f);
                var p = new Painter();
                p.Circle(64, 64, 28, Pal.Osso);
                p.Circle(76, 58, 24, Pal.NevoaFunda);
                p.Draw(g);
            });

            var hills = Gen(list, "hills", 1280, 300, g =>
            {
                const double tau = Math.PI * 2;
                void Ridge(float bse, float a1, float a2, double ph, uint col)
                {
                    var xs = new List<float> { 0 };
                    var ys = new List<float> { 300 };
                    for (int x = 0; x <= 1280; x += 8)
                    {
                        double y = bse + a1 * Math.Sin(tau * x * 2 / 1280 + ph) + a2 * Math.Sin(tau * x * 5 / 1280);
                        xs.Add(x); ys.Add(S((float)y));
                    }
                    xs.Add(1280); ys.Add(300);
                    g.FillPolygon(xs.ToArray(), ys.ToArray(), col);
                }
                Ridge(120, 34, 16, 0, Pal.Nevoa);
                Ridge(190, 24, 12, 2, Pal.NevoaFunda);
            }, 0.5f, 1f);
            hills.Tiled = true;

            var far = Paint(list, "farruins", 1280, 380, p =>
            {
                uint c = Pal.Ardosia;
                p.Rect(180, 80, 90, 300, c);
                p.Mask(180, 20, 90, 60, c, (x, y) => Math.Abs(x - 45) < y * 0.75f);
                p.Rect(222, 0, 6, 26, c);
                p.Rect(214, 8, 22, 6, c);
                for (int i = 0; i < 6; i++)
                {
                    float x0 = 420 + i * 80;
                    float top = i == 3 ? 230 : 180;
                    p.Rect(x0, top, 18, 380 - top, c);
                    if (i < 5 && i != 2)
                        p.Mask(x0, top - 40, 98, 40, c, (x, y) =>
                        {
                            double d = Math.Sqrt((x - 49) * (x - 49) + (y - 44) * (y - 44));
                            return d > 30 && d < 46;
                        });
                }
                p.Rect(400, 300, 520, 80, c);
                p.Mask(980, 200, 200, 180, c, (x, y) => y > 40 + Math.Abs(Math.Sin(x * 0.05)) * 60);
                p.Rect(1080, 140, 50, 240, c);
                p.Rect(40, 260, 100, 120, c);
            }, null, 0.5f, 1f);
            far.Tiled = true;

            var fog = Gen(list, "fog", 512, 200, g =>
            {
                var r = new Rng(21);
                for (int i = 0; i < 26; i++)
                {
                    float x = r.Next() * 512;
                    float y = 40 + r.Next() * 120;
                    float w = 80 + r.Next() * 160;
                    float h = 30 + r.Next() * 50;
                    foreach (var ox in new[] { -512f, 0f, 512f }) g.FillEllipse(x + ox, y, w, h, Pal.Branco, 0.06f);
                }
            }, 0.5f, 1f);
            fog.Tiled = true;

            var fore = Gen(list, "fore", 1280, 220, g =>
            {
                var r = new Rng(31);
                foreach (var cx in new[] { 90f, 470f, 860f, 1150f })
                    for (int b = 0; b < 16; b++)
                    {
                        float x = cx + (r.Next() - 0.5f) * 120;
                        float h = 40 + r.Next() * 120;
                        float lean = (r.Next() - 0.5f) * 40;
                        g.FillTriangle(x - 5, 220, x + 5, 220, x + lean, 220 - h, Pal.Musgo);
                    }
            }, 0.5f, 1f);
            fore.Tiled = true;
        }

        static ArtPiece WithNormal(ArtPiece piece, float bevel, float strength)
        {
            piece.Normal = NormalMapper.FromSprite(piece.Image, bevel, strength);
            return piece;
        }
    }
}
