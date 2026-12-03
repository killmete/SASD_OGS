# Progress

**Current phase:** Phase 4 done + S6 Web UI and one-click run scripts (3 Dec 2026). Only team tasks left (see bottom). Feature freeze 3 Dec 22:00.

Time check: S2 finished 3 Dec 2026 ~01:35. Feature freeze Thu 3 Dec 2026 22:00. Presentation Fri 4 Dec 13:00.

## Done
- Phase 0–2: setup, background research, design (D1–D20 **Approved by team, 3 Dec 2026**).
- S0: solution, DAL (12 tables, `InitialCreate` migration + seed), API skeleton (ProblemDetails, OpenAPI + Scalar on
  http://localhost:5080), simulated bank, test project, `.http`. Lead added `nuget.config`, `.config/dotnet-tools.json`, `global.json`.
- S1: E01–E04, E07, E08, E19, E20 (browse, buy all-or-nothing, order history, bank demo).
- S2: E09, E10 (Game List, play) + `Services/RefundRule.cs` (pure rule, already used for `isRefundable`).
- Tests 46/46; httpyac 29/29 on a fresh DB; reviewer APPROVE for S0, S1, S2. `docs/code-walkthrough.md` covers S0–S2.

## Next
1. S3 Seller: E13–E18 (UC-11/12/13). PurchaseService is 204 lines: if S3 touches it, move `GetOrdersAsync` to an OrderHistoryService.
2. S4: E05, E06 (interests, recommendations).
3. S5: E11, E12 (refund). Refund must guard against a concurrent play (lock the row or conditional delete).
4. Phase 4: slides, Q&A prep, demo script.

## Notes for the next session
- Local DB password is in the git-ignored `src/GameStore.DomainLayer/appsettings.Development.local.json` (never commit it).
- Reset the demo DB: `dotnet ef database drop --force` then `dotnet ef database update` (both with `--project src/GameStore.DataAccessLayer --startup-project src/GameStore.DomainLayer`).
- Tests use a separate DB `gamestore_test` (dropped + migrated once per run). DB tests are in one `[Collection("Database")]`.
- Subagents must stop any API they start (port 5080), or `bin/` is locked for every build.
- `psql`: `"C:\Program Files\PostgreSQL\18\bin\psql.exe"`. No Docker, no Java.

## Open questions for the team (batched at the S2 checkpoint)
- T1 Deposit (E20) has no upper limit: a huge amount overflows numeric(12,2) → 500. Proposal: 400 above 1,000,000.00.
- T2 rest-api.md clarifications (code already does this): E07 `Location` = the orders list; validation order 400 → 404 → 422 not on sale → 409 → 422 bank; extra 400 texts on E02/E10/E20 (page ≥ 1, no negative prices, minutes 1–1440, ≤ 2 decimals); search treats `%` `_` literally.
- T3 rest-api.md example values don't match the seed, and its header still says "waiting for approval" → architect fixes.
- T4 UC-02 4.4a: in a double-click with a balance that covers only one copy, the second request may get 422 (insufficient funds) instead of 409. Money is still safe. Add one sentence to the use case?

## Status 3 Dec 2026 ~07:30
All slices S0–S5 committed (R1, R2, O1, O2, O3 done). Phase 4 done: slides.pdf (21 pages), code-walkthrough, qa-prep (46 Q),
demo-script, README, AI log summary. 82 tests, 71-request `.http` run, fresh clone verified.

## Status 3 Dec 2026 (afternoon): S6 Web UI + run scripts
- Static Web UI `src/GameStore.PresentationLayer` (:5090, HTML/CSS/JS, calls only the REST API; CORS from `Cors:AllowedOrigins`).
  Screen flow: `src/GameStore.PresentationLayer/SCREEN-FLOW.md`; screen → endpoint table: `docs/design/rest-api.md` §2.1.
- One click: `run.cmd` (checks .NET 10 + PostgreSQL, asks the password once, builds, migrates, starts API + UI), `run.cmd -Reset`, `stop.cmd`.
- Checked in the browser: buy, insufficient funds 422, deposit, play, refund, seller add/publish/sales, recommendations.
- Decision **D23 (Web UI) approved by the team, 3 Dec 2026**.
- Slides: ERD uses the team's `img/dbdiagram.png`; `img/Containers.png` was exported before the UI existed → re-export it
  from the updated `docs/design/c4-container.dsl`, swap it in, re-export the PDF.

## Left for the team (humans)
0. Re-export the C4 (see above). Before the demo: `run.cmd -Reset` (the dev DB has test data).
(T1–T5 and the doc changes were approved 3 Dec 2026 and applied: D21, D22; 86 tests, 73-request `.http` run.)
1. Export the C4 from playground.structurizr.com (`docs/design/c4-container.dsl`) and the ERD from dbdiagram.io
   (`docs/design/erd.dbml`) into `docs/presentation/img/`, swap them into slides.md, re-export the PDF.
2. Fill every *Team check* cell in `docs/ai-usage-log.md`.
3. Rehearse with `docs/demo-script.md`; use `quiz me` to practise.
