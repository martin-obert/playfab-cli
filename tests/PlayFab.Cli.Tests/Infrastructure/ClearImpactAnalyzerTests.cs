using PlayFab.Cli.Infrastructure;
using Xunit;

namespace PlayFab.Cli.Tests.Infrastructure;

public class ClearImpactAnalyzerTests
{
    [Fact]
    public void NoOtherLeaderboards_NoCollateral()
    {
        var linkedLeaderboards = new Dictionary<string, List<string>>
        {
            ["PlayerScore"] = ["TopScores"]
        };

        var result = ClearImpactAnalyzer.Analyze("TopScores", linkedLeaderboards);

        Assert.False(result.HasCollateral);
        Assert.Empty(result.CollateralImpacts);
    }

    [Fact]
    public void OneOtherLeaderboard_ReportsCollateral()
    {
        var linkedLeaderboards = new Dictionary<string, List<string>>
        {
            ["PlayerScore"] = ["TopScores", "WeeklyBoard"]
        };

        var result = ClearImpactAnalyzer.Analyze("TopScores", linkedLeaderboards);

        Assert.True(result.HasCollateral);
        Assert.Single(result.CollateralImpacts);
        Assert.Equal("PlayerScore", result.CollateralImpacts[0].StatisticName);
        Assert.Equal(["WeeklyBoard"], result.CollateralImpacts[0].OtherLeaderboards);
    }

    [Fact]
    public void SeveralOtherLeaderboards_ReportsAll()
    {
        var linkedLeaderboards = new Dictionary<string, List<string>>
        {
            ["PlayerScore"] = ["TopScores", "WeeklyBoard", "MonthlyBoard"]
        };

        var result = ClearImpactAnalyzer.Analyze("TopScores", linkedLeaderboards);

        Assert.True(result.HasCollateral);
        Assert.Single(result.CollateralImpacts);
        Assert.Equal(2, result.CollateralImpacts[0].OtherLeaderboards.Count);
        Assert.Contains("WeeklyBoard", result.CollateralImpacts[0].OtherLeaderboards);
        Assert.Contains("MonthlyBoard", result.CollateralImpacts[0].OtherLeaderboards);
    }

    [Fact]
    public void CaseInsensitive_ExcludesCurrentLeaderboard()
    {
        var linkedLeaderboards = new Dictionary<string, List<string>>
        {
            ["PlayerScore"] = ["topscores", "WeeklyBoard"]
        };

        var result = ClearImpactAnalyzer.Analyze("TopScores", linkedLeaderboards);

        Assert.True(result.HasCollateral);
        Assert.Single(result.CollateralImpacts);
        Assert.Equal(["WeeklyBoard"], result.CollateralImpacts[0].OtherLeaderboards);
    }

    [Fact]
    public void MultipleStatistics_ReportsEachSeparately()
    {
        var linkedLeaderboards = new Dictionary<string, List<string>>
        {
            ["PlayerScore"] = ["TopScores", "WeeklyBoard"],
            ["PlayerKills"] = ["TopScores", "KillLeaders"]
        };

        var result = ClearImpactAnalyzer.Analyze("TopScores", linkedLeaderboards);

        Assert.True(result.HasCollateral);
        Assert.Equal(2, result.CollateralImpacts.Count);
    }

    [Fact]
    public void EmptyLinkedLeaderboards_NoCollateral()
    {
        var linkedLeaderboards = new Dictionary<string, List<string>>
        {
            ["PlayerScore"] = []
        };

        var result = ClearImpactAnalyzer.Analyze("TopScores", linkedLeaderboards);

        Assert.False(result.HasCollateral);
    }

    [Fact]
    public void FormatWarning_IncludesLeaderboardNameAndForceHint()
    {
        var linkedLeaderboards = new Dictionary<string, List<string>>
        {
            ["PlayerScore"] = ["TopScores", "WeeklyBoard"]
        };

        var result = ClearImpactAnalyzer.Analyze("TopScores", linkedLeaderboards);
        var warning = result.FormatWarning("TopScores");

        Assert.Contains("TopScores", warning);
        Assert.Contains("WeeklyBoard", warning);
        Assert.Contains("PlayerScore", warning);
        Assert.Contains("--force", warning);
    }

    [Fact]
    public void NoStatistics_EmptyDictionary_NoCollateral()
    {
        var linkedLeaderboards = new Dictionary<string, List<string>>();

        var result = ClearImpactAnalyzer.Analyze("TopScores", linkedLeaderboards);

        Assert.False(result.HasCollateral);
        Assert.Empty(result.CollateralImpacts);
    }
}
