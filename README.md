# GameStore — SASD 2026 · Group 4 · Problem B: Online Game Store

ร้านขายเกมออนไลน์ (อ้างอิง Steam, GOG) สำหรับโปรเจกต์วิชา SASD: ลูกค้าเลือกซื้อเกม (จำลองการตัดเงินจากบัญชีธนาคาร),
มี Game List ของเกมที่เป็นเจ้าของ, ขอคืนเงินได้ และค้นหาเกมตามความสนใจ ส่วนผู้ขายเพิ่มเกมเพื่อวางขายได้

> Status: **R1, R2, O1, O2, O3 all built** (slices S0–S5) plus a Web UI (S6); 86 xUnit tests and a 73-request `.http` demo pass.
> Presentation material in `docs/presentation/`. Current state: `docs/progress.md`.

## สรุปสั้น ๆ (Thai summary)
- **Domain Layer** = ASP.NET Core Web API (`src/GameStore.DomainLayer`): Controllers รับ HTTP → Services ถือกฎธุรกิจ → คืน DTO
- **Data Access Layer** = EF Core 10 + Npgsql (`src/GameStore.DataAccessLayer`): `GameStoreDbContext` คือ data access (ไม่มี repository)
- **Database** = PostgreSQL 18 (12 ตาราง), **ธนาคารจำลอง** อยู่ใน DB เดียวกัน (`bank_accounts`, `bank_transactions`)
- **Presentation Layer** = Web UI แบบ static (HTML + CSS + JavaScript, `src/GameStore.PresentationLayer`) เรียกเฉพาะ REST API; เดโมได้ทั้งผ่าน UI และไฟล์ `.http` / Scalar UI
- ยังไม่มี login: เลือก "Demo account" ใน UI แล้ว id จะอยู่ใน URL ของ API (D1)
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
### Quick start (Windows) - one click
1. Install the two prerequisites once (skip what you already have), then open a **new** terminal:
   ```powershell
   winget install Microsoft.DotNet.SDK.10
   winget install PostgreSQL.PostgreSQL.18
   ```
   Remember the password you give the PostgreSQL `postgres` user during its setup.
2. Get the code: `git clone https://github.com/killmete/SASD_OGS` (or download the ZIP from GitHub and extract it).
3. Double-click **`run.cmd`** in the repo folder (or run `.\run.cmd` in a terminal there).
   - The first time it asks for the PostgreSQL password and saves it in the git-ignored
     `src/GameStore.DomainLayer/appsettings.Development.local.json`.
   - It checks .NET 10 and PostgreSQL, builds, creates/updates the database with the seed data, starts the
     **REST API** (http://localhost:5080, Scalar UI at `/scalar`) and the **Web UI** (http://localhost:5090) in two
     windows, and opens the browser.
4. Stop: double-click **`stop.cmd`** (or close the two "GameStore" windows).

| Command | What it does |
|---|---|
| `run.cmd` | Start everything (keeps the data from the last run) |
| `run.cmd -Reset` | Wipe the database back to the seed data, then start (use before every demo / `.http` run) |
| `run.cmd -SetPassword` | Ask for the PostgreSQL password again (wrong password, new PC) |
| `stop.cmd` | Stop the API and UI started from this folder |

### Manual steps (any OS)
Needs: .NET SDK 10, PostgreSQL 18 on `localhost:5432` (Node.js only for the command-line `.http` runner).

1. Create `src/GameStore.DomainLayer/appsettings.Development.local.json` (git-ignored) with your local password:
   ```json
   { "ConnectionStrings": { "GameStore": "Host=localhost;Port=5432;Database=gamestore;Username=postgres;Password=<your password>" } }
   ```
2. `dotnet tool restore` (installs the local `dotnet-ef` tool)
3. `dotnet ef database update --project src/GameStore.DataAccessLayer --startup-project src/GameStore.DomainLayer`
   (creates the `gamestore` database, all tables and the seed data)
4. `dotnet run --project src/GameStore.DomainLayer` → API on http://localhost:5080, Scalar UI at http://localhost:5080/scalar
5. In a second terminal: `dotnet run --project src/GameStore.PresentationLayer` → Web UI on http://localhost:5090
6. Demo with the `.http` file instead: open `src/GameStore.DomainLayer/GameStore.DomainLayer.http` in Visual Studio and
   send the requests in order, or run them all: `npx httpyac send src/GameStore.DomainLayer/GameStore.DomainLayer.http --all`
   (needs a freshly reset database).
7. Tests: `dotnet test`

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
| `src/GameStore.PresentationLayer` | Presentation | Web UI: static HTML + CSS + JavaScript (no build step) served on :5090; calls only the REST API |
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
