# Code Walkthrough: GameStore (SASD 2026, Group 4, Problem B)

เอกสารนี้อธิบายโค้ด **เท่าที่มีอยู่จริงตอนนี้ (slice S0 ถึง S4)** เพื่อให้สมาชิกทุกคนอธิบายและแก้ไขได้ (AI rule ข้อ 2).
ทุกเลขบรรทัด (`ไฟล์:บรรทัด`) ตรวจจากโค้ดจริงอีกครั้งหลังย้าย `GetOrdersAsync` ออกจาก `PurchaseService` (ตอนนี้ `PurchaseService.cs` เหลือ 180 บรรทัด)
แต่ **โค้ดของ S3-S4 ยังไม่ commit** ถ้าเลขบรรทัดเลื่อน ให้ค้นด้วยชื่อ method ที่ระบุไว้แทน

| Slice | สถานะ | ขอบเขต |
|---|---|---|
| S0 | commit แล้ว (`3d475d6`) | โครง solution, schema + seed migration, ธนาคารจำลอง, test project |
| S1 | commit แล้ว (`82beac1`) | UC-01 Browse, UC-06 (ส่วนดูข้อมูลลูกค้า), UC-02 Buy games, UC-07 ประวัติ, E19/E20 bank demo |
| S2 | commit แล้ว (`82beac1`) | UC-03 Game List, UC-04 Play, `RefundRule` |
| S3 | เขียนแล้ว ยังไม่ commit | Seller: UC-11 เพิ่มเกม, UC-12 แก้/publish/unlist, UC-13 ยอดขาย (E13-E18) + `OrderHistoryService` ที่แยกออกจาก `PurchaseService` (หัวข้อ 2.9, 3.4) |
| S4 | เขียนแล้ว ยังไม่ commit | UC-06 ส่วนที่เหลือ: ตั้ง interests (E05) และ recommended games (E06) (หัวข้อ 2.10, 3.5). **ยังไม่มีเทสต์และยังไม่มี request ใน `.http`** |
| S5 | ยังไม่ทำ | UC-05 Refund |

---

## 1. Layer map

ระบบเป็น classic layered architecture: Controller เรียก Service, Service ใช้ `DbContext`, `DbContext` คุยกับ PostgreSQL.
ไม่มี repository, MediatR, AutoMapper (กฎ Simplicity ใน `CLAUDE.md`). `DomainLayer` อ้างถึง `DataAccessLayer` ได้ แต่ห้ามกลับกัน.

| Folder / ไฟล์ | Layer | หน้าที่ |
|---|---|---|
| `src/GameStore.DomainLayer/Program.cs` | Domain (startup) | ลงทะเบียน service, DbContext, error handler, OpenAPI |
| `src/GameStore.DomainLayer/Controllers` | Domain (REST API) | HTTP เท่านั้น: รับ request, เรียก service ตัวเดียว, คืน DTO |
| `src/GameStore.DomainLayer/Services` | Domain | กฎธุรกิจ (ซื้อ, Game List, ค้นหา, refund rule, bank demo) |
| `src/GameStore.DomainLayer/Bank` | Domain | ธนาคารจำลอง: `IBankService` + `SimulatedBankService` |
| `src/GameStore.DomainLayer/Dtos` | Domain | record ของ request/response |
| `src/GameStore.DomainLayer/Errors` | Domain | `ApiException` + `ApiExceptionHandler` แปลงเป็น ProblemDetails |
| `src/GameStore.DomainLayer/GameStore.DomainLayer.http` | เดโม | ชุด request แทน UI (รันด้วย httpyac) |
| `src/GameStore.DataAccessLayer/Entities` | Data Access | 1 class ต่อ 1 ตาราง (12 ตาราง) + `Enums.cs` |
| `src/GameStore.DataAccessLayer/GameStoreDbContext.cs` | Data Access | mapping, constraint, index, เรียก seed |
| `src/GameStore.DataAccessLayer/SeedData.cs` | Data Access | ข้อมูลตั้งต้น (HasData) |
| `src/GameStore.DataAccessLayer/Migrations` | Data Access | โค้ดสร้าง schema ที่ EF generate |
| `tests/GameStore.Tests` | Tests | xUnit: unit test ของ `RefundRule` + API test บน DB จริง |

กฎที่ต้องจำ: Controller ไม่ใช้ `DbContext`; Controller คืน DTO ไม่คืน entity; Service เป็นผู้ใช้ `DbContext`.

### เส้นทางของ request (ภาพรวม)

```
.http  ->  Kestrel  ->  Controller (route + model binding)  ->  Service (กฎธุรกิจ)
       ->  DbContext (EF Core + Npgsql)  ->  PostgreSQL  ->  DTO  ->  JSON response
                                 error: throw ApiException -> ApiExceptionHandler -> ProblemDetails
```

---

## 2. ทีละ folder / ไฟล์

### 2.1 `Program.cs` (DomainLayer)
- `:12-20` เฉพาะ Development: อ่าน `appsettings.Development.local.json` (optional) แล้ว add environment variables และ command-line ซ้ำอีกครั้ง
  เพราะ config provider ที่ add ทีหลังชนะตัวก่อนหน้า เราต้องการให้ env var (เช่น `ConnectionStrings__GameStore`) ชนะไฟล์เสมอ
- `:22-25` ดึง connection string `GameStore` ถ้าไม่มี throw พร้อมบอกวิธีแก้
- `:28` `AddDbContext<GameStoreDbContext>(UseNpgsql)` (DbContext = data access layer)
- `:31` `AddSingleton(TimeProvider.System)` ให้ "ตอนนี้" มาจาก `TimeProvider` ทดสอบด้วยนาฬิกาปลอมได้
- `:34` `IBankService` -> `SimulatedBankService` (scoped เพราะใช้ DbContext ซึ่ง scoped)
- `:37-45` ลงทะเบียน service 9 ตัว: `GameSearchService`, `PurchaseService`, `BankDemoService`, `GameListService`, `OrderHistoryService`, `SellerGameService`, `SellerSalesService`, `InterestService`, `RecommendationService`
- `:49-50` `AddProblemDetails` + `AddExceptionHandler<ApiExceptionHandler>`
- `:52-54` `AddControllers` + `JsonStringEnumConverter` (enum ใน JSON เป็นชื่อ เช่น `"OnSale"` แต่ใน DB เก็บเป็น smallint, D19)
- `:60-62` `UseExceptionHandler()` และ `UseStatusCodePages()` (URL ที่ไม่มี -> 404 ก็ได้ body เป็น ProblemDetails)
- `:64-68` OpenAPI `/openapi/v1.json` และ Scalar `/scalar` เฉพาะ Development
- `:70` `app.MapControllers()`, `:75` `public partial class Program;` เปิดให้ `WebApplicationFactory<Program>` ในเทสต์ใช้ได้

### 2.2 `Errors/`
- `ApiException.cs`: exception ที่ service โยนเพื่อหยุด use case พร้อม status code. factory 4 ตัว:
  `BadRequest` 400 (`:20`), `NotFound` 404 (`:23`), `Conflict` 409 (`:26`), `BusinessRule` 422 (`:29`).
  เหตุผลที่ใช้ exception: service ยังเป็น method ธรรมดาที่คืน DTO และ error ทุกชนิดผ่านจุดเดียว
- `ApiExceptionHandler.cs`: `IExceptionHandler` (`:11`). ถ้าเป็น `ApiException` ตั้ง status + ใส่ `detail` แล้วให้ `IProblemDetailsService` เขียน body
  (title/type เติมให้อัตโนมัติจาก status). ถ้าเป็น exception อื่นคืน `false` ปล่อยให้ default handler ตอบ 500 (`:16-19`, `:21-34`)

ตัวอย่าง response (409):
```json
{ "title": "Conflict", "status": 409, "detail": "Game 1 is already in your Game List" }
```
(ASP.NET Core อาจเติมฟิลด์ `type` ให้ด้วย ดู `rest-api.md` สำหรับรูปแบบที่ตกลงกัน)

