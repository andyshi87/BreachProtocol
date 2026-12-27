using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BreachProtocol.EditorTools
{
    public static class BreachBuild
    {
        public const string DiagnosticsDefine = "BP_ENABLE_DIAGNOSTICS";
        private const string OutputOverrideArg = "-bpBuildOutput";

        [MenuItem("破阵协议/构建 Windows x64 验收包（含诊断入口）")]
        public static void BuildWindows64()
        {
            BuildInternal(
                Path.Combine("Builds", "Windows", "BreachProtocol.exe"),
                BuildOptions.None,
                true);
        }

        [MenuItem("破阵协议/构建 Windows x64 正式发行包")]
        public static void BuildReleaseWindows64()
        {
            BuildInternal(
                Path.Combine("Builds", "WindowsRelease", "BreachProtocol.exe"),
                BuildOptions.None,
                false);
        }

        [MenuItem("破阵协议/构建 Windows x64 性能采样包")]
        public static void BuildPerformanceWindows64()
        {
            BuildInternal(
                Path.Combine("Builds", "Perf", "BreachProtocol.exe"),
                BuildOptions.Development,
                true);
        }

        private static void BuildInternal(string defaultRelativeOutput, BuildOptions buildOptions, bool withDiagnostics)
        {
            BreachDefaultContent.EnsureDefaultAssets();
            List<string> scenes = new List<string>();
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
                if (scene.enabled && File.Exists(scene.path))
                    scenes.Add(scene.path);
            if (scenes.Count < 2 || scenes[0] != "Assets/Scenes/MainMenu.unity")
                throw new InvalidOperationException("构建场景列表无效，MainMenu 必须排在第一位。");

            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string outputPath = ResolveOutputPath(projectRoot, defaultRelativeOutput);
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = outputPath,
                target = BuildTarget.StandaloneWindows64,
                options = buildOptions
            };
            if (withDiagnostics)
                options.extraScriptingDefines = new[] { DiagnosticsDefine };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            Debug.Log("破阵协议构建结果：" + summary.result + "，错误 " + summary.totalErrors +
                      "，大小 " + summary.totalSize + " 字节，输出 " + outputPath +
                      "，选项 " + buildOptions + "，诊断宏 " + (withDiagnostics ? "开启" : "关闭"));
            if (summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Windows x64 构建失败：" + summary.result + "，错误数 " + summary.totalErrors);
        }

        private static string ResolveOutputPath(string projectRoot, string defaultRelativeOutput)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (!string.Equals(args[i], OutputOverrideArg, StringComparison.OrdinalIgnoreCase))
                    continue;
                string custom = args[i + 1];
                if (string.IsNullOrWhiteSpace(custom))
                    break;
                return Path.GetFullPath(Path.IsPathRooted(custom)
                    ? custom
                    : Path.Combine(projectRoot, custom));
            }
            return Path.Combine(projectRoot, defaultRelativeOutput);
        }
    }
}