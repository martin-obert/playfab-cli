using System.CommandLine;
using PlayFab.Cli.Infrastructure;

namespace PlayFab.Cli.Commands.Config;

public static class ConfigCommands
{
    public static Command CreateGroup(GlobalOptions globalOptions)
    {
        var group = new Command("config", "Manage PlayFab CLI credentials and configuration");
        group.Add(CreateSetCommand());
        group.Add(CreateShowCommand(globalOptions));
        return group;
    }

    private static Command CreateSetCommand()
    {
        var titleIdOption = new Option<string?>("--title-id") { Description = "PlayFab Title ID to store" };
        var secretKeyOption = new Option<string?>("--secret-key") { Description = "PlayFab Developer Secret Key to store" };
        var migrationsDirOption = new Option<string?>("--migrations-dir") { Description = "Default migrations directory path" };
        var statisticsDirOption = new Option<string?>("--statistics-dir") { Description = "Default statistic definitions directory path" };
        var leaderboardsDirOption = new Option<string?>("--leaderboards-dir") { Description = "Default leaderboard definitions directory path" };

        var command = new Command("set", "Save PlayFab credentials and directory paths to ~/.playfab/config.json");
        command.Add(titleIdOption);
        command.Add(secretKeyOption);
        command.Add(migrationsDirOption);
        command.Add(statisticsDirOption);
        command.Add(leaderboardsDirOption);

        command.SetAction((parseResult, ct) =>
        {
            return CommandRunner.RunAsync(() =>
            {
                var titleId = parseResult.GetValue(titleIdOption);
                var secretKey = parseResult.GetValue(secretKeyOption);
                var migrationsDir = parseResult.GetValue(migrationsDirOption);
                var statisticsDir = parseResult.GetValue(statisticsDirOption);
                var leaderboardsDir = parseResult.GetValue(leaderboardsDirOption);

                var config = CliConfig.Load();
                if (titleId is not null) config.TitleId = titleId;
                if (secretKey is not null) config.SecretKey = secretKey;
                if (migrationsDir is not null) config.MigrationsDir = migrationsDir;
                if (statisticsDir is not null) config.StatisticsDir = statisticsDir;
                if (leaderboardsDir is not null) config.LeaderboardsDir = leaderboardsDir;
                config.Save();

                Console.Error.WriteLine("Configuration saved.");
                return Task.FromResult(ExitCodes.Success);
            });
        });

        return command;
    }

    private static Command CreateShowCommand(GlobalOptions globalOptions)
    {
        var command = new Command("show", "Display the resolved configuration (secrets masked)");

        command.SetAction((parseResult, ct) =>
        {
            return CommandRunner.RunAsync(() =>
            {
                var titleId = parseResult.GetValue(globalOptions.TitleId);
                var secretKey = parseResult.GetValue(globalOptions.SecretKey);
                var output = parseResult.GetValue(globalOptions.Output);
                var migrationsDir = parseResult.GetValue(globalOptions.MigrationsDir)!;
                var statisticsDir = parseResult.GetValue(globalOptions.StatisticsDir)!;
                var leaderboardsDir = parseResult.GetValue(globalOptions.LeaderboardsDir)!;

                var persisted = CliConfig.Load();
                var resolved = CredentialResolver.Resolve(titleId, secretKey);

                var data = new Dictionary<string, string>
                {
                    ["TitleId"] = resolved.TitleId ?? "(not set)",
                    ["SecretKey"] = MaskSecret(resolved.SecretKey),
                    ["Source: TitleId"] = CredentialResolver.DescribeSource(titleId, "PLAYFAB_TITLE_ID", persisted.TitleId),
                    ["Source: SecretKey"] = CredentialResolver.DescribeSource(secretKey, "PLAYFAB_SECRET_KEY", persisted.SecretKey),
                    ["MigrationsDir"] = migrationsDir,
                    ["StatisticsDir"] = statisticsDir,
                    ["LeaderboardsDir"] = leaderboardsDir,
                };

                if (output == OutputFormat.Table)
                    OutputHelper.WriteTable("PlayFab Configuration", data);
                else
                    OutputHelper.WriteJson(data);

                return Task.FromResult(ExitCodes.Success);
            });
        });

        return command;
    }

    private static string MaskSecret(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "(not set)";
        if (value.Length <= 4) return new string('*', value.Length);
        return string.Concat(value.AsSpan(0, 4), new string('*', value.Length - 4));
    }
}
