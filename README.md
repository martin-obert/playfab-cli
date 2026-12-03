# PlayFab CLI — Command Tree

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
├── leaderboard                      Read back leaderboard rankings and definitions
│   ├── get                          Read back a leaderboard's ranked entries straight from PlayFab
│   │   ├── --name <string>          Name of the leaderboard to display (required)
│   │   ├── --page-size <uint>       Maximum number of ranked entries to return (default: 100)
│   │   ├── --starting-position <uint>   Zero-based rank to start reading from
│   │   └── --version <uint>         Leaderboard version to read (omit for current/live)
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
