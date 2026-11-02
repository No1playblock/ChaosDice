using System;

namespace ChaosDice
{
    /// <summary>Explicit decimal DTO; Unity serialization never sees BigInteger internals.</summary>
    [Serializable]
    internal sealed class NumericSaveDataV9
    {
        public string NumericModelVersion;
        public string HighScore;
        public string[] CommanderHighScores;
        public string TotalKills;
        public string HighestPayout;
        public string TotalKillsPlayerId;
        public PlayerKillsV9[] OtherPlayerKills;
        public void Validate()
        {
            if (NumericModelVersion != null && NumericModelVersion != WaveNumericModel.Version)
                throw new FormatException("Unsupported numeric model version; original save preserved.");
            NonNegativeCount.Parse(HighScore);
            NonNegativeCount.Parse(TotalKills);
            NonNegativeCount.Parse(HighestPayout ?? "0");
            if (CommanderHighScores == null || CommanderHighScores.Length != 6)
                throw new FormatException("Invalid numeric save commander count.");
            foreach (var score in CommanderHighScores) NonNegativeCount.Parse(score);
            if (OtherPlayerKills != null)
            {
                var players = new System.Collections.Generic.HashSet<string>();
                foreach (var record in OtherPlayerKills)
                {
                    if (record == null || string.IsNullOrEmpty(record.PlayerId) || record.PlayerId == TotalKillsPlayerId || !players.Add(record.PlayerId))
                        throw new FormatException("Invalid or duplicate kill-record player.");
                    NonNegativeCount.Parse(record.TotalKills);
                    NonNegativeCount.Parse(record.HighestPayout ?? "0");
                }
            }
        }
    }

    [Serializable]
    internal sealed class PlayerKillsV9
    {
        public string PlayerId;
        public string TotalKills;
        public string HighestPayout;
    }
}