### 2.3 `Bank/`
- `BankResult.cs`: enum ผลลัพธ์ `Success`, `AccountNotFound`, `AccountFrozen`, `InsufficientFunds`. ผู้เรียกแปลงเป็น 404/422 เอง
- `IBankService.cs`: interface 3 method `DebitAsync`, `CreditAsync`, `GetAccountAsync`. ถ้าเปลี่ยนเป็นธนาคารจริง เปลี่ยนแค่ class ที่ implement (D2)
- `SimulatedBankService.cs`: implement บนตาราง `bank_accounts` และ `bank_transactions` ใน DB เดียวกัน
  - `DebitAsync` `:15-33`: `EnsureCallerTransaction()` แล้ว `ExecuteUpdateAsync` คำสั่งเดียว (ดูหัวข้อ 4.4)
  - `CreditAsync` `:36-52`: เหมือนกันแต่เช็กแค่ `!IsFrozen` (บัญชี frozen รับเงินไม่ได้, D13)
  - `GetAccountAsync` `:55-78`: คืนบัญชี + 10 รายการล่าสุด (`RecentTransactionCount = 10`, `:12`)
  - `EnsureCallerTransaction` `:82-88`, `FindFailureReasonAsync` `:91-100`, `AddTransactionAsync` `:104-115`

### 2.4 `Services/`
| ไฟล์ | UC / endpoint | หน้าที่ |
|---|---|---|
| `PurchaseService.cs` | UC-02 (E07) | ซื้อเกม all-or-nothing (180 บรรทัด) |
| `OrderHistoryService.cs` | UC-07 (E08) | ประวัติ order อ่านอย่างเดียว (ย้ายมาจาก `PurchaseService`) |
| `GameListService.cs` | UC-03, UC-04 (E09, E10) | อ่าน Game List และเพิ่ม playtime |
| `SellerGameService.cs` | UC-11, UC-12 (E13-E17) | seller เพิ่ม/แก้/publish/unlist เกมของตัวเอง (หัวข้อ 2.9) |
| `SellerSalesService.cs` | UC-13 (E18) | รายงานยอดขายต่อเกม อ่านอย่างเดียว |
| `InterestService.cs` | UC-06 (E05) | ตั้ง interests แบบ replace-all (หัวข้อ 2.10) |
| `RecommendationService.cs` | UC-06 (E06) | เกมแนะนำตาม interests (D9) |
| `GameSearchService.cs` | UC-01, UC-06 บางส่วน (E01-E04) | genres, ค้นหา/ดูเกม (OnSale เท่านั้น, D15), ข้อมูลลูกค้า |
| `BankDemoService.cs` | E19, E20 | ดูบัญชี + เติมเงิน (เฉพาะ demo; เปิด transaction เอง เพราะ bank ไม่เปิดให้) |
| `RefundRule.cs` | UC-03/04/05 | กฎ refund เป็น pure method (หัวข้อ 3.3) |

`GameSearchService` (`:25-71`): กรองด้วย `ILike` (ไม่สนตัวพิมพ์, escape `%` `_`), genre, ช่วงราคา, หน้าละ 20 (`PageSize`, `:14`, D20); validate ที่ `:109-123`.

### 2.5 `Controllers/`
ทุกตัวมี `[ApiController]` และ `[Route("api")]` เป็น prefix แล้วเขียน path เต็มที่ `[HttpGet("...")]`.

| Controller | Route | Service ที่เรียก |
|---|---|---|
| `GenresController` | `GET genres` | `GameSearchService` |
| `GamesController` | `GET games`, `GET games/{gameId}` | `GameSearchService` |
| `CustomersController` | `GET customers/{customerId}` | `GameSearchService` |
| `OrdersController` | `POST customers/{customerId}/orders`, `GET customers/{customerId}/orders` | `PurchaseService` (POST), `OrderHistoryService` (GET) |
| `GameListController` | `GET customers/{customerId}/game-list`, `POST customers/{customerId}/game-list/{gameId}:play` | `GameListService` |
| `BankController` | `GET bank/accounts/{accountNo}`, `POST bank/accounts/{accountNo}:deposit` | `BankDemoService` |
| `SellerGamesController` | `GET/POST sellers/{sellerId}/games`, `PUT sellers/{sellerId}/games/{gameId}`, `POST .../{gameId}:publish`, `POST .../{gameId}:unlist`, `GET sellers/{sellerId}/sales` | `SellerGameService` (5 ตัวแรก), `SellerSalesService` (sales) |
| `CustomerInterestsController` | `PUT customers/{customerId}/interests`, `GET customers/{customerId}/recommended-games` | `InterestService`, `RecommendationService` |

`OrdersController`, `SellerGamesController` และ `CustomerInterestsController` inject service 2 ตัว แต่ **แต่ละ action เรียก service ตัวเดียว** ตามกฎ.
ข้อสังเกต: ไม่มี try/catch ใน controller เลย error ทั้งหมดมาจาก `ApiException` ผ่าน `ApiExceptionHandler`.
Route แบบ `{gameId}:play` คือสไตล์ "resource + `:verb`" ตามที่ตกลงไว้ใน `CLAUDE.md`.

### 2.6 `Dtos/`
Record ล้วน ๆ (ไม่มี logic): `OrderDtos.cs` (`BuyGamesRequest`, `OrderDto`, `OrderItemDto`), `GameListDtos.cs` (`GameListEntryDto`, `PlayRequest`),
`GameDtos.cs` (`GenreDto`, `GameSummaryDto`, `GameDetailDto`), `CustomerDtos.cs` (`CustomerDto`), `BankDtos.cs` (`DepositRequest`, `BankAccountDto`, `BankTransactionDto`),
`SellerDtos.cs` (`SaveGameRequest`, `SellerGameDto`, `GameSalesDto`), `InterestDtos.cs` (`SetInterestsRequest`).
request DTO ใช้ชนิด nullable (`List<int>?`, `int?`) เพื่อให้ค่าที่หายไปได้ 400 พร้อมข้อความของเราเอง ไม่ใช่ข้อความทั่วไปของ framework.
แมป entity -> DTO ด้วยมือในแต่ละ service (ไม่มี AutoMapper).

### 2.7 `GameStore.DataAccessLayer`
- `Entities/*.cs`: 12 class ตามตารางใน `docs/design/erd.dbml` (`BankAccount`, `BankTransaction`, `Customer`, `Seller`, `Genre`, `Game`, `GameGenre`,
  `CustomerInterest`, `Order`, `OrderItem`, `GameListEntry`, `RefundRequest`). property เป็น PascalCase, คอลัมน์เป็น snake_case (map ใน DbContext)
- `Entities/Enums.cs`: `GameStatus` (Draft 0, OnSale 1, Unlisted 2), `RefundStatus` (Approved 0, Rejected 1), `BankTransactionType` (Debit 0, Credit 1), ทั้งหมดเป็น `short`
- `GameStoreDbContext.cs` (196 บรรทัด): `DbSet` 12 ตัว (`:13-24`) แล้ว `OnModelCreating` (`:27`) map ทีละตาราง ท้ายสุดเรียก `SeedData.Apply(b)` (`:194`)
  - เงินทุกคอลัมน์ `numeric(12,2)`: `bank_accounts.balance` `:36`, `bank_transactions.amount` `:48`, `games.price` `:100`, `orders.total_amount` `:141`, `order_items.unit_price` `:153`
  - เวลาเป็น `timestamptz` เช่น `:50`, `:64`, `:103`, `:140`, `:154`, `:169`
  - enum เก็บเป็น smallint ด้วย `HasConversion<short>()` เช่น `:47`, `:101`, `:188`
  - CHECK constraint: `balance >= 0` (`:32`), `amount > 0` (`:43`), `price > 0` (`:94`), `total_amount > 0` (`:136`), `playtime_minutes >= 0` (`:163`)
  - unique index ที่สำคัญ: `ux_game_list_entries_customer_id_game_id` (`:175`, กัน double click), `ux_order_items_order_id_game_id` (`:157`), `ux_customers_email` (`:65`), `ux_genres_name` (`:88`)
  - FK ทั่วไปเป็น `Restrict`; เฉพาะ `game_genres` และ `customer_interests` เป็น `Cascade` (`:117`, `:129`) เพราะแทนที่ชุดแถวทั้งชุด
  - `genres.id` และ `bank_accounts.account_no` ใช้ `ValueGeneratedNever()` (`:34`, `:86`): กรอกเอง ไม่ใช้ identity (D8)
