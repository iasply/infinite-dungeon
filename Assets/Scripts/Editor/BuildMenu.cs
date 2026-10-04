using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ProceduralHappy.EditorTools
{
    /// <summary>
    /// Menu Build: gera a versão de desenvolvimento (com o botão de cheats no menu) e a
    /// versão de mercado (sem cheats, sem Development Build). Saída em Builds/Dev e
    /// Builds/Release. Também dá pra chamar em linha de comando:
    ///   Unity -batchmode -quit -executeMethod ProceduralHappy.EditorTools.BuildMenu.BuildRelease
    /// </summary>
    public static class BuildMenu
    {
        private const string ExeName = "ProceduralHappy.exe";

        [MenuItem("Build/Dev (com cheats)")]
        public static void BuildDev() => Build("Builds/Dev", BuildOptions.Development);

        [MenuItem("Build/Mercado (sem cheats)")]
        public static void BuildRelease() => Build("Builds/Release", BuildOptions.None);

        private static void Build(string folder, BuildOptions options)
        {
            var scenes = new System.Collections.Generic.List<string>();
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled)
                {
                    scenes.Add(scene.path);
                }
            }

            Directory.CreateDirectory(folder);

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = Path.Combine(folder, ExeName),
                target = BuildTarget.StandaloneWindows64,
                options = options,
            });

            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"Build ok: {folder} ({report.summary.totalSize / (1024 * 1024)} MB)");
                EditorUtility.RevealInFinder(Path.Combine(folder, ExeName));
            }
            else
            {
                Debug.LogError($"Build falhou: {report.summary.result}");
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
            }
        }
    }
}
