using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace DuoCurtain.Editor
{
    public static class DuoCurtainWebGLBuilder
    {
        public const string OutputFolder = "WebGL";
        public const string StagingFolder = "Temp/curtainWebGLRelease";
        private const string ArchiveFolder = "WebGL.Archive";

        [MenuItem("Duo Curtain/WebGL/Build Release Package")]
        public static void BuildReleasePackageMenu() => BuildReleasePackage();

        public static void BuildReleasePackageBatch() => BuildReleasePackage();

        public static string BuildReleasePackage()
        {
            var projectRoot = Directory.GetParent(Application.dataPath).FullName;
            var staging = Path.Combine(projectRoot, StagingFolder.Replace('/', Path.DirectorySeparatorChar));
            var output = Path.Combine(projectRoot, OutputFolder);
            var timer = Stopwatch.StartNew();
            var scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            if (scenes.Length == 0) throw new InvalidOperationException("No enabled scenes are present in EditorBuildSettings.");
            if (Directory.Exists(staging)) Directory.Delete(staging, true);
            Directory.CreateDirectory(staging);
            DuoCurtainWebGLBuildOptimizer.ApplyReleaseOptimization();
            var previousTarget = EditorUserBuildSettings.activeBuildTarget;
            try
            {
                if (previousTarget != BuildTarget.WebGL) EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = scenes, locationPathName = staging, target = BuildTarget.WebGL, options = BuildOptions.None });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new InvalidOperationException($"WebGL build failed with result {report.summary.result}. Existing {OutputFolder}/ was preserved.");
                ValidatePackage(staging);
                if (Directory.Exists(output))
                {
                    Directory.CreateDirectory(Path.Combine(projectRoot, ArchiveFolder));
                    Directory.Move(output, Path.Combine(projectRoot, ArchiveFolder, DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")));
                }
                Directory.Move(staging, output);
                timer.Stop();
                var files = PackageFiles(output);
                var totalBytes = files.Sum(file => new FileInfo(file).Length);
                File.WriteAllText(Path.Combine(output, "unity-build.provenance.json"), $"{{\n  \"editor\": \"{Application.unityVersion}\",\n  \"scenes\": [{string.Join(", ", scenes.Select(scene => \"\\\"\" + scene.Replace("\\", "/") + \"\\\"\"))}],\n  \"sizeBytes\": {totalBytes},\n  \"durationSeconds\": {timer.Elapsed.TotalSeconds:0.0},\n  \"compression\": \"Disabled\",\n  \"threads\": false,\n  \"wasm2023\": true\n}}\n");
                Debug.Log($"Duo Curtain WebGL release succeeded: {totalBytes / 1048576d:0.00} MB, {timer.Elapsed.TotalSeconds:0.0}s, scenes={scenes.Length}, files={string.Join(", ", files.Select(Path.GetFileName))}");
                return output;
            }
            catch
            {
                if (Directory.Exists(staging)) Directory.Delete(staging, true);
                throw;
            }
            finally
            {
                if (previousTarget != BuildTarget.WebGL) EditorUserBuildSettings.SwitchActiveBuildTarget(BuildPipeline.GetBuildTargetGroup(previousTarget), previousTarget);
            }
        }

        internal static string[] PackageFiles(string root)
        {
            var build = Path.Combine(root, "Build");
            return Directory.Exists(build) ? Directory.GetFiles(build, "*", SearchOption.TopDirectoryOnly) : Array.Empty<string>();
        }

        internal static void ValidatePackage(string root)
        {
            var index = Path.Combine(root, "index.html");
            var build = Path.Combine(root, "Build");
            if (!File.Exists(index) || !Directory.Exists(build)) throw new InvalidDataException("WebGL package must contain index.html and Build/.");
            var html = File.ReadAllText(index);
            var references = Regex.Matches(html, "(?:Build/|buildUrl\\s*\\+\\s*['\"])([^\"'\\s<>]+)").Cast<Match>().Select(match => match.Groups[1].Value.TrimStart('/')).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            foreach (var reference in references)
                if (!File.Exists(Path.Combine(build, reference))) throw new InvalidDataException($"index.html references missing Build/{reference}.");
            if (!references.Any(file => file.EndsWith(".loader.js", StringComparison.OrdinalIgnoreCase)) || !references.Any(file => file.EndsWith(".data", StringComparison.OrdinalIgnoreCase)) || !references.Any(file => file.EndsWith(".framework.js", StringComparison.OrdinalIgnoreCase)) || !references.Any(file => file.EndsWith(".wasm", StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException("WebGL package does not contain the four uncompressed Unity artifacts.");
        }
    }
}