- `SeedData.cs` (133 บรรทัด): `Apply` `:15-22` เรียก `SeedBank`, `SeedPeople`, `SeedGenres` (`:53`, 8 genre `:56-63`), `SeedGames` (`:75`), `SeedPastPurchase` (`:117`).
  ใช้ `Utc(...)` วันที่คงที่ ไม่ใช้ `DateTime.UtcNow` เพื่อให้ seed เหมือนกันทุกเครื่อง
  - ลูกค้า 3 คน: Somchai (id 1, เงิน 20000.00), Malee (id 2, เงิน 50.00), Preecha (id 3, บัญชี frozen)
  - `SeedPastPurchase`: Somchai ซื้อเกม 1 ราคา 459.00 เมื่อ 10 พ.ย. 2026 (เล่น 45 นาที) ใช้เดโม "เลย 14 วันแล้ว ขอคืนไม่ได้"
- `Migrations/20261202181006_InitialCreate.cs`: `Up` `:15` สร้าง 12 ตาราง + index + seed (`InsertData` เริ่ม `:289`), `Down` `:527`. ไฟล์ `.Designer.cs` และ `GameStoreDbContextModelSnapshot.cs` เป็นไฟล์ที่ EF generate **ห้ามแก้มือ**

### 2.8 `tests/GameStore.Tests`
- `RefundRuleTests.cs`: unit test ไม่ใช้ DB ทดสอบขอบเขต 14 วัน / 120 นาที
- `TestDatabase.cs`: สร้าง DB แยกชื่อ `gamestore_test` (`:16`) drop + migrate ใหม่หนึ่งครั้งต่อรอบ (`:58-59`) ถ้าไม่มี PostgreSQL จะ skip เทสต์ที่ใช้ DB (`SkipIfUnavailable`, `:26`)
  `CreateFactory` (`:33`) เปลี่ยน DbContext ของ API ให้ชี้ไป `gamestore_test`
- `DbCollection.cs`: collection ชื่อ `"Database"` ให้เทสต์ที่ใช้ DB รันทีละตัว (ไม่ขนานกัน)
- `PurchaseApiTests.cs`: 409/422/404/400, ซื้อสำเร็จ, deposit, และ `Double_click_purchase_creates_one_order_one_debit_and_one_game_list_entry` (`:216`) ยิง 2 request พร้อมกันด้วย `Task.WhenAll`
- `GameListApiTests.cs`, `BrowseApiTests.cs`, `SeedSmokeTests.cs`: test ของ UC-03/04, UC-01 และ seed. `RollbackAfterDebitTests.cs`: ตรวจ rollback หลัง debit
- `SellerGamesApiTests.cs` (14 test: Draft ไม่อยู่ในร้าน, publish ต้องมี genre, 404 ของ seller อื่น, 400 ราคา/ชื่อ/genre), `SellerSalesApiTests.cs` (2 test: D11 และการนับยอดขาย), `SellerTestHelpers.cs` (ตัวช่วย)
- **ยังไม่มี test ของ E05/E06** (interests, recommended games)

### 2.9 Seller (S3): `SellerGamesController`, `SellerGameService`, `SellerSalesService`, `SellerDtos`

กติกาที่ใช้ทั้งชุด (UC-11/12/13):
- **D10 seller เห็นและแก้ได้เฉพาะเกมของตัวเอง**: `FindOwnGameAsync` (`SellerGameService.cs:131-137`) ค้นด้วย `g.Id == gameId && g.SellerId == sellerId` ใน query เดียว
  เกมของ seller อื่นจึงได้ **404 ข้อความเดียวกับเกมที่ไม่มีจริง** (`Game {id} not found for seller {sellerId}`) ไม่รั่วว่า id นั้นมีอยู่. ยังไม่มีระบบ login (seller id มาจาก URL)
- **D12 สถานะ**: เกมใหม่เป็น `Draft` เสมอ (`:50`) -> `OnSale` ด้วย `:publish` -> `Unlisted` ด้วย `:unlist` -> publish กลับเป็น `OnSale` ได้อีก (Draft -> OnSale <-> Unlisted).
  `PublishAsync` (`:86-103`): ถ้าเป็น `OnSale` อยู่แล้ว 422 (`:90-93`); ถ้า `GameGenres.Count == 0` 422 `A game needs at least one genre before publishing` (`:95-98`) เพราะเกมที่ขายต้องค้นหาตาม genre และถูกแนะนำตาม interests ได้.
  `UnlistAsync` (`:106-118`): ต้องเป็น `OnSale` เท่านั้น ไม่งั้น 422 (`:110-113`) เช่น unlist เกม Draft (`.http:333-336`). คนที่ซื้อไปแล้วยังเก็บเกมใน Game List (`GameListService` ไม่กรองสถานะ)
- **D11 แก้ราคาไม่กระทบประวัติ**: `EditGameAsync` (`:69-83`) เปลี่ยน `games.price` เท่านั้น. `order_items.unit_price` เป็นสำเนาของราคาที่จ่ายจริงตอนซื้อ (`PurchaseService.cs:57`) จึงไม่ถูกแตะ
  พิสูจน์ใน `.http:269-284` (แก้ 99 -> 79 แต่ประวัติยังเห็น 99) และเทสต์ `SellerSalesApiTests.cs:19`. `EditGameAsync` ไม่เปลี่ยน status (แก้ได้ทุกสถานะ)
- **Validate** (`ValidateAsync` `:140-185`): ชื่อไม่ว่างและไม่เกิน 150 ตัว, ราคา > 0, ทศนิยมไม่เกิน 2 ตำแหน่ง, ไม่เกิน `MaxPrice` (`:19`, กัน overflow ของ `numeric(12,2)` ที่จะกลายเป็น 500), genre ไม่ซ้ำและมีจริง (400 ไม่ใช่ 404 เพราะ URL ถูกต้อง). `genreIds` ว่าง/ไม่ส่ง = Draft ไม่มี genre ได้
- **แทนที่ genre ทั้งชุด**: `ReplaceGenres` (`:188-199`) ลบแถวที่ไม่ต้องการ เพิ่มแถวใหม่ แถวเดิมไม่แตะ. `SaveChangesAsync` ครั้งเดียวเขียน `games` + `game_genres` พร้อมกัน (all-or-nothing)
- `SellerSalesService.GetSalesAsync` (`SellerSalesService.cs:16-37`): ต่อหนึ่งเกมของ seller (ทุกสถานะ แม้ไม่เคยขาย) นับ `unitsSold` = order_items ทั้งหมด, `unitsRefunded` = ที่มี `refunded_at`, `revenue` = ผลรวม `unit_price` ของรายการที่ยังไม่ refund (D18: คำนวณเฉย ๆ ไม่มีการจ่ายเงินให้ seller).
  `Sum` ของศูนย์แถวใน SQL ได้ NULL จึง cast เป็น `decimal?` แล้ว `?? 0m` (`:35`)

**รายละเอียดรูปแบบตัวเลขเงินใน JSON (ไม่ใช่บั๊ก)**: `POST`/`PUT` เกมคืน `price` **ตามที่ส่งมา** เช่น ส่ง `10` ได้ `10` ส่ง `10.00` ได้ `10.00`
(`AddGameAsync` คืน `ToDto(game)` จากออบเจ็กต์ในหน่วยความจำ ไม่ได้อ่านกลับจาก DB) ส่วนรายได้ของเกมที่ยังไม่ขายอาจแสดงเป็น `0.0`.
JSON number ไม่มี scale ค่าเท่ากัน (`10` = `10.00`, `0` = `0.0`) เทสต์/`.http` จึงเทียบเป็นตัวเลข (`price == 79`, `revenue == 99`) ไม่เทียบเป็น string. ในฐานข้อมูลยังเก็บเป็น `numeric(12,2)` เสมอ

