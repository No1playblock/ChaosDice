using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// BuildPlayerOptions.subtarget is platform-specific: StandaloneBuildSubtarget.Player
// has the same numeric value as Android PVRTC. Never reuse a desktop subtarget here.
public static class AndroidEtc2ReleaseBuild
{
    public static void BuildFromCommandLine()
    {
        var outputPath = Environment.GetEnvironmentVariable("CHAOSDICE_AAB_OUTPUT");
        if (string.IsNullOrWhiteSpace(outputPath))
            throw new InvalidOperationException("CHAOSDICE_AAB_OUTPUT is required.");
        EditorUserBuildSettings.buildAppBundle = true;
        Build(outputPath);
    }
    public static void Build(string outputPath)
    {
        if (EditorApplication.isPlaying || EditorApplication.isCompiling)
            throw new InvalidOperationException("The Editor must be idle before building.");
        if (!EditorUserBuildSettings.buildAppBundle)
            throw new InvalidOperationException("Enable Android App Bundle before this build.");
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0) throw new InvalidOperationException("No enabled build scenes.");
        EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ETC2;
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            subtarget = (int)MobileTextureSubtarget.ETC2,
            scenes = scenes,
            locationPathName = outputPath,
            options = BuildOptions.DetailedBuildReport
        });
        var s = report.summary;
        var evidence = new Result { result = s.result.ToString(), errors = s.totalErrors,
            warnings = s.totalWarnings, bytes = s.totalSize, output = outputPath,
            texture = MobileTextureSubtarget.ETC2.ToString(), subtarget = (int)MobileTextureSubtarget.ETC2,
            options = s.options.ToString(), seconds = s.totalTime.TotalSeconds };
        File.WriteAllText(outputPath + ".build-result.json", JsonUtility.ToJson(evidence, true));
        Debug.Log("[AndroidEtc2ReleaseBuild] result=" + s.result + " errors=" + s.totalErrors + " warnings=" + s.totalWarnings);
        if (s.result != BuildResult.Succeeded) throw new BuildFailedException("ETC2 Android build failed.");
    }
    [Serializable] private sealed class Result
    {
        public string result, output, texture, options;
        public int errors, warnings;
        public ulong bytes;
        public int subtarget;
        public double seconds;
    }
}
