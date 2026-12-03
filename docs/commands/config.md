# playfab config

Manage PlayFab CLI credentials and configuration. Credentials and default directory paths are stored in `~/.playfab/config.json`.

## Commands

### `playfab config set`

Save PlayFab credentials and default directory paths to the config file.

**Options:**

| Option | Type | Description |
|--------|------|-------------|
| `--title-id` | string | PlayFab Title ID to store |
| `--secret-key` | string | PlayFab Developer Secret Key to store |
| `--migrations-dir` | string | Default migrations directory path |
| `--statistics-dir` | string | Default statistic definitions directory path |
| `--leaderboards-dir` | string | Default leaderboard definitions directory path |

All options are optional — only the provided values are written.

**Examples:**

```bash
# Save both credentials at once
playfab config set --title-id ABCD1 --secret-key X7K9M2P4Q8R1T6W3Y5

# Update just the title ID
playfab config set --title-id EFGH2

# Set default directory paths for a monorepo layout
playfab config set --migrations-dir infra/playfab/migrations \
                   --statistics-dir infra/playfab/statistics \
                   --leaderboards-dir infra/playfab/leaderboards
```

---

### `playfab config show`

Display the resolved configuration from all sources (CLI flags, environment variables, config file) with secrets masked.

**Examples:**

```bash
# Show resolved config in table format
playfab config show -o Table
```

Example output:

```
┌──────────────────┬──────────────────┬────────┐
│ Setting          │ Value            │ Source │
├──────────────────┼──────────────────┼────────┤
│ Title ID         │ ABCD1            │ Config │
│ Secret Key       │ X7K9****T6W3Y5   │ Config │
│ Migrations Dir   │ migrations       │ Default│
│ Statistics Dir   │ statistics       │ Default│
│ Leaderboards Dir │ leaderboards     │ Default│
└──────────────────┴──────────────────┴────────┘
```

```bash
# Show as JSON
playfab config show
```

## Configuration Resolution Order

When running any command, credentials and paths are resolved in this order (first wins):

1. **CLI flags** — `--title-id ABCD1`
2. **Environment variables** — `PLAYFAB_TITLE_ID`, `PLAYFAB_SECRET_KEY`
3. **Config file** — `~/.playfab/config.json`

This means you can store defaults in the config file and override per-invocation with flags or environment variables — useful for CI/CD pipelines:

```bash
# CI pipeline example: credentials from env vars, directory from flag
export PLAYFAB_TITLE_ID=PROD1
export PLAYFAB_SECRET_KEY=$PLAYFAB_SECRET
playfab migrate up --migrations-dir deploy/migrations
```
