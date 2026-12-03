# CLAUDE.md — GameStore (SASD 2026, Group 4, Problem B: Online Game Store)

GameStore is a student course project: an online game store (references: Steam, GOG). Customers browse and buy games
(payment simulates a debit from a bank account), own a Game List, can refund (Steam-style: ≤ 14 days and < 120 min
played), and get recommendations by interest. Sellers add and publish games. Stack: ASP.NET Core Web API (.NET 10) as the
Domain Layer, EF Core 10 + Npgsql as the Data Access Layer, PostgreSQL 18 (local install). Presentation Layer: a static web UI
(`src/GameStore.PresentationLayer`, :5090) that calls only the REST API; the `.http` file is the second demo client.
The full brief is in `PROMPT.md`; current state is in `docs/progress.md`.

## AI rules (course, fixed)
1. The team owns the design. AI proposes, the team decides. Design docs change only with the team's approval.
2. Every team member must be able to explain and edit every part of the code. Keep it simple.
3. All AI use is disclosed in `docs/ai-usage-log.md` (one row per phase and slice; humans fill "Team check").

## Simplicity rules
- Classic layered architecture. No clean/onion, MediatR, AutoMapper, generic repositories, CQRS, event sourcing, queues.
- `DbContext` IS the data access layer: no repository classes.
- Plain explicit C#: clear names, small methods, manual DTO mapping, no clever LINQ chains or reflection.
- Every `.cs` file starts with a one-line comment (purpose + layer). Every public method has a one-line `///` summary.
  Non-obvious lines get a short "why" comment. Code comments in English; Thai explanations go in `docs/code-walkthrough.md`.
- Target < ~2,000 lines of hand-written C# (excluding migrations). Files over ~200 lines should be split.
- Use only packages/APIs verified to exist (NuGet/npm, then build). Never invent methods, packages, config keys or versions.

## Layer map and rules
| Folder | Layer | Responsibility |
|---|---|---|
| `src/GameStore.PresentationLayer` | Presentation | Static web UI (HTML/CSS/JS in `wwwroot`), calls only the REST API |
| `src/GameStore.DomainLayer/Controllers` | Domain (REST API) | HTTP only: read request → call one service → return DTO |
| `src/GameStore.DomainLayer/Services` | Domain | Business rules (purchase, game list, refund, search, seller) |
| `src/GameStore.DomainLayer/Bank` | Domain | Simulated bank: `IBankService` + `SimulatedBankService` |
| `src/GameStore.DomainLayer/Dtos` | Domain | Request/response records |
| `src/GameStore.DomainLayer/Errors` | Domain | `ApiException` (status + message) and the one handler that turns it into ProblemDetails |
| `src/GameStore.DataAccessLayer/Entities` | Data Access | One class per table |
| `src/GameStore.DataAccessLayer/GameStoreDbContext.cs` | Data Access | Mappings, constraints, seed data |
| `tests/GameStore.Tests` | Tests | xUnit business-rule tests |

- DomainLayer → DataAccessLayer, never the reverse.
- Controllers never use `DbContext`; services do.
- Controllers return DTOs, never entities.
- The Presentation Layer talks only to the REST API (CORS origins in `Cors:AllowedOrigins`); it references no other project.

## Ownership (who writes what)
| Agent | Writes only to |
|---|---|
| researcher | `docs/background-research.md` |
| architect | `docs/design/**` (not the Status field in decisions.md) |
| data-engineer | `src/GameStore.DataAccessLayer/**`, `docker-compose.yml`, `.env.example` |
| backend-engineer | `src/GameStore.DomainLayer/**` except the `.http` file |
| qa-engineer | `tests/**`, `src/GameStore.DomainLayer/GameStore.DomainLayer.http` |
| frontend-engineer | `src/GameStore.PresentationLayer/**` |
| reviewer | nothing (read-only) |
| presenter | `docs/presentation/**`, `docs/code-walkthrough.md`, `docs/qa-prep.md`, `docs/demo-script.md` |
| lead (main session) | `CLAUDE.md`, `README.md`, `run.ps1`/`run.cmd`/`stop.ps1`/`stop.cmd`, `GameStore.sln`, `.claude/**`, `docs/progress.md`, `docs/ai-usage-log.md`, Status in decisions.md |

Only the lead runs `git commit` / `git push`. If you need a change outside your files, say so in your final reply.

## Commands (PowerShell or bash, from the repo root)
- Database: local PostgreSQL 18 on `localhost:5432` (no Docker). Real connection string (`ConnectionStrings:GameStore`) in the
  git-ignored `src/GameStore.DomainLayer/appsettings.Development.local.json`; the committed `appsettings.Development.json` has a placeholder.
- API port: `http://localhost:5080`. Never leave an API process running after a check: it locks `bin/` for every build.
- dotnet-ef: `dotnet tool restore` (local tool manifest `.config/dotnet-tools.json`).
- Add migration: `dotnet ef migrations add <Name> --project src/GameStore.DataAccessLayer --startup-project src/GameStore.DomainLayer`
- Apply migrations: `dotnet ef database update --project src/GameStore.DataAccessLayer --startup-project src/GameStore.DomainLayer`
- Pending model changes: `dotnet ef migrations has-pending-model-changes --project src/GameStore.DataAccessLayer --startup-project src/GameStore.DomainLayer`
- One click: `run.cmd` (`-Reset` wipes the DB to the seed), `stop.cmd`.
- Run API: `dotnet run --project src/GameStore.DomainLayer` (Scalar UI at `/scalar` in Development); UI: `dotnet run --project src/GameStore.PresentationLayer` (:5090)
- Tests: `dotnet test`
- Demo script: `npx httpyac send src/GameStore.DomainLayer/GameStore.DomainLayer.http --all`

## Conventions
- Tables/columns snake_case exactly as in `docs/design/erd.dbml`. Enums stored as documented integer codes.
- Money: `decimal` → `numeric(12,2)` (not `money`), currency THB. Time: `timestamptz` UTC; "now" via `TimeProvider`.
- Routes: resource URLs plus `:verb` for non-CRUD actions (e.g. `game-list/{gameId}:refund`).
- Errors: ProblemDetails. 400 invalid input, 404 not found, 409 conflict, 422 business rule failed.
- Commits: Conventional Commits with the slice ID, e.g. `feat(S1): buy games`.
- Docs/slides in Thai with English technical terms.

## Definition of Done (every slice)
- The slice's use cases work exactly as in `docs/design/`, shown by tests and the `.http` run.
- `dotnet build` has no warnings in our projects; `dotnet test` passes; migrations apply to a fresh DB.
- Reviewer verdict is APPROVE (incl. explainability and hallucination checks).
- `rest-api.md` matches the code; `docs/code-walkthrough.md` has the slice's section; AI log has the slice's row.
