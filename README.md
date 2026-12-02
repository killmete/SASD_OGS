# GameStore — SASD 2026 · Group 4 · Problem B: Online Game Store

ร้านขายเกมออนไลน์ (อ้างอิง Steam, GOG) สำหรับโปรเจกต์วิชา SASD: ลูกค้าเลือกซื้อเกม (จำลองการตัดเงินจากบัญชีธนาคาร),
มี Game List ของเกมที่เป็นเจ้าของ, ขอคืนเงินได้ และค้นหาเกมตามความสนใจ ส่วนผู้ขายเพิ่มเกมเพื่อวางขายได้

> Status: **R1, R2, O1, O2, O3 all built** (slices S0–S5), 82 xUnit tests and a 71-request `.http` demo pass.
> Presentation material in `docs/presentation/`. Current state: `docs/progress.md`.

## สรุปสั้น ๆ (Thai summary)
- **Domain Layer** = ASP.NET Core Web API (`src/GameStore.DomainLayer`): Controllers รับ HTTP → Services ถือกฎธุรกิจ → คืน DTO
- **Data Access Layer** = EF Core 10 + Npgsql (`src/GameStore.DataAccessLayer`): `GameStoreDbContext` คือ data access (ไม่มี repository)
- **Database** = PostgreSQL 18 (12 ตาราง), **ธนาคารจำลอง** อยู่ใน DB เดียวกัน (`bank_accounts`, `bank_transactions`)
- ไม่มี UI ในเฟสนี้: เดโมผ่านไฟล์ `.http` (หรือ Scalar UI) และยังไม่มี login (ส่ง id ใน URL, D1)
- การซื้อและการคืนเงินทำใน transaction เดียว (all-or-nothing), กฎคืนเงินแบบ Steam: ซื้อไม่เกิน 14 วัน **และ** เล่นไม่ถึง 120 นาที

## Group members
| Name | Student ID |
|---|---|
| นายกฤชตฤณ บุญสู่ | 67102010157 |
| นายอานัส มีสัตย์ | 67102010180 |
| นายโกวิทย์ เพชรนิล | 67102010509 |
| นายธนภูมิ ด้วงมาก | 67102010515 |
| นายพณพัฒน์ เขื่อนข่ายแก้ว | 67102010522 |

## Tech stack
Versions checked on NuGet / npm on 2 Dec 2026. We target the .NET 10 (LTS) line, so we pin the latest **10.x** packages,
not the newer 11.x ones.

| Part | Package / tool | Version |
|---|---|---|
| Runtime / SDK | .NET SDK | 10.0.404 |
| Domain Layer | ASP.NET Core Web API (controllers) | net10.0 |
| OpenAPI | Microsoft.AspNetCore.OpenApi | 10.0.15 |
| API UI (Development) | Scalar.AspNetCore | 3.4.1 |
| Data Access Layer | Npgsql.EntityFrameworkCore.PostgreSQL (EF Core 10) | 10.0.4 |
| Migrations | Microsoft.EntityFrameworkCore.Design · dotnet-ef (local tool) | 10.0.15 · 10.0.15 |
| Database | PostgreSQL (local install, no Docker) | 18 |
| Tests | xunit.v3 · xunit.runner.visualstudio · Microsoft.NET.Test.Sdk | 4.0.3 · 4.0.1 · 18.12.0 |
| API tests | Microsoft.AspNetCore.Mvc.Testing (against a local `gamestore_test` DB; Testcontainers not used, no Docker) | 10.0.15 |
| `.http` runner (CLI) | httpyac | 6.16.7 |
| Slides | @marp-team/marp-cli | 4.5.1 |
| Diagrams | @mermaid-js/mermaid-cli | 12.2.0 |

## How to run
Needs: .NET SDK 10, Node.js (for the `.http` runner), PostgreSQL 18 installed locally on `localhost:5432`.

1. Create `src/GameStore.DomainLayer/appsettings.Development.local.json` (git-ignored) with your local password:
   ```json
   { "ConnectionStrings": { "GameStore": "Host=localhost;Port=5432;Database=gamestore;Username=postgres;Password=<your password>" } }
   ```
2. `dotnet tool restore` (installs the local `dotnet-ef` tool)
3. `dotnet ef database update --project src/GameStore.DataAccessLayer --startup-project src/GameStore.DomainLayer`
   (creates the `gamestore` database, all tables and the seed data)
4. `dotnet run --project src/GameStore.DomainLayer` (uses the Development profile) → API on http://localhost:5080, Scalar UI at http://localhost:5080/scalar
5. Demo: open `src/GameStore.DomainLayer/GameStore.DomainLayer.http` in Visual Studio and send the requests in order,
   or run them all: `npx httpyac send src/GameStore.DomainLayer/GameStore.DomainLayer.http --all`
6. Tests: `dotnet test`

## Demo data (seed)
| Who | Id | Bank account | Balance (THB) | Notes |
|---|---|---|---|---|
| Customer Somchai | 1 | `123-4-56789-0` | 20,000.00 | well funded; owns game 1 (bought 10 Nov 2026 → too late to refund); interests Strategy, Puzzle |
| Customer Malee | 2 | `234-5-67890-1` | 50.00 | low balance → first purchase fails, deposit, then buy; interests Action, RPG |
| Customer Preecha | 3 | `345-6-78901-2` | 5,000.00 | **frozen** account → purchase / deposit return 422 |
| Seller Moonlit Pixel Studio | 1 | — | — | games 1–9 |
| Seller Copper Kettle Games | 2 | — | — | games 10–18 (17 Unlisted, 18 Draft) |

Genres 1–8: Action, RPG, Strategy, Puzzle, Simulation, Adventure, Racing, Horror (ids entered manually, D8).
Reset the demo DB: `dotnet ef database drop --force` then step 3 above (same `--project`/`--startup-project`), then restart the API.

## Layer map
| Folder | Layer | Responsibility |
|---|---|---|
| `src/GameStore.DomainLayer/Controllers` | Domain (REST API) | HTTP only: read request → call one service → return DTO |
| `src/GameStore.DomainLayer/Services` | Domain | Business rules: purchase, game list, refund (+ `RefundRule`), search, interests/recommendations, seller |
| `src/GameStore.DomainLayer/Bank` | Domain | Simulated bank: `IBankService` + `SimulatedBankService` |
| `src/GameStore.DomainLayer/Dtos`, `Errors` | Domain | Request/response records; `ApiException` → ProblemDetails |
| `src/GameStore.DataAccessLayer` | Data Access | Entities (one per table), `GameStoreDbContext`, `SeedData`, migrations |
| `tests/GameStore.Tests` | Tests | xUnit: pure rule tests + API tests via `WebApplicationFactory` |

## Documentation
- Design (approved by the team): `docs/design/` (use cases, C4, ERD, data dictionary, state diagrams, REST API, decisions)
- Understanding pack: `docs/code-walkthrough.md`, `docs/qa-prep.md`, `docs/demo-script.md`
- Slides: `docs/presentation/slides.pdf` · AI usage: `docs/ai-usage-log.md`
