using PlayFab;
using PlayFab.Cli.Infrastructure;
using Xunit;

namespace PlayFab.Cli.Tests.Infrastructure;

[Collection("Console")]
public class CommandRunnerTests
{
    [Fact]
    public async Task Success_ReturnsZero()
    {
        var exitCode = await CommandRunner.RunAsync(() => Task.FromResult(ExitCodes.Success));
        Assert.Equal(ExitCodes.Success, exitCode);
    }

    [Fact]
    public async Task PlayFabCallException_ReturnsFailure_WritesToStderr()
    {
        var stderr = new StringWriter();
        Console.SetError(stderr);

        try
        {
            var exitCode = await CommandRunner.RunAsync(Task<int> () =>
                throw new PlayFabCallException(PlayFabErrorCode.LeaderboardNotFound, "GetLeaderboard", "TopScores", "Leaderboard 'TopScores' was not found on this title."));

            Assert.Equal(ExitCodes.Failure, exitCode);
            Assert.Contains("TopScores", stderr.ToString());
        }
        finally
        {
            Console.SetError(new StreamWriter(Console.OpenStandardError()) { AutoFlush = true });
        }
    }

    [Fact]
    public async Task InvalidOperationException_ReturnsFailure_WritesToStderr()
    {
        var stderr = new StringWriter();
        Console.SetError(stderr);

        try
        {
            var exitCode = await CommandRunner.RunAsync(Task<int> () =>
                throw new InvalidOperationException("Something went wrong"));

            Assert.Equal(ExitCodes.Failure, exitCode);
            Assert.Contains("Something went wrong", stderr.ToString());
        }
        finally
        {
            Console.SetError(new StreamWriter(Console.OpenStandardError()) { AutoFlush = true });
        }
    }

    [Fact]
    public async Task OperationCanceledException_ReturnsFailure()
    {
        var exitCode = await CommandRunner.RunAsync(Task<int> () =>
            throw new OperationCanceledException());

        Assert.Equal(ExitCodes.Failure, exitCode);
    }

    [Fact]
    public async Task PartialFailure_ReturnsThree()
    {
        var exitCode = await CommandRunner.RunAsync(() => Task.FromResult(ExitCodes.PartialFailure));
        Assert.Equal(ExitCodes.PartialFailure, exitCode);
    }
}
