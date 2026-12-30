using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Tcherex.SepeSouls.EditorTools
{
    /// <summary>Build para macOS, pelo menu ou pela linha de comando (-executeMethod Tcherex.SepeSouls.EditorTools.BuildScript.BuildMac).</summary>
    public static class BuildScript
    {
        [MenuItem("Tcherex/Gerar build para macOS")]
        public static void BuildMac()
        {
            var options = new BuildPlayerOptions
            {
                scenes = new[] { SceneBuilder.ScenePath },
                locationPathName = "Builds/macOS/BrasaERuina.app",
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            Debug.Log($"[Tcherex] Build {s.result}: {s.outputPath} ({s.totalSize / (1024 * 1024)} MB, {s.totalTime.TotalSeconds:0} s)");
            if (Application.isBatchMode && s.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
