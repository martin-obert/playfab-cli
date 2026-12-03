using System.CommandLine;
using PlayFab.Cli.Infrastructure;
using PlayFab.Cli.Models;

namespace PlayFab.Cli.Commands.Codegen;

public static class CodegenCommands
{
    public static Command CreateGroup(GlobalOptions globalOptions)
    {
        var outputDirOption = new Option<string>("--output-dir")
        {
            Description = "Directory to write generated C# files to",
            DefaultValueFactory = _ => "generated",
            Recursive = true,
        };
        var namespaceOption = new Option<string>("--namespace")
        {
            Description = "Namespace for generated classes",
            DefaultValueFactory = _ => "PlayFab.Generated",
            Recursive = true,
        };

        var group = new Command("codegen", "Generate strongly-typed C# classes from statistic/leaderboard definition files");
        group.Add(outputDirOption);
        group.Add(namespaceOption);
        group.Add(CreateStatisticsCommand(globalOptions, outputDirOption, namespaceOption));
        group.Add(CreateLeaderboardsCommand(globalOptions, outputDirOption, namespaceOption));
        group.Add(CreateAllCommand(globalOptions, outputDirOption, namespaceOption));
        return group;
    }

    private static Command CreateStatisticsCommand(GlobalOptions globalOptions, Option<string> outputDirOption, Option<string> namespaceOption)
    {
        var nameOption = new Option<string?>("--name")
        {
            Description = "Generate only this statistic by name",
        };

        var command = new Command("statistics", "Generate C# classes from statistic definition files");
        command.Add(nameOption);

        command.SetAction((parseResult, ct) =>
        {
            return CommandRunner.RunAsync(() =>
            {
                var statisticsDir = parseResult.GetValue(globalOptions.StatisticsDir)!;
                var outputDir = parseResult.GetValue(outputDirOption)!;
                var @namespace = parseResult.GetValue(namespaceOption)!;
                var name = parseResult.GetValue(nameOption);

                var statistics = LoadAndValidateStatistics(statisticsDir, name);
                if (statistics is null)
                    return Task.FromResult(ExitCodes.Failure);

                if (statistics.Count == 0)
                {
                    Console.Error.WriteLine("No statistic definitions to generate.");
                    return Task.FromResult(ExitCodes.Success);
                }

                var count = WriteStatisticClasses(statistics, outputDir, @namespace);
                Console.Error.WriteLine($"{count} statistic class(es) generated to '{Path.Combine(outputDir, "Statistics")}/'.");
                return Task.FromResult(ExitCodes.Success);
            });
        });

        return command;
    }

    private static Command CreateLeaderboardsCommand(
        GlobalOptions globalOptions, Option<string> outputDirOption, Option<string> namespaceOption)
    {
        var nameOption = new Option<string?>("--name")
        {
            Description = "Generate only this leaderboard by name",
        };

        var command = new Command("leaderboards", "Generate C# classes from leaderboard definition files");
        command.Add(nameOption);

        command.SetAction((parseResult, ct) =>
        {
            return CommandRunner.RunAsync(() =>
            {
                var statisticsDir = parseResult.GetValue(globalOptions.StatisticsDir)!;
                var leaderboardsDir = parseResult.GetValue(globalOptions.LeaderboardsDir)!;
                var outputDir = parseResult.GetValue(outputDirOption)!;
                var @namespace = parseResult.GetValue(namespaceOption)!;
                var name = parseResult.GetValue(nameOption);

                var statistics = LoadAndValidateStatistics(statisticsDir, nameFilter: null);
                if (statistics is null)
                    return Task.FromResult(ExitCodes.Failure);

                var leaderboards = LoadAndValidateLeaderboards(leaderboardsDir, name);
                if (leaderboards is null)
                    return Task.FromResult(ExitCodes.Failure);

                if (leaderboards.Count == 0)
                {
                    Console.Error.WriteLine("No leaderboard definitions to generate.");
                    return Task.FromResult(ExitCodes.Success);
                }

                var count = WriteLeaderboardClasses(leaderboards, statistics, outputDir, @namespace);
                Console.Error.WriteLine($"{count} leaderboard class(es) generated to '{Path.Combine(outputDir, "Leaderboards")}/'.");
                return Task.FromResult(ExitCodes.Success);
            });
        });

        return command;
    }

