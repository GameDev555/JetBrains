using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class LeaderboardRecord
{
    public string playerName;
    public int healthBars;
    public float elapsedSeconds;
    public int shotsFired;
    public float score;
}

public static class LocalLeaderboard
{
    public const int MaxEntries = 10;
    public const int HealthBarCount = 3;
    public const float TimeReferenceSeconds = 180f;
    public const float ShotsReferenceCount = 100f;
    public const string PendingPlayerNameKey = "LocalLeaderboard.PendingPlayerName";

    private const string RecordsKey = "LocalLeaderboard.Records.v1";

    [Serializable]
    private class LeaderboardData
    {
        public List<LeaderboardRecord> entries = new List<LeaderboardRecord>();
    }

    public static float CalculateScore(int healthBars, float elapsedSeconds, int shotsFired)
    {
        float healthScore = Mathf.Clamp(healthBars, 0, HealthBarCount) / (float)HealthBarCount * 100f;
        float timeScore = 100f / (1f + Mathf.Max(0f, elapsedSeconds) / TimeReferenceSeconds);
        float shotsScore = 100f / (1f + Mathf.Max(0, shotsFired) / ShotsReferenceCount);

        return (healthScore + timeScore + shotsScore) / 3f;
    }

    public static List<LeaderboardRecord> LoadRecords()
    {
        string json = PlayerPrefs.GetString(RecordsKey, string.Empty);
        if (string.IsNullOrEmpty(json))
            return new List<LeaderboardRecord>();

        LeaderboardData data;
        try
        {
            data = JsonUtility.FromJson<LeaderboardData>(json);
        }
        catch (ArgumentException)
        {
            return new List<LeaderboardRecord>();
        }

        List<LeaderboardRecord> records = data?.entries ?? new List<LeaderboardRecord>();
        SortAndTrim(records);
        return records;
    }

    public static void RecordVictory(string playerName, int healthBars, float elapsedSeconds, int shotsFired)
    {
        List<LeaderboardRecord> records = LoadRecords();
        int clampedHealth = Mathf.Clamp(healthBars, 0, HealthBarCount);
        float safeElapsedSeconds = Mathf.Max(0f, elapsedSeconds);
        int safeShotsFired = Mathf.Max(0, shotsFired);

        records.Add(new LeaderboardRecord
        {
            playerName = string.IsNullOrWhiteSpace(playerName) ? "Player" : playerName.Trim(),
            healthBars = clampedHealth,
            elapsedSeconds = safeElapsedSeconds,
            shotsFired = safeShotsFired,
            score = CalculateScore(clampedHealth, safeElapsedSeconds, safeShotsFired)
        });

        SortAndTrim(records);
        PlayerPrefs.SetString(RecordsKey, JsonUtility.ToJson(new LeaderboardData { entries = records }));
        PlayerPrefs.Save();
    }

    public static void SortAndTrim(List<LeaderboardRecord> records)
    {
        if (records == null)
            return;

        records.RemoveAll(record => record == null);
        records.Sort(CompareRecords);

        if (records.Count > MaxEntries)
            records.RemoveRange(MaxEntries, records.Count - MaxEntries);
    }

    private static int CompareRecords(LeaderboardRecord left, LeaderboardRecord right)
    {
        int comparison = right.score.CompareTo(left.score);
        if (comparison != 0)
            return comparison;

        comparison = left.elapsedSeconds.CompareTo(right.elapsedSeconds);
        if (comparison != 0)
            return comparison;

        comparison = right.healthBars.CompareTo(left.healthBars);
        if (comparison != 0)
            return comparison;

        comparison = left.shotsFired.CompareTo(right.shotsFired);
        if (comparison != 0)
            return comparison;

        return string.Compare(left.playerName, right.playerName, StringComparison.OrdinalIgnoreCase);
    }
}