Test: `SellerGamesApiTests.cs` (14 test) และ `SellerSalesApiTests.cs` (2 test) รันบน DB จริงเหมือน test อื่น

### 2.10 Interests และ Recommendation (S4): `CustomerInterestsController`, `InterestService`, `RecommendationService`

- `InterestService.SetInterestsAsync` (`InterestService.cs:14-50`, E05, `PUT customers/{id}/interests`): ลูกค้าต้องมีจริง (404); `genreIds` ต้องส่งมา (ไม่ส่ง = 400 เพื่อไม่ให้ล้างข้อมูลโดยไม่ตั้งใจ, ส่ง `[]` = ล้างทั้งหมด), ห้ามซ้ำ, ต้องมีจริง (`:53-78`, 400).
  แบบ **replace-all**: ลบแถวเก่าที่ไม่ต้องการ (`:31-37`) เพิ่มแถวใหม่ (`:38-45`) แถวที่เหมือนเดิมไม่แตะ แล้ว `SaveChangesAsync` ครั้งเดียว (`:48`) ตอบ list ของ `GenreDto` เรียงตาม id
- `RecommendationService.GetRecommendedGamesAsync` (`RecommendationService.cs:23-75`, E06): D9 แบ่ง 3 ขั้นเขียนเป็น C# ธรรมดาเพื่ออธิบายง่าย
  1. อ่าน interest genre id ของลูกค้า (`:33-36`); ไม่มี interest = list ว่าง (`:37-40`, UC-06 5a)
  2. โหลด candidate จาก DB (`:44-55`): `OnSale` + มีอย่างน้อย 1 genre ตรง interest + **ยังไม่อยู่ใน Game List ของลูกค้า**; พร้อมนับ `UnitsSold` = order_items ที่ `refunded_at` เป็น null
  3. เรียงใน C# (`:57-65`) ตาม (1) จำนวน genre ที่ตรง interest มาก -> น้อย, (2) `UnitsSold` มาก -> น้อย, (3) ชื่อ A -> Z แบบ `StringComparer.Ordinal`, (4) id; เอา 10 อันดับแรก (`MaxRecommendations`, `:17`)
  แล้วแมปเป็น `GameSummaryDto` ตัวเดียวกับที่ค้นหาในร้านใช้ (`:68-74`)
- ข้อจำกัดที่ต้องบอกตรง ๆ: **S4 ยังไม่มีเทสต์และไม่มี request ใน `.http`** (ใช้ `GET customers/{id}` ของ E04 ดู `interestGenreIds` ได้ตามที่มีอยู่แล้ว)

---

## 3. Request trace แบบเต็ม

### 3.1 UC-02 ซื้อเกม: `POST /api/customers/{customerId}/orders`

Request ใน `.http`: `GameStore.DomainLayer.http:127-133`
```http
POST http://localhost:5080/api/customers/2/orders
Content-Type: application/json

{ "gameIds": [5] }
```
(Malee id 2 ซื้อเกม 5 ราคา 890.00 หลังเติมเงิน 1000.00 ที่ `.http:119-125` ได้ 201.)

ลำดับการทำงาน:

1. **Routing**: `app.MapControllers()` (`Program.cs:65`) หา `OrdersController` จาก `[Route("api")]` (`OrdersController.cs:9`)
   + `[HttpPost("customers/{customerId}/orders")]` (`:13`). model binding: `customerId` จาก URL, `request` จาก JSON body (`BuyGamesRequest`)
2. **Controller** `OrdersController.BuyGames` (`:14-19`): เรียก `purchaseService.BuyGamesAsync(customerId, request)` (`:16`) แล้วคืน `Created(...)` (201). ไม่มี logic อื่น
3. **Service** `PurchaseService.BuyGamesAsync` (`PurchaseService.cs:17-87`; `GetOrdersAsync` ย้ายไป `OrderHistoryService` แล้ว ไฟล์นี้จึงมีแต่การซื้อ):

| ขั้น | บรรทัด | ทำอะไร | ตาราง | error ถ้าไม่ผ่าน |
|---|---|---|---|---|
| validate gameIds | `:20-24` | ไม่ว่าง ไม่ซ้ำ | - | 400 |
| หาลูกค้า | `:26-27` | `Customers` AsNoTracking | `customers` (อ่าน) | 404 |
| โหลดเกม | `:29` -> `:90-109` | id ต้องมีจริง แล้วทุกเกมต้อง `OnSale` | `games` (อ่าน) | 404 / 422 |
| เช็กว่าเป็นเจ้าของแล้ว | `:30` -> `:112-119` (ใช้ `FindFirstOwnedGameIdAsync` `:130-145`) | ซื้อซ้ำ | `game_list_entries` (อ่าน) | 409 |
| รวมราคา | `:33` | `games.Sum(g => g.Price)` ราคาจาก DB ไม่ใช่จาก request | - | - |
| ตัดเวลาเป็น µs | `:34-36` | ดูหัวข้อ 4.5 | - | - |
| เริ่ม transaction | `:39` | `BeginTransactionAsync` | - | - |
| insert order | `:42-44` | ต้องการ `order.Id` เพื่อใช้เป็น reference | `orders` (เขียน) | - |
| debit | `:47` | `bank.DebitAsync(accountNo, total, "ORDER-{id}")` | ดูข้างล่าง | 422 (rollback `:50`) |
| สร้างรายการ | `:55-64` | `OrderItem` ต่อเกม (`unit_price` = ราคาที่จ่ายจริง) + `GameListEntry` | `order_items`, `game_list_entries` (เขียน) | - |
| บันทึก | `:68` | `SaveChangesAsync` | | 409 ถ้า unique ชน (`:70-76`) |
| อ่านยอดคงเหลือ | `:79-82` | ในทรานแซกชันเดียวกัน | `bank_accounts` (อ่าน) | - |
| commit | `:84` | | | |
| ตอบ | `:86` -> `:170-179` | `ToOrderDto` แมปด้วยมือ | | |

4. **Bank** `SimulatedBankService.DebitAsync` (`SimulatedBankService.cs:15-33`):
   - `EnsureCallerTransaction()` (`:17`, ตัวฟังก์ชัน `:82-88`): ถ้า `db.Database.CurrentTransaction == null` ให้ throw `InvalidOperationException`
   - `ExecuteUpdateAsync` (`:22-24`) ได้ SQL ประมาณ `UPDATE bank_accounts SET balance = balance - @amount WHERE account_no = @a AND balance >= @amount AND NOT is_frozen`
   - ถ้าได้ 0 แถว -> `FindFailureReasonAsync` (`:91-100`) อ่านบัญชีเพื่อบอกว่า `AccountNotFound`, `AccountFrozen` หรือ `InsufficientFunds`
   - ถ้าสำเร็จ -> `AddTransactionAsync` (`:104-115`) insert `bank_transactions` (Debit, reference `ORDER-{id}`)
5. **ตารางที่ถูกแตะทั้งหมด**: อ่าน `customers`, `games`, `game_list_entries`, `bank_accounts`; เขียน `orders`, `bank_accounts` (UPDATE), `bank_transactions`, `order_items`, `game_list_entries`
6. **Response** 201 + `OrderDto` (`OrderDtos.cs:8-13`): `orderId`, `orderedAt`, `totalAmount`, `items[]` (`orderItemId`, `gameId`, `title`, `unitPrice`, `refundedAt: null`), `balanceAfter` (ตัวอย่าง: เติม 1000 + มี 50 = 1050, ซื้อ 890 -> เหลือ 160.00 ตรงกับคอมเมนต์ใน `.http:174`)

**ทางที่ล้มเหลว** (ทุกอันมีใน `.http`):

