# playfab codegen

Generate strongly-typed C# classes from local statistic and leaderboard definition files. Purely local — no PlayFab API calls. The generated classes have no PlayFab SDK dependency (just `List<string>` in/out), so they drop into any consumer including Unity projects.

## Group Options

These options apply to all `codegen` subcommands:

| Option | Type | Default | Description |
|--------|------|---------|-------------|
| `--output-dir` | string | `generated` | Directory to write generated C# files to |
| `--namespace` | string | `PlayFab.Generated` | Namespace for generated classes |

## Commands

### `playfab codegen statistics`

Generate a C# class per statistic definition file. Files are written to `{output-dir}/Statistics/`.

**Options:**

| Option | Type | Description |
|--------|------|-------------|
| `--name` | string | Generate only this statistic by name |

**Examples:**

```bash
# Generate all statistic classes
playfab codegen statistics

# Generate a single statistic class
playfab codegen statistics --name PlayerScore

# Custom output directory and namespace (e.g. for a Unity project)
playfab codegen statistics --output-dir Assets/Scripts/Generated --namespace MyGame.PlayFab
```

Given a statistic definition `statistics/PlayerScore.yml`:

```yaml
name: PlayerScore
columns:
  - name: Value
    aggregationMethod: Sum
    type: int32
```

The generated class (`generated/Statistics/PlayerScoreStatistic.cs`):

```csharp
using System.Globalization;

namespace PlayFab.Generated;

public sealed class PlayerScoreStatistic
{
    public const string Name = "PlayerScore";

    public int Value { get; set; }

    public static PlayerScoreStatistic FromScores(IReadOnlyList<string> scores) =>
        new() { Value = int.Parse(scores[0], CultureInfo.InvariantCulture) };

    public List<string> ToScores() =>
        [Value.ToString(CultureInfo.InvariantCulture)];
}
```

---

### `playfab codegen leaderboards`

Generate a C# class per leaderboard definition file. Files are written to `{output-dir}/Leaderboards/`. Always loads statistic definitions too (to resolve linked-column types).

**Options:**

| Option | Type | Description |
|--------|------|-------------|
| `--name` | string | Generate only this leaderboard by name |

**Examples:**

```bash
# Generate all leaderboard classes
playfab codegen leaderboards

# Generate a single leaderboard class
playfab codegen leaderboards --name TopScores
```

Given a leaderboard definition `leaderboards/TopScores.yml`:

```yaml
name: TopScores
columns:
  - name: Score
    sortDirection: Descending
    linkedStatistic: PlayerScore
    linkedStatisticColumn: Value
  - name: Rank
    sortDirection: Ascending
    type: int32
```

The generated class includes `Rank`, `EntityId`, and `DisplayName` properties (from the ranking entry) in addition to per-column score properties:

```csharp
using System.Globalization;

namespace PlayFab.Generated;

public sealed class TopScoresLeaderboardEntry
{
    public const string Name = "TopScores";

    public int Rank { get; set; }
    public string EntityId { get; set; } = "";
    public string DisplayName { get; set; } = "";

    public int Score { get; set; }
    public int RankValue { get; set; }

    public static TopScoresLeaderboardEntry FromScores(IReadOnlyList<string> scores) =>
        new()
        {
            Score = int.Parse(scores[0], CultureInfo.InvariantCulture),
            RankValue = int.Parse(scores[1], CultureInfo.InvariantCulture),
        };

    public List<string> ToScores() =>
        [
            Score.ToString(CultureInfo.InvariantCulture),
            RankValue.ToString(CultureInfo.InvariantCulture),
        ];
}
```

The `Score` column's type is inherited from the linked statistic's `Value` column (`int32`), since no explicit `type` is set on the leaderboard column. An explicit `type` on the leaderboard column always overrides the inferred one.

---

### `playfab codegen all`

Generate C# classes for both statistics and leaderboards in a single command.

**Examples:**

```bash
# Generate everything into the default directory
playfab codegen all

# Generate into a Unity project
playfab codegen all --output-dir ../MyGame/Assets/Scripts/Generated --namespace MyGame.PlayFab
```

## Column Type Reference

The `type` field on definition file columns controls what C# type the generated property uses:

| `type` | C# Type | | `type` | C# Type |
|--------|---------|---|--------|---------|
| `string` | `string` | | `uint8` | `byte` |
| `bool` | `bool` | | `uint16` | `ushort` |
| `number` | `float` | | `uint32` | `uint` |
| `int8` | `sbyte` | | `uint64` | `ulong` |
| `int16` | `short` | | `float32` | `float` |
| `int32` | `int` | | `float64` | `double` |
| `int64` | `long` | | | |

`number` is a legacy alias for `float32`. Statistics default to `string` when omitted. Leaderboard columns with no explicit `type` inherit from their linked statistic column if one exists, otherwise fall back to `string`.
