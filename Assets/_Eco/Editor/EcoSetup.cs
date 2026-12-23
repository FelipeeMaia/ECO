using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace Eco.EditorTools
{
    /// Monta materiais, pós-processamento e a cena principal. Preserva o EcoConfig existente.
    public static class EcoSetup
    {
        const string Root = "Assets/_Eco";
        public const string ScenePath = Root + "/Eco.unity";

        [MenuItem("ECO/Reconstruir cena")]
        public static void Rebuild()
        {
            Folder("Materials");
            Folder("UI");
            EcoConfig config = Load<EcoConfig>("EcoConfig.asset");
            config.floor = Lit("Floor", Palette.Floor, 0.35f);
            config.floorAlt = Lit("FloorAlt", Palette.FloorAlt, 0.3f);
            config.wall = Lit("Wall", Palette.Wall, 0.25f);
            config.prop = Lit("Prop", Palette.Prop, 0.2f);
            config.dark = Lit("Dark", Palette.Shadow, 0.4f);
            config.player = Lit("Player", Palette.Player, 0.3f);
            config.hostileBody = Lit("HostileBody", Color.Lerp(Palette.Hostile, Palette.Shadow, 0.6f), 0.3f);
            config.echoBody = Lit("EchoBody", Color.Lerp(Palette.Echo, Palette.Shadow, 0.55f), 0.5f);
            config.accent = Glow("Accent", Palette.Accent, 0.9f);
            config.hostile = Glow("Hostile", Palette.Hostile, 0.9f);
            config.echo = Glow("Echo", Palette.Echo, 0.8f);
            config.gate = Glow("Gate", Palette.Hostile, 0.25f);
            config.flash = Glow("Flash", Palette.Player, 0.5f);
            config.telegraph = Transparent("Telegraph", "Universal Render Pipeline/Unlit", Palette.Hostile.WithAlpha(0.32f));
            config.echoGlass = Transparent("EchoGlass", "Universal Render Pipeline/Unlit", Palette.Echo.WithAlpha(0.3f));
            config.particle = Transparent("Particle", "Universal Render Pipeline/Particles/Unlit", new Color(1.6f, 1.6f, 1.6f, 1));
            EcoArt.Apply(config);
            EditorUtility.SetDirty(config);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Lighting();
            Transform target = new GameObject("Camera Target").transform;
            CinemachineImpulseSource impulse = Cameras(target);

            var game = new GameObject("Game");
            var fx = game.AddComponent<Fx>();
            var fxData = new SerializedObject(fx);
            fxData.FindProperty("impulse").objectReferenceValue = impulse;
            fxData.ApplyModifiedPropertiesWithoutUndo();
            game.AddComponent<Bullets>();
            var audio = new GameObject("Audio");
            audio.AddComponent<Sfx>().config = config;
            audio.AddComponent<Music>().config = config;
            var loop = game.AddComponent<GameLoop>();
            loop.config = config;
            loop.fx = fx;
            loop.cameraTarget = target;
            loop.rig = Object.FindAnyObjectByType<CinemachineCamera>();
            loop.station = new GameObject("Station").AddComponent<Station>();

            var hud = new GameObject("HUD");
            hud.AddComponent<UIDocument>().panelSettings = Panel();
            hud.AddComponent<Hud>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.productName = "ECO";
            PlayerSettings.companyName = "Felipe Maia";
            AssetDatabase.SaveAssets();
        }

        static void Lighting()
        {
            var key = new GameObject("Key Light").AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = Palette.Light;
            key.intensity = 1.6f;
            key.shadows = LightShadows.Soft;
            key.transform.rotation = Quaternion.Euler(52, -38, 0);
            RenderSettings.sun = key;
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.Floor * 1.1f;
            RenderSettings.ambientEquatorColor = Palette.Floor * 0.8f;
            RenderSettings.ambientGroundColor = Palette.Shadow * 1.5f;

            VolumeProfile profile = Load<VolumeProfile>("EcoVolume.asset");
            Effect<Tonemapping>(profile).mode.Override(TonemappingMode.Neutral);
            var bloom = Effect<Bloom>(profile);
            bloom.intensity.Override(0.45f);
            bloom.threshold.Override(1f);
            Effect<Vignette>(profile).intensity.Override(0.28f);
            var color = Effect<ColorAdjustments>(profile);
            color.postExposure.Override(0.35f);
            color.contrast.Override(12);
            color.saturation.Override(4);
            EditorUtility.SetDirty(profile);
            var volume = new GameObject("Volume").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        static T Effect<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet(out T existing)) return existing;
            T added = profile.Add<T>(true);
            AssetDatabase.AddObjectToAsset(added, profile);
            return added;
        }

        static CinemachineImpulseSource Cameras(Transform target)
        {
            var main = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = main.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Palette.Shadow;
            main.AddComponent<AudioListener>();
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            main.AddComponent<CinemachineBrain>();

            var rig = new GameObject("Gameplay Camera");
            rig.transform.rotation = Quaternion.Euler(66, 0, 0);
            var cm = rig.AddComponent<CinemachineCamera>();
            cm.Follow = target;
            LensSettings lens = LensSettings.Default;
            lens.FieldOfView = 45;
            cm.Lens = lens;
            var follow = rig.AddComponent<CinemachineFollow>();
            follow.FollowOffset = new Vector3(0, 20, -8.9f);
            TrackerSettings tracker = follow.TrackerSettings;
            tracker.BindingMode = Unity.Cinemachine.TargetTracking.BindingMode.WorldSpace;
            tracker.PositionDamping = Vector3.one * 0.35f;
            follow.TrackerSettings = tracker;
            rig.AddComponent<CinemachineImpulseListener>();
            return new GameObject("Impulse").AddComponent<CinemachineImpulseSource>();
        }

        static PanelSettings Panel()
        {
            string theme = Root + "/UI/Theme.tss";
            if (!System.IO.File.Exists(theme))
            {
                System.IO.File.WriteAllText(theme, "@import url(\"unity-theme://default\");\n");
                AssetDatabase.ImportAsset(theme);
            }
            PanelSettings panel = Load<PanelSettings>("UI/Panel.asset");
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(theme);
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1600, 900);
            panel.match = 0.5f;
            EditorUtility.SetDirty(panel);
            return panel;
        }

        static T Load<T>(string file) where T : ScriptableObject
        {
            string path = $"{Root}/{file}";
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static Material Mat(string name, string shaderName)
        {
            string path = $"{Root}/Materials/{name}.mat";
            Shader shader = Shader.Find(shaderName);
            if (!shader) throw new System.InvalidOperationException("Shader não encontrado: " + shaderName);
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m) { m.shader = shader; return m; }
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        internal static Material Lit(string name, Color color, float smoothness)
        {
            Material m = Mat(name, "Universal Render Pipeline/Lit");
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Glow(string name, Color color, float intensity)
        {
            Material m = Lit(name, color, 0.2f);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            m.SetColor("_EmissionColor", color.linear * intensity);
            return m;
        }

        static Material Transparent(string name, string shader, Color color)
        {
            Material m = Mat(name, shader);
            m.SetFloat("_Surface", 1);
            m.SetFloat("_Blend", 0);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void Folder(string name)
        {
            if (!AssetDatabase.IsValidFolder($"{Root}/{name}")) AssetDatabase.CreateFolder(Root, name);
        }
    }
}