| กรณี | `.http` | ผล |
|---|---|---|
| gameIds ว่าง | `:79-85` | 400 |
| เกมไม่มีจริง (999) | `:87-93` | 404 |
| เงินไม่พอ (Malee ซื้อเกม 5 ตอนมี 50) | `:95-101` | 422 `Insufficient funds: need 890.00, balance 50.00`; rollback, ไม่มี order |
| ซื้อซ้ำ (Somchai มีเกม 1) | `:180-186` | 409 `Game 1 is already in your Game List`; ไม่ตัดเงิน เพราะเช็กก่อนเริ่ม transaction |
| เกม Draft (18) | `:188-194` | 422 |
| บัญชี frozen (Preecha) | `:196-202` | 422 `Bank account is frozen` |

**Double-click -> 409 (ทางที่ผ่าน unique index)**: กรณีที่ 2 request มาพร้อมกัน ทั้งคู่ผ่านการเช็ก `EnsureNotOwnedAsync` (`:30`) เพราะอีกฝั่งยังไม่ commit.
- request A: insert order, debit, insert order_items + game_list_entries, commit
- request B: insert order, debit (UPDATE ต้องรอ row lock ของบัญชีจน A commit), แล้ว insert `game_list_entries` ชน unique `(customer_id, game_id)` (`GameStoreDbContext.cs:175`)
- Npgsql โยน `PostgresException` ที่ `SqlState == "23505"` (`PostgresErrorCodes.UniqueViolation`) ห่อใน `DbUpdateException` ถูกจับที่ `PurchaseService.cs:70`
  -> `RollbackAsync()` (`:74`) ซึ่ง **ยกเลิกการ debit ของ B ด้วย** -> throw `AlreadyOwnedConflictAsync` (`:75`, `:122-127`) -> 409
- ผล: 1 order, 1 debit, 1 game list entry. เทสต์พิสูจน์ที่ `PurchaseApiTests.cs:216-242`

### 3.2 UC-03 Game List: `GET /api/customers/{customerId}/game-list`

`.http:135-139` (Malee หลังซื้อ ต้องมีเกม 5, `isRefundable == true`) และ `.http:152-158` (Somchai เกม 1 `isRefundable == false`).

1. Route: `GameListController.cs:13` `[HttpGet("customers/{customerId}/game-list")]`
2. Controller `GetGameList` (`:14-17`) -> `gameListService.GetGameListAsync(customerId)`
3. Service `GameListService.GetGameListAsync` (`GameListService.cs:20-39`):
   - `EnsureCustomerExistsAsync` (`:22`, ตัวฟังก์ชัน `:73-80`): ไม่มีลูกค้า -> 404 (ไม่ใช่ list ว่าง)
   - Query `:25-30`: `GameListEntries` + `Include(e => e.Game)` กรอง `CustomerId`, เรียงใหม่ก่อน (`AddedAt` ลดลง แล้ว `GameId`). **ไม่กรองสถานะเกม** เพราะเกมที่ Unlisted ยังเป็นของลูกค้า (D12)
   - `now = time.GetUtcNow().UtcDateTime` (`:32`) แล้ววน `ToDto(entry, now)` (`:36`)
   - `ToDto` (`:83-93`): `RefundRule.Check(entry.AddedAt, now, entry.PlaytimeMinutes).IsAllowed` (`:85`) และ `RefundRule.Deadline(entry.AddedAt)` (`:91`)
4. ตารางที่แตะ: อ่าน `customers`, `game_list_entries`, `games` (ผ่าน `Include`). ไม่เขียนอะไร
5. Response 200: array ของ `GameListEntryDto`: `gameId`, `title`, `addedAt`, `playtimeMinutes`, `refundDeadline` (= `addedAt` + 14 วัน), `isRefundable`

### 3.3 UC-04 Play: `POST /api/customers/{customerId}/game-list/{gameId}:play`

`.http:142-150` ส่ง `{ "minutes": 30 }` -> 200, `playtimeMinutes == 30`, `isRefundable == true`. `.http:160-166` เล่นเกมที่ไม่ได้เป็นเจ้าของ -> 404.

1. Route: `GameListController.cs:20` -> `PlayGame` (`:21-24`) -> `gameListService.PlayAsync`
2. `GameListService.PlayAsync` (`:42-70`):
   - validate `minutes` อยู่ใน 1-1440 (`MinPlayMinutes`/`MaxPlayMinutes` `:14`, `:17`; เช็ก `:44-48`) ไม่งั้น 400; ค่าที่หายไปนับเป็น 0 -> 400 เหมือนกัน
   - เช็กว่าลูกค้ามีจริง (`:50`)
   - **`ExecuteUpdateAsync` คำสั่งเดียว** (`:54-56`): `UPDATE game_list_entries SET playtime_minutes = playtime_minutes + @minutes WHERE customer_id = @c AND game_id = @g`.
     ให้ฐานข้อมูลเป็นคนบวก ไม่ใช่อ่านมาบวกใน C# แล้วเขียนกลับ ดังนั้นเล่น 2 request พร้อมกันก็ไม่ทับกัน (ไม่มีช่องว่าง read-then-write)
   - ได้ 0 แถว -> 404 `Game {id} is not in your Game List` (`:57-60`)
   - อ่านแถวกลับมา (`:63-67`) เพื่อคืนยอดรวมใหม่และ `isRefundable` ใหม่ (เล่นถึง 120 นาทีแล้วจะเป็น `false`, เทสต์ `GameListApiTests.cs:101`)
3. ตารางที่แตะ: `customers` (อ่าน), `game_list_entries` (UPDATE + อ่าน), `games` (Include)

### 3.4 UC-11 เพิ่มเกม: `POST /api/sellers/{sellerId}/games`

Request ใน `.http:229-237` (Copper Kettle Games = seller 2 เพิ่ม "Tinker Teapot Tales" genre Puzzle(4) + 6):
```http
POST http://localhost:5080/api/sellers/2/games
Content-Type: application/json

{ "title": "Tinker Teapot Tales", "description": "Cozy puzzle adventure", "price": 99.00, "releaseDate": "2026-12-03", "genreIds": [4, 6] }
```

1. **Routing**: `[HttpPost("sellers/{sellerId}/games")]` (`SellerGamesController.cs:20`) + `[Route("api")]` (`:9`). `sellerId` จาก URL, `request` (`SaveGameRequest`, `SellerDtos.cs:10-15`) จาก JSON body
2. **Controller** `AddGame` (`:21-26`): เรียก `sellerGameService.AddGameAsync(sellerId, request)` (`:23`) แล้ว `Created("/api/sellers/{sellerId}/games", game)` (`:25`) = 201 (ไม่มี endpoint "ดูเกมเดียว" จึงชี้ Location ไปที่ list)
3. **Service** `SellerGameService.AddGameAsync` (`SellerGameService.cs:35-63`):

| ขั้น | บรรทัด | ทำอะไร | ตาราง | error |
|---|---|---|---|---|
| หา seller | `:37` -> `:121-128` | `Sellers.AnyAsync` | `sellers` (อ่าน) | 404 |
| validate | `:38` -> `:140-185` | ชื่อ/ราคา/genre | `genres` (อ่านเช็ก id) | 400 |
| เวลา | `:40-42` | `TimeProvider` + ตัดเป็น µs | - | - |
| สร้าง `Game` | `:44-53` | `Status = Draft` เสมอ, `Title` ตัดช่องว่าง | - | - |
| เพิ่ม `GameGenre` | `:54-57` | หนึ่งแถวต่อ genre | - | - |
| บันทึก | `:59-61` | `Add` + `SaveChangesAsync` **ครั้งเดียว** เขียน game และ game_genres พร้อมกัน (EF ใส่ `game_id` ให้เอง) | `games`, `game_genres` (เขียน) | - |
| ตอบ | `:62` -> `:202-207` | `ToDto` แมปด้วยมือ (genreIds เรียงตาม id) | - | - |

4. **Response** 201 + `SellerGameDto` (`SellerDtos.cs:18-26`): `id`, `title`, `description`, `price` (99.00), `status` = `"Draft"`, `releaseDate`, `genreIds` [4, 6], `createdAt`
5. **ผลต่อลูกค้า**: เกมเป็น Draft จึงยังไม่อยู่ใน `GET /api/games` (`.http:239-244` ค้น "teapot" ได้ array ว่าง). หลัง `:publish` (`.http:246-250`) ถึงจะค้นเจอ (`.http:252-258`)

