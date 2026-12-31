// Test-only. Copy it into Assets/<any folder>/Editor of a throwaway copy of the project, never into the project itself.
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class FontProbeBuild
{
    // Unity -batchmode -quit -projectPath <copy> -buildTarget StandaloneOSX -executeMethod FontProbeBuild.Build -out <Probe.app>
    public static void Build()
    {
        string[] args = Environment.GetCommandLineArgs();
        PlayerSettings.productName = "CurtainFontProbe";
        PlayerSettings.companyName = "FontProbe";
        // macOS players store preferences under the bundle id. Without this the probe overwrites the real game's settings.
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.fontprobe.curtain");
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = args[Array.IndexOf(args, "-out") + 1],
            target = BuildTarget.StandaloneOSX,
            targetGroup = BuildTargetGroup.Standalone
        });
        Debug.Log("[FontProbeBuild] " + report.summary.result);
        if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(3);
    }
}
