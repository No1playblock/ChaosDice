using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using ChaosDice;
using NUnit.Framework;
using UnityEngine;

public sealed class NumericSaveMigrationTests
{
    private readonly Dictionary<string, int?> integerBackup = new Dictionary<string, int?>();
    private readonly Dictionary<string, string> stringBackup = new Dictionary<string, string>();
    private const string Schema = "ChaosDice.Save.SchemaVersion";
    private const string LegacyHigh = "ChaosDice.Save.HighScore";
    private const string Numeric = "ChaosDice.Save.NumericV9";
    private const string LegacyKills = "ChaosDice.Save.PlayRecord.numeric-migration-test.TotalKills";

    [SetUp] public void Setup()
    {
        var keys = new List<string> { Schema, LegacyHigh, LegacyKills };
        foreach (var suffix in new[] { "TotalGambles", "HighestPayout", "HighestPayoutHand", "YachtCount", "HighTierCount", "TotalRuns" })
            keys.Add("ChaosDice.Save.PlayRecord.numeric-migration-test." + suffix);
        for (int i = 0; i < RunHandLog.RankCount; i++) keys.Add("ChaosDice.Save.PlayRecord.numeric-migration-test.Hand." + i);
        foreach (var suffix in new[] { "TotalKills", "TotalGambles", "HighestPayout", "HighestPayoutHand", "YachtCount", "HighTierCount", "TotalRuns" })
            keys.Add("ChaosDice.Save.PlayRecord.numeric-migration-other." + suffix);
        for (int i = 0; i < RunHandLog.RankCount; i++) keys.Add("ChaosDice.Save.PlayRecord.numeric-migration-other.Hand." + i);
        for (int i = 0; i < 6; i++) keys.Add("ChaosDice.Save.CommanderHighScore." + i);
        foreach (var key in keys) integerBackup[key] = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetInt(key) : (int?)null;
        foreach (var key in new[] { Numeric, "ChaosDice.Save.PlayerId" })
            stringBackup[key] = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;
        PlayerPrefs.SetString("ChaosDice.Save.PlayerId", "numeric-migration-test");
        PlayerPrefs.SetInt(Schema, 8); PlayerPrefs.SetInt(LegacyHigh, 17);
        PlayerPrefs.SetInt(LegacyKills, int.MaxValue);
        for (int i = 0; i < 6; i++) PlayerPrefs.SetInt("ChaosDice.Save.CommanderHighScore." + i, i + 1);
        PlayerPrefs.DeleteKey(Numeric);
    }
    [TearDown] public void Teardown()
    {
        foreach (var pair in integerBackup)
            if (pair.Value.HasValue) PlayerPrefs.SetInt(pair.Key, pair.Value.Value); else PlayerPrefs.DeleteKey(pair.Key);
        foreach (var pair in stringBackup)
            if (pair.Value != null) PlayerPrefs.SetString(pair.Key, pair.Value); else PlayerPrefs.DeleteKey(pair.Key);
        PlayerPrefs.Save(); integerBackup.Clear(); stringBackup.Clear();
    }

    [Test] public void V8MigrationPreservesOldKeysAndExactIntegerValues()
    {
        SaveManager.EnsureInitialized();
        Assert.That(PlayerPrefs.GetInt(Schema), Is.EqualTo(9));
        Assert.That(SaveManager.LoadHighScore() == 17, Is.True);
        Assert.That(SaveManager.LoadPlayRecord().TotalKills == int.MaxValue, Is.True);
        for (int i = 0; i < 6; i++) Assert.That(SaveManager.LoadCommanderHighScore(i) == i + 1, Is.True);
        Assert.That(PlayerPrefs.GetInt(LegacyHigh), Is.EqualTo(17));
        Assert.That(PlayerPrefs.GetInt(LegacyKills), Is.EqualTo(int.MaxValue));
    }
    [Test] public void LargeValuesRoundTripAndRepeatedMigrationDoesNotOverwriteThem()
    {
        BigInteger value = BigInteger.One << 100;
        Assert.That(SaveManager.TrySaveHighScore(value), Is.True);
        Assert.That(SaveManager.TrySaveCommanderHighScore(2, value + 3), Is.True);
        PlayerPrefs.SetInt(Schema, 8); // Interruption before the schema marker was persisted.
        SaveManager.EnsureInitialized();
        Assert.That(SaveManager.LoadHighScore() == value, Is.True);
        Assert.That(SaveManager.LoadCommanderHighScore(2) == value + 3, Is.True);
        Assert.That(PlayerPrefs.GetString(Numeric), Does.Contain(value.ToString(CultureInfo.InvariantCulture)));
        Assert.That(PlayerPrefs.GetInt(LegacyHigh), Is.EqualTo(17));
    }
    [Test] public void CumulativeKillsRoundTripBeyondLongRange()
    {
        var record = SaveManager.LoadPlayRecord();
        record.TotalKills = (BigInteger.One << 100) + 37;
        SaveManager.SavePlayRecord(record, false);
        Assert.That(SaveManager.LoadPlayRecord().TotalKills == record.TotalKills, Is.True);
        Assert.That(PlayerPrefs.GetInt(LegacyKills), Is.EqualTo(int.MaxValue));
    }

    [Test] public void PlayerSwitchPreservesSeparateLargeKillCounts()
    {
        var first = SaveManager.LoadPlayRecord();
        first.TotalKills = BigInteger.One << 100;
        first.HighestPayout = BigInteger.One << 150;
        SaveManager.SavePlayRecord(first, false);
        PlayerPrefs.SetString("ChaosDice.Save.PlayerId", "numeric-migration-other");
        PlayerPrefs.SetInt("ChaosDice.Save.PlayRecord.numeric-migration-other.TotalKills", 53);
        var second = SaveManager.LoadPlayRecord();
        Assert.That(second.TotalKills == 53, Is.True);
        second.TotalKills = (BigInteger.One << 110) + 11;
        second.HighestPayout = (BigInteger.One << 160) + 17;
        SaveManager.SavePlayRecord(second, false);
        PlayerPrefs.SetString("ChaosDice.Save.PlayerId", "numeric-migration-test");
        Assert.That(SaveManager.LoadPlayRecord().TotalKills == first.TotalKills, Is.True);
        Assert.That(SaveManager.LoadPlayRecord().HighestPayout == first.HighestPayout, Is.True);
        PlayerPrefs.SetString("ChaosDice.Save.PlayerId", "numeric-migration-other");
        Assert.That(SaveManager.LoadPlayRecord().TotalKills == second.TotalKills, Is.True);
        Assert.That(SaveManager.LoadPlayRecord().HighestPayout == second.HighestPayout, Is.True);
    }

    [Test] public void CorruptExistingPayloadIsNotReplacedOrMarkedMigrated()
    {
        const string corrupt = "{\"HighScore\":\"01\",\"CommanderHighScores\":[\"0\",\"0\",\"0\",\"0\",\"0\",\"0\"],\"TotalKills\":\"0\"}";
        PlayerPrefs.SetString(Numeric, corrupt);
        Assert.Throws<FormatException>(() => SaveManager.EnsureInitialized());
        Assert.That(PlayerPrefs.GetString(Numeric), Is.EqualTo(corrupt));
        Assert.That(PlayerPrefs.GetInt(Schema), Is.EqualTo(8));
    }
}
