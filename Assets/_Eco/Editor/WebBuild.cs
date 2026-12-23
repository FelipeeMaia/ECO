using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.WebGL;
using UnityEngine;

namespace Eco.EditorTools
{
    /// Build para navegador, pronta para o itch.io, em Builds/Web.
    public static class WebBuild
    {
        public const string Folder = "Builds/Web";

        [MenuItem("ECO/Build para navegador")]
        public static void Run()
        {
            PlayerSettings.WebGL.template = "PROJECT:Eco";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            // O itch.io serve .gz com o cabeçalho certo, e o navegador compila enquanto baixa.
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Medium);
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL, Il2CppCodeGeneration.OptimizeSize);
            UserBuildSettings.codeOptimization = WasmCodeOptimization.RuntimeSpeed;

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { EcoSetup.ScenePath },
                locationPathName = Folder,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL
            });
            BuildSummary s = report.summary;
            Debug.Log($"BUILD WEB {s.result}: {s.totalSize / 1048576f:0.0} MB em {s.totalTime.TotalMinutes:0.0} min, {s.totalErrors} erros");
        }
    }
}