using UnityEngine;
using System;
using System.Security.Cryptography;
using System.Text;

namespace ChaosDice
{
    public static partial class SaveManager
    {
        // Existing run-only key, unchanged. Account numeric schema v9 and currencies are untouched.
        private const string KeyPendingTowerUpgrade = "ChaosDice.Run.PendingTowerUpgrade";
        private const string KeyPendingArchiveLast = "ChaosDice.Run.PendingTowerUpgrade.Archive.Last";
        private const string KeyPendingArchivePrefix = "ChaosDice.Run.PendingTowerUpgrade.Archive.V1.";
        public static string LastPendingUpgradeArchiveKey => PlayerPrefs.GetString(KeyPendingArchiveLast,string.Empty);
        public static string ReadPendingUpgradeArchive(string key) => !string.IsNullOrEmpty(key) && key.StartsWith(KeyPendingArchivePrefix,StringComparison.Ordinal)
            ? PlayerPrefs.GetString(key,string.Empty) : string.Empty;
        // Called exclusively by the existing explicit new-run action, before any run reset.
        // Recovery metadata has its own V1 namespace; account numeric schema v9 is not migrated or edited.
        public static bool TryArchivePendingUpgradeForNewRun(out string archiveKey)
        {
            archiveKey = null;
            if (!HasPendingTowerUpgrade()) return true;
            var original = ReadPendingTowerUpgrade();
            try
            {
                using (var hash = SHA256.Create())
                    archiveKey = KeyPendingArchivePrefix + BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(original))).Replace("-",string.Empty);
                PlayerPrefs.SetString(archiveKey,original);
                PlayerPrefs.Save(); // Preserve and verify exact original before clearing the active run pointer.
                if (PlayerPrefs.GetString(archiveKey,string.Empty) != original) return false;
                PlayerPrefs.SetString(KeyPendingArchiveLast,archiveKey);
                PlayerPrefs.DeleteKey(KeyPendingTowerUpgrade);
                PlayerPrefs.Save();
                return true;
            }
            catch (Exception error)
            {
                Debug.LogError("Pending archive failed; no new run or account change performed: " + error.Message);
                return false;
            }
        }
        public static bool HasPendingTowerUpgrade() => PlayerPrefs.HasKey(KeyPendingTowerUpgrade);
        public static string ReadPendingTowerUpgrade() => PlayerPrefs.GetString(KeyPendingTowerUpgrade,string.Empty);
        public static void WritePendingTowerUpgrade(string payload)
        {
            PlayerPrefs.SetString(KeyPendingTowerUpgrade,payload);
            PlayerPrefs.Save();
        }
        public static void ClearPendingTowerUpgrade()
        {
            PlayerPrefs.DeleteKey(KeyPendingTowerUpgrade);
            PlayerPrefs.Save();
        }
    }
}
