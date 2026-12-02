# GameStore — SASD 2026 · Group 4 · Problem B: Online Game Store

ร้านขายเกมออนไลน์ (อ้างอิง Steam, GOG) สำหรับโปรเจกต์วิชา SASD: ลูกค้าเลือกซื้อเกม (จำลองการตัดเงินจากบัญชีธนาคาร),
มี Game List ของเกมที่เป็นเจ้าของ, ขอคืนเงินได้ และค้นหาเกมตามความสนใจ ส่วนผู้ขายเพิ่มเกมเพื่อวางขายได้

> Status: **Phase 0 — project setup.** See `docs/progress.md`.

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
| API tests (if Docker is available) | Microsoft.AspNetCore.Mvc.Testing · Testcontainers.PostgreSql | 10.0.15 · 4.17.0 |
| `.http` runner (CLI) | httpyac | 6.16.7 |
| Slides | @marp-team/marp-cli | 4.5.1 |
| Diagrams | @mermaid-js/mermaid-cli | 12.2.0 |

## How to run
_Filled in during slice S0._

## Repository layout
See `CLAUDE.md` (layer map) and `PROMPT.md` §3.
