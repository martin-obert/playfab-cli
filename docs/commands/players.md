# playfab players

Manage synthetic test player accounts. Creates and tracks throwaway player accounts for testing statistics, leaderboards, and other player-scoped features without polluting real player data.

Tracked players are stored locally in `~/.playfab/synthetic-players-{TITLEID}.json`. Only accounts created by this tool can be deleted by it — there's no risk of accidentally deleting real players.

## Commands

### `playfab players create`

Create one or more synthetic test player accounts with randomly generated display names.

**Options:**

| Option | Type | Default | Description |
|--------|------|---------|-------------|
| `--count` | int | 1 | Number of accounts to create (max 100) |

Each player gets a display name set via both the Classic API and the Entity Profile API (leaderboards and Progression APIs read the Entity Profile name).

**Examples:**

```bash
# Create a single test player
playfab players create

# Create 10 test players
playfab players create --count 10
```

---

### `playfab players delete`

Delete previously created synthetic accounts. Only tracked accounts (created by this tool) can be deleted. Requires either `--all` or `--player-id`.

**Options:**

| Option | Type | Description |
|--------|------|-------------|
| `--all` | flag | Delete all tracked synthetic accounts for this title |
| `--player-id` | string | Delete a specific tracked account by PlayFab ID |

**Examples:**

```bash
# Delete a specific player
playfab players delete --player-id A1B2C3D4E5F6G7H8

# Delete all tracked synthetic players for the current title
playfab players delete --all
```

---

### `playfab players list`

List all synthetic accounts tracked locally for the current title.

**Examples:**

```bash
# List as table
playfab players list -o Table
```

Example output:

```
┌──────────────────┬─────────────────┬─────────────────────┐
│ PlayFab ID       │ Display Name    │ Created At          │
├──────────────────┼─────────────────┼─────────────────────┤
│ A1B2C3D4E5F6G7H8 │ BraveFalcon42   │ 2026-12-01 10:30:00 │
│ I9J0K1L2M3N4O5P6 │ SwiftEagle17   │ 2026-12-01 10:30:01 │
│ Q7R8S9T0U1V2W3X4 │ QuietWolf88    │ 2026-12-01 10:30:02 │
└──────────────────┴─────────────────┴─────────────────────┘
```

```bash
# List as JSON
playfab players list
```

## Typical Workflow

```bash
# 1. Create some test players
playfab players create --count 5

# 2. Use them for seeding statistics
playfab stats seed --statistic PlayerScore --column Value:100-5000 --all

# 3. Verify the data
playfab stats get --statistic PlayerScore --all

# 4. Clean up when done
playfab players delete --all
```