**ทางที่ล้มเหลว** (มีใน `.http`): ราคา 0 -> 400 (`:338-344`); seller 999 -> 404 (`:346-352`); genreIds ว่าง -> **201 ได้** (`:314-321`) แต่ publish ไม่ได้ 422 (`:323-326`); publish เกมของ seller อื่น (เกม 1) -> 404 (`:328-331`, D10); unlist เกม Draft -> 422 (`:333-336`)

(ข้อสังเกตตัวเลข: `price` ที่ตอบกลับ POST/PUT เป็นค่าที่ส่งมา ไม่ใช่ค่าที่อ่านจาก DB ดูหัวข้อ 2.9)

### 3.5 UC-06 interests และ recommended games (S4): ยังไม่มี request ใน `.http`

- E05 `PUT /api/customers/{customerId}/interests` body `{ "genreIds": [4, 6] }`: `CustomerInterestsController.cs:15-19` -> `InterestService.SetInterestsAsync` (`InterestService.cs:14-50`) -> `customer_interests` (ลบ/เพิ่ม) -> 200 list ของ genre
- E06 `GET /api/customers/{customerId}/recommended-games`: `CustomerInterestsController.cs:22-26` -> `RecommendationService.GetRecommendedGamesAsync` (`RecommendationService.cs:23-75`) -> อ่าน `customers`, `customer_interests`, `games` + `game_genres` + `sellers` + `genres`, `game_list_entries` (กรองเกมที่เป็นเจ้าของ), `order_items` (นับ `UnitsSold`) ไม่เขียนอะไร -> 200 array ของ `GameSummaryDto` ไม่เกิน 10 เกม
- ลำดับ D9 อธิบายในหัวข้อ 2.10. ยังไม่มีไฟล์ test และไม่มี request ใน `.http` สำหรับสองตัวนี้ ต้องทดสอบมือผ่าน Scalar (`/scalar`) จนกว่า qa-engineer จะเพิ่ม

### 3.6 UC-05 Refund: S5 — ยังไม่ทำ

ยังไม่มี `RefundService`, controller หรือ endpoint `game-list/{gameId}:refund` (มีแต่ตาราง `refund_requests`/ `order_items.refunded_at` ใน schema).
สิ่งที่ **มีอยู่แล้ว** คือกฎ `RefundRule.cs` ซึ่ง S2 ใช้โชว์ `isRefundable` และ S5 จะเรียกใช้ซ้ำ:

- `RefundRule` เป็น `static class` (`:11`) **pure** ไม่แตะ DB ไม่อ่านนาฬิกา ผู้เรียกส่ง `now` มาเอง จึงทดสอบด้วยเวลาใดก็ได้ (`RefundRuleTests.cs`)
- ค่าคงที่: `RefundWindowDays = 14` (`:14`), `PlaytimeLimitMinutes = 120` (`:17`)
- `Deadline(purchasedAt)` = `purchasedAt.AddDays(14)` (`:20`)
- `Check(purchasedAt, now, playtimeMinutes)` (`:23-36`): ตรวจ **เวลาก่อน**: `now > Deadline` -> ปฏิเสธ `Bought N days ago (limit 14 days)` (`:25-30`; ใช้ `Math.Ceiling` เพื่อไม่ให้ข้อความเป็น "14 days (limit 14)");
  จากนั้นเล่น `>= 120` นาที -> ปฏิเสธ `Played N minutes (must be < 120)` (`:31-34`); ผ่านทั้งสอง -> `RefundDecision(true, null)`
- ขอบเขต: ซื้อมา **ครบ 14 วันพอดี ยังคืนได้** (`>` ไม่ใช่ `>=`) แต่เล่น **120 นาทีพอดี คืนไม่ได้** (`>=`)
- ผลลัพธ์เป็น `record RefundDecision(bool IsAllowed, string? RejectReason)` (`:5`)

ตามแผน S5 จะเพิ่ม service ที่เรียก `RefundRule.Check`, เปิด transaction, เรียก `bank.CreditAsync`, ตั้ง `order_items.refunded_at`, ลบแถว `game_list_entries` (D5), และบันทึก `refund_requests` (ทั้ง Approved/Rejected, D6) รายละเอียดอยู่ใน `docs/design/use-cases.md` (UC-05, `:160`).

---

## 4. จุดที่ไม่ชัดเจน (อธิบายเหตุผล)

### 4.1 `numeric(12,2)` ไม่ใช้ PostgreSQL `money` (D3)
เงินทุกคอลัมน์เป็น `numeric(12,2)` และ `decimal` ใน C# (สกุลเงิน THB). ไม่ใช้ `money` เพราะผลขึ้นกับ `lc_monetary` ของ server;
ไม่ใช้ `float/double` เพราะทศนิยมเพี้ยน. ใช้ชนิดเดียวทั้งระบบ ไม่ต้องกังวลว่าค่าใหญ่ไม่พอเวลาคัดลอก `price` ไป `unit_price`/`total_amount`.
API ปฏิเสธจำนวนเงินที่มีทศนิยมเกิน 2 ตำแหน่ง (`BankDemoService.cs:32-35`, 400). ข้อความ error ใช้ `CultureInfo.InvariantCulture` เพื่อให้เป็น `1748.00` เสมอไม่ว่า server ตั้งภาษาอะไร (`PurchaseService.cs:161-163`).

### 4.2 `timestamptz`, UTC และ `TimeProvider`
เวลาทุกคอลัมน์เป็น `timestamptz` และ C# เป็น `DateTime` แบบ UTC (Npgsql รับเฉพาะ `Kind=Utc`). "ตอนนี้" ไม่เรียก `DateTime.UtcNow` ตรง ๆ แต่ขอจาก `TimeProvider` ที่ inject เข้ามา
(`Program.cs:31`; ใช้ที่ `PurchaseService.cs:34`, `GameListService.cs:32`, `SellerGameService.cs:40`, `SimulatedBankService.cs:112`) เพื่อให้เทสต์ใช้นาฬิกาปลอมจำลอง "ผ่านไป 14 วัน" ได้.
seed ใช้เวลาคงที่ (`SeedData.cs:10-11`).

### 4.3 ทำไม Bank ต้องให้ผู้เรียกเปิด transaction (`EnsureCallerTransaction`)
ถ้าธนาคารเปิด transaction เอง UPDATE จะ commit ไปแล้วและ rollback พร้อม order ไม่ได้ ทำให้ "เงินหายแต่ไม่ได้เกม" ได้.
จึงให้ `PurchaseService` (และ `BankDemoService.cs:38`) เป็นเจ้าของ transaction แล้ว `EnsureCallerTransaction` (`SimulatedBankService.cs:82-88`) throw `InvalidOperationException` ถ้าลืม
(เป็นข้อผิดพลาดของโปรแกรมเมอร์ ไม่ใช่ error ของผู้ใช้ จึงไม่ใช้ `ApiException`). `AddTransactionAsync` เรียก `SaveChangesAsync` ซึ่งเข้าร่วม transaction เดิม
(คอมเมนต์ `:102-103` เตือนว่ามันเซฟ change ที่ค้างอยู่ของผู้เรียกด้วย เพราะ DbContext ตัวเดียวกัน).

### 4.4 ทำไม debit เป็น UPDATE แบบมีเงื่อนไขคำสั่งเดียว
`SimulatedBankService.cs:20-24`: `WHERE balance >= amount AND NOT is_frozen` ทำการเช็กและหักเงินในคำสั่งเดียว จึงแยกกันไม่ได้.
ถ้าอ่านยอดมาเช็กใน C# แล้วค่อย UPDATE สอง request พร้อมกันอาจเห็นยอดเดิมทั้งคู่แล้วใช้เงินก้อนเดียวกันสองครั้ง (race condition).
ยังมี `CHECK (balance >= 0)` (`GameStoreDbContext.cs:32`) เป็นตาข่ายชั้นสุดท้ายใน DB. ผลจำนวนแถว 0 = ไม่ผ่าน แล้วอ่านซ้ำหนึ่งครั้งเพื่อรู้สาเหตุ (`:91-100`).

