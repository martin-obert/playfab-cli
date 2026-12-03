using System.CommandLine;
using PlayFab;
using PlayFab.Cli.Infrastructure;
using PlayFab.Cli.Models;
using PlayFab.ProgressionModels;
using Spectre.Console;

using SpectreTable = Spectre.Console.Table;

namespace PlayFab.Cli.Commands.Leaderboard;

public static class LeaderboardCommands
{
    public static Command CreateGroup(GlobalOptions globalOptions)
    {
        var group = new Command("leaderboard", "Manage leaderboard rankings, definitions and entries");
        group.Add(CreateGetCommand(globalOptions));
        group.Add(CreateClearCommand(globalOptions));
        group.Add(CreateDefinitionGroup(globalOptions));
        group.Add(CreateNukeCommand(globalOptions));
        return group;
    }

    private static Command CreateDefinitionGroup(GlobalOptions globalOptions)
    {
        var definitionGroup = new Command("definition", "Inspect and pull leaderboard definitions");
        definitionGroup.Add(CreateDefinitionShowCommand(globalOptions));
        definitionGroup.Add(CreateDefinitionPullCommand(globalOptions));
        return definitionGroup;
    }

    private static Command CreateGetCommand(GlobalOptions globalOptions)
    {
        var nameOption = new Option<string>("--name")
        {
            Description = "Name of the leaderboard to display",
            Required = true,
        };
        var pageSizeOption = new Option<uint>("--page-size")
        {
            Description = "Maximum number of ranked entries to return",
            DefaultValueFactory = _ => 100,
        };
        var startingPositionOption = new Option<uint?>("--starting-position")
        {
            Description = "Zero-based rank to start reading from; omit to start at rank 0",
        };
        var versionOption = new Option<uint?>("--version")
        {
            Description = "Leaderboard version to read; omit for the current/live version",
        };

        var command = new Command("get", "Read back a leaderboard's ranked entries straight from PlayFab");
        command.Add(nameOption);
        command.Add(pageSizeOption);
        command.Add(startingPositionOption);
        command.Add(versionOption);

        command.SetAction(async (parseResult, ct) =>
        {
            return await CommandRunner.RunAsync(async () =>
            {
                var titleId = parseResult.GetValue(globalOptions.TitleId);
                var secretKey = parseResult.GetValue(globalOptions.SecretKey);
                var name = parseResult.GetRequiredValue(nameOption);
                var pageSize = parseResult.GetValue(pageSizeOption);
                var startingPosition = parseResult.GetValue(startingPositionOption);
                var version = parseResult.GetValue(versionOption);
                var output = parseResult.GetValue(globalOptions.Output);

                await PlayFabAuth.RequireEntityCredentialsAsync(titleId, secretKey);

                var result = await PlayFabRetry.ExecuteWithThrottleRetryAsync(() =>
                    PlayFabProgressionAPI.GetLeaderboardAsync(new GetEntityLeaderboardRequest
                    {
                        LeaderboardName = name,
                        PageSize = pageSize,
                        StartingPosition = startingPosition,
                        Version = version,
                    }));

                if (result.Error is not null)
                    throw PlayFabCallException.FromError(result.Error, "GetLeaderboard", name);

                var leaderboard = result.Result;
                var columnNames = (leaderboard.Columns ?? []).Select(c => c.Name).ToList();
                var rankings = leaderboard.Rankings ?? [];

                if (output == OutputFormat.Table)
                {
                    var table = new SpectreTable()
                        .Title($"Leaderboard '{name}' (version {leaderboard.Version}, {leaderboard.EntryCount} entries)")
                        .Border(TableBorder.Rounded);
                    table.AddColumn("Rank");
                    table.AddColumn("Entity ID");
                    table.AddColumn("Display Name");
                    foreach (var columnName in columnNames)
                        table.AddColumn(columnName);

                    foreach (var entry in rankings)
                    {
                        var scores = entry.Scores ?? [];
                        var values = columnNames.Select((_, i) => i < scores.Count ? scores[i] : "—");
                        table.AddRow([entry.Rank.ToString(), entry.Entity?.Id ?? "—", entry.DisplayName ?? "—", .. values]);
                    }

                    AnsiConsole.Write(table);
                }
                else
                {
                    OutputHelper.WriteJson(new
                    {
                        name,
                        version = leaderboard.Version,
                        entryCount = leaderboard.EntryCount,
                        nextReset = leaderboard.NextReset,
                        columns = columnNames,
                        rankings = rankings.Select(r => new
                        {
                            rank = r.Rank,
                            entityId = r.Entity?.Id,
                            displayName = r.DisplayName,
                            scores = r.Scores,
                            lastUpdated = r.LastUpdated,
                        }),
                    });
                }

                return ExitCodes.Success;
            });
        });

        return command;
    }

