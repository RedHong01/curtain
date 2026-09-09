using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Process = System.Diagnostics.Process;
using ProcessStartInfo = System.Diagnostics.ProcessStartInfo;

namespace DuoCurtain.Editor
{
    public static class DuoCurtainWebGLPublishPipeline
    {
        [MenuItem("Duo Curtain/WebGL/Build + Update Website + Push")]
        public static void BuildUpdateWebsiteAndPush()
        {
            var websiteRoot = Environment.GetEnvironmentVariable("DUOCURTAIN_WEBSITE_ROOT");
            if (string.IsNullOrWhiteSpace(websiteRoot)) throw new InvalidOperationException("Set DUOCURTAIN_WEBSITE_ROOT to the local ReDInAStrike.com checkout before publishing.");
            var slug = Environment.GetEnvironmentVariable("DUOCURTAIN_GAME_SLUG") ?? "curtain";
            Publish(DuoCurtainWebGLBuilder.BuildReleasePackage(), websiteRoot, slug);
        }

        public static void Publish(string packageRoot, string websiteRoot, string slug)
        {
            DuoCurtainWebGLBuilder.ValidatePackage(packageRoot);
            CopyPackage(packageRoot, Path.Combine(websiteRoot, "public", slug));
            CopyPackage(packageRoot, Path.Combine(websiteRoot, "docs", slug));
            RunGit(websiteRoot, "add", "--", $"public/{slug}", $"docs/{slug}");
            var status = RunGit(websiteRoot, "status", "--porcelain", "--", $"public/{slug}", $"docs/{slug}");
            if (string.IsNullOrWhiteSpace(status)) { Debug.Log("Website package unchanged; no empty commit created."); return; }
            RunGit(websiteRoot, "commit", "-m", $"Publish Curtain WebGL build {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC");
            var branch = Environment.GetEnvironmentVariable("DUOCURTAIN_WEBSITE_BRANCH") ?? "main";
            RunGit(websiteRoot, "push", "origin", branch);
            Debug.Log($"Curtain WebGL published: {Environment.GetEnvironmentVariable("DUOCURTAIN_PAGES_URL") ?? "https://redhong01.github.io/ReDInAStrike.com/curtain/"}");
        }

        private static void CopyPackage(string source, string target)
        {
            if (Directory.Exists(target)) Directory.Delete(target, true);
            Directory.CreateDirectory(target);
            foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
            {
                var relative = file.Substring(source.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                var destination = Path.Combine(target, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(destination));
                File.Copy(file, destination, true);
            }
            File.WriteAllText(Path.Combine(target, ".nojekyll"), "");
            DuoCurtainWebGLBuilder.ValidatePackage(target);
        }

        private static string RunGit(string worktree, params string[] args)
        {
            var info = new ProcessStartInfo("git") { WorkingDirectory = worktree, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            foreach (var arg in args) info.ArgumentList.Add(arg);
            using var process = Process.Start(info);
            var output = process.StandardOutput.ReadToEnd();
            var error = process.StandardError.ReadToEnd();
            process.WaitForExit();
            if (process.ExitCode != 0) throw new InvalidOperationException($"git {string.Join(" ", args)} failed: {error}");
            return output;
        }
    }
}