### 4.5 ตัด tick ให้เหลือไมโครวินาที (`PurchaseService.cs:34-36`)
```csharp
DateTime utcNow = time.GetUtcNow().UtcDateTime;
DateTime now = new DateTime(utcNow.Ticks - utcNow.Ticks % 10, DateTimeKind.Utc);
```
1 tick = 100 ns แต่ PostgreSQL `timestamptz` เก็บแค่ ไมโครวินาที = 10 ticks. ถ้าไม่ตัด ค่าที่ตอบกลับตอนซื้อ (มีเศษ 100 ns) จะต่างจากค่าที่อ่านจาก DB ในประวัติ/Game List
ทั้งที่เป็นเวลาเดียวกัน. `ticks % 10` คือเศษที่ DB เก็บไม่ได้ ตัดออกก่อนบันทึก จึงตรงกันเสมอ. (โค้ดชุดเดียวกันใช้ซ้ำที่ `SellerGameService.cs:40-42` ตอนเพิ่มเกม เพื่อให้ `createdAt` ตรงกับที่อ่านจาก DB)

### 4.6 ทำไม id ของ seed ไม่ชนกับ id ที่ระบบ generate
Seed ใส่ `Id` ตรง ๆ (เช่น order id 1) ซึ่งปกติไม่ขยับ sequence ของ identity ทำให้ order แรกจริงได้ id 1 แล้วชน.
Npgsql provider แก้โดยสร้าง `SELECT setval(pg_get_serial_sequence('orders','id'), GREATEST(MAX(id)+1, nextval(...)), false)` ต่อท้าย `InsertData` **ตอน generate SQL**
(ไม่เห็นใน `InitialCreate.cs` แต่เห็นด้วย `dotnet ef migrations script ...`) ผลคือ order แรกที่ซื้อจริงได้ id 2 (ดูคอมเมนต์ `SeedData.cs:13`).
ข้อยกเว้น: `genres` ไม่ใช้ identity จึงกำหนด id เอง (D8).

### 4.7 `ApiException` + `ApiExceptionHandler` -> ProblemDetails
Service โยน `ApiException.NotFound("...")` เป็นต้น -> middleware `UseExceptionHandler()` (`Program.cs:55`) เรียก `ApiExceptionHandler.TryHandleAsync` (`ApiExceptionHandler.cs:14`)
-> ตั้ง status และเขียน `ProblemDetails` (status, title, detail). Error ที่ไม่คาดคิดได้ 500 จาก default handler. ความผิดพลาดของ JSON/ชนิดข้อมูล ได้ 400 จาก `[ApiController]` เอง (`Program.cs:43`).
ตารางสถานะ: 400 input ไม่ถูก, 404 ไม่พบ, 409 ขัดแย้ง (มีเกมแล้ว), 422 ผิดกฎธุรกิจ (เงินไม่พอ, frozen, เกมไม่ได้ขาย).

### 4.8 ทำไม `appsettings.Development.local.json` ถูก git-ignore
ไฟล์ `appsettings.Development.json` ที่ commit มี password เป็นค่า placeholder. เครื่องใครรหัสไม่ตรง ให้สร้าง `appsettings.Development.local.json` (อยู่ใน `.gitignore` บรรทัด 22)
ใส่ connection string จริง `Program.cs:15` อ่านไฟล์นี้แบบ `optional: true` (เฉพาะ Development) และ `TestDatabase.cs:74` อ่านไฟล์เดียวกัน เพื่อให้รหัสผ่านไม่เข้า git.

---

## 5. How to change it (สูตรแก้โค้ด)

> เปลี่ยน schema/ข้อกำหนดต้องได้รับอนุมัติจากทีมก่อน (AI rule ข้อ 1) และแก้ `docs/design/` ให้ตรงด้วย. คำสั่งรันจาก repo root.

### 5.1 เพิ่มคอลัมน์ + migration (ตัวอย่าง: `games.age_rating`, ตัวเลขอายุ ค่าเริ่มต้น 0)
1. **Entity** `Entities/Game.cs`: เพิ่ม `public int AgeRating { get; set; }` พร้อมคอมเมนต์ `///`
2. **Mapping** `GameStoreDbContext.cs` ในบล็อก `games` (`:92-107`): `e.Property(x => x.AgeRating).HasColumnName("age_rating").HasDefaultValue(0);` (snake_case ตาม `erd.dbml`)
3. **Seed**: ถ้า seed ใช้ `Game` ใน `SeedData.cs:75` ต้องกำหนดค่าให้ครบด้วย (ไม่งั้นเป็น default)
4. **DTO + Service**: เพิ่มใน record `GameDetailDto` (`GameDtos.cs`) และเพิ่มค่าใน `Select(...)` ของ `GameSearchService.GetGameAsync` (`:77-87`). ถ้า seller ต้องตั้งค่านี้ได้ ให้เพิ่มใน `SaveGameRequest`/`SellerGameDto` (`SellerDtos.cs`) และใน `AddGameAsync` (`SellerGameService.cs:44-53`), `EditGameAsync` (`:74-77`), `ToDto` (`:202-207`) ด้วย
5. **Migration**:
   ```
   dotnet ef migrations add AddGameAgeRating --project src/GameStore.DataAccessLayer --startup-project src/GameStore.DomainLayer
   dotnet ef database update --project src/GameStore.DataAccessLayer --startup-project src/GameStore.DomainLayer
   ```
   เปิดไฟล์ migration ใหม่ ตรวจว่า `Up` มี `AddColumn` แค่ที่ตั้งใจ จากนั้นเช็ก `dotnet ef migrations has-pending-model-changes ...` ต้องไม่มีค้าง
6. อัปเดต `docs/design/erd.dbml`, `erd.mmd`, `data-dictionary.md`, `rest-api.md` (ผ่านทีม), เพิ่มเทสต์, `dotnet build` และ `dotnet test`
7. **ห้ามแก้ไฟล์ migration ที่ commit แล้ว** ให้เพิ่ม migration ใหม่เสมอ

### 5.2 เพิ่ม endpoint (ตัวอย่าง: `GET /api/customers/{customerId}/game-list/{gameId}`)
1. **DTO**: ใช้ `GameListEntryDto` ที่มีอยู่ หรือเพิ่ม record ใน `Dtos/`
2. **Service** `GameListService`: เพิ่ม method `GetEntryAsync(int customerId, int gameId)` พร้อม `///`. ใช้ `EnsureCustomerExistsAsync`, query ด้วย `AsNoTracking`, ไม่พบ -> `throw ApiException.NotFound(...)`, แมปด้วย `ToDto` (`:83`)
3. **Controller** `GameListController`: เพิ่ม
   ```csharp
   [HttpGet("customers/{customerId}/game-list/{gameId}")]
   public async Task<ActionResult<GameListEntryDto>> GetGameListEntry(int customerId, int gameId)
   {
       return await gameListService.GetEntryAsync(customerId, gameId);
   }
   ```
   (Controller เรียก service ตัวเดียว ห้ามแตะ `DbContext`.) action ที่ไม่ใช่ CRUD ใช้ `:verb`
4. ถ้าเป็น service ใหม่ ต้อง `AddScoped<...>()` ใน `Program.cs:37-45`
5. เพิ่ม request + `?? status == ...` ใน `GameStore.DomainLayer.http` (ผ่าน qa-engineer), เพิ่มเทสต์ใน `tests/GameStore.Tests`, อัปเดต `docs/design/rest-api.md` (เพดาน 25 endpoint, D18)

### 5.3 เปลี่ยนกฎ refund (ค่าคงที่)
1. แก้ที่เดียวใน `Services/RefundRule.cs`: `RefundWindowDays = 14` (`:14`) หรือ `PlaytimeLimitMinutes = 120` (`:17`)
   ข้อความ error (`:29`, `:33`) ใช้ค่าคงที่ จึงเปลี่ยนตามเอง
