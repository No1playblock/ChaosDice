using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ChaosDice.BalanceLab
{
    public static class LabMenu
    {
        [MenuItem("Tools/ChaosDice/Balance Lab/Run Wave One Example")]
        public static void RunExample() => Run("tools/balance-lab/examples/wave-one.json");

        [MenuItem("Tools/ChaosDice/Balance Lab/Auto Play Until Defeat")]
        public static void RunAutoPlay() => Run("tools/balance-lab/examples/auto-survival.json");

        [MenuItem("Tools/ChaosDice/Balance Lab/Run Config JSON...")]
        private static void ChooseConfig()
        {
            var path = EditorUtility.OpenFilePanel("Balance Lab config", "tools/balance-lab/examples", "json");
            if (!string.IsNullOrEmpty(path)) Run(path);
        }

        [MenuItem("Tools/ChaosDice/Balance Lab/Replay Saved Run...")]
        private static void Replay()
        {
            var path = EditorUtility.OpenFilePanel("Select saved replay.json", LabRunner.OutputRoot, "json");
            if (string.IsNullOrEmpty(path)) return;
            var next = Run(path);
            var previous = JsonUtility.FromJson<LabResult>(File.ReadAllText(Path.Combine(Path.GetDirectoryName(path), "result.json")));
            var current = JsonUtility.FromJson<LabResult>(File.ReadAllText(Path.Combine(next, "result.json")));
            Debug.Log("[BalanceLab] replay match=" + (previous.coreDigest == current.coreDigest) + " result=" + current.termination);
        }

        public static string Run(string path)
        {
            var output = LabRunner.RunFile(path);
            Debug.Log("[BalanceLab] Result: " + output);
            return output;
        }
    }
}
