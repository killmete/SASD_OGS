# Progress

**Current phase:** Phase 2 design proposal done → **⛔ STOP: waiting for the team to approve or change decisions D1–D20 and
answer open questions Q1–Q5** (see `docs/design/decisions.md`). Write no production code until the team answers.

Time check: Phase 2 finished 2 Dec 2026 ~23:30. Feature freeze Thu 3 Dec 2026 22:00. Presentation Fri 4 Dec 13:00.

## Done
- Phase 0: toolchain checked (.NET SDK 10.0.404, Node v26.14.0, git 2.56, PostgreSQL 18.7 local on :5432). Repo is a clone
  of killmete/SASD_OGS. `.gitignore`, folder skeleton, 8 agent files, `.claude/settings.json`, `CLAUDE.md`, `README.md`,
  `docs/ai-usage-log.md`, this file.
- Phase 1: `docs/background-research.md` (Steam vs GOG, 11 references; GOG support pages 403 → some points "unverified").
- Phase 2: `docs/design/*` (12 use cases + 5 next phase, 12 tables, 20 endpoints E01–E20, decisions D1–D20, all
  *Proposed by AI*). Diagrams rendered to `docs/presentation/img/` (fallbacks; the team still exports the C4 from
  playground.structurizr.com and the ERD from dbdiagram.io).

## Next
1. Team answers approve/change per decision (D1–D20) and Q1–Q5.
2. `architect` applies changes; lead sets each Status to *Approved by team (date)* / *Changed by team*; AI log row; design frozen.
3. Phase 3, S0 (skeleton + InitialCreate migration + seed), then S1, S2, checkpoint, S3–S5.

## Notes for the next session
- `dotnet-ef` is not installed globally: S0 should add a local tool manifest (`dotnet new tool-manifest` + `dotnet tool install dotnet-ef --version 10.0.15`).
- `psql` is not on PATH: use `"C:\Program Files\PostgreSQL\18\bin\psql.exe"`. The team gave the local postgres password
  (default dev password). Keep it out of git: put the connection string in user secrets or
  `appsettings.Development.local.json` (git-ignored), and commit only a placeholder.
- No Docker and no Java: PlantUML renders via the public PlantUML server; Mermaid CLI for the rest. Testcontainers tests will be skipped.
- Brief changes after approval: data-engineer price check `> 0` (if D16), new `refund_requests.playtime_minutes` (D7);
  qa-engineer frozen-account refund/deposit test (if D13). Backend must prove `{id}:verb` routes work first thing in S1.

## Open questions for the team
- Q1 Recommendations from chosen interests (proposed) or from genres of owned games?
- Q2 Price > 0 (no free games) OK?
- Q3 Frozen account blocks refunds too (proposed), or allow credit into a frozen account?
- Q4 Rejected refund returns 422 with a saved Rejected row (proposed), or 200 with status "Rejected"?
- Q5 Recommendations with no interests: empty list (proposed) or best sellers?
