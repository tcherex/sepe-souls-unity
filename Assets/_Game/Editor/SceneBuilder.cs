using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Tcherex.SepeSouls.EditorTools
{
    /// <summary>
    /// Monta a cena "Ruínas de Santa Cinza" inteira por código: arte, colisões, luzes 2D, sombras,
    /// partículas, pós-processamento, jogador, almas penadas e Boitatá. Rodar de novo refaz tudo.
    /// Assim os agentes nunca precisam editar o arquivo .unity à mão (regra do AGENTS.md).
    /// </summary>
    public static class SceneBuilder
    {
        public const string ScenePath = "Assets/_Game/Scenes/Ruinas.unity";
        const string SettingsFolder = "Assets/_Game/Settings";
        const string MaterialsFolder = "Assets/_Game/Art/Materials";
        const string LitPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";
        const string UnlitPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        // Blocos de ruína da versão web (x, y = canto superior esquerdo, em px).
        static readonly int[,] Blocks =
        {
            { 360, 576, 128, 64 }, { 560, 488, 192, 32 }, { 860, 404, 160, 32 }, { 1200, 544, 96, 96 },
            { 1400, 456, 224, 32 }, { 1860, 528, 64, 112 }, { 2000, 440, 192, 32 }, { 2290, 576, 128, 64 },
            { 2840, 500, 128, 24 }, { 3620, 500, 128, 24 },
        };

        // Decoração de fundo: (sprite, x em px, escala).
        static readonly (string, int, float)[] Decor =
        {
            ("column", 250, 1f), ("arch", 980, 1f), ("column", 1700, 0.9f), ("column", 2120, 1.1f),
            ("arch", 2560, 1.15f), ("column", 2960, 1f), ("column", 3560, 0.95f),
        };

        static Dictionary<string, Sprite> _sp;
        static Material _lit, _unlit, _particleSoft, _particlePixel;

        [MenuItem("Tcherex/Montar cena Ruínas de Santa Cinza", priority = 0)]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (Build()) EditorUtility.DisplayDialog("Tcherex", "Cena montada em " + ScenePath + ".\nAperte Play para jogar.", "Jogar depois");
        }

        /// <summary>Para a linha de comando: -executeMethod Tcherex.SepeSouls.EditorTools.SceneBuilder.BuildFromCommandLine</summary>
        public static void BuildFromCommandLine()
        {
            if (!Build()) EditorApplication.Exit(1);
        }

        [MenuItem("Tcherex/Gerar só a arte", priority = 20)]
        public static void ArtOnly() => ArtImporter.ImportAll();

        public static bool Build()
        {
            if (!ProjectSetup.CheckRenderPipeline()) return false;
            ProjectSetup.Apply();
            _sp = ArtImporter.ImportAll();
            LoadMaterials();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cam = BuildCamera();
            BuildPostProcessing(cam);
            BuildLights(cam);
            BuildBackdrop(cam);
            BuildLevel();
            var fogao = BuildFogao();
            var barrier = BuildBarrier();
            var player = BuildPlayer();
            var ghosts = BuildGhosts();
            var boss = BuildBoss();
            BuildDirector(cam, player, ghosts, boss, fogao, barrier);

            cam.GetComponent<CameraRig>().target = player.transform;

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[Tcherex] Cena montada: " + ScenePath);
            return true;
        }

        // ------------------------------------------------------------ utilidades

        static void LoadMaterials()
        {
            _lit = AssetDatabase.LoadAssetAtPath<Material>(LitPath);
            _unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitPath);
            if (_lit == null || _unlit == null)
                Debug.LogWarning("[Tcherex] Materiais Sprite-Lit/Unlit do URP não encontrados; usando o padrão do pipeline.");
            Directory.CreateDirectory(MaterialsFolder);
            _particleSoft = ParticleMaterial("M_ParticulaSuave", "soft");
            _particlePixel = ParticleMaterial("M_ParticulaPixel", "px");
        }

        static Material ParticleMaterial(string name, string texture)
        {
            string path = $"{MaterialsFolder}/{name}.mat";
            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (shader != null) mat.shader = shader;
            mat.mainTexture = ArtImporter.Texture(texture);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static GameObject Go(string name, Transform parent = null, Vector3? pos = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            if (pos.HasValue) go.transform.position = pos.Value;
            return go;
        }

        static SpriteRenderer Sr(GameObject go, string sprite, bool lit, int order, Color? color = null)
        {
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _sp.TryGetValue(sprite, out var s) ? s : null;
            var mat = lit ? _lit : _unlit;
            if (mat != null) sr.sharedMaterial = mat;
            sr.sortingOrder = order;
            if (color.HasValue) sr.color = color.Value;
            return sr;
        }

        static SpriteRenderer Tiled(GameObject go, string sprite, bool lit, int order, Vector2 size, Color? color = null)
        {
            var sr = Sr(go, sprite, lit, order, color);
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            sr.size = size;
            return sr;
        }

        static Light2D Light(GameObject go, Light2D.LightType type, Color color, float intensity, float outer = 5f, float inner = 0f,
            bool shadows = false, float shadowIntensity = 0.7f, bool normals = false, float normalDistance = 3f)
        {
            var l = go.AddComponent<Light2D>();
            l.lightType = type;
            l.color = color;
            l.intensity = intensity;
            if (type == Light2D.LightType.Point)
            {
                l.pointLightOuterRadius = outer;
                l.pointLightInnerRadius = inner;
                l.falloffIntensity = 0.55f;
            }
            l.shadowsEnabled = shadows;
            l.shadowIntensity = shadowIntensity;
            l.shadowSoftness = 0.35f;
            var layers = new List<int>();
            foreach (var layer in SortingLayer.layers) layers.Add(layer.id);
            l.targetSortingLayers = layers.ToArray();

            var so = new SerializedObject(l);
            var q = so.FindProperty("m_NormalMapQuality");
            if (q != null) q.intValue = normals ? 1 : 2; // 1 = Accurate, 2 = Disabled
            var d = so.FindProperty("m_NormalMapDistance");
            if (d != null) d.floatValue = normalDistance;
            so.ApplyModifiedPropertiesWithoutUndo();
            return l;
        }

        /// <summary>Sombra com o formato de um retângulo (blocos com sprite repetido).</summary>
        static void RectShadow(GameObject go, Vector2 size)
        {
            var sc = go.AddComponent<ShadowCaster2D>();
            sc.castingOption = ShadowCaster2D.ShadowCastingOptions.CastShadow;
            var so = new SerializedObject(sc);
            var src = so.FindProperty("m_ShadowCastingSource");
            if (src != null) src.intValue = 1; // ShapeEditor
            var path = so.FindProperty("m_ShapePath");
            if (path != null)
            {
                float hx = size.x / 2f, hy = size.y / 2f;
                var pts = new[] { new Vector3(-hx, -hy), new Vector3(hx, -hy), new Vector3(hx, hy), new Vector3(-hx, hy) };
                path.arraySize = pts.Length;
                for (int i = 0; i < pts.Length; i++) path.GetArrayElementAtIndex(i).vector3Value = pts[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SpriteShadow(GameObject go)
        {
            var sc = go.AddComponent<ShadowCaster2D>();
            sc.castingOption = ShadowCaster2D.ShadowCastingOptions.CastShadow;
        }

        static ParticleSystem Particles(string name, Transform parent, Vector3 localPos, Material mat, int order,
            Color a, Color b, float size, float speed, float lifetime, float gravity, float rate,
            ParticleSystemShapeType shape, float radius, float angle = 25f, bool loop = true, int max = 200)
        {
            var go = Go(name, parent);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f); // emite para cima
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = loop;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.6f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = max;
            var em = ps.emission;
            em.rateOverTime = rate;
            var sh = ps.shape;
            sh.shapeType = shape;
            sh.radius = radius;
            sh.angle = angle;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(grad);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.sortingOrder = order;
            return ps;
        }

        static float Px(float v) => U.Px(v);

        // ------------------------------------------------------------ câmera e pós

        static Camera BuildCamera()
        {
            var go = Go("Main Camera", null, new Vector3(World.PlayerStartX, World.CameraHalfHeight - U.Px(80), -10f));
            go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = World.CameraHalfHeight;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Pal.Noite.ToColor();
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 50f;
            go.AddComponent<AudioListener>();
            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null) data.renderPostProcessing = true;
            var rig = go.AddComponent<CameraRig>();
            rig.minX = 0f;
            rig.maxX = World.Width;
            return cam;
        }

        static void BuildPostProcessing(Camera cam)
        {
            Directory.CreateDirectory(SettingsFolder);
            string path = $"{SettingsFolder}/PosProcessoRuinas.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.82f);
            bloom.intensity.Override(1.1f);
            bloom.scatter.Override(0.65f);
            AssetDatabase.AddObjectToAsset(bloom, profile);

            var vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.38f);
            vig.smoothness.Override(0.5f);
            vig.color.Override(Pal.Noite.ToColor());
            AssetDatabase.AddObjectToAsset(vig, profile);
            EditorUtility.SetDirty(profile);

            var go = Go("Pós-processamento");
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
        }

        static void BuildLights(Camera cam)
        {
            var root = Go("Luzes");
            Light(Go("Luz global (noite)", root.transform), Light2D.LightType.Global, new Color(0.55f, 0.62f, 0.82f), 0.55f);

            // Lua: luz grande que acompanha a câmera pelo alto, à esquerda. As colunas projetam sombra longa.
            var moon = Go("Luar", cam.transform);
            moon.transform.localPosition = new Vector3(-16f, 13f, 10f);
            Light(moon, Light2D.LightType.Point, new Color(0.72f, 0.8f, 1f), 0.6f, 46f, 6f, true, 0.55f, true, 12f);
        }

        // ------------------------------------------------------------ fundo

        static void BuildBackdrop(Camera cam)
        {
            var root = Go("Fundo");
            var sky = Go("Céu", cam.transform);
            sky.transform.localPosition = new Vector3(0f, 0f, 20f);
            sky.transform.localScale = new Vector3(1.4f, 1f, 1f);
            Sr(sky, "sky", false, -100);

            var moon = Go("Lua", cam.transform);
            moon.transform.localPosition = new Vector3(Px(360), Px(230), 19f);
            Sr(moon, "moon", false, -99, new Color(1f, 1f, 1f, 0.6f));

            Layer(root, cam, "Colinas", "hills", Px(380), -90, 0.15f, 0f, Color.white);
            Layer(root, cam, "Névoa distante", "fog", Px(330), -85, 0.25f, 0.4f, Pal.Espectro.ToColor(0.22f));
            Layer(root, cam, "Ruínas distantes", "farruins", Px(300), -80, 0.4f, 0f, Color.white);
            Layer(root, cam, "Névoa média", "fog", Px(430), -75, 0.6f, 0.9f, Pal.Ardosia.ToColor(0.3f));
            Layer(root, cam, "Capim da frente", "fore", Px(500), 60, 1.2f, 0f, new Color(1f, 1f, 1f, 0.9f));
            Layer(root, cam, "Névoa da frente", "fog", Px(520), 61, 1.1f, 1.8f, Pal.Espectro.ToColor(0.16f));
        }

        /// <param name="topFromScreenTop">distância do topo da tela, em unidades (y da versão web / 32)</param>
        static void Layer(GameObject root, Camera cam, string name, string sprite, float topFromScreenTop, int order,
            float factor, float drift, Color color)
        {
            var go = Go(name, root.transform);
            var s = _sp[sprite];
            float w = s.rect.width / U.PixelsPerUnit, h = s.rect.height / U.PixelsPerUnit;
            float screenTop = World.CameraHalfHeight * 2f - U.Px(80); // y do topo da tela no mundo
            go.transform.position = new Vector3(0f, screenTop - topFromScreenTop, order >= 0 ? -1f : 5f);
            // Cópias suficientes para cobrir a tela mais larga com folga, mesmo com a camada se deslocando.
            int copies = Mathf.CeilToInt(2f * (26f + w) / w);
            Tiled(go, sprite, false, order, new Vector2(w * copies, h), color);
            var p = go.AddComponent<ParallaxLayer>();
            p.cam = cam.transform;
            p.factor = factor;
            p.drift = drift;
            p.tileWidth = w;
        }

        // ------------------------------------------------------------ cenário

        static void BuildLevel()
        {
            var root = Go("Cenário");

            var ground = Go("Chão", root.transform, new Vector3(World.Width / 2f, 0f, 0f));
            Tiled(ground, "ground", true, 20, new Vector2(World.Width, Px(80)));
            var gc = ground.AddComponent<BoxCollider2D>();
            gc.size = new Vector2(World.Width, Px(80));
            gc.offset = new Vector2(0f, -Px(40));

            var wl = Go("Parede esquerda", root.transform, new Vector3(-0.5f, 10f, 0f));
            wl.AddComponent<BoxCollider2D>().size = new Vector2(1f, 40f);
            var wr = Go("Parede direita", root.transform, new Vector3(World.Width + 0.5f, 10f, 0f));
            wr.AddComponent<BoxCollider2D>().size = new Vector2(1f, 40f);

            var decor = Go("Ruínas (decoração)", root.transform);
            foreach (var (sprite, x, scale) in Decor)
            {
                var go = Go(sprite == "arch" ? "Arco" : "Coluna", decor.transform, new Vector3(Px(x), 0f, 1f));
                go.transform.localScale = new Vector3(scale, scale, 1f);
                Sr(go, sprite, true, 10, Pal.OssoSombra.ToColor());
                SpriteShadow(go);
            }

            var blocks = Go("Blocos", root.transform);
            var grass = Go("Capim", root.transform);
            for (int i = 0; i < Blocks.GetLength(0); i++)
            {
                float x = Blocks[i, 0], y = Blocks[i, 1], w = Blocks[i, 2], h = Blocks[i, 3];
                var size = new Vector2(Px(w), Px(h));
                var go = Go($"Bloco {i + 1}", blocks.transform, new Vector3(Px(x + w / 2f), U.WebY(y + h / 2f), 0f));
                Tiled(go, "block" + (i % 4), true, 20, size);
                go.AddComponent<BoxCollider2D>().size = size;
                RectShadow(go, size);
                for (float gx = x + 10; gx < x + w - 10; gx += 36) Grass(grass.transform, gx, y + 2);
            }
            for (float x = 20; x < 3840; x += 44) Grass(grass.transform, x + ((x * 7) % 17), World.GroundYWeb + 2);
        }

        static void Grass(Transform parent, float xWeb, float yWeb)
        {
            var go = Go("Capim", parent, new Vector3(Px(xWeb), U.WebY(yWeb), 0.5f));
            Sr(go, "grass", true, 22);
            var sway = go.AddComponent<GrassSway>();
            sway.phase = (xWeb * 13f % 2000f) / 1000f;
        }

        static FogaoCheckpoint BuildFogao()
        {
            var go = Go("Fogão de chão", null, new Vector3(World.CheckpointX, 0f, 0f));
            var coal = Go("Brasas", go.transform);
            coal.transform.localPosition = new Vector3(0f, Px(-2), 0f);
            Sr(coal, "coal", false, 24);
            var stones = Go("Pedras", go.transform);
            Sr(stones, "fogao", true, 26);
            var flame = Go("Chama", go.transform);
            flame.transform.localPosition = new Vector3(0f, Px(4), 0f);
            var flameSr = Sr(flame, "flame", false, 25);

            var lightGo = Go("Luz do fogo", go.transform);
            lightGo.transform.localPosition = new Vector3(0f, Px(40), 0f);
            var light = Light(lightGo, Light2D.LightType.Point, new Color(1f, 0.62f, 0.3f), 1.5f, 11f, 0.5f, true, 0.85f, true, 2.5f);
            var flicker = lightGo.AddComponent<Flicker>();

            var embers = Particles("Fagulhas", go.transform, new Vector3(0, Px(16), 0), _particlePixel, 27,
                Pal.Brasa.ToColor(), Pal.Chama.ToColor(), 0.12f, 2.2f, 1.6f, -0.05f, 14f, ParticleSystemShapeType.Cone, 0.4f, 18f);
            var smoke = Particles("Fumaça", go.transform, new Vector3(0, Px(40), 0), _particleSoft, 23,
                Pal.Ardosia.ToColor(0.35f), Pal.Nevoa.ToColor(0.25f), 1.2f, 0.9f, 3f, -0.01f, 3f, ParticleSystemShapeType.Cone, 0.3f, 10f);

            var f = go.AddComponent<FogaoCheckpoint>();
            f.fireLight = light;
            f.flicker = flicker;
            f.flame = flameSr;
            f.embers = embers;
            f.smoke = smoke;
            return f;
        }

        static FireBarrier BuildBarrier()
        {
            var go = Go("Barreira de fogo", null, new Vector3(World.BossDoorX, 0f, 0f));
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1f, 30f);
            col.offset = new Vector2(0f, 15f);
            var flames = new List<SpriteRenderer>();
            for (int i = 0; i < 2; i++)
            {
                var f = Go("Chamas " + (i + 1), go.transform);
                f.transform.localPosition = new Vector3(i == 0 ? -0.35f : 0.35f, 0f, 0f);
                flames.Add(Tiled(f, "firewall", false, 40, new Vector2(2f, i == 0 ? 8f : 6f)));
            }
            var lightGo = Go("Luz da barreira", go.transform);
            lightGo.transform.localPosition = new Vector3(0f, 2.5f, 0f);
            var light = Light(lightGo, Light2D.LightType.Point, new Color(1f, 0.5f, 0.2f), 1.3f, 9f, 0.5f, true, 0.7f, true, 3f);
            lightGo.AddComponent<Flicker>().baseRadius = 9f;
            var embers = Particles("Fagulhas", go.transform, new Vector3(0, 0.2f, 0), _particlePixel, 41,
                Pal.Brasa.ToColor(), Pal.Chama.ToColor(), 0.12f, 3f, 1.4f, -0.05f, 30f, ParticleSystemShapeType.Box, 1f);
            var sh = embers.shape;
            sh.scale = new Vector3(1.2f, 0.2f, 0.2f);

            var b = go.AddComponent<FireBarrier>();
            b.blocker = col;
            b.flames = flames.ToArray();
            b.glow = light;
            b.embers = embers;
            return b;
        }

        // ------------------------------------------------------------ personagens

        static PlayerController BuildPlayer()
        {
            var go = Go("Andarilho", null, new Vector3(World.PlayerStartX, 0.05f, 0f));
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(Px(20), Px(50));
            col.offset = new Vector2(0f, Px(25));

            var visual = Go("Visual", go.transform);
            var sr = Sr(visual, "p_idle", true, 35);
            var slashGo = Go("Golpe", go.transform);
            var slash = Sr(slashGo, "slash", false, 36);
            slash.enabled = false;

            var lamp = Go("Lampião", go.transform);
            lamp.transform.localPosition = new Vector3(Px(10), Px(44), 0f);
            Light(lamp, Light2D.LightType.Point, new Color(1f, 0.78f, 0.5f), 0.7f, 4.8f, 0.4f, true, 0.5f, true, 2f);

            var pc = go.AddComponent<PlayerController>();
            pc.visual = sr;
            pc.slash = slash;
            pc.sprites = new PlayerSprites
            {
                idle = _sp["p_idle"], idle2 = _sp["p_idle2"], run1 = _sp["p_run1"], run2 = _sp["p_run2"],
                jump = _sp["p_jump"], att1 = _sp["p_att1"], att2 = _sp["p_att2"], att3 = _sp["p_att3"],
                heal = _sp["p_heal"], hurt = _sp["p_hurt"], roll = _sp["p_roll"],
            };
            return pc;
        }

        static GhostEnemy[] BuildGhosts()
        {
            var root = Go("Almas penadas");
            var list = new List<GhostEnemy>();
            for (int i = 0; i < GhostTuning.Spawns.Length; i++)
            {
                var s = GhostTuning.Spawns[i];
                var go = Go($"Alma penada {i + 1}", root.transform, new Vector3(s.X, World.GroundTop + GhostTuning.HoverAboveGround, 0f));
                var sr = Sr(go, "g_idle", false, 30, new Color(1f, 1f, 1f, 0.85f));
                var lightGo = Go("Brilho", go.transform);
                lightGo.transform.localPosition = new Vector3(0f, Px(10), 0f);
                var light = Light(lightGo, Light2D.LightType.Point, Pal.Espectro.ToColor(), 0.9f, 3.2f, 0.2f, false, 0.5f, true, 1.5f);
                var g = go.AddComponent<GhostEnemy>();
                g.body = sr;
                g.glow = light;
                g.idle = _sp["g_idle"]; g.idle2 = _sp["g_idle2"]; g.wind = _sp["g_wind"]; g.att = _sp["g_att"];
                g.spawnX = s.X; g.minX = s.MinX; g.maxX = s.MaxX;
                list.Add(g);
            }
            return list.ToArray();
        }

        static BoitataBoss BuildBoss()
        {
            var go = Go("Boitatá", null, new Vector3(World.ArenaRight - 6f, -4f, 0f));
            var headGo = Go("Cabeça", go.transform);
            var head = Sr(headGo, "bt_head", false, 45);
            var body = Go("Corpo");
            var segs = new List<SpriteRenderer>();
            for (int i = 0; i < BossTuning.Segments; i++)
            {
                var sgo = Go($"Segmento {i + 1}", body.transform);
                segs.Add(Sr(sgo, "bt_seg", false, 44 - i));
            }
            var lightGo = Go("Luz do Boitatá", go.transform);
            var light = Light(lightGo, Light2D.LightType.Point, new Color(1f, 0.55f, 0.22f), 1.6f, 11f, 1f, true, 0.85f, true, 3f);
            var flicker = lightGo.AddComponent<Flicker>();
            flicker.baseIntensity = 1.6f;
            flicker.baseRadius = 11f;

            var warn = Go("Aviso da investida");
            var warnSr = Sr(warn, "px", false, 23, Pal.Perigo.ToColor(0.85f));
            warn.transform.localScale = new Vector3((World.ArenaRight - World.ArenaLeft) / 0.125f, Px(6) / 0.125f, 1f);
            warnSr.enabled = false;

            var fbGo = Go("Bola de fogo (modelo)");
            Sr(fbGo, "fireball", false, 46);
            var fbLightGo = Go("Luz", fbGo.transform);
            Light(fbLightGo, Light2D.LightType.Point, new Color(1f, 0.6f, 0.25f), 1.1f, 2.6f, 0.2f, false, 0.5f, false);
            var fb = fbGo.AddComponent<Fireball>();
            fbGo.SetActive(false);

            var b = go.AddComponent<BoitataBoss>();
            b.head = head;
            b.segments = segs.ToArray();
            b.headLight = light;
            b.headFlicker = flicker;
            b.warnLine = warnSr;
            b.fireballTemplate = fb;
            b.headSprite = _sp["bt_head"]; b.headSprite2 = _sp["bt_head2"];
            b.segSprite = _sp["bt_seg"]; b.segSprite2 = _sp["bt_seg2"];
            return b;
        }

        static void BuildDirector(Camera cam, PlayerController player, GhostEnemy[] ghosts, BoitataBoss boss,
            FogaoCheckpoint fogao, FireBarrier barrier)
        {
            var go = Go("Diretor");
            go.AddComponent<Sfx>();
            var d = go.AddComponent<GameDirector>();
            d.player = player;
            d.ghosts = ghosts;
            d.boss = boss;
            d.fogao = fogao;
            d.barrier = barrier;
            d.cameraRig = cam.GetComponent<CameraRig>();
            d.sparks = Particles("Faíscas", go.transform, Vector3.zero, _particlePixel, 50,
                Pal.Chama.ToColor(), Pal.Olho.ToColor(), 0.14f, 7f, 0.35f, 0.6f, 0f, ParticleSystemShapeType.Sphere, 0.1f, 25f, false, 300);
            d.healChips = Particles("Lascas de cura", go.transform, Vector3.zero, _particlePixel, 50,
                Pal.Brasa.ToColor(), Pal.Chama.ToColor(), 0.12f, 3f, 0.7f, -0.2f, 0f, ParticleSystemShapeType.Sphere, 0.4f, 25f, false, 100);

            var hud = go.AddComponent<Hud>();
            hud.director = d;
            hud.flaskFull = ArtImporter.Texture("flask");
            hud.flaskEmpty = ArtImporter.Texture("flask_empty");
        }

        static void AddToBuildSettings()
        {
            var list = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
            foreach (var s in EditorBuildSettings.scenes)
                if (s.path != ScenePath) list.Add(new EditorBuildSettingsScene(s.path, false));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
