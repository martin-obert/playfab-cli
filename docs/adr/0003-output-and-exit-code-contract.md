# ADR-0003: Output and Exit Code Contract

**Status:** Accepted  
**Date:** 2026-12-04  
**Context:** Commands mix status text into stdout, breaking `jq` pipelines; failures exit 0; no contract exists for scripts to rely on

## Problem

1. **Broken JSON piping.** `clear` prints status lines before and after its JSON output. `PlayFabRetry` prints rate-limit warnings to stdout. Any `playfab ... | jq .` fails when these appear.

2. **Silent failures.** API errors and auth failures exit 0. Scripts cannot distinguish success from failure without parsing stderr text.

3. **No partial-failure signal.** Batch commands (`clear`, `nuke`) that succeed for some items and fail for others exit 0, indistinguishable from full success.

4. **Inconsistent error presentation.** Some errors surface as raw exception stack traces (auth failures via `RequireEntityCredentialsAsync`), others as `Console.Error.WriteLine` messages, and some are swallowed entirely.

## Decision

### Exit codes

| Code | Meaning | When |
|------|---------|------|
| 0 | Success | All operations completed successfully |
| 1 | Failure | Nothing succeeded, or a non-batch command failed |
| 3 | Partial failure | A batch command succeeded for some items but not all |

Parse errors retain System.CommandLine's own exit code. Code 2 is reserved (POSIX convention for misuse of shell builtins).

### Stream contract

- **stdout** carries only the command's result: JSON (default) or a Spectre.Console table. Nothing else.
- **stderr** carries progress, warnings, status lines, and error messages.

### Error model

- `PlayFabCallException` wraps every PlayFab API error with the error code, operation name, and target name.
- `PlayFabErrorMessages` maps known error codes to actionable, user-facing messages.
- `CommandRunner.RunAsync` is the single catch site: it catches `PlayFabCallException`, `InvalidOperationException`, `OperationCanceledException`, and unexpected exceptions, writes one line to stderr, and returns the appropriate exit code.

### Adoption

The leaderboard command group is the first adopter. Other groups (`stats`, `migrate`, `players`, `codegen`, `config`) adopt `CommandRunner` in a follow-up mechanical PR within the same release.

## Consequences

- Scripts can rely on exit codes: `playfab leaderboard clear ... && echo ok` works.
- JSON piping works: `playfab leaderboard get --name X | jq .rankings` succeeds.
- `--force` on `clear` is a behaviour change — existing scripts that clear linked leaderboards without `--force` will now exit 1 if collateral impact is detected.
- Batch commands returning exit 3 is a new signal that callers may want to handle.
