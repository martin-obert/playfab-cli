using System.CommandLine;
using PlayFab.Cli.Infrastructure;
using PlayFab.Cli.Models;
using Spectre.Console;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

using SpectreTable = Spectre.Console.Table;

namespace PlayFab.Cli.Commands.Migrate;

public static class MigrateCommands
{
    private static readonly ISerializer YamlSerializer = new SerializerBuilder()
        .WithNamingConvention(CamelCaseNamingConvention.Instance)
        .ConfigureDefaultValuesHandling(DefaultValuesHandling.OmitNull)
        .Build();

    public static Command CreateGroup(GlobalOptions globalOptions)
    {
        var group = new Command("migrate", "Manage PlayFab title configuration migrations");
        group.Add(CreateStatusCommand(globalOptions));
        group.Add(CreateUpCommand(globalOptions));
        group.Add(CreateDownCommand(globalOptions));
        group.Add(CreateCreateCommand(globalOptions));
        group.Add(CreatePlanGroup(globalOptions));
        return group;
    }

    private static Command CreateStatusCommand(GlobalOptions globalOptions)
    {
        var command = new Command("status", "Show applied and pending migrations");

        command.SetAction(async (parseResult, ct) =>
        {
            return await CommandRunner.RunAsync(async () =>
            {
                var titleId = parseResult.GetValue(globalOptions.TitleId);
                var secretKey = parseResult.GetValue(globalOptions.SecretKey);
                var output = parseResult.GetValue(globalOptions.Output);
                var migrationsDir = parseResult.GetValue(globalOptions.MigrationsDir)!;

                PlayFabAuth.RequireCredentials(titleId, secretKey);

                var localMigrations = MigrationLoader.LoadAll(migrationsDir);
                var ledger = await MigrationLedgerService.ReadLedgerAsync();
                var appliedIds = ledger.AppliedMigrations.Select(r => r.Id).ToHashSet();

                var rows = localMigrations.Select(m =>
                {
                    var record = ledger.AppliedMigrations.FirstOrDefault(r => r.Id == m.Id);
                    return new
                    {
                        Id = m.Id,
                        Name = m.Name,
                        Status = appliedIds.Contains(m.Id) ? "Applied" : "Pending",
                        AppliedAt = record?.AppliedAt.ToString("o") ?? "",
                    };
                }).ToList();

                if (output == OutputFormat.Table)
                {
                    var table = new SpectreTable()
                        .Title("Migration Status")
                        .Border(TableBorder.Rounded);
                    table.AddColumn("ID");
                    table.AddColumn("Name");
                    table.AddColumn("Status");
                    table.AddColumn("Applied At");

                    foreach (var row in rows)
                        table.AddRow(row.Id, row.Name, row.Status, row.AppliedAt);

                    AnsiConsole.Write(table);
                }
                else
                {
                    OutputHelper.WriteJson(rows);
                }

                return ExitCodes.Success;
            });
        });

        return command;
    }

    private static Command CreateUpCommand(GlobalOptions globalOptions)
    {
        var toOption = new Option<string?>("--to") { Description = "Apply up to and including this migration ID" };

        var command = new Command("up", "Apply pending migrations");
        command.Add(toOption);

        command.SetAction(async (parseResult, ct) =>
        {
            return await CommandRunner.RunAsync(async () =>
            {
                var titleId = parseResult.GetValue(globalOptions.TitleId);
                var secretKey = parseResult.GetValue(globalOptions.SecretKey);
                var migrationsDir = parseResult.GetValue(globalOptions.MigrationsDir)!;
                var toId = parseResult.GetValue(toOption);

                await PlayFabAuth.RequireEntityCredentialsAsync(titleId, secretKey);

                var localMigrations = MigrationLoader.LoadAll(migrationsDir);
                var ledger = await MigrationLedgerService.ReadLedgerAsync();
                var appliedIds = ledger.AppliedMigrations.Select(r => r.Id).ToHashSet();

                var pending = localMigrations.Where(m => !appliedIds.Contains(m.Id)).ToList();
                if (toId is not null)
                    pending = pending.Where(m => string.Compare(m.Id, toId, StringComparison.Ordinal) <= 0).ToList();

                if (pending.Count == 0)
                {
                    Console.Error.WriteLine("No pending migrations.");
                    return ExitCodes.Success;
                }

                var applied = 0;
                foreach (var migration in pending)
                {
                    Console.Error.Write($"Applying {migration.Id}_{migration.Name}...");
                    var result = await MigrationRunner.ApplyAsync(migration, ledger);
                    if (result.Success)
                    {
                        Console.Error.WriteLine(" done.");
                        applied++;
                    }
                    else
                    {
                        Console.Error.WriteLine($" FAILED: {result.ErrorMessage}");
                        break;
                    }
                }

                Console.Error.WriteLine($"{applied}/{pending.Count} migration(s) applied.");

                if (applied == 0) return ExitCodes.Failure;
                if (applied < pending.Count) return ExitCodes.PartialFailure;
                return ExitCodes.Success;
            });
        });

        return command;
    }

