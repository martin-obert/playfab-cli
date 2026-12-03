# playfab leaderboard

Manage leaderboard rankings, definitions and entries on a PlayFab title.

## Exit codes

| Code | Meaning |
|------|---------|
| 0 | Success |
| 1 | Failure (API error, auth error, collateral guard blocked) |
| 3 | Partial failure (batch command succeeded for some items, failed for others) |

All status and progress text goes to stderr. stdout carries only JSON or table output, so `playfab leaderboard ... | jq .` works.

## Commands

### `playfab leaderboard get`

Read a leaderboard's ranked entries from PlayFab. Unlike `stats get`, this returns the real ranking (not scoped to synthetic players) — it reads the same data Game Manager shows.

**Options:**

| Option | Type | Default | Description |
|--------|------|---------|-------------|
| `--name` | string | *(required)* | Name of the leaderboard |
| `--page-size` | uint | 100 | Maximum number of ranked entries to return |
| `--starting-position` | uint | 0 | Zero-based rank to start reading from |
| `--version` | uint | *(current)* | Leaderboard version to read (omit for current/live) |

**Examples:**

```bash
# Read the top 10 entries
playfab leaderboard get --name TopScores --page-size 10 -o Table
```

Example output:

```
┌──────┬──────────────────┬────────────────┬───────┐
│ Rank │ Entity ID        │ Display Name   │ Score │
├──────┼──────────────────┼────────────────┼───────┤
│ 0    │ A1B2C3D4E5F6G7H8 │ BraveFalcon42  │ 4250  │
│ 1    │ I9J0K1L2M3N4O5P6 │ SwiftEagle17   │ 3800  │
│ 2    │ Q7R8S9T0U1V2W3X4 │ QuietWolf88    │ 2100  │
└──────┴──────────────────┴────────────────┴───────┘
```

```bash
# Paginate: read entries 50-99
playfab leaderboard get --name TopScores --starting-position 50 --page-size 50

# Read a previous version
playfab leaderboard get --name TopScores --version 2
```

---

### `playfab leaderboard clear`

Remove specific player entries from a leaderboard. For **linked leaderboards** (columns linked to statistics), the command auto-detects the linked statistics and clears the player's statistics via the `DeleteStatistics` API — PlayFab automatically removes the corresponding leaderboard entries. For **non-linked leaderboards**, it calls `DeleteLeaderboardEntries` directly.

**Collateral guard:** When a linked statistic is also linked to *other* leaderboards, the command refuses without `--force` and names the affected leaderboards. This prevents accidentally removing a player from leaderboards you didn't intend to touch.

This command does **not** reset or delete the leaderboard or statistic definitions — it only removes the specified player's entries.

**Options:**

| Option | Type | Description |
|--------|------|-------------|
| `--name` | string | *(required)* Name of the leaderboard |
| `--player-id` | string[] | *(required, repeatable)* Player entity ID(s) to remove |
| `--force` | flag | Proceed even when clearing would affect other leaderboards |

**Exit codes:** 0 if all players cleared, 1 if none cleared (or collateral guard blocked), 3 if some but not all cleared.

**Examples:**

### `playfab leaderboard definition show`

Display a leaderboard's definition from PlayFab: entity type, version, size limit, reset interval, columns, sort directions, and linked statistics.

**Options:**

| Option | Type | Description |
|--------|------|-------------|
| `--name` | string | *(required)* Name of the leaderboard to display |

**Examples:**

```bash
playfab leaderboard definition show --name TopScores -o Table
```

Example output:

```
Name:                    TopScores
Entity Type:             title_player_account
Version:                 2
Size Limit:              1000
Reset Interval:          Month
Max Queryable Versions:  3
Created:                 2026-10-28 12:10:00
Last Reset:              2026-12-01 00:00:00

Columns:
┌───────┬────────────┬───────────────────┬──────────────────────────┐
│ Name  │ Sort Dir   │ Linked Statistic  │ Linked Statistic Column  │
├───────┼────────────┼───────────────────┼──────────────────────────┤
│ Score │ Descending │ PlayerScore       │ Value                    │
│ Rank  │ Ascending  │                   │                          │
└───────┴────────────┴───────────────────┴──────────────────────────┘
```

---

### `playfab leaderboard definition pull`

Fetch leaderboard definitions from PlayFab and save them as YAML files in the leaderboards directory.

**Options:**

| Option | Type | Description |
|--------|------|-------------|
| `--name` | string | Pull a single leaderboard by name |
| `--all` | flag | Pull all leaderboard definitions from PlayFab |

Requires either `--name` or `--all`. Overwrites existing files (pull is always a fresh snapshot).

**Examples:**

```bash
# Pull a single leaderboard
playfab leaderboard definition pull --name TopScores

# Pull all leaderboards
playfab leaderboard definition pull --all
```

This writes files to `leaderboards/` (or the configured `--leaderboards-dir`). See [Definition Files](../definition-files.md) for the YAML format.

---

### `playfab leaderboard nuke`

Delete **every** leaderboard definition on the title. Irreversible.

Automatically unlinks from any statistics before deleting. Continues past individual failures and reports a final count. Order-independent with `stats nuke` — either can run first.

**Exit codes:** 0 if all deleted, 1 if none deleted, 3 if some but not all deleted.

> **Warning:** This deletes all leaderboards on the title, not just ones created by this tool. All ranking data is lost permanently.

**Examples:**

```bash
playfab leaderboard nuke
```
