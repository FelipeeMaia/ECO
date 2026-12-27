using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Eco.EditorTools
{
    /// Liga os pacotes CC0 de Assets/ThirdParty ao EcoConfig.
    static class EcoArt
    {
        const string Models = "Assets/ThirdParty/Quaternius/";
        const string Kit = "Assets/ThirdParty/Kenney/StationKit/";
        const string Motion = "Assets/_Eco/Animation";
        const string Textures = "Assets/_Eco/Textures/";

        public static void Apply(EcoConfig config)
        {
            if (!AssetDatabase.IsValidFolder(Motion)) AssetDatabase.CreateFolder("Assets/_Eco", "Animation");
            Astronauts(config);
            config.chaserModel = Mech("MechChaser", 0.58f, new Color(1f, 0.24f, 0.18f), new Vector3(0, 2.62f, 0.42f), 1f, "Run", "Kick", 5f, config);
            config.sentinelModel = Mech("MechSentinel", 0.6f, new Color(0.78f, 0.14f, 0.2f), new Vector3(0, 2.8f, 0.22f), 1.1f, "Walk", "Shoot_Small", 2.5f, config);
            config.sentinelModel.barrels = new[] { new Vector3(0.6f, 2.33f, 0.84f), new Vector3(-0.6f, 2.33f, 0.84f) };
            config.mortarModel = Mech("MechMortar", 0.8f, new Color(0.72f, 0.27f, 0.12f), new Vector3(0, 2.5f, 0f), 1.15f, "Walk", "Shoot_Big", 2.2f, config);

            config.floorPieces = Pieces("floor", "floor-detail", "floor-panel");
            config.wallPieces = Pieces("wall", "wall-pillar", "wall-window");
            config.coverPieces = Pieces("container-wide", "container-flat", "computer-system", "skip-rocks");
            var colors = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "station_colormap.png");
            config.stationFloor = Textured("StationFloor", colors, new Color(0.36f, 0.34f, 0.31f), Color.black);
            config.stationWall = Textured("StationWall", colors, new Color(0.24f, 0.27f, 0.31f), Color.black);
            config.stationCover = Textured("StationCover", colors, new Color(0.7f, 0.68f, 0.64f), Color.black);
            config.studioRobot = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "StudioRobot.png");
            config.studioName = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "StudioName.png");
            Quality();

            if (config.sounds.Length > 0) return;
            config.sounds = new[]
            {
                Bank(Sound.Shoot, "shot_"), Bank(Sound.HostileShoot, "hostileShot_"), Bank(Sound.Hit, "hit_"),
                Bank(Sound.Dash, "dash_"), Bank(Sound.Hurt, "hurt_"), Bank(Sound.Kill, "kill_"), Bank(Sound.Boom, "boom_"),
                Bank(Sound.Shield, "shield_"), Bank(Sound.Echo, "echo_"), Bank(Sound.Lock, "doorClose_"), Bank(Sound.Unlock, "doorOpen_")
            };
        }

        static void Astronauts(EcoConfig config)
        {
            string path = Models + "Astronaut.glb";
            Texture atlas = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Texture2D>().First();
            var spec = new ModelSpec
            {
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path),
                motion = Controller("Astronaut", path, ("Idle", "Idle_Gun"), ("Run", "Run_Gun"), ("RunShoot", "Run_Gun_Shoot"), ("Death", "Death")),
                scale = 0.76f,
                aims = true,
                coverSize = 1.05f
            };
            GameObject sample = Object.Instantiate(spec.prefab);
            spec.coverCenter = CharacterView.Find(sample.transform, "Head").position + new Vector3(0, 0.08f, 0.03f);
            Object.DestroyImmediate(sample);
            Measure(spec, path, "Idle_Gun", "Run_Gun");

            config.playerModel = Dress(spec, Textured("PlayerSuit", atlas, new Color(1f, 0.93f, 0.8f), Color.black), config.player, config.accent);
            config.echoModel = Dress(spec, Textured("EchoSuit", atlas, Color.Lerp(Palette.Echo, Palette.Shadow, 0.15f), Palette.Echo * 0.16f), config.echoBody, config.echo);
        }

        static ModelSpec Dress(ModelSpec source, Material suit, Material shell, Material glow)
        {
            var copy = JsonUtility.FromJson<ModelSpec>(JsonUtility.ToJson(source));
            copy.prefab = source.prefab;
            copy.motion = source.motion;
            copy.suit = suit;
            copy.shell = shell;
            copy.glow = glow;
            return copy;
        }

        static ModelSpec Mech(string name, float scale, Color tint, Vector3 cover, float coverSize, string run, string attack, float stride, EcoConfig config)
        {
            string path = Models + name + ".glb";
            var spec = new ModelSpec
            {
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path),
                motion = Controller(name, path, ("Idle", "Idle"), ("Run", run), ("Attack", attack), ("Death", "Death")),
                suit = Textured(name, AssetDatabase.LoadAssetAtPath<Texture2D>($"{Textures}{name}_gray.png"), tint, Color.black),
                shell = config.dark,
                glow = config.hostile,
                scale = scale,
                stride = stride,
                coverCenter = cover,
                coverSize = coverSize
            };
            Measure(spec, path, "Idle", run);
            return spec;
        }

        /// Quanto cada animação afunda no chão, para compensar em jogo.
        static void Measure(ModelSpec spec, string path, string idle, string run)
        {
            GameObject body = Object.Instantiate(spec.prefab);
            var skin = body.GetComponentInChildren<SkinnedMeshRenderer>();
            var mesh = new Mesh();
            spec.idleLift = Sink(idle, 0, 1);
            spec.runLift = Sink(run, 0, 1);
            spec.deathLift = Sink("Death", 0.8f, 1);
            Object.DestroyImmediate(mesh);
            Object.DestroyImmediate(body);

            float Sink(string clipName, float from, float to)
            {
                AnimationClip clip = Clip(path, clipName);
                float lowest = float.MaxValue;
                for (int i = 0; i <= 12; i++)
                {
                    clip.SampleAnimation(body, clip.length * Mathf.Lerp(from, to, i / 12f));
                    skin.BakeMesh(mesh, true);
                    foreach (Vector3 v in mesh.vertices) lowest = Mathf.Min(lowest, skin.transform.TransformPoint(v).y);
                }
                return -lowest;
            }
        }

        static AnimationClip Clip(string path, string name) =>
            AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c => c.name.EndsWith("|" + name));

        static AnimatorController Controller(string name, string source, params (string state, string clip)[] states)
        {
            string path = $"{Motion}/{name}.controller";
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (existing) return existing;
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter(new AnimatorControllerParameter { name = "Rate", type = AnimatorControllerParameterType.Float, defaultFloat = 1 });
            foreach ((string state, string clip) in states)
            {
                AnimationClip copy = Object.Instantiate(Clip(source, clip));
                copy.name = name + state;
                AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(copy);
                settings.loopTime = state != "Death" && state != "Attack";
                AnimationUtility.SetAnimationClipSettings(copy, settings);
                AssetDatabase.CreateAsset(copy, $"{Motion}/{name}{state}.anim");
                AnimatorState node = controller.layers[0].stateMachine.AddState(state);
                node.motion = copy;
                node.speedParameterActive = state.StartsWith("Run");
                if (node.speedParameterActive) node.speedParameter = "Rate";
            }
            return controller;
        }

        /// Sem suavização, as frestas do piso cintilam quando a câmera anda.
        static void Quality()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset", new[] { "Assets/Settings" }))
            {
                var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(guid));
                asset.msaaSampleCount = 4;
                asset.shadowDistance = 45;
                // O navegador usa o nível "Mobile": mesma nitidez do PC, sem o oclusor de ambiente.
                asset.renderScale = 1;
                asset.mainLightShadowmapResolution = 2048;
                var data = new SerializedObject(asset);
                data.FindProperty("m_SoftShadowsSupported").boolValue = true;
                data.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
            }
        }

        static Material Textured(string name, Texture texture, Color tint, Color emission)
        {
            Material m = EcoSetup.Lit(name, tint, 0.25f);
            m.SetTexture("_BaseMap", texture);
            if (emission.maxColorComponent <= 0) return m;
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            m.SetColor("_EmissionColor", emission);
            return m;
        }

        static Mesh[] Pieces(params string[] names) => names.Select(name =>
        {
            string path = Kit + name + ".fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            if (!importer.isReadable || importer.materialImportMode != ModelImporterMaterialImportMode.None)
            {
                // A fusão de peças em tempo de execução precisa ler a malha.
                importer.isReadable = true;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importAnimation = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentInChildren<MeshFilter>().sharedMesh;
        }).ToArray();

        static SoundBank Bank(Sound sound, string prefix) => new SoundBank
        {
            sound = sound,
            gain = 1,
            clips = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Eco/Audio", "Assets/ThirdParty/Kenney/SciFiSounds" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => System.IO.Path.GetFileName(path).StartsWith(prefix))
                .OrderBy(path => path)
                .Select(AssetDatabase.LoadAssetAtPath<AudioClip>).ToArray()
        };
    }
}