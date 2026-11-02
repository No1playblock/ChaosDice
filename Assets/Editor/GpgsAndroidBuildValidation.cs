using System;
using System.IO;
using System.Linq;

using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class GpgsAndroidBuildValidation
{
    public static void BuildAndroid()
    {
        var scenes = EditorBuildSettings.scenes
            .Where(scene => scene.enabled)
            .Select(scene => scene.path)
            .ToArray();

        if (scenes.Length == 0)
        {
            throw new InvalidOperationException("No enabled scenes are configured for this Android build.");
        }

        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = "Temp/GPGSValidation.apk",
            target = BuildTarget.Android,
            options = BuildOptions.Development
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;
        string result = string.Format(
            "Result={0}; Errors={1}; Warnings={2}; Size={3}; Duration={4}; Output={5}",
            summary.result,
            summary.totalErrors,
            summary.totalWarnings,
            summary.totalSize,
            summary.totalTime,
            options.locationPathName);

        File.WriteAllText("Temp/GPGSValidationBuildResult.txt", result);
        Debug.Log("GPGS Android validation build: " + result);

        if (summary.result != BuildResult.Succeeded)
        {
            throw new InvalidOperationException("Android validation build failed: " + result);
        }
    }
}
