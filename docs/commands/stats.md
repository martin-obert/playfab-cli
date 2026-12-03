# playfab stats

Seed and read back statistic values for synthetic test players, inspect statistic definitions, and manage the statistic lifecycle on a PlayFab title.

## Commands

### `playfab stats seed`

Write randomized values into selected columns of an existing statistic for tracked synthetic players.

**Options:**

| Option | Type | Default | Description |
|--------|------|---------|-------------|
| `--statistic` | string | *(required)* | Name of the target statistic |
| `--column` | string[] | *(required, repeatable)* | Column to seed, format `Name:min-max` |
| `--all` | flag | | Seed all tracked synthetic accounts for this title |
| `--player-id` | string[] | *(repeatable)* | Seed a specific tracked account by PlayFab ID |
| `--count` | int | 1 | Number of independent randomized writes per player |

Requires either `--all` or at least one `--player-id`. Column existence is validated against the live statistic definition. Only tracked synthetic players (created via `playfab players create`) are accepted.

> **Sum column safety:** If the statistic has a `Sum` column not included in `--column`, the command refuses to run — resending that column's existing value would double it. `Min`/`Max`/`Last` columns left untouched are safe.

**Examples:**

```bash
# Seed a single column for all test players
playfab stats seed --statistic PlayerScore --column Value:100-5000 --all

# Seed multiple columns
playfab stats seed --statistic RaceResult --column Time:30-120 --column Distance:1000-5000 --all

# Build up a Sum column with 10 writes per player
playfab stats seed --statistic PlayerScore --column Value:10-50 --all --count 10

# Seed a specific player
playfab stats seed --statistic PlayerScore --column Value:100-5000 --player-id A1B2C3D4E5F6G7H8
```

---

### `playfab stats get`

Read a statistic's current stored values for synthetic test players, straight from PlayFab's `GetStatisticsAsync`.

**Options:**

| Option | Type | Description |
|--------|------|-------------|
| `--statistic` | string | *(required)* Name of the target statistic |
| `--all` | flag | Read all tracked synthetic accounts for this title |
| `--player-id` | string[] | *(repeatable)* Read a specific tracked account by PlayFab ID |

**Examples:**

```bash
# Read values for all test players
playfab stats get --statistic PlayerScore --all -o Table
```

Example output:

```
┌──────────────────┬─────────┬───────┐
│ Player ID        │ Version │ Value │
├──────────────────┼─────────┼───────┤
│ A1B2C3D4E5F6G7H8 │ 1       │ 4250  │
│ I9J0K1L2M3N4O5P6 │ 1       │ 1830  │
│ Q7R8S9T0U1V2W3X4 │ 1       │ —     │
└──────────────────┴─────────┴───────┘
```

A `—` indicates no value recorded yet. A version mismatch warning appears if any player's value version differs from the statistic's current definition version.

```bash
# Read a specific player
playfab stats get --statistic PlayerScore --player-id A1B2C3D4E5F6G7H8
```

---

### `playfab stats definition show`

Display a statistic's definition (not values) from PlayFab: entity type, version, reset interval, columns, aggregation methods, and linked leaderboards.

**Options:**

| Option | Type | Description |
|--------|------|-------------|
| `--statistic` | string | *(required)* Name of the statistic to display |

**Examples:**

```bash
playfab stats definition show --statistic PlayerScore -o Table
```

Example output:

```
Name:                    PlayerScore
Entity Type:             title_player_account
Version:                 3
Reset Interval:          Month
Max Queryable Versions:  3
Created:                 2026-10-28 12:05:00
Last Reset:              2026-12-01 00:00:00
Linked Leaderboards:     TopScores

Columns:
┌───────┬────────────────────┐
│ Name  │ Aggregation Method │
├───────┼────────────────────┤
│ Value │ Sum                │
└───────┴────────────────────┘
```

---

### `playfab stats definition pull`

Fetch statistic definitions from PlayFab and save them as YAML files in the statistics directory.

**Options:**

| Option | Type | Description |
|--------|------|-------------|
| `--statistic` | string | Pull a single statistic by name |
| `--all` | flag | Pull all statistic definitions from PlayFab |

Requires either `--statistic` or `--all`. Overwrites existing files (pull is always a fresh snapshot).

**Examples:**

```bash
# Pull a single statistic
playfab stats definition pull --statistic PlayerScore

# Pull all statistics
playfab stats definition pull --all
```

This writes files to `statistics/` (or the configured `--statistics-dir`). See [Definition Files](../definition-files.md) for the YAML format.

---

### `playfab stats nuke`

Delete **every** statistic definition on the title. Irreversible.

Automatically unlinks any leaderboards before deleting (via `LinkedDefinitionDeleter`). Continues past individual failures and reports a final count.

> **Warning:** This deletes all statistics on the title, not just ones created by this tool. All player statistic data is lost permanently.

**Examples:**

```bash
playfab stats nuke
```
