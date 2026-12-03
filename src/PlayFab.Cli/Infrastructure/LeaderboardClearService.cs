using PlayFab;
using PlayFab.ProgressionModels;

namespace PlayFab.Cli.Infrastructure;

public static class LeaderboardClearService
{
    public static async Task<List<string>> GetLinkedStatisticNamesAsync(string leaderboardName)
    {
        var result = await PlayFabRetry.ExecuteWithThrottleRetryAsync(() =>
            PlayFabProgressionAPI.GetLeaderboardDefinitionAsync(new GetLeaderboardDefinitionRequest { Name = leaderboardName }));

        if (result.Error is not null)
            throw new InvalidOperationException($"Failed to get leaderboard definition '{leaderboardName}': {result.Error.ErrorMessage}");

        return (result.Result.Columns ?? [])
            .Select(c => c.LinkedStatisticColumn?.LinkedStatisticName)
            .Where(n => n is not null)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList()!;
    }

    public static async Task ClearPlayerAsync(string leaderboardName, string playerEntityId, List<string> linkedStatisticNames)
    {
        if (linkedStatisticNames.Count > 0)
        {
            var result = await PlayFabRetry.ExecuteWithThrottleRetryAsync(() =>
                PlayFabProgressionAPI.DeleteStatisticsAsync(new DeleteStatisticsRequest
                {
                    Entity = new EntityKey { Id = playerEntityId, Type = "title_player_account" },
                    Statistics = linkedStatisticNames.Select(n => new StatisticDelete { Name = n }).ToList(),
                }));

            if (result.Error is not null)
                throw new InvalidOperationException(
                    $"Failed to clear statistics for player '{playerEntityId}' on leaderboard '{leaderboardName}': {result.Error.ErrorMessage}");
        }
        else
        {
            var result = await PlayFabRetry.ExecuteWithThrottleRetryAsync(() =>
                PlayFabProgressionAPI.DeleteLeaderboardEntriesAsync(new DeleteLeaderboardEntriesRequest
                {
                    Name = leaderboardName,
                    EntityIds = [playerEntityId],
                }));

            if (result.Error is not null)
                throw new InvalidOperationException(
                    $"Failed to clear player '{playerEntityId}' from leaderboard '{leaderboardName}': {result.Error.ErrorMessage}");
        }
    }
}
