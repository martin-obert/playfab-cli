using System.CommandLine;
using PlayFab.Cli.Commands.Codegen;
using PlayFab.Cli.Commands.Config;
using PlayFab.Cli.Commands.Leaderboard;
using PlayFab.Cli.Commands.Migrate;
using PlayFab.Cli.Commands.Players;
using PlayFab.Cli.Commands.Stats;
using PlayFab.Cli.Infrastructure;

var titleIdOption = new Option<string?>("--title-id")
{
    Description = "PlayFab Title ID (overrides env/config)",
    Recursive = true,
};

var secretKeyOption = new Option<string?>("--secret-key")
{
    Description = "PlayFab Developer Secret Key (overrides env/config)",
    Recursive = true,
};

var outputOption = new Option<OutputFormat>("--output", "-o")
{
    Description = "Output format",
    DefaultValueFactory = _ => OutputFormat.Json,
    Recursive = true,
};

var config = CliConfig.Load();

var migrationsDirOption = new Option<string>("--migrations-dir")
{
    Description = "Path to migrations directory (overrides config; default: \"migrations\")",
    DefaultValueFactory = _ => config.MigrationsDir ?? "migrations",
    Recursive = true,
};

var statisticsDirOption = new Option<string>("--statistics-dir")
{
    Description = "Path to statistic definitions directory (overrides config; default: \"statistics\")",
    DefaultValueFactory = _ => config.StatisticsDir ?? "statistics",
    Recursive = true,
};

var leaderboardsDirOption = new Option<string>("--leaderboards-dir")
{
    Description = "Path to leaderboard definitions directory (overrides config; default: \"leaderboards\")",
    DefaultValueFactory = _ => config.LeaderboardsDir ?? "leaderboards",
    Recursive = true,
};

var globalOptions = new GlobalOptions(
    titleIdOption, secretKeyOption, outputOption,
    migrationsDirOption, statisticsDirOption, leaderboardsDirOption);

var rootCommand = new RootCommand("PlayFab CLI — configure PlayFab titles from declarative configuration files");
rootCommand.Add(titleIdOption);
rootCommand.Add(secretKeyOption);
rootCommand.Add(outputOption);
rootCommand.Add(migrationsDirOption);
rootCommand.Add(statisticsDirOption);
rootCommand.Add(leaderboardsDirOption);
rootCommand.Add(ConfigCommands.CreateGroup(globalOptions));
rootCommand.Add(MigrateCommands.CreateGroup(globalOptions));
rootCommand.Add(PlayersCommands.CreateGroup(globalOptions));
rootCommand.Add(StatsCommands.CreateGroup(globalOptions));
rootCommand.Add(LeaderboardCommands.CreateGroup(globalOptions));
rootCommand.Add(CodegenCommands.CreateGroup(globalOptions));

var parseResult = rootCommand.Parse(args);
return await parseResult.InvokeAsync();
