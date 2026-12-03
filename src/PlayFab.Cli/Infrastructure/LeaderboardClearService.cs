using PlayFab;
using PlayFab.ProgressionModels;

namespace PlayFab.Cli.Infrastructure;

public static class LeaderboardClearService
{
    public sealed record LeaderboardLinkInfo(string EntityType, List<string> LinkedStatisticNames);

    public static async Task<LeaderboardLinkInfo> GetLeaderboardInfoAsync(string leaderboardName)
    {
        var result = await PlayFabRetry.ExecuteWithThrottleRetryAsync(() =>
            PlayFabProgressionAPI.GetLeaderboardDefinitionAsync(new GetLeaderboardDefinitionRequest { Name = leaderboardName }));

        if (result.Error is not null)
            throw PlayFabCallException.FromError(result.Error, "GetLeaderboardDefinition", leaderboardName);

        var entityType = result.Result.EntityType ?? "title_player_account";
        var linkedStats = (result.Result.Columns ?? [])
            .Select(c => c.LinkedStatisticColumn?.LinkedStatisticName)
            .OfType<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new LeaderboardLinkInfo(entityType, linkedStats);
    }

    public static async Task<Dictionary<string, List<string>>> GetLinkedLeaderboardsByStatisticAsync(List<string> statisticNames)
    {
        var result = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        foreach (var statName in statisticNames)
        {
            var defResult = await PlayFabRetry.ExecuteWithThrottleRetryAsync(() =>
                PlayFabProgressionAPI.GetStatisticDefinitionAsync(new GetStatisticDefinitionRequest { Name = statName }));

            if (defResult.Error is not null)
                throw PlayFabCallException.FromError(defResult.Error, "GetStatisticDefinition", statName);

            result[statName] = (defResult.Result.LinkedLeaderboardNames ?? []).ToList();
        }

        return result;
    }

    public static async Task ClearPlayerAsync(string leaderboardName, string playerEntityId, string entityType, List<string> linkedStatisticNames)
    {
        if (linkedStatisticNames.Count > 0)
        {
            var result = await PlayFabRetry.ExecuteWithThrottleRetryAsync(() =>
                PlayFabProgressionAPI.DeleteStatisticsAsync(new DeleteStatisticsRequest
                {
                    Entity = new EntityKey { Id = playerEntityId, Type = entityType },
                    Statistics = linkedStatisticNames.Select(n => new StatisticDelete { Name = n }).ToList(),
                }));

            if (result.Error is not null)
                throw PlayFabCallException.FromError(result.Error, "DeleteStatistics", leaderboardName);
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
                throw PlayFabCallException.FromError(result.Error, "DeleteLeaderboardEntries", leaderboardName);
        }
    }
}