    private static Command CreateAllCommand(
        GlobalOptions globalOptions, Option<string> outputDirOption, Option<string> namespaceOption)
    {
        var command = new Command("all", "Generate C# classes from both statistic and leaderboard definition files");

        command.SetAction((parseResult, ct) =>
        {
            return CommandRunner.RunAsync(() =>
            {
                var statisticsDir = parseResult.GetValue(globalOptions.StatisticsDir)!;
                var leaderboardsDir = parseResult.GetValue(globalOptions.LeaderboardsDir)!;
                var outputDir = parseResult.GetValue(outputDirOption)!;
                var @namespace = parseResult.GetValue(namespaceOption)!;

                var statistics = LoadAndValidateStatistics(statisticsDir, nameFilter: null);
                if (statistics is null)
                    return Task.FromResult(ExitCodes.Failure);

                var leaderboards = LoadAndValidateLeaderboards(leaderboardsDir, nameFilter: null);
                if (leaderboards is null)
                    return Task.FromResult(ExitCodes.Failure);

                var statisticCount = WriteStatisticClasses(statistics, outputDir, @namespace);
                var leaderboardCount = WriteLeaderboardClasses(leaderboards, statistics, outputDir, @namespace);

                Console.Error.WriteLine($"{statisticCount} statistic class(es) and {leaderboardCount} leaderboard class(es) generated to '{outputDir}/'.");
                return Task.FromResult(ExitCodes.Success);
            });
        });

        return command;
    }

    private static List<StatisticDefinitionFile>? LoadAndValidateStatistics(string statisticsDir, string? nameFilter)
    {
        List<StatisticDefinitionFile> statistics;
        try
        {
            statistics = StatisticDefinitionStore.LoadAll(statisticsDir);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Failed to load statistic definitions from '{statisticsDir}': {ex.Message}");
            return null;
        }

        if (nameFilter is not null)
            statistics = statistics.Where(s => string.Equals(s.Name, nameFilter, StringComparison.OrdinalIgnoreCase)).ToList();

        var errors = statistics.SelectMany(s => StatisticDefinitionStore.Validate(s).Select(e => $"{s.Name}: {e}")).ToList();
        if (errors.Count == 0)
            return statistics;

        Console.Error.WriteLine("Validation failed:");
        foreach (var error in errors)
            Console.Error.WriteLine($"  {error}");
        return null;
    }

    private static List<LeaderboardDefinitionFile>? LoadAndValidateLeaderboards(string leaderboardsDir, string? nameFilter)
    {
        List<LeaderboardDefinitionFile> leaderboards;
        try
        {
            leaderboards = LeaderboardDefinitionStore.LoadAll(leaderboardsDir);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Failed to load leaderboard definitions from '{leaderboardsDir}': {ex.Message}");
            return null;
        }

        if (nameFilter is not null)
            leaderboards = leaderboards.Where(l => string.Equals(l.Name, nameFilter, StringComparison.OrdinalIgnoreCase)).ToList();

        var errors = leaderboards.SelectMany(l => LeaderboardDefinitionStore.Validate(l).Select(e => $"{l.Name}: {e}")).ToList();
        if (errors.Count == 0)
            return leaderboards;

        Console.Error.WriteLine("Validation failed:");
        foreach (var error in errors)
            Console.Error.WriteLine($"  {error}");
        return null;
    }

    private static int WriteStatisticClasses(List<StatisticDefinitionFile> statistics, string outputDir, string @namespace)
    {
        var dir = Path.Combine(outputDir, "Statistics");
        Directory.CreateDirectory(dir);

        foreach (var statistic in statistics)
        {
            var spec = CodeGenerator.BuildStatisticClassSpec(statistic);
            var source = CodeGenerator.Render(spec, @namespace);
            var filePath = Path.Combine(dir, $"{CodeGenerator.SanitizeIdentifier(statistic.Name)}.cs");
            File.WriteAllText(filePath, source);
            Console.Error.WriteLine($"  Wrote {filePath}");
        }

        return statistics.Count;
    }

    private static int WriteLeaderboardClasses(
        List<LeaderboardDefinitionFile> leaderboards, List<StatisticDefinitionFile> statistics, string outputDir, string @namespace)
    {
        var dir = Path.Combine(outputDir, "Leaderboards");
        Directory.CreateDirectory(dir);

        foreach (var leaderboard in leaderboards)
        {
            var spec = CodeGenerator.BuildLeaderboardClassSpec(leaderboard, statistics);
            var source = CodeGenerator.Render(spec, @namespace);
            var filePath = Path.Combine(dir, $"{CodeGenerator.SanitizeIdentifier(leaderboard.Name)}.cs");
            File.WriteAllText(filePath, source);
            Console.Error.WriteLine($"  Wrote {filePath}");
        }

        return leaderboards.Count;
    }
}
