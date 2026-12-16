# Pennino hand-off

Plan: `docs/plans/2026-12-16-pennino-p1-local.md`. Decisions: `docs/decisions-2026-12-16-night.md`.
Spec (German): `C:\SourceCode\docs\superpowers\specs\2026-12-16-pennino-design.md`.

## State

| Task | State | Commit | Notes |
|---|---|---|---|
| 1 Skeleton + Distill copy | done | 12ca707 | One commit with Task 2: a Task-1-only state was never built or tested on its own, so it was not split. Copied files: `docs/distill-divergences.md`. Start gates: loopback binding, DB name `pennino*`. |
| 2 Persistence + session | done | 12ca707 | Migration `Initial` (owner_account, owner_session). 96 tests green (`dotnet test`, 3 s). Smoke run: listens on `http://127.0.0.1:5090` only, `--urls http://0.0.0.0:5090` refused, `localhost` → 308 to `127.0.0.1:5090`, POST without header 403. |
| 3 Document pipeline | open | | |
| 4 Preview converter | open | | |
| 5 Orders, drafts, release | open | | |
| 6 LLM | open | | |
| 7 UI | open | | |
| 8 E2E + scripts | open | | |
| 9 Extras | open | | |

## Open issues

- **No sign-in brake.** Distill's persistent throttle (auth_throttle, sign-in log) was not copied. A wrong password is only
  answered 401. This is acceptable while the API binds to loopback only, but it needs a brake before any server deployment.
- **No session sweep.** Ended `owner_session` rows are never deleted (Distill has `OwnerSessionSweeper`). They are harmless
  in local use.
- **`appsettings.Development.json` holds the connection string.** Without `ASPNETCORE_ENVIRONMENT=Development` the API
  refuses to start ("connection string is empty"). The start script of Task 8 must set the environment or pass
  `--ConnectionStrings:Default=...`. The same holds for `dotnet ef`: from `Klacks.Pennino.Api` run
  `ASPNETCORE_ENVIRONMENT=Development dotnet ef migrations add <Name> --no-build --output-dir Infrastructure/Persistence/Migrations`
  (after a `dotnet build`).
- **`dotnet-ef` 10.0.5 is older than the runtime 10.0.15.** It only warns, and the migration was generated fine.
- The smoke run created the local dev database `pennino` (empty owner, migrated). Tests use only `pennino_test`.
