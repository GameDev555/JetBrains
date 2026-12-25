using System.Collections.Generic;
using NUnit.Framework;

public class LocalLeaderboardTests
{
    [Test]
    public void CalculateScoreWeightsHealthTimeAndShotsEqually()
    {
        float score = LocalLeaderboard.CalculateScore(3, LocalLeaderboard.TimeReferenceSeconds,
            (int)LocalLeaderboard.ShotsReferenceCount);

        Assert.That(score, Is.EqualTo(200f / 3f).Within(0.001f));
    }

    [Test]
    public void CalculateScoreClampsHealthToTheThreeBarRange()
    {
        float fullHealthScore = LocalLeaderboard.CalculateScore(10, 0f, 0);
        float noHealthScore = LocalLeaderboard.CalculateScore(-2, 0f, 0);

        Assert.That(fullHealthScore, Is.EqualTo(100f).Within(0.001f));
        Assert.That(noHealthScore, Is.EqualTo(200f / 3f).Within(0.001f));
    }

    [Test]
    public void SortAndTrimKeepsOnlyTheTenHighestScores()
    {
        var records = new List<LeaderboardRecord>();
        for (int i = 0; i < 12; i++)
        {
            records.Add(new LeaderboardRecord
            {
                playerName = "Player " + i,
                score = i,
                elapsedSeconds = i,
                healthBars = 3,
                shotsFired = i
            });
        }

        LocalLeaderboard.SortAndTrim(records);

        Assert.That(records, Has.Count.EqualTo(LocalLeaderboard.MaxEntries));
        Assert.That(records[0].score, Is.EqualTo(11f));
        Assert.That(records[9].score, Is.EqualTo(2f));
    }

    [Test]
    public void EqualScoresPreferFasterRuns()
    {
        var records = new List<LeaderboardRecord>
        {
            new LeaderboardRecord { playerName = "Slower", score = 50f, elapsedSeconds = 40f },
            new LeaderboardRecord { playerName = "Faster", score = 50f, elapsedSeconds = 20f }
        };

        LocalLeaderboard.SortAndTrim(records);

        Assert.That(records[0].playerName, Is.EqualTo("Faster"));
    }
}