    private static Command CreateDownCommand(GlobalOptions globalOptions)
    {
        var toOption = new Option<string?>("--to") { Description = "Rollback down to (but not including) this migration ID" };

        var command = new Command("down", "Rollback applied migrations");
        command.Add(toOption);

        command.SetAction(async (parseResult, ct) =>
        {
            return await CommandRunner.RunAsync(async () =>
            {
                var titleId = parseResult.GetValue(globalOptions.TitleId);
                var secretKey = parseResult.GetValue(globalOptions.SecretKey);
                var migrationsDir = parseResult.GetValue(globalOptions.MigrationsDir)!;
                var toId = parseResult.GetValue(toOption);

                await PlayFabAuth.RequireEntityCredentialsAsync(titleId, secretKey);

                var localMigrations = MigrationLoader.LoadAll(migrationsDir);
                var ledger = await MigrationLedgerService.ReadLedgerAsync();
                var localById = localMigrations.ToDictionary(m => m.Id);

                List<MigrationFile> toRollback;
                if (toId is not null)
                {
                    toRollback = ledger.AppliedMigrations
                        .Where(r => string.Compare(r.Id, toId, StringComparison.Ordinal) > 0)
                        .OrderByDescending(r => r.Id)
                        .Select(r => localById.GetValueOrDefault(r.Id))
                        .Where(m => m is not null)
                        .ToList()!;
                }
                else
                {
                    var last = ledger.AppliedMigrations.MaxBy(r => r.Id);
                    toRollback = last is not null && localById.TryGetValue(last.Id, out var m) ? [m] : [];
                }

                if (toRollback.Count == 0)
                {
                    Console.Error.WriteLine("No migrations to rollback.");
                    return ExitCodes.Success;
                }

                var rolledBack = 0;
                foreach (var migration in toRollback)
                {
                    Console.Error.Write($"Rolling back {migration.Id}_{migration.Name}...");
                    var result = await MigrationRunner.RollbackAsync(migration, ledger);
                    if (result.Success)
                    {
                        Console.Error.WriteLine(" done.");
                        rolledBack++;
                    }
                    else
                    {
                        Console.Error.WriteLine($" FAILED: {result.ErrorMessage}");
                        break;
                    }
                }

                Console.Error.WriteLine($"{rolledBack}/{toRollback.Count} migration(s) rolled back.");

                if (rolledBack == 0) return ExitCodes.Failure;
                if (rolledBack < toRollback.Count) return ExitCodes.PartialFailure;
                return ExitCodes.Success;
            });
        });

        return command;
    }

    private static Command CreateCreateCommand(GlobalOptions globalOptions)
    {
        var nameArgument = new Argument<string>("name") { Description = "Migration name (e.g., add_leaderboards)" };

        var command = new Command("create", "Scaffold a new migration file");
        command.Add(nameArgument);

        command.SetAction((parseResult, ct) =>
        {
            return CommandRunner.RunAsync(() =>
            {
                var migrationsDir = parseResult.GetValue(globalOptions.MigrationsDir)!;
                var name = parseResult.GetValue(nameArgument);

                var timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
                var filename = $"{timestamp}_{name}.yml";
                var filePath = Path.Combine(migrationsDir, filename);

                Directory.CreateDirectory(migrationsDir);

                var scaffold = new MigrationDefinition
                {
                    Description = "",
                    Up = [new MigrationStep { Type = OperationTypes.SetTitleData, Key = "ExampleKey", Value = "ExampleValue" }],
                    Down = [new MigrationStep { Type = OperationTypes.DeleteTitleData, Key = "ExampleKey" }],
                };

                var yaml = YamlSerializer.Serialize(scaffold);
                File.WriteAllText(filePath, yaml);

                Console.Error.WriteLine($"Created: {filePath}");
                return Task.FromResult(ExitCodes.Success);
            });
        });

        return command;
    }

    private static Command CreatePlanGroup(GlobalOptions globalOptions)
    {
        var planGroup = new Command("plan", "Compare desired-state definitions against PlayFab and generate a migration");
        planGroup.Add(CreatePlanStatisticsCommand(globalOptions));
        planGroup.Add(CreatePlanLeaderboardsCommand(globalOptions));
        return planGroup;
    }

    private static Command CreatePlanStatisticsCommand(GlobalOptions globalOptions)
    {
        var statisticNameOption = new Option<string?>("--statistic")
        {
            Description = "Reconcile only this statistic (by name). When omitted, reconciles all.",
        };
        var includeDeletesOption = new Option<bool>("--include-deletes")
        {
            Description = "Generate delete-statistic steps for statistics on PlayFab with no local definition",
        };
        var allowRecreateOption = new Option<bool>("--allow-recreate")
        {
            Description = "Generate delete+create steps for column mismatches (destructive: loses player data)",
        };

        var command = new Command("statistics", "Reconcile local statistic definition files against PlayFab");
        command.Add(statisticNameOption);
        command.Add(includeDeletesOption);
        command.Add(allowRecreateOption);

        command.SetAction(async (parseResult, ct) =>
        {
            return await CommandRunner.RunAsync(async () =>
            {
                var titleId = parseResult.GetValue(globalOptions.TitleId);
                var secretKey = parseResult.GetValue(globalOptions.SecretKey);
                var migrationsDir = parseResult.GetValue(globalOptions.MigrationsDir)!;
                var statisticsDir = parseResult.GetValue(globalOptions.StatisticsDir)!;
                var statisticName = parseResult.GetValue(statisticNameOption);
                var includeDeletes = parseResult.GetValue(includeDeletesOption);
                var allowRecreate = parseResult.GetValue(allowRecreateOption);

                var localDefinitions = StatisticDefinitionStore.LoadAll(statisticsDir);

                if (statisticName is not null)
                    localDefinitions = localDefinitions
                        .Where(d => string.Equals(d.Name, statisticName, StringComparison.OrdinalIgnoreCase))
                        .ToList();

                var validationErrors = new List<string>();
                foreach (var def in localDefinitions)
                {
                    var errors = StatisticDefinitionStore.Validate(def);
                    foreach (var error in errors)
                        validationErrors.Add($"{def.Name}: {error}");
                }

                if (validationErrors.Count > 0)
                {
                    Console.Error.WriteLine("Local definition validation failed:");
                    foreach (var error in validationErrors)
                        Console.Error.WriteLine($"  {error}");
                    return ExitCodes.Failure;
                }

                await PlayFabAuth.RequireEntityCredentialsAsync(titleId, secretKey);

                var remoteDefinitions = await StatisticDefinitionStore.FetchAllFromPlayFabAsync();

                if (statisticName is not null)
                    remoteDefinitions = remoteDefinitions
                        .Where(d => string.Equals(d.Name, statisticName, StringComparison.OrdinalIgnoreCase))
                        .ToList();

                var options = new ReconcileOptions(includeDeletes, allowRecreate);
                var result = StatisticReconciler.Reconcile(localDefinitions, remoteDefinitions, options);

                var table = new SpectreTable()
                    .Title("Statistic Reconciliation")
                    .Border(TableBorder.Rounded);
                table.AddColumn("Statistic");
                table.AddColumn("Status");
                table.AddColumn("Details");

                foreach (var action in result.Actions)
                {
                    var (status, details) = action.Kind switch
                    {
                        ReconcileActionKind.Create => ("Create", "Local only — will create on PlayFab"),
                        ReconcileActionKind.Delete => ("Delete", "PlayFab only — will delete from PlayFab"),
                        ReconcileActionKind.Recreate => ("Recreate", "Column mismatch — will delete and recreate (destructive)"),
                        ReconcileActionKind.Synced when action.Warning is not null => ("Warning", action.Warning),
                        ReconcileActionKind.VersionConfigDrift => ("Warning", action.Warning ?? ""),
                        _ => ("Synced", ""),
                    };

                    table.AddRow(
                        Markup.Escape(action.StatisticName),
                        Markup.Escape(status),
                        Markup.Escape(details));
                }

                AnsiConsole.Write(table);

                if (!result.HasChanges)
                {
                    Console.Error.WriteLine("No differences found.");
                    return ExitCodes.Success;
                }

                var timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
                var filename = $"{timestamp}_plan_statistics.yml";
                var filePath = Path.Combine(migrationsDir, filename);

                Directory.CreateDirectory(migrationsDir);

                var migration = MigrationGenerator.GenerateStatisticMigration(result, "Auto-generated from statistic definition reconciliation");
                var yaml = YamlSerializer.Serialize(migration);
                File.WriteAllText(filePath, yaml);

                Console.Error.WriteLine($"Generated migration: {filePath}");
                return ExitCodes.Success;
            });
        });

        return command;
    }

