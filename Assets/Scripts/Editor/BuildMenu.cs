using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ProceduralHappy.EditorTools
{
    /// <summary>
    /// Menu Build: versão de desenvolvimento (com o painel de cheats) e versão de mercado
    /// (sem cheats, sem Development Build), para Windows e Linux. Saída em
    /// Builds/{Dev|Release}-{Windows|Linux}.
    ///
    /// Também roda em linha de comando — os scripts Tools/build.ps1 e Tools/build.sh já
    /// chamam isto. Direto:
    ///   Unity -batchmode -quit -executeMethod ProceduralHappy.EditorTools.BuildMenu.BuildReleaseWindows
    /// Build de Linux precisa do módulo "Linux Build Support" instalado no Unity Hub.
    /// </summary>
    public static class BuildMenu
    {
        [MenuItem("Build/Dev - Windows (com cheats)")]
        public static void BuildDevWindows() => Run(Windows(dev: true));

        [MenuItem("Build/Mercado - Windows (sem cheats)")]
        public static void BuildReleaseWindows() => Run(Windows(dev: false));

        [MenuItem("Build/Dev - Linux (com cheats)")]
        public static void BuildDevLinux() => Run(Linux(dev: true));

        [MenuItem("Build/Mercado - Linux (sem cheats)")]
        public static void BuildReleaseLinux() => Run(Linux(dev: false));

        [MenuItem("Build/Release com cheats - Windows (sem logs de dev)")]
        public static void BuildCheatsWindows() => Run(Windows(dev: false, cheats: true));

        [MenuItem("Build/Release com cheats - Linux (sem logs de dev)")]
        public static void BuildCheatsLinux() => Run(Linux(dev: false, cheats: true));

        [MenuItem("Build/Todos (Dev e Mercado, Windows e Linux)")]
        public static void BuildAll() =>
            Run(Windows(true), Windows(false), Linux(true), Linux(false));

        [MenuItem("Build/Windows (Dev e Mercado)")]
        public static void BuildWindows() => Run(Windows(true), Windows(false));

        [MenuItem("Build/Linux (Dev e Mercado)")]
        public static void BuildLinux() => Run(Linux(true), Linux(false));

        [MenuItem("Build/Dev - Windows e Linux")]
        public static void BuildDevAll() => Run(Windows(true), Linux(true));

        [MenuItem("Build/Mercado - Windows e Linux")]
        public static void BuildReleaseAll() => Run(Windows(false), Linux(false));

        private readonly struct Target
        {
            public readonly string Folder;
            public readonly string File;
            public readonly BuildTarget Platform;
            public readonly bool Dev;
            public readonly bool Cheats;

            public Target(string folder, string file, BuildTarget platform, bool dev, bool cheats = false)
            {
                Folder = folder;
                File = file;
                Platform = platform;
                Dev = dev;
                Cheats = cheats;
            }
        }

        private static Target Windows(bool dev, bool cheats = false) => new Target(
            cheats ? "Builds/Release-Cheats-Windows" : dev ? "Builds/Dev-Windows" : "Builds/Release-Windows",
            "ProceduralHappy.exe", BuildTarget.StandaloneWindows64, dev, cheats);

        private static Target Linux(bool dev, bool cheats = false) => new Target(
            cheats ? "Builds/Release-Cheats-Linux" : dev ? "Builds/Dev-Linux" : "Builds/Release-Linux",
            "ProceduralHappy.x86_64", BuildTarget.StandaloneLinux64, dev, cheats);

        private static void Run(params Target[] targets)
        {
            bool allOk = true;

            foreach (Target target in targets)
            {
                allOk &= Build(target);
            }

            // Em linha de comando o código de saída é o que o script/CI enxerga.
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(allOk ? 0 : 1);
            }
        }

        private static bool Build(Target target)
        {
            var scenes = new List<string>();
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled)
                {
                    scenes.Add(scene.path);
                }
            }

            Directory.CreateDirectory(target.Folder);
            string path = string.IsNullOrEmpty(target.File)
                ? target.Folder
                : Path.Combine(target.Folder, target.File);

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = path,
                target = target.Platform,
                options = target.Dev ? BuildOptions.Development : BuildOptions.None,
                extraScriptingDefines = target.Cheats ? new[] { "CHEATS_ENABLED" } : new string[0],
            });

            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"Build ok: {path} ({report.summary.totalSize / (1024 * 1024)} MB)");
                return true;
            }

            Debug.LogError($"Build falhou ({target.Folder}): {report.summary.result}");
            return false;
        }
    }
}
