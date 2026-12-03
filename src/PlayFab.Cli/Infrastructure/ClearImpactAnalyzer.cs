namespace PlayFab.Cli.Infrastructure;

public static class ClearImpactAnalyzer
{
    public sealed record CollateralImpact(
        string StatisticName,
        List<string> OtherLeaderboards);

    public sealed record ImpactAnalysis(
        List<CollateralImpact> CollateralImpacts)
    {
        public bool HasCollateral => CollateralImpacts.Count > 0;

        public string FormatWarning(string leaderboardName)
        {
            var lines = new List<string>
            {
                $"Clearing entries from '{leaderboardName}' would also remove players from other leaderboards:"
            };

            foreach (var impact in CollateralImpacts)
            {
                var boards = string.Join(", ", impact.OtherLeaderboards);
                lines.Add($"  Statistic '{impact.StatisticName}' is also linked to: {boards}");
            }

            lines.Add("Use --force to proceed anyway.");
            return string.Join(Environment.NewLine, lines);
        }
    }

    public static ImpactAnalysis Analyze(
        string leaderboardName,
        IDictionary<string, List<string>> linkedLeaderboardsByStatistic)
    {
        var collateral = new List<CollateralImpact>();

        foreach (var (statisticName, linkedLeaderboards) in linkedLeaderboardsByStatistic)
        {
            var others = linkedLeaderboards
                .Where(lb => !lb.Equals(leaderboardName, StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (others.Count > 0)
                collateral.Add(new CollateralImpact(statisticName, others));
        }

        return new ImpactAnalysis(collateral);
    }
}