    private static Command CreateClearCommand(GlobalOptions globalOptions)
    {
        var nameOption = new Option<string>("--name")
        {
            Description = "Name of the leaderboard to clear entries from",
            Required = true,
        };
        var playerIdOption = new Option<string[]>("--player-id")
        {
            Description = "Player entity ID(s) to remove from the leaderboard",
            Required = true,
            Arity = ArgumentArity.OneOrMore,
        };

        var forceOption = new Option<bool>("--force")
        {
            Description = "Proceed even when clearing linked statistics would affect other leaderboards",
        };

        var command = new Command("clear", "Remove specific player entries from a leaderboard (clears linked statistics automatically)");
        command.Add(nameOption);
        command.Add(playerIdOption);
        command.Add(forceOption);

        command.SetAction(async (parseResult, ct) =>
        {
            return await CommandRunner.RunAsync(async () =>
            {
                var titleId = parseResult.GetValue(globalOptions.TitleId);
                var secretKey = parseResult.GetValue(globalOptions.SecretKey);
                var name = parseResult.GetRequiredValue(nameOption);
                var playerIds = parseResult.GetRequiredValue(playerIdOption);
                var force = parseResult.GetValue(forceOption);
                var output = parseResult.GetValue(globalOptions.Output);

                await PlayFabAuth.RequireEntityCredentialsAsync(titleId, secretKey);

                var info = await LeaderboardClearService.GetLeaderboardInfoAsync(name);

                if (info.LinkedStatisticNames.Count > 0)
                {
                    var linkedLeaderboards = await LeaderboardClearService.GetLinkedLeaderboardsByStatisticAsync(info.LinkedStatisticNames);
                    var impact = ClearImpactAnalyzer.Analyze(name, linkedLeaderboards);

                    if (impact.HasCollateral && !force)
                    {
                        Console.Error.WriteLine(impact.FormatWarning(name));
                        return ExitCodes.Failure;
                    }

                    if (impact.HasCollateral)
                        Console.Error.WriteLine($"WARNING: --force specified; clearing will also affect other leaderboards.");

                    Console.Error.WriteLine($"Leaderboard '{name}' has linked statistics: {string.Join(", ", info.LinkedStatisticNames)}. Player statistics will be cleared to remove leaderboard entries.");
                }

                var results = new List<(string PlayerId, bool Success, string? Error)>();
                for (var i = 0; i < playerIds.Length; i++)
                {
                    var playerId = playerIds[i];
                    try
                    {
                        await LeaderboardClearService.ClearPlayerAsync(name, playerId, info.EntityType, info.LinkedStatisticNames);
                        results.Add((playerId, true, null));
                    }
                    catch (Exception ex)
                    {
                        results.Add((playerId, false, ex.Message));
                    }

                    if (playerIds.Length > 10)
                        await Task.Delay(100, ct);
                }

                if (output == OutputFormat.Table)
                {
                    var table = new SpectreTable()
                        .Title($"Leaderboard '{name}' — clear results")
                        .Border(TableBorder.Rounded);
                    table.AddColumn("Player Entity ID");
                    table.AddColumn("Status");

                    foreach (var (playerId, success, error) in results)
                        table.AddRow(playerId, success ? "cleared" : $"FAILED: {error}");

                    AnsiConsole.Write(table);
                }
                else
                {
                    OutputHelper.WriteJson(new
                    {
                        leaderboard = name,
                        linkedStatistics = info.LinkedStatisticNames,
                        results = results.Select(r => new
                        {
                            playerEntityId = r.PlayerId,
                            status = r.Success ? "cleared" : "failed",
                            error = r.Error,
                        }),
                    });
                }

                var cleared = results.Count(r => r.Success);
                Console.Error.WriteLine($"{cleared}/{playerIds.Length} player(s) cleared from leaderboard '{name}'.");

                if (cleared == 0) return ExitCodes.Failure;
                if (cleared < playerIds.Length) return ExitCodes.PartialFailure;
                return ExitCodes.Success;
            });
        });

        return command;
    }

