using UnityEngine;

namespace Tcherex.SepeSouls
{
    /// <summary>
    /// HUD e telas (título, pausa, queda, vitória) desenhados com IMGUI, numa tela virtual de 1280×720.
    /// IMGUI não precisa de nenhum pacote extra nem de importar recursos do TextMeshPro.
    /// </summary>
    public sealed class Hud : MonoBehaviour
    {
        public GameDirector director;
        public Texture2D flaskFull, flaskEmpty;
        public Font titleFont;

        Texture2D _px;
        GUIStyle _title, _sub, _text, _small, _prompt;
        float _fpsT, _fps;
        int _frames;

        const float VH = 720f;

        void Awake()
        {
            _px = new Texture2D(1, 1) { filterMode = FilterMode.Point };
            _px.SetPixel(0, 0, Color.white);
            _px.Apply();
        }

        void Update()
        {
            _frames++;
            _fpsT += Time.unscaledDeltaTime;
            if (_fpsT >= 0.5f) { _fps = _frames / _fpsT; _frames = 0; _fpsT = 0f; }
        }

        void Styles()
        {
            if (_title != null) return;
            _title = new GUIStyle(GUI.skin.label) { fontSize = 64, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            if (titleFont != null) _title.font = titleFont;
            _title.normal.textColor = Pal.Osso.ToColor();
            _sub = new GUIStyle(_title) { fontSize = 24, fontStyle = FontStyle.Normal };
            _sub.normal.textColor = Pal.Ocre.ToColor();
            _text = new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleCenter };
            _text.normal.textColor = Pal.Osso.ToColor();
            _small = new GUIStyle(_text) { fontSize = 16, alignment = TextAnchor.UpperLeft };
            _small.normal.textColor = Pal.OssoSombra.ToColor();
            _prompt = new GUIStyle(_text) { fontSize = 18 };
            _prompt.normal.textColor = Pal.Chama.ToColor();
        }

        void Box(float x, float y, float w, float h, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(new Rect(x, y, w, h), _px);
            GUI.color = old;
        }

        void Bar(float x, float y, float w, float h, float frac, Color fill)
        {
            Box(x - 2, y - 2, w + 4, h + 4, Pal.Noite.ToColor(0.9f));
            Box(x, y, w, h, Pal.Ardosia.ToColor(0.8f));
            Box(x, y, w * Mathf.Clamp01(frac), h, fill);
        }

        void Shadowed(Rect r, string s, GUIStyle st)
        {
            var c = st.normal.textColor;
            st.normal.textColor = new Color(0, 0, 0, 0.7f);
            GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), s, st);
            st.normal.textColor = c;
            GUI.Label(r, s, st);
        }

        void OnGUI()
        {
            if (director == null || director.player == null) return;
            Styles();
            float s = Screen.height / VH;
            float vw = Screen.width / s;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(s, s, 1f));
            var p = director.player;

            if (director.DamageFlash > 0f)
                Box(0, 0, vw, VH, Pal.Perigo.ToColor(Mathf.Min(GameSettings.ReduceShake ? 0.15f : 0.3f, director.DamageFlash)));

            if (director.State != GameState.Title)
            {
                Bar(28, 26, 260, 14, p.Health.Fraction, Pal.Perigo.ToColor());
                Bar(28, 48, 200, 8, p.Stamina.Fraction, Pal.Ocre.ToColor());
                for (int i = 0; i < p.Flasks.Max; i++)
                {
                    var tex = i < p.Flasks.Charges ? flaskFull : flaskEmpty;
                    if (tex != null) GUI.DrawTexture(new Rect(28 + i * 26, 66, 20, 24), tex);
                }
            }

            if (director.BossBarVisible && director.boss != null)
            {
                float w = 640f, x = (vw - w) / 2f, y = VH - 44f;
                Shadowed(new Rect(x, y - 30, w, 24), "BOITATÁ", _sub);
                Bar(x, y, w, 12, director.boss.Hp / BossTuning.Hp, Pal.Brasa.ToColor());
            }

            if (director.PromptVisible && Camera.main != null)
            {
                var sp = Camera.main.WorldToScreenPoint(director.fogao.transform.position + Vector3.up * 2.6f);
                float gx = sp.x / s, gy = (Screen.height - sp.y) / s;
                string msg = director.fogao.Lit ? "Z  descansar no fogão" : "Z  acender o fogão de chão";
                Box(gx - 130, gy - 16, 260, 32, Pal.Noite.ToColor(0.75f));
                GUI.Label(new Rect(gx - 130, gy - 16, 260, 32), msg, _prompt);
            }

            switch (director.State)
            {
                case GameState.Title:
                    Box(0, 0, vw, VH, Pal.Noite.ToColor(0.55f));
                    Shadowed(new Rect(0, 170, vw, 80), "BRASA E RUÍNA", _title);
                    Shadowed(new Rect(0, 245, vw, 30), "Ruínas de Santa Cinza", _sub);
                    if (Mathf.FloorToInt(Time.unscaledTime / 0.6f) % 2 == 0)
                        Shadowed(new Rect(0, 330, vw, 30), "pressione Espaço", _text);
                    GUI.Label(new Rect(vw / 2 - 210, 400, 420, 200),
                        "←→ / A D   mover\n↑ / W   pular\nZ / Espaço   atacar · interagir\nX / Shift   esquivar\nC   frasco de cura\nEsc   pausa      R   reiniciar", _small);
                    GUI.Label(new Rect(vw - 330, VH - 34, 320, 24), "Tchê-Rex Games · piloto na Unity", _small);
                    break;
                case GameState.Paused:
                    Box(0, 0, vw, VH, Pal.Noite.ToColor(0.7f));
                    Shadowed(new Rect(0, 220, vw, 70), "PAUSA", _title);
                    Shadowed(new Rect(0, 320, vw, 30), "Esc continua   ·   R reinicia", _text);
                    Shadowed(new Rect(0, 360, vw, 30), "T  Reduzir tremor/flash: " + (GameSettings.ReduceShake ? "sim" : "não"), _text);
                    break;
                case GameState.Dead:
                    if (director.DeadFor > FxTuning.DeathOverlayDelay)
                    {
                        float a = Mathf.Clamp01((director.DeadFor - FxTuning.DeathOverlayDelay) / 0.4f);
                        Box(0, 0, vw, VH, Pal.Noite.ToColor(0.6f * a));
                        Shadowed(new Rect(0, 260, vw, 80), "VOCÊ CAIU", _title);
                        Shadowed(new Rect(0, 350, vw, 30), "Espaço para voltar ao fogão", _text);
                    }
                    break;
                case GameState.Won:
                    Box(0, 0, vw, VH, Pal.Noite.ToColor(0.6f));
                    Shadowed(new Rect(0, 200, vw, 80), "O BOITATÁ SE APAGOU", _title);
                    int secs = Mathf.FloorToInt(director.RunTime);
                    Shadowed(new Rect(0, 300, vw, 30),
                        $"Tempo {secs / 60}:{secs % 60:00}   ·   Quedas {director.Deaths}   ·   Frascos {p.Flasks.Used}", _text);
                    Shadowed(new Rect(0, 350, vw, 30), "Espaço ou R para jogar de novo", _text);
                    break;
            }

            if (director.ShowFps) GUI.Label(new Rect(vw - 110, 10, 100, 24), $"{_fps:0} fps", _small);
        }
    }
}
