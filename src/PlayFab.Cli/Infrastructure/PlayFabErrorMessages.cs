using PlayFab;

namespace PlayFab.Cli.Infrastructure;

public static class PlayFabErrorMessages
{
    public static string? GetMessage(PlayFabErrorCode code, string operation, string target)
    {
        return code switch
        {
            PlayFabErrorCode.LeaderboardNotFound =>
                $"Leaderboard '{target}' was not found on this title.",
            PlayFabErrorCode.StatisticNotFound =>
                $"Statistic '{target}' was not found on this title.",
            PlayFabErrorCode.LeaderboardCountLimitExceeded =>
                $"Cannot create leaderboard '{target}': this title has reached its leaderboard limit. Delete unused leaderboards or upgrade your title tier.",
            PlayFabErrorCode.StatisticCountLimitExceeded =>
                $"Cannot create statistic '{target}': this title has reached its statistic limit. Delete unused statistics or upgrade your title tier.",
            PlayFabErrorCode.LeaderboardNameConflict =>
                $"A leaderboard named '{target}' already exists on this title.",
            PlayFabErrorCode.DuplicateStatisticName =>
                $"A statistic named '{target}' already exists on this title.",
            PlayFabErrorCode.StatisticDefinitionModificationNotAllowedWhileLinked =>
                $"Cannot modify statistic '{target}' because it is linked to a leaderboard. Unlink first.",
            PlayFabErrorCode.LeaderboardDefinitionModificationNotAllowedWhileLinked =>
                $"Cannot modify leaderboard '{target}' because it is linked to a statistic. Unlink first.",
            _ => null,
        };
    }
}
