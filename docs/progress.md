# Progress

**Current phase:** Phase 0 done → **next: Phase 1 (background study, `researcher`)**, then Phase 2 (design proposal, ends in a STOP for team approval).

Time check: Phase 0 finished 2 Dec 2026 ~22:30. Feature freeze Thu 3 Dec 2026 22:00. Presentation Fri 4 Dec 13:00.

## Done
- Phase 0: toolchain checked (.NET SDK 10.0.404, Node v26.14.0, git 2.56, PostgreSQL 18 local on :5432 accepting connections;
  Docker not installed, which is fine since §0 = local). Repo is a clone of killmete/SASD_OGS (was empty).
  Created `.gitignore`, folder skeleton, 8 agent files, `.claude/settings.json`, `CLAUDE.md`, `README.md` (tech stack),
  `docs/ai-usage-log.md`, this file.

## Next
1. Phase 1: `researcher` writes `docs/background-research.md`. Continue straight to Phase 2.
2. Phase 2: `architect` writes `docs/design/**`; `presenter` renders diagrams; commit + push; STOP and ask the team to approve.

## Notes for the next session
- `dotnet-ef` is not installed globally: S0 should add a local tool manifest (`dotnet new tool-manifest` + `dotnet tool install dotnet-ef --version 10.0.15`).
- `psql` is not on PATH: use `"C:\Program Files\PostgreSQL\18\bin\psql.exe"`. The postgres password is not known to the AI; the team puts it in `appsettings.Development.json` / user secrets locally (never commit it).
- No Docker: PlantUML rendering needs another route (e.g. the plantuml.jar with Java, or the public PlantUML server); Testcontainers tests will be skipped.

## Open questions for the team
- (none yet; design questions come at the Phase 2 STOP)