    private static Command CreateDefinitionShowCommand(GlobalOptions globalOptions)
    {
        var nameOption = new Option<string>("--name")
        {
            Description = "Name of the leaderboard to display",
            Required = true,
        };

        var command = new Command("show", "Display a leaderboard's definition (columns, sort/link config, versioning) straight from PlayFab");
        command.Add(nameOption);

        command.SetAction(async (parseResult, ct) =>
        {
            return await CommandRunner.RunAsync(async () =>
            {
                var titleId = parseResult.GetValue(globalOptions.TitleId);
                var secretKey = parseResult.GetValue(globalOptions.SecretKey);
                var name = parseResult.GetRequiredValue(nameOption);
                var output = parseResult.GetValue(globalOptions.Output);

                await PlayFabAuth.RequireEntityCredentialsAsync(titleId, secretKey);

                var result = await PlayFabRetry.ExecuteWithThrottleRetryAsync(() =>
                    PlayFabProgressionAPI.GetLeaderboardDefinitionAsync(new GetLeaderboardDefinitionRequest { Name = name }));

                if (result.Error is not null)
                    throw PlayFabCallException.FromError(result.Error, "GetLeaderboardDefinition", name);

                var definition = result.Result;
                var columns = definition.Columns ?? [];

                if (output == OutputFormat.Table)
                {
                    var table = new SpectreTable()
                        .Title($"Leaderboard '{name}'")
                        .Border(TableBorder.Rounded);
                    table.AddColumn("Field");
                    table.AddColumn("Value");
                    table.AddRow("Entity Type", definition.EntityType ?? "—");
                    table.AddRow("Current Version", definition.Version.ToString());
                    table.AddRow("Size Limit", definition.SizeLimit.ToString());
                    table.AddRow("Reset Interval", definition.VersionConfiguration?.ResetInterval.ToString() ?? "—");
                    table.AddRow("Max Queryable Versions", definition.VersionConfiguration?.MaxQueryableVersions.ToString() ?? "—");
                    table.AddRow("Created", definition.Created.ToString("o"));
                    table.AddRow("Last Reset", definition.LastResetTime?.ToString("o") ?? "—");
                    AnsiConsole.Write(table);

                    var columnsTable = new SpectreTable()
                        .Title("Columns")
                        .Border(TableBorder.Rounded);
                    columnsTable.AddColumn("Name");
                    columnsTable.AddColumn("Sort Direction");
                    columnsTable.AddColumn("Linked Statistic");
                    foreach (var column in columns)
                    {
                        var linked = column.LinkedStatisticColumn is not null
                            ? $"{column.LinkedStatisticColumn.LinkedStatisticName}.{column.LinkedStatisticColumn.LinkedStatisticColumnName}"
                            : "(none)";
                        columnsTable.AddRow(column.Name, column.SortDirection.ToString(), linked);
                    }
                    AnsiConsole.Write(columnsTable);
                }
                else
                {
                    OutputHelper.WriteJson(new
                    {
                        name,
                        entityType = definition.EntityType,
                        version = definition.Version,
                        sizeLimit = definition.SizeLimit,
                        resetInterval = definition.VersionConfiguration?.ResetInterval.ToString(),
                        maxQueryableVersions = definition.VersionConfiguration?.MaxQueryableVersions,
                        created = definition.Created,
                        lastResetTime = definition.LastResetTime,
                        columns = columns.Select(c => new
                        {
                            name = c.Name,
                            sortDirection = c.SortDirection.ToString(),
                            linkedStatistic = c.LinkedStatisticColumn?.LinkedStatisticName,
                            linkedStatisticColumn = c.LinkedStatisticColumn?.LinkedStatisticColumnName,
                        }),
                    });
                }

                return ExitCodes.Success;
            });
        });

        return command;
    }

