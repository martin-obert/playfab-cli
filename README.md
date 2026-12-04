# PlayFab CLI

A migration-based CLI tool for configuring PlayFab titles — like EF Core migrations, but for PlayFab. Define your title's statistics, leaderboards, and title data as code, then apply changes reproducibly across environments.

Packaged as a `dotnet tool` via NuGet.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- A PlayFab title with a Developer Secret Key (find it in Game Manager → Settings → Secret Keys)

## Installation

Download the latest `.nupkg` from [GitHub Releases](https://github.com/martin-obert/playfab-cli/releases), then install it as a dotnet tool:

```bash
# Global install from a downloaded .nupkg
dotnet tool install --global --add-source . PlayFab.Cli

# Or as a local tool
dotnet new tool-manifest
dotnet tool install --add-source . PlayFab.Cli
```

Or build and pack from source:

```bash
dotnet pack src/PlayFab.Cli/PlayFab.Cli.csproj -o artifacts
dotnet tool install --global --add-source artifacts PlayFab.Cli
```

## Quick Start

```bash
# 1. Save your credentials
playfab config set --title-id ABCD1 --secret-key YOUR_SECRET_KEY_HERE

# 2. Scaffold a migration
playfab migrate create add_game_version

# 3. Edit the generated file (migrations/20261203120000_add_game_version.yml)
#    to add your steps, then apply it
playfab migrate up

# 4. Check what's applied
playfab migrate status

# 5. Roll back if needed
playfab migrate down
```

## Command Reference

```
playfab
├── --title-id <string>              PlayFab Title ID (overrides env/config) [recursive]
├── --secret-key <string>            PlayFab Developer Secret Key (overrides env/config) [recursive]
├── --output, -o <Json|Table>        Output format (default: Json) [recursive]
├── --migrations-dir <string>        Path to migrations directory (overrides config; default: "migrations") [recursive]
├── --statistics-dir <string>        Path to statistic definitions directory (overrides config; default: "statistics") [recursive]
├── --leaderboards-dir <string>      Path to leaderboard definitions directory (overrides config; default: "leaderboards") [recursive]
│
├── config                           Manage PlayFab CLI credentials and configuration
│   ├── set                          Save PlayFab credentials and directory paths to ~/.playfab/config.json
│   │   ├── --title-id <string>      PlayFab Title ID to store
│   │   ├── --secret-key <string>    PlayFab Developer Secret Key to store
│   │   ├── --migrations-dir <string>    Default migrations directory path
│   │   ├── --statistics-dir <string>    Default statistic definitions directory path
│   │   └── --leaderboards-dir <string>  Default leaderboard definitions directory path
│   └── show                         Display the resolved configuration (secrets masked)
│
├── migrate                          Manage PlayFab title configuration migrations
│   ├── status                       Show applied and pending migrations
│   ├── up                           Apply pending migrations
│   │   └── --to <string>            Apply up to and including this migration ID
│   ├── down                         Rollback applied migrations
│   │   └── --to <string>            Rollback down to (but not including) this migration ID
│   ├── create <name>                Scaffold a new migration file
│   └── plan                         Compare desired-state definitions against PlayFab and generate a migration
│       ├── statistics               Reconcile local statistic definition files against PlayFab
│       │   ├── --statistic <string>         Reconcile only this statistic (by name)
│       │   ├── --include-deletes            Generate delete-statistic steps for PlayFab-only statistics
│       │   └── --allow-recreate             Generate delete+create steps for column mismatches (destructive)
│       └── leaderboards             Reconcile local leaderboard definition files against PlayFab
│           ├── --name <string>              Reconcile only this leaderboard (by name)
│           ├── --include-deletes            Generate delete-leaderboard steps for PlayFab-only leaderboards
│           └── --allow-recreate             Generate delete+create steps for column mismatches (destructive)
│
├── players                          Manage synthetic test player accounts
│   ├── create                       Create synthetic test player accounts with random display names
│   │   └── --count <int>            Number of synthetic accounts to create, max 100 (default: 1)
│   ├── delete                       Delete previously created synthetic accounts
│   │   ├── --all                    Delete all tracked synthetic accounts for this title
│   │   └── --player-id <string>     Delete a specific tracked synthetic account by PlayFab ID
│   └── list                         List locally tracked synthetic accounts for the current title
│
├── stats                            Seed and read back statistic values for synthetic test players
│   ├── seed                         Write randomized values into selected columns of a statistic
│   │   ├── --statistic <string>     Name of the target statistic (required)
│   │   ├── --column <string[]>      Column to seed, format 'Name:min-max' (repeatable)
│   │   ├── --all                    Seed all tracked synthetic accounts for this title
│   │   ├── --player-id <string[]>   Seed a specific tracked synthetic account by PlayFab ID (repeatable)
│   │   └── --count <int>            Number of independent randomized writes per player (default: 1)
│   ├── get                          Read back a statistic's current stored value for synthetic test players
│   │   ├── --statistic <string>     Name of the target statistic (required)
│   │   ├── --all                    Read all tracked synthetic accounts for this title
│   │   └── --player-id <string[]>   Read a specific tracked synthetic account by PlayFab ID (repeatable)
│   ├── definition                   Inspect and pull statistic definitions
│   │   ├── show                     Display a statistic's definition (columns, aggregation, versioning)
│   │   │   └── --statistic <string> Name of the statistic to display (required)
│   │   └── pull                     Pull statistic definitions from PlayFab and save as YAML files
│   │       ├── --statistic <string> Name of a single statistic to pull
│   │       └── --all                Pull all statistic definitions from PlayFab
│   └── nuke                         Delete ALL statistic definitions on the title (irreversible)
│
├── leaderboard                      Manage leaderboard rankings, definitions and entries
│   ├── get                          Read back a leaderboard's ranked entries straight from PlayFab
│   │   ├── --name <string>          Name of the leaderboard to display (required)
│   │   ├── --page-size <uint>       Maximum number of ranked entries to return (default: 100)
│   │   ├── --starting-position <uint>   Zero-based rank to start reading from
│   │   └── --version <uint>         Leaderboard version to read (omit for current/live)
│   ├── clear                        Remove specific player entries from a leaderboard
│   │   ├── --name <string>          Name of the leaderboard to clear entries from (required)
│   │   ├── --player-id <string[]>   Player entity ID(s) to remove (repeatable, required)
│   │   └── --force                  Proceed even when clearing linked statistics would affect other leaderboards
│   ├── definition                   Inspect and pull leaderboard definitions
│   │   ├── show                     Display a leaderboard's definition (columns, sort/link config, versioning)
│   │   │   └── --name <string>      Name of the leaderboard to display (required)
│   │   └── pull                     Pull leaderboard definitions from PlayFab and save as YAML files
│   │       ├── --name <string>      Name of a single leaderboard to pull
│   │       └── --all                Pull all leaderboard definitions from PlayFab
│   └── nuke                         Delete ALL leaderboard definitions on the title (irreversible)
│
└── codegen                          Generate strongly-typed C# classes from statistic/leaderboard definition files
    ├── --output-dir <string>        Directory to write generated C# files to (default: "generated") [recursive]
    ├── --namespace <string>         Namespace for generated classes (default: "PlayFab.Generated") [recursive]
    │
    ├── statistics                   Generate C# classes from statistic definition files
    │   └── --name <string>          Generate only this statistic by name
    ├── leaderboards                 Generate C# classes from leaderboard definition files
    │   └── --name <string>          Generate only this leaderboard by name
    └── all                          Generate C# classes from both statistic and leaderboard definition files
```

### Detailed Documentation

| Command Group | Description | Docs |
|---------------|-------------|------|
| `config` | Credentials and configuration management | [docs/commands/config.md](docs/commands/config.md) |
| `migrate` | Migration lifecycle (status, up, down, create, plan) | [docs/commands/migrate.md](docs/commands/migrate.md) |
| `players` | Synthetic test player accounts | [docs/commands/players.md](docs/commands/players.md) |
| `stats` | Statistic seeding, readback, and definitions | [docs/commands/stats.md](docs/commands/stats.md) |
| `leaderboard` | Leaderboard rankings and definitions | [docs/commands/leaderboard.md](docs/commands/leaderboard.md) |
| `codegen` | C# code generation from definition files | [docs/commands/codegen.md](docs/commands/codegen.md) |

## Configuration

Credentials and directory paths are resolved in this order (first wins):

1. **CLI flags** — `--title-id`, `--secret-key`, `--migrations-dir`, etc.
2. **Environment variables** — `PLAYFAB_TITLE_ID`, `PLAYFAB_SECRET_KEY`
3. **Config file** — `~/.playfab/config.json` (written by `playfab config set`)

Use `playfab config show` to see the resolved values and where each comes from.

## Further Reading

- [Migration File Format](docs/migration-format.md) — YAML structure, all step types, validation rules
- [Definition Files](docs/definition-files.md) — desired-state `statistics/*.yml` and `leaderboards/*.yml` format
- [ADR-0001: Partial Migration Failure Handling](docs/adr/0001-partial-migration-failure-handling.md)
- [ADR-0002: Synthetic Player Accounts](docs/adr/0002-synthetic-player-accounts.md)
- [ADR-0003: Output and Exit Code Contract](docs/adr/0003-output-and-exit-code-contract.md)

## Development

```bash
dotnet build                                             # Build entire solution
dotnet test                                              # Run all tests
dotnet run --project src/PlayFab.Cli -- --help           # Run CLI locally
dotnet pack src/PlayFab.Cli/PlayFab.Cli.csproj -o artifacts  # Package as dotnet tool
```

Requires .NET 10 SDK. Main branch is `master` (squash-merge only).