2. อัปเดต `RefundRuleTests.cs` (ขอบเขตผูกกับค่าเดิม เช่น `Bought.AddDays(14)`) และเทสต์ใน `GameListApiTests.cs` (เช่นเทสต์ 120 นาที `:101`)
3. ข้อสังเกตเมื่อเปลี่ยนเลขวัน: seed ของ Somchai (ซื้อ 10 พ.ย. 2026) คือเดโม "เกิน 14 วัน" (`.http:152`, `SeedData.cs:116-120`); ถ้าเพิ่มวันมาก ๆ เดโมนี้จะกลายเป็นคืนได้ และคอมเมนต์ใน `.http` จะผิด
4. แก้ `docs/design/use-cases.md` (UC-05) และ `CLAUDE.md`/สไลด์ที่เขียนว่า "14 วัน, 120 นาที" ผ่านทีม (D-ที่เกี่ยวข้อง)
5. เพราะ `GameListService.ToDto` ใช้ `RefundRule` ตัวเดียวกัน `isRefundable` และการ refund จริงจะเปลี่ยนพร้อมกัน

### 5.4 เพิ่ม genre ผ่าน `SeedData` + migration
`genres` ไม่ใช้ identity (D8) ต้องกำหนด `Id` เอง และไม่มี endpoint เพิ่ม genre.
1. `SeedData.cs` ใน `SeedGenres` (`:53-63`): เพิ่ม `new Genre { Id = 9, Name = "Sports" }` (Id ใหม่ต้องไม่ซ้ำ, `Name` ต้องไม่ซ้ำเพราะ `ux_genres_name`)
2. `dotnet ef migrations add AddSportsGenre --project src/GameStore.DataAccessLayer --startup-project src/GameStore.DomainLayer` ควรได้ `InsertData` 1 แถวในไฟล์ migration ใหม่
3. `dotnet ef database update ...` แล้วเรียก `GET /api/genres` (`.http:19-23`) ต้องเห็น genre ใหม่
4. อัปเดตเทสต์/เอกสารที่ระบุจำนวน genre = 8 (เช่น `data-dictionary.md`, เทสต์ที่นับ genre ถ้ามี)

---

## 6. Glossary

| คำ | ความหมายในโปรเจกต์นี้ |
|---|---|
| Domain Layer | ชั้นกฎธุรกิจ + REST API (`GameStore.DomainLayer`) |
| Data Access Layer | ชั้นข้อมูล: entity + `DbContext` + migration (`GameStore.DataAccessLayer`) |
| Presentation Layer | ชั้น UI: **ไม่มี**ในเฟสนี้ เดโมด้วย `.http` |
| Controller | class รับ HTTP เรียก service แล้วคืน DTO |
| Service | class ที่มีกฎธุรกิจและใช้ `DbContext` |
| DTO (Data Transfer Object) | record สำหรับ request/response ไม่ใช่ entity |
| Entity | class ที่แมปกับตารางหนึ่งตาราง |
| `DbContext` | ตัวแทนฐานข้อมูลใน EF Core และคือ data access layer ของเรา |
| ORM / EF Core | เครื่องมือแมป class กับตาราง (Entity Framework Core 10) |
| Npgsql | driver/provider ของ PostgreSQL สำหรับ .NET |
| Migration | ไฟล์โค้ดที่ EF สร้างเพื่ออัปเดต schema ทีละเวอร์ชัน (`Up`/`Down`) |
| Snapshot | `GameStoreDbContextModelSnapshot.cs` โมเดลล่าสุดที่ EF ใช้เทียบเพื่อสร้าง migration ถัดไป |
| Seed data | ข้อมูลตั้งต้นที่ใส่ด้วย `HasData` ใน `SeedData.cs` |
| Fluent API | การตั้งค่า mapping ด้วย method ใน `OnModelCreating` |
| `ExecuteUpdateAsync` | สั่ง UPDATE ตรงที่ DB ในคำสั่งเดียว ไม่โหลด entity มาแก้ |
| `AsNoTracking` | อ่านอย่างเดียว EF ไม่ติดตามการเปลี่ยนแปลง (เร็วกว่า) |
| Transaction | กลุ่มคำสั่ง DB ที่สำเร็จทั้งหมดหรือยกเลิกทั้งหมด (all-or-nothing) |
| Commit / Rollback | ยืนยัน / ยกเลิกทั้ง transaction |
| Unique index | ดัชนีที่กันค่าซ้ำ (ใช้กัน double click: `customer_id, game_id`) |
| `PostgresErrorCodes.UniqueViolation` | SqlState `23505` เมื่อชน unique constraint |
| Race condition | ผลผิดเพราะสอง request ทำพร้อมกัน |
| Idempotency | ทำซ้ำแล้วผลเท่าเดิม (ธนาคารจริงต้องมี, ดู D2) |
| `numeric(12,2)` | ตัวเลขทศนิยมแม่นยำ 12 หลัก 2 ตำแหน่งทศนิยม (ชนิดของเงิน) |
| `timestamptz` | timestamp พร้อม time zone (เก็บเป็น UTC) |
| `TimeProvider` | abstraction ของ "เวลาปัจจุบัน" ทำให้ทดสอบด้วยนาฬิกาปลอมได้ |
| tick | หน่วยเวลาของ .NET = 100 ns (PostgreSQL เก็บละเอียดถึง µs = 10 ticks) |
| ProblemDetails | รูปแบบ JSON มาตรฐาน (RFC 9457) สำหรับ error response |
| `ApiException` | exception ของเราที่พก HTTP status code ให้ handler แปลงเป็น ProblemDetails |
| Dependency Injection (DI) | ASP.NET สร้างและส่ง dependency ให้ constructor (ลงทะเบียนใน `Program.cs`) |
| Scoped | อายุของ object = 1 HTTP request (DbContext และ service ของเรา) |
| Simulated bank | ธนาคารจำลองบนตาราง `bank_accounts`/`bank_transactions` (D2) |
| Frozen account | บัญชีที่ถูกอายัด จ่ายและรับเงินไม่ได้ (D13) |
| Game List | เกมที่ลูกค้าเป็นเจ้าของ (ตาราง `game_list_entries`) |
| Refund rule | คืนเงินได้เมื่อซื้อไม่เกิน 14 วัน และเล่นน้อยกว่า 120 นาที (`RefundRule`) |
| Unlisted | สถานะเกมที่เลิกขาย แต่คนที่ซื้อแล้วยังเล่น/ขอคืนได้ (D12) |
| Draft / OnSale / Unlisted | สถานะเกม: ร่าง (ลูกค้าไม่เห็น) / กำลังขาย / เลิกขาย (D12; Draft -> OnSale <-> Unlisted) |
| Publish / Unlist | seller เปลี่ยนสถานะเกมด้วย `:publish` (ต้องมีอย่างน้อย 1 genre) / `:unlist` |
| Replace-all | ส่งชุดข้อมูลใหม่ทั้งชุดมาแทนของเดิม (genres ของเกม, interests ของลูกค้า) |
| Interest | genre ที่ลูกค้าสนใจ (`customer_interests`) ใช้แนะนำเกม (D9) |
| Recommendation (D9) | เกม OnSale ที่ตรง interest และยังไม่เป็นของลูกค้า เรียงตามจำนวน genre ที่ตรง, ยอดขายที่ไม่ถูก refund, ชื่อ; ไม่เกิน 10 |
| Unit price (D11) | `order_items.unit_price` ราคาที่จ่ายจริง ณ ตอนซื้อ ไม่เปลี่ยนเมื่อ seller แก้ราคา |
| Revenue (D18) | ผลรวม `unit_price` ของรายการที่ยังไม่ refund (คำนวณ ไม่มีการจ่ายเงินให้ seller) |
| UC / E / D | Use case (`UC-02`) / REST endpoint id (`E07`) / Decision (`D3`) ใน `docs/design/` |
| httpyac | เครื่องมือรันไฟล์ `.http` จาก command line เพื่อเดโม |
| Scalar | หน้า UI ดู OpenAPI ที่ `/scalar` (Development) |
| `WebApplicationFactory` | ตัวช่วยของ ASP.NET สำหรับยก API ขึ้นมาทดสอบในโปรเซสเทสต์ |