    private static Command CreateDefinitionPullCommand(GlobalOptions globalOptions)
    {
        var nameOption = new Option<string?>("--name")
        {
            Description = "Name of a single leaderboard to pull",
        };
        var allOption = new Option<bool>("--all")
        {
            Description = "Pull all leaderboard definitions from PlayFab",
        };

        var command = new Command("pull", "Pull leaderboard definitions from PlayFab and save as YAML files");
        command.Add(nameOption);
        command.Add(allOption);

        command.SetAction(async (parseResult, ct) =>
        {
            return await CommandRunner.RunAsync(async () =>
            {
                var titleId = parseResult.GetValue(globalOptions.TitleId);
                var secretKey = parseResult.GetValue(globalOptions.SecretKey);
                var leaderboardName = parseResult.GetValue(nameOption);
                var pullAll = parseResult.GetValue(allOption);
                var leaderboardsDir = parseResult.GetValue(globalOptions.LeaderboardsDir)!;

                if (!pullAll && leaderboardName is null)
                {
                    Console.Error.WriteLine("Specify --name <name> or --all.");
                    return ExitCodes.Failure;
                }

                await PlayFabAuth.RequireEntityCredentialsAsync(titleId, secretKey);

                if (pullAll)
                {
                    var definitions = await LeaderboardDefinitionStore.FetchAllFromPlayFabAsync();

                    if (definitions.Count == 0)
                    {
                        Console.Error.WriteLine("No leaderboard definitions found.");
                        return ExitCodes.Success;
                    }

                    foreach (var mapped in definitions)
                    {
                        LeaderboardDefinitionStore.Save(mapped, leaderboardsDir);
                        Console.Error.WriteLine($"  Saved {mapped.Name}.yml");
                    }

                    Console.Error.WriteLine($"{definitions.Count} leaderboard definition(s) pulled to '{leaderboardsDir}/'.");
                }
                else
                {
                    var result = await PlayFabRetry.ExecuteWithThrottleRetryAsync(() =>
                        PlayFabProgressionAPI.GetLeaderboardDefinitionAsync(
                            new GetLeaderboardDefinitionRequest { Name = leaderboardName! }));

                    if (result.Error is not null)
                        throw PlayFabCallException.FromError(result.Error, "GetLeaderboardDefinition", leaderboardName!);

                    var mapped = LeaderboardDefinitionStore.MapFromPlayFab(result.Result);
                    LeaderboardDefinitionStore.Save(mapped, leaderboardsDir);
                    Console.Error.WriteLine($"Saved {mapped.Name}.yml to '{leaderboardsDir}/'.");
                }

                return ExitCodes.Success;
            });
        });

        return command;
    }

    private static Command CreateNukeCommand(GlobalOptions globalOptions)
    {
        var command = new Command("nuke", "Delete ALL leaderboard definitions on the title. Irreversible.");

        command.SetAction(async (parseResult, ct) =>
        {
            return await CommandRunner.RunAsync(async () =>
            {
                var titleId = parseResult.GetValue(globalOptions.TitleId);
                var secretKey = parseResult.GetValue(globalOptions.SecretKey);

                await PlayFabAuth.RequireEntityCredentialsAsync(titleId, secretKey);

                var definitions = await LeaderboardDefinitionStore.FetchAllFromPlayFabAsync();

                if (definitions.Count == 0)
                {
                    Console.Error.WriteLine("No leaderboard definitions to delete.");
                    return ExitCodes.Success;
                }

                var total = definitions.Count;
                var deleted = 0;
                for (var i = 0; i < total; i++)
                {
                    var name = definitions[i].Name;
                    Console.Error.Write($"Deleting leaderboard {i + 1}/{total} ({name})...");

                    try
                    {
                        await LinkedDefinitionDeleter.DeleteLeaderboardAsync(name);
                    }
                    catch (Exception ex)
                    {
                        Console.Error.WriteLine($" FAILED: {ex.Message}");
                        continue;
                    }

                    Console.Error.WriteLine(" done.");
                    deleted++;

                    if (total > 10)
                        await Task.Delay(100, ct);
                }

                Console.Error.WriteLine($"{deleted}/{total} leaderboard definition(s) deleted.");

                if (deleted == 0) return ExitCodes.Failure;
                if (deleted < total) return ExitCodes.PartialFailure;
                return ExitCodes.Success;
            });
        });

        return command;
    }
}
