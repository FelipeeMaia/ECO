using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Eco.EditorTools
{
    /// Liga os pacotes CC0 de Assets/ThirdParty ao EcoConfig.
    static class EcoArt
    {
        const string Astronaut = "Assets/ThirdParty/Quaternius/Astronaut.glb";
        const string Kit = "Assets/ThirdParty/Kenney/StationKit/";
        const string Audio = "Assets/ThirdParty/Kenney/SciFiSounds/";
        const string Motion = "Assets/_Eco/Animation";

        public static void Apply(EcoConfig config)
        {
            config.astronaut = AssetDatabase.LoadAssetAtPath<GameObject>(Astronaut);
            config.astronautMotion = Controller();
            Texture atlas = AssetDatabase.LoadAllAssetsAtPath(Astronaut).OfType<Texture2D>().First();
            config.playerSuit = Textured("PlayerSuit", atlas, new Color(1f, 0.93f, 0.8f), Color.black);
            config.echoSuit = Textured("EchoSuit", atlas, Color.Lerp(Palette.Echo, Palette.Shadow, 0.15f), Palette.Echo * 0.16f);

            config.floorPieces = Pieces("floor", "floor-detail", "floor-panel");
            config.wallPieces = Pieces("wall", "wall-pillar", "wall-window");
            config.coverPieces = Pieces("container-wide", "container-flat", "computer-system", "skip-rocks");
            var colors = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Eco/Textures/station_colormap.png");
            config.stationFloor = Textured("StationFloor", colors, new Color(0.36f, 0.34f, 0.31f), Color.black);
            config.stationWall = Textured("StationWall", colors, new Color(0.24f, 0.27f, 0.31f), Color.black);
            config.stationCover = Textured("StationCover", colors, new Color(0.7f, 0.68f, 0.64f), Color.black);

            if (config.sounds.Length > 0) return;
            config.sounds = new[]
            {
                Bank(Sound.Shoot, 0.8f, "laserSmall_"), Bank(Sound.HostileShoot, 0.7f, "laserRetro_"),
                Bank(Sound.Hit, 0.7f, "impactMetal_"), Bank(Sound.Kill, 0.7f, "explosionCrunch_"),
                Bank(Sound.Boom, 0.9f, "lowFrequency_explosion_"), Bank(Sound.Lock, 0.9f, "doorClose_"),
                Bank(Sound.Unlock, 0.9f, "doorOpen_"), Bank(Sound.Echo, 0.9f, "forceField_")
            };
        }

        static AnimatorController Controller()
        {
            if (!AssetDatabase.IsValidFolder(Motion)) AssetDatabase.CreateFolder("Assets/_Eco", "Animation");
            string path = Motion + "/Astronaut.controller";
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (existing) return existing;
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter(new AnimatorControllerParameter { name = "Rate", type = AnimatorControllerParameterType.Float, defaultFloat = 1 });
            State(controller, "Idle", "Idle_Gun", true, false);
            State(controller, "Run", "Run_Gun", true, true);
            State(controller, "RunShoot", "Run_Gun_Shoot", true, true);
            State(controller, "Death", "Death", false, false);
            return controller;
        }

        static void State(AnimatorController controller, string name, string source, bool loop, bool rated)
        {
            AnimationClip original = AssetDatabase.LoadAllAssetsAtPath(Astronaut).OfType<AnimationClip>().First(c => c.name.EndsWith("|" + source));
            AnimationClip clip = Object.Instantiate(original);
            clip.name = name;
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, $"{Motion}/{name}.anim");
            AnimatorState state = controller.layers[0].stateMachine.AddState(name);
            state.motion = clip;
            state.speedParameterActive = rated;
            if (rated) state.speedParameter = "Rate";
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

        static SoundBank Bank(Sound sound, float gain, string prefix) => new SoundBank
        {
            sound = sound,
            gain = gain,
            clips = AssetDatabase.FindAssets("t:AudioClip", new[] { Audio.TrimEnd('/') })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => System.IO.Path.GetFileName(path).StartsWith(prefix))
                .OrderBy(path => path)
                .Select(AssetDatabase.LoadAssetAtPath<AudioClip>).ToArray()
        };
    }
}