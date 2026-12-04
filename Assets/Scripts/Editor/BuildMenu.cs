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

        [MenuItem("Build/Dev - WebGL (com cheats)")]
        public static void BuildDevWebGL() => Run(WebGL(dev: true));

        [MenuItem("Build/Mercado - WebGL (sem cheats)")]
        public static void BuildReleaseWebGL() => Run(WebGL(dev: false));

        [MenuItem("Build/GitHub Pages (docs, WebGL sem cheats)")]
        public static void BuildGitHubPages()
        {
            Target target = WebGL(dev: false, folder: "docs");
            bool ok = Build(target);
            if (ok)
            {
                // .nojekyll garante que o GitHub Pages sirva todas as pastas e arquivos estáticos sem filtro do Jekyll.
                File.WriteAllText(Path.Combine(target.Folder, ".nojekyll"), string.Empty);
            }

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(ok ? 0 : 1);
            }
        }

        [MenuItem("Build/Todos (Dev e Mercado, Windows e Linux)")]
        public static void BuildAll() =>
            Run(Windows(true), Windows(false), Linux(true), Linux(false));

        [MenuItem("Build/Windows (Dev e Mercado)")]
        public static void BuildWindows() => Run(Windows(true), Windows(false));

        [MenuItem("Build/Linux (Dev e Mercado)")]
        public static void BuildLinux() => Run(Linux(true), Linux(false));

        [MenuItem("Build/WebGL (Dev e Mercado)")]
        public static void BuildWebGL() => Run(WebGL(true), WebGL(false));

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

            public Target(string folder, string file, BuildTarget platform, bool dev)
            {
                Folder = folder;
                File = file;
                Platform = platform;
                Dev = dev;
            }
        }

        private static Target Windows(bool dev) => new Target(
            dev ? "Builds/Dev-Windows" : "Builds/Release-Windows",
            "ProceduralHappy.exe", BuildTarget.StandaloneWindows64, dev);

        private static Target Linux(bool dev) => new Target(
            dev ? "Builds/Dev-Linux" : "Builds/Release-Linux",
            "ProceduralHappy.x86_64", BuildTarget.StandaloneLinux64, dev);

        private static Target WebGL(bool dev, string folder = null) => new Target(
            folder ?? (dev ? "Builds/Dev-WebGL" : "Builds/Release-WebGL"),
            string.Empty, BuildTarget.WebGL, dev);

        private static void ConfigureWebGLForStaticHosting()
        {
            // GitHub Pages não envia Content-Encoding para .gz/.br; decompressionFallback
            // permite carregar a build compactada diretamente em hospedagem estática.
            PlayerSettings.WebGL.template = "PROJECT:InfiniteDungeon";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
        }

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

            if (target.Platform == BuildTarget.WebGL)
            {
                ConfigureWebGLForStaticHosting();
                if (Directory.Exists(target.Folder))
                {
                    Directory.Delete(target.Folder, recursive: true);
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
