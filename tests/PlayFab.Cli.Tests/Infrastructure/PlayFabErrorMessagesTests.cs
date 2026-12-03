using PlayFab;
using PlayFab.Cli.Infrastructure;
using Xunit;

namespace PlayFab.Cli.Tests.Infrastructure;

public class PlayFabErrorMessagesTests
{
    [Fact]
    public void LeaderboardNotFound_ReturnsActionableMessage()
    {
        var message = PlayFabErrorMessages.GetMessage(PlayFabErrorCode.LeaderboardNotFound, "GetLeaderboard", "TopScores");
        Assert.NotNull(message);
        Assert.Contains("TopScores", message);
        Assert.Contains("not found", message);
    }

    [Fact]
    public void StatisticNotFound_ReturnsActionableMessage()
    {
        var message = PlayFabErrorMessages.GetMessage(PlayFabErrorCode.StatisticNotFound, "GetStatistic", "PlayerScore");
        Assert.NotNull(message);
        Assert.Contains("PlayerScore", message);
    }

    [Fact]
    public void LeaderboardCountLimitExceeded_SuggestsAction()
    {
        var message = PlayFabErrorMessages.GetMessage(PlayFabErrorCode.LeaderboardCountLimitExceeded, "CreateLeaderboard", "NewBoard");
        Assert.NotNull(message);
        Assert.Contains("limit", message);
        Assert.Contains("Delete unused", message.ToLowerInvariant().Contains("delete") ? message : "");
    }

    [Fact]
    public void StatisticCountLimitExceeded_SuggestsAction()
    {
        var message = PlayFabErrorMessages.GetMessage(PlayFabErrorCode.StatisticCountLimitExceeded, "CreateStatistic", "NewStat");
        Assert.NotNull(message);
        Assert.Contains("limit", message);
    }

    [Fact]
    public void LeaderboardNameConflict_ReturnsMessage()
    {
        var message = PlayFabErrorMessages.GetMessage(PlayFabErrorCode.LeaderboardNameConflict, "CreateLeaderboard", "TopScores");
        Assert.NotNull(message);
        Assert.Contains("already exists", message);
    }

    [Fact]
    public void DuplicateStatisticName_ReturnsMessage()
    {
        var message = PlayFabErrorMessages.GetMessage(PlayFabErrorCode.DuplicateStatisticName, "CreateStatistic", "PlayerScore");
        Assert.NotNull(message);
        Assert.Contains("already exists", message);
    }

    [Fact]
    public void LinkedModificationErrors_ReturnMessages()
    {
        var statMsg = PlayFabErrorMessages.GetMessage(
            PlayFabErrorCode.StatisticDefinitionModificationNotAllowedWhileLinked, "DeleteStatistic", "PlayerScore");
        Assert.NotNull(statMsg);
        Assert.Contains("linked", statMsg);

        var lbMsg = PlayFabErrorMessages.GetMessage(
            PlayFabErrorCode.LeaderboardDefinitionModificationNotAllowedWhileLinked, "DeleteLeaderboard", "TopScores");
        Assert.NotNull(lbMsg);
        Assert.Contains("linked", lbMsg);
    }

    [Fact]
    public void UnknownErrorCode_ReturnsNull()
    {
        var message = PlayFabErrorMessages.GetMessage((PlayFabErrorCode)99999, "SomeOp", "SomeTarget");
        Assert.Null(message);
    }
}
