using System.CommandLine;
using PlayFab.Cli.Commands.Leaderboard;
using PlayFab.Cli.Infrastructure;
using Xunit;

namespace PlayFab.Cli.Tests.Commands;

public class LeaderboardCommandParsingTests
{
    private readonly RootCommand _rootCommand;
    private readonly GlobalOptions _globalOptions;

    public LeaderboardCommandParsingTests()
    {
        var titleIdOption = new Option<string?>("--title-id") { Recursive = true };
        var secretKeyOption = new Option<string?>("--secret-key") { Recursive = true };
        var outputOption = new Option<OutputFormat>("--output", "-o")
        {
            DefaultValueFactory = _ => OutputFormat.Json,
            Recursive = true,
        };
        var migrationsDirOption = new Option<string>("--migrations-dir")
        {
            DefaultValueFactory = _ => "migrations",
            Recursive = true,
        };
        var statisticsDirOption = new Option<string>("--statistics-dir")
        {
            DefaultValueFactory = _ => "statistics",
            Recursive = true,
        };
        var leaderboardsDirOption = new Option<string>("--leaderboards-dir")
        {
            DefaultValueFactory = _ => "leaderboards",
            Recursive = true,
        };

        _globalOptions = new GlobalOptions(titleIdOption, secretKeyOption, outputOption,
            migrationsDirOption, statisticsDirOption, leaderboardsDirOption);

        _rootCommand = new RootCommand("test");
        _rootCommand.Add(titleIdOption);
        _rootCommand.Add(secretKeyOption);
        _rootCommand.Add(outputOption);
        _rootCommand.Add(migrationsDirOption);
        _rootCommand.Add(statisticsDirOption);
        _rootCommand.Add(leaderboardsDirOption);
        _rootCommand.Add(LeaderboardCommands.CreateGroup(_globalOptions));
    }

    [Fact]
    public void LeaderboardGet_ParsesWithRequiredOption()
    {
        var result = _rootCommand.Parse("leaderboard get --name TopScores");
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void LeaderboardGet_MissingName_ReturnsParseError()
    {
        var result = _rootCommand.Parse("leaderboard get");
        Assert.NotEmpty(result.Errors);
    }

    [Fact]
    public void LeaderboardGet_ParsesPageSizeOption()
    {
        var result = _rootCommand.Parse("leaderboard get --name TopScores --page-size 10");
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void LeaderboardGet_ParsesStartingPositionOption()
    {
        var result = _rootCommand.Parse("leaderboard get --name TopScores --starting-position 50");
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void LeaderboardGet_ParsesVersionOption()
    {
        var result = _rootCommand.Parse("leaderboard get --name TopScores --version 2");
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void LeaderboardDefinition_ParsesWithRequiredOption()
    {
        var result = _rootCommand.Parse("leaderboard definition show --name TopScores");
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void LeaderboardDefinition_MissingName_ReturnsParseError()
    {
        var result = _rootCommand.Parse("leaderboard definition show");
        Assert.NotEmpty(result.Errors);
    }

    [Fact]
    public void GlobalOptions_PropagateToLeaderboardSubcommands()
    {
        var result = _rootCommand.Parse("--title-id GLOBAL leaderboard get --name TopScores");

        Assert.Empty(result.Errors);
        Assert.Equal("GLOBAL", result.GetValue(_globalOptions.TitleId));
    }

    // --- pull ---

    [Fact]
    public void LeaderboardPull_ParsesWithNameOption()
    {
        var result = _rootCommand.Parse("leaderboard definition pull --name TopScores");
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void LeaderboardPull_ParsesWithAllOption()
    {
        var result = _rootCommand.Parse("leaderboard definition pull --all");
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void LeaderboardPull_ParsesLeaderboardsDirOption()
    {
        var result = _rootCommand.Parse("--leaderboards-dir custom/path leaderboard definition pull --all");
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void LeaderboardPull_GlobalOptionsPropagated()
    {
        var result = _rootCommand.Parse("--title-id GLOBAL leaderboard definition pull --all");

        Assert.Empty(result.Errors);
        Assert.Equal("GLOBAL", result.GetValue(_globalOptions.TitleId));
    }

    // --- clear ---

    [Fact]
    public void LeaderboardClear_ParsesWithRequiredOptions()
    {
        var result = _rootCommand.Parse("leaderboard clear --name TopScores --player-id ABC123");
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void LeaderboardClear_MissingName_ReturnsParseError()
    {
        var result = _rootCommand.Parse("leaderboard clear --player-id ABC123");
        Assert.NotEmpty(result.Errors);
    }

    [Fact]
    public void LeaderboardClear_MissingPlayerId_ReturnsParseError()
    {
        var result = _rootCommand.Parse("leaderboard clear --name TopScores");
        Assert.NotEmpty(result.Errors);
    }

    [Fact]
    public void LeaderboardClear_MultiplePlayerIds_ParsesSuccessfully()
    {
        var result = _rootCommand.Parse("leaderboard clear --name TopScores --player-id ABC123 --player-id DEF456");
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void LeaderboardClear_GlobalOptionsPropagated()
    {
        var result = _rootCommand.Parse("--title-id GLOBAL leaderboard clear --name TopScores --player-id ABC123");

        Assert.Empty(result.Errors);
        Assert.Equal("GLOBAL", result.GetValue(_globalOptions.TitleId));
    }

    [Fact]
    public void LeaderboardClear_ParsesForceOption()
    {
        var result = _rootCommand.Parse("leaderboard clear --name TopScores --player-id ABC123 --force");
        Assert.Empty(result.Errors);
    }

    // --- nuke ---

    [Fact]
    public void LeaderboardNuke_ParsesWithoutArgs()
    {
        var result = _rootCommand.Parse("leaderboard nuke");
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void LeaderboardNuke_GlobalOptionsPropagated()
    {
        var result = _rootCommand.Parse("--title-id GLOBAL leaderboard nuke");

        Assert.Empty(result.Errors);
        Assert.Equal("GLOBAL", result.GetValue(_globalOptions.TitleId));
    }
}
