# playfab migrate

Manage PlayFab title configuration migrations. Migrations are YAML files that define steps to apply (`up`) and roll back (`down`) changes to a PlayFab title's configuration. The ledger of applied migrations is stored as PlayFab Title Internal Data.

For the full YAML migration file reference, see [Migration File Format](../migration-format.md).

## Commands

### `playfab migrate status`

Show all local migrations and whether each has been applied to the current title.

**Examples:**

```bash
# Table output
playfab migrate status -o Table
```

Example output:

```
┌────────────────────────────────────────────┬─────────┬─────────────────────┐
│ Migration                                  │ Status  │ Applied At          │
├────────────────────────────────────────────┼─────────┼─────────────────────┤
│ 20261028120000_add_game_version            │ Applied │ 2026-10-28 12:05:00 │
│ 20261103090000_add_matchmaking_config      │ Applied │ 2026-11-03 09:15:00 │
│ 20261203120000_add_player_score            │ Pending │                     │
└────────────────────────────────────────────┴─────────┴─────────────────────┘
```

```bash
# JSON output (default)
playfab migrate status
```

---

### `playfab migrate up`

Apply all pending migrations in order. Migrations run sequentially by timestamp.

**Options:**

| Option | Type | Description |
|--------|------|-------------|
| `--to` | string | Apply up to and including this migration ID |

**Examples:**

```bash
# Apply all pending migrations
playfab migrate up

# Apply only up to a specific migration
playfab migrate up --to 20261103090000

# Override credentials for a different title
playfab migrate up --title-id PROD1 --secret-key YOUR_PROD_KEY
```

---

### `playfab migrate down`

Roll back applied migrations. Without `--to`, rolls back only the last applied migration. With `--to`, rolls back all migrations after the specified ID.

**Options:**

| Option | Type | Description |
|--------|------|-------------|
| `--to` | string | Roll back down to (but not including) this migration ID |

**Examples:**

```bash
# Roll back only the last applied migration
playfab migrate down

# Roll back everything after the specified migration
playfab migrate down --to 20261028120000
```

---

### `playfab migrate create`

Scaffold a new timestamped migration YAML file with a skeleton structure.

**Arguments:**

| Argument | Type | Required | Description |
|----------|------|----------|-------------|
| `name` | string | Yes | Migration name (use snake_case, e.g. `add_leaderboards`) |

**Examples:**

```bash
# Create a new migration
playfab migrate create add_player_score
```

This creates `migrations/20261203120000_add_player_score.yml` with a skeleton:

```yaml
description: add_player_score
up:
  - type: set-title-data
    key: ExampleKey
    value: "ExampleValue"
down:
  - type: delete-title-data
    key: ExampleKey
```

Edit the file to define your actual steps. See [Migration File Format](../migration-format.md) for all available step types.

---

### `playfab migrate plan statistics`

Compare local statistic definition files (`statistics/*.yml`) against the live PlayFab title and generate a migration file for the differences.

**Options:**

| Option | Type | Description |
|--------|------|-------------|
| `--statistic` | string | Reconcile only this statistic (by name). Omit to reconcile all. |
| `--include-deletes` | flag | Generate `delete-statistic` steps for statistics on PlayFab with no local definition |
| `--allow-recreate` | flag | Generate delete+create steps for column mismatches (destructive — loses player data) |

**Examples:**

```bash
# See what's different between local definitions and PlayFab
playfab migrate plan statistics

# Plan for a single statistic
playfab migrate plan statistics --statistic PlayerScore

# Include deletions for statistics that exist on PlayFab but not locally
playfab migrate plan statistics --include-deletes

# Allow destructive recreate when columns have changed
playfab migrate plan statistics --allow-recreate
```

For the definition file format, see [Definition Files](../definition-files.md).

---

### `playfab migrate plan leaderboards`

Compare local leaderboard definition files (`leaderboards/*.yml`) against the live PlayFab title and generate a migration file for the differences.

**Options:**

| Option | Type | Description |
|--------|------|-------------|
| `--name` | string | Reconcile only this leaderboard (by name). Omit to reconcile all. |
| `--include-deletes` | flag | Generate `delete-leaderboard` steps for leaderboards on PlayFab with no local definition |
| `--allow-recreate` | flag | Generate delete+create steps for column mismatches (destructive — loses data) |

**Examples:**

```bash
# Reconcile all leaderboard definitions
playfab migrate plan leaderboards

# Reconcile a single leaderboard
playfab migrate plan leaderboards --name TopScores

# Include deletions and allow destructive recreates
playfab migrate plan leaderboards --include-deletes --allow-recreate
```

## Typical Workflow

```bash
# 1. Pull current state from PlayFab into definition files
playfab stats definition pull --all
playfab leaderboard definition pull --all

# 2. Edit the YAML definition files to your desired state

# 3. Generate a migration from the diff
playfab migrate plan statistics
playfab migrate plan leaderboards

# 4. Review and apply the generated migration
playfab migrate status
playfab migrate up
```
