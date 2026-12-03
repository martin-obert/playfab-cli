# Migration File Format

Migrations are YAML files in the `migrations/` directory (configurable via `--migrations-dir`). Each file defines a set of steps to apply (`up`) and roll back (`down`) changes to a PlayFab title's configuration.

## File Naming

```
YYYYMMDDHHMMSS_name.yml
```

The timestamp prefix is the migration ID, used for ordering and ledger tracking. The name is descriptive only. Example: `20261203120000_add_player_score.yml`.

Use `playfab migrate create <name>` to scaffold a new file with the correct timestamp.

## Top-Level Structure

```yaml
description: A human-readable description of what this migration does
up:
  - type: set-title-data
    key: GameVersion
    value: "1.0.0"
down:
  - type: delete-title-data
    key: GameVersion
```

- `description` — free text, shown in `migrate status`
- `up` — list of steps applied by `migrate up`
- `down` — list of steps applied by `migrate down` (reverse of `up`)

## Step Types

### Title Data Operations

#### `set-title-data` / `set-title-internal-data`

Set key/value pairs on Title Data or Title Internal Data. Three mutually exclusive forms:

**Single key/value:**

```yaml
- type: set-title-data
  key: GameVersion
  value: "1.0.0"
```

**Batch set (values dictionary):**

```yaml
- type: set-title-data
  values:
    GameVersion: "1.0.0"
    MatchmakingConfig: '{"maxPlayers": 10}'
    WelcomeMessage: "Hello, player!"
```

**Validation rules:**
- `key`+`value`, or `values` — mutually exclusive, exactly one form required
- `keys` is not allowed on set operations
- Batch steps are expanded into individual API calls at runtime

#### `delete-title-data` / `delete-title-internal-data`

Delete keys from Title Data or Title Internal Data. Two mutually exclusive forms:

**Single key:**

```yaml
- type: delete-title-data
  key: GameVersion
```

**Batch delete (keys list):**

```yaml
- type: delete-title-data
  keys:
    - GameVersion
    - MatchmakingConfig
    - WelcomeMessage
```

**Validation rules:**
- `key`, or `keys` — mutually exclusive, exactly one form required
- `value` and `values` are not allowed on delete operations

---

### Statistic Operations

#### `create-statistic`

Create a statistic definition via the Progression API.

**Single-column shorthand** (most common — creates a one-column statistic):

```yaml
- type: create-statistic
  name: PlayerScore
  aggregationMethod: Sum
  resetInterval: Month
  maxQueryableVersions: 3
  entityType: title_player_account
```

**Multi-column form** (mutually exclusive with `aggregationMethod`):

```yaml
- type: create-statistic
  name: RaceResult
  resetInterval: Manual
  columns:
    - name: Time
      aggregationMethod: Min
    - name: Distance
      aggregationMethod: Max
```

**Fields:**

| Field | Required | Default | Description |
|-------|----------|---------|-------------|
| `name` | Yes | | Statistic name |
| `aggregationMethod` | Yes (single-column) | | `Last`, `Min`, `Max`, or `Sum` |
| `columns` | Yes (multi-column) | | List of column definitions |
| `resetInterval` | No | `Manual` | `Manual`, `Hour`, `Day`, `Week`, or `Month` |
| `maxQueryableVersions` | No | `1` | Number of historical versions to retain |
| `entityType` | No | `title_player_account` | PlayFab entity type |

**Validation rules:**
- `aggregationMethod` and `columns` are mutually exclusive
- Column names must be unique (case-insensitive)
- No `key`/`keys`/`value`/`values` fields allowed
- If the statistic already exists on PlayFab, `migrate up` treats it as success (idempotent retry)

#### `delete-statistic`

```yaml
- type: delete-statistic
  name: PlayerScore
```

Name only — no other fields allowed. Automatically unlinks from any leaderboards before deleting.

---

### Leaderboard Operations

#### `create-leaderboard`

Create a leaderboard definition via the Progression API. Columns are always explicit (no shorthand).

```yaml
- type: create-leaderboard
  name: TopScores
  sizeLimit: 1000
  resetInterval: Month
  maxQueryableVersions: 3
  entityType: title_player_account
  leaderboardColumns:
    - name: Score
      sortDirection: Descending
      linkedStatistic: PlayerScore
      linkedStatisticColumn: Value
    - name: Rank
      sortDirection: Ascending
```

**Fields:**

| Field | Required | Default | Description |
|-------|----------|---------|-------------|
| `name` | Yes | | Leaderboard name |
| `leaderboardColumns` | Yes | | List of column definitions |
| `sizeLimit` | No | `1000` | Maximum number of entries |
| `resetInterval` | No | `Manual` | `Manual`, `Hour`, `Day`, `Week`, or `Month` |
| `maxQueryableVersions` | No | `1` | Number of historical versions to retain |
| `entityType` | No | `title_player_account` | PlayFab entity type |

**Column fields:**

| Field | Required | Description |
|-------|----------|-------------|
| `name` | Yes | Column name |
| `sortDirection` | Yes | `Ascending` or `Descending` |
| `linkedStatistic` | No | Name of the statistic to link to (must pair with `linkedStatisticColumn`) |
| `linkedStatisticColumn` | No | Column within the linked statistic (must pair with `linkedStatistic`) |

**Validation rules:**
- `linkedStatistic` and `linkedStatisticColumn` must both be set or both omitted
- Column names must be unique (case-insensitive)
- No `key`/`keys`/`value`/`values` fields allowed
- If the leaderboard already exists on PlayFab, `migrate up` treats it as success (idempotent retry)

#### `delete-leaderboard`

```yaml
- type: delete-leaderboard
  name: TopScores
```

Name only — no other fields allowed. Automatically unlinks from any statistics before deleting.

---

### Not Yet Implemented

These operation types are defined but not yet implemented:

- `reset-statistic` — reset a statistic version
- `set-policy` — set API access policies

## Complete Example

A migration that sets up a game's initial statistics and leaderboard:

```yaml
description: Set up PlayerScore statistic and TopScores leaderboard
up:
  - type: set-title-data
    values:
      GameVersion: "1.0.0"
      SeasonName: "Season 1"

  - type: create-statistic
    name: PlayerScore
    aggregationMethod: Sum
    resetInterval: Month
    maxQueryableVersions: 3

  - type: create-leaderboard
    name: TopScores
    sizeLimit: 500
    resetInterval: Month
    maxQueryableVersions: 3
    leaderboardColumns:
      - name: Score
        sortDirection: Descending
        linkedStatistic: PlayerScore
        linkedStatisticColumn: Value

down:
  - type: delete-leaderboard
    name: TopScores

  - type: delete-statistic
    name: PlayerScore

  - type: delete-title-data
    keys:
      - GameVersion
      - SeasonName
```