    private static Command CreatePlanLeaderboardsCommand(GlobalOptions globalOptions)
    {
        var leaderboardNameOption = new Option<string?>("--name")
        {
            Description = "Reconcile only this leaderboard (by name). When omitted, reconciles all.",
        };
        var includeDeletesOption = new Option<bool>("--include-deletes")
        {
            Description = "Generate delete-leaderboard steps for leaderboards on PlayFab with no local definition",
        };
        var allowRecreateOption = new Option<bool>("--allow-recreate")
        {
            Description = "Generate delete+create steps for column mismatches (destructive: loses data)",
        };

        var command = new Command("leaderboards", "Reconcile local leaderboard definition files against PlayFab");
        command.Add(leaderboardNameOption);
        command.Add(includeDeletesOption);
        command.Add(allowRecreateOption);

        command.SetAction(async (parseResult, ct) =>
        {
            return await CommandRunner.RunAsync(async () =>
            {
                var titleId = parseResult.GetValue(globalOptions.TitleId);
                var secretKey = parseResult.GetValue(globalOptions.SecretKey);
                var migrationsDir = parseResult.GetValue(globalOptions.MigrationsDir)!;
                var leaderboardsDir = parseResult.GetValue(globalOptions.LeaderboardsDir)!;
                var leaderboardName = parseResult.GetValue(leaderboardNameOption);
                var includeDeletes = parseResult.GetValue(includeDeletesOption);
                var allowRecreate = parseResult.GetValue(allowRecreateOption);

                var localDefinitions = LeaderboardDefinitionStore.LoadAll(leaderboardsDir);

                if (leaderboardName is not null)
                    localDefinitions = localDefinitions
                        .Where(d => string.Equals(d.Name, leaderboardName, StringComparison.OrdinalIgnoreCase))
                        .ToList();

                var validationErrors = new List<string>();
                foreach (var def in localDefinitions)
                {
                    var errors = LeaderboardDefinitionStore.Validate(def);
                    foreach (var error in errors)
                        validationErrors.Add($"{def.Name}: {error}");
                }

                if (validationErrors.Count > 0)
                {
                    Console.Error.WriteLine("Local definition validation failed:");
                    foreach (var error in validationErrors)
                        Console.Error.WriteLine($"  {error}");
                    return ExitCodes.Failure;
                }

                await PlayFabAuth.RequireEntityCredentialsAsync(titleId, secretKey);

                var remoteDefinitions = await LeaderboardDefinitionStore.FetchAllFromPlayFabAsync();

                if (leaderboardName is not null)
                    remoteDefinitions = remoteDefinitions
                        .Where(d => string.Equals(d.Name, leaderboardName, StringComparison.OrdinalIgnoreCase))
                        .ToList();

                var options = new ReconcileOptions(includeDeletes, allowRecreate);
                var result = LeaderboardReconciler.Reconcile(localDefinitions, remoteDefinitions, options);

                var table = new SpectreTable()
                    .Title("Leaderboard Reconciliation")
                    .Border(TableBorder.Rounded);
                table.AddColumn("Leaderboard");
                table.AddColumn("Status");
                table.AddColumn("Details");

                foreach (var action in result.Actions)
                {
                    var (status, details) = action.Kind switch
                    {
                        ReconcileActionKind.Create => ("Create", "Local only — will create on PlayFab"),
                        ReconcileActionKind.Delete => ("Delete", "PlayFab only — will delete from PlayFab"),
                        ReconcileActionKind.Recreate => ("Recreate", "Column mismatch — will delete and recreate (destructive)"),
                        ReconcileActionKind.Synced when action.Warning is not null => ("Warning", action.Warning),
                        ReconcileActionKind.VersionConfigDrift => ("Warning", action.Warning ?? ""),
                        _ => ("Synced", ""),
                    };

                    table.AddRow(
                        Markup.Escape(action.LeaderboardName),
                        Markup.Escape(status),
                        Markup.Escape(details));
                }

                AnsiConsole.Write(table);

                if (!result.HasChanges)
                {
                    Console.Error.WriteLine("No differences found.");
                    return ExitCodes.Success;
                }

                var timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
                var filename = $"{timestamp}_plan_leaderboards.yml";
                var filePath = Path.Combine(migrationsDir, filename);

                Directory.CreateDirectory(migrationsDir);

                var migration = MigrationGenerator.GenerateLeaderboardMigration(result, "Auto-generated from leaderboard definition reconciliation");
                var yaml = YamlSerializer.Serialize(migration);
                File.WriteAllText(filePath, yaml);

                Console.Error.WriteLine($"Generated migration: {filePath}");
                return ExitCodes.Success;
            });
        });

        return command;
    }
}
