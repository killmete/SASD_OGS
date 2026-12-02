<!-- Design (Phase 2): REST API of GameStore (Domain Layer). PROPOSED BY AI, waiting for team approval. -->
# REST API: GameStore

> **สถานะ: ข้อเสนอจาก AI** ทั้งหมด **20 endpoints** ไม่มี UI ในเฟสนี้ จึงไม่มีคอลัมน์ screen แต่ทุก endpoint ติด use case ID และจะถูกเรียกจากไฟล์ `.http` (และ Scalar UI ที่ `/scalar`)

## 1. ข้อตกลงร่วม
- Base URL: `http://localhost:<port>/api` ทุก request/response เป็น JSON (camelCase)
- Route: resource URL + `:verb` สำหรับ action ที่ไม่ใช่ CRUD เช่น `game-list/{gameId}:refund`
- ไม่มี login (D1): id ของ customer / seller อยู่ใน URL
- เงินเป็น THB, ตัวเลขทศนิยม 2 ตำแหน่ง (เช่น `459.00`). เวลาเป็น ISO 8601 UTC (เช่น `2026-12-03T06:15:00Z`)
- enum ใน response เป็นชื่อ (`"OnSale"`, `"Approved"`) ส่วน DB เก็บเลข code (D19)
- Error เป็น **ProblemDetails** (`application/problem+json`, field `title`, `status`, `detail`)

| Status | ใช้เมื่อ |
|---|---|
| 200 OK | อ่าน/แก้ไข/ทำ action สำเร็จ |
| 201 Created | สร้าง resource ใหม่ (order, game) พร้อม header `Location` |
| 400 Bad Request | ข้อมูลใน request ผิดรูปแบบ (ว่าง, ซ้ำ, ติดลบ, id ของ genre ไม่มีจริง) |
| 404 Not Found | customer / seller / game / account ไม่มี, เกมไม่อยู่ใน Game List, หรือเกมเป็นของ seller อื่น (D10) |
| 409 Conflict | ซื้อเกมที่มีอยู่แล้วใน Game List |
| 422 Unprocessable Entity | กฎธุรกิจไม่ผ่าน: เงินไม่พอ, บัญชี frozen, เกมไม่ได้ OnSale, refund ไม่ผ่านกฎ, เปลี่ยนสถานะเกมไม่ได้ |

## 2. Endpoint table

| # | Method | URL | ความหมาย | Request body | Response (สำเร็จ) | Status codes | UC |
|---|---|---|---|---|---|---|---|
| E01 | GET | `/api/genres` | รายการแนวเกมทั้งหมด เรียงตาม id | — | `GenreDto[]` | 200 | UC-01, UC-06, UC-11 |
| E02 | GET | `/api/games?search=&genreId=&minPrice=&maxPrice=&page=` | ค้นหาเกม **OnSale เท่านั้น** ทุก parameter ไม่บังคับ, search = ILIKE บนชื่อ, หน้าละ 20 เรียงตามชื่อ, page เริ่ม 1 | — | `GameSummaryDto[]` | 200, 400 | UC-01 |
| E03 | GET | `/api/games/{gameId}` | รายละเอียดเกมที่ OnSale | — | `GameDetailDto` | 200, 404 | UC-01 |
| E04 | GET | `/api/customers/{customerId}` | ข้อมูลลูกค้า + เลขบัญชี + ความสนใจ | — | `CustomerDto` | 200, 404 | UC-06 |
| E05 | PUT | `/api/customers/{customerId}/interests` | ตั้งความสนใจใหม่ทั้งชุด | `{ "genreIds": [1, 3] }` | `GenreDto[]` | 200, 400, 404 | UC-06 |
| E06 | GET | `/api/customers/{customerId}/recommended-games` | เกมแนะนำ (OnSale, genre ตรงความสนใจ, ยังไม่มี) สูงสุด 10 (D9) | — | `GameSummaryDto[]` | 200, 404 | UC-06 |
| E07 | POST | `/api/customers/{customerId}/orders` | **ซื้อเกม**: ตัดเงิน + สร้าง order + เพิ่มเข้า Game List แบบ all-or-nothing | `{ "gameIds": [1, 5] }` | `OrderDto` | 201, 400, 404, 409, 422 | UC-02 |
| E08 | GET | `/api/customers/{customerId}/orders` | ประวัติการซื้อ ใหม่ก่อน | — | `OrderDto[]` | 200, 404 | UC-07 |
| E09 | GET | `/api/customers/{customerId}/game-list` | **Game List** ของลูกค้า | — | `GameListEntryDto[]` | 200, 404 | UC-03 |
| E10 | POST | `/api/customers/{customerId}/game-list/{gameId}:play` | เล่นเกม (จำลอง) เพิ่มเวลาเล่น | `{ "minutes": 30 }` (1–1440) | `GameListEntryDto` | 200, 400, 404 | UC-04 |
| E11 | POST | `/api/customers/{customerId}/game-list/{gameId}:refund` | **ขอคืนเงิน** ตามกฎ ≤ 14 วัน และ < 120 นาที | `{ "reason": "..." }` (ไม่บังคับ) | `RefundResultDto` | 200, 404, 422 | UC-05 |
| E12 | GET | `/api/customers/{customerId}/refund-requests` | ประวัติคำขอคืนเงิน (ทั้งอนุมัติและปฏิเสธ) ใหม่ก่อน | — | `RefundRequestDto[]` | 200, 404 | UC-05 |
| E13 | GET | `/api/sellers/{sellerId}/games` | เกมทั้งหมดของ seller ทุกสถานะ | — | `SellerGameDto[]` | 200, 404 | UC-11, UC-12 |
| E14 | POST | `/api/sellers/{sellerId}/games` | เพิ่มเกมใหม่ (Draft) | `SaveGameRequest` | `SellerGameDto` | 201, 400, 404 | UC-11 |
| E15 | PUT | `/api/sellers/{sellerId}/games/{gameId}` | แก้ข้อมูลเกม (status ไม่เปลี่ยน) | `SaveGameRequest` | `SellerGameDto` | 200, 400, 404 | UC-12 |
| E16 | POST | `/api/sellers/{sellerId}/games/{gameId}:publish` | Draft/Unlisted → OnSale | — | `SellerGameDto` | 200, 404, 422 | UC-12 |
| E17 | POST | `/api/sellers/{sellerId}/games/{gameId}:unlist` | OnSale → Unlisted | — | `SellerGameDto` | 200, 404, 422 | UC-12 |
| E18 | GET | `/api/sellers/{sellerId}/sales` | ยอดขายต่อเกม | — | `GameSalesDto[]` | 200, 404 | UC-13 |
| E19 | GET | `/api/bank/accounts/{accountNo}` | (demo) ยอดเงิน + 10 รายการล่าสุด | — | `BankAccountDto` | 200, 404 | UC-02 (demo support) |
| E20 | POST | `/api/bank/accounts/{accountNo}:deposit` | (demo) เติมเงินเข้าบัญชีจำลอง | `{ "amount": 1000.00 }` (> 0) | `BankAccountDto` | 200, 400, 404, 422 | UC-02 (demo support) |

### รายละเอียด error ที่สำคัญ
| Endpoint | กรณี | Status | `detail` (ตัวอย่าง) |
|---|---|---|---|
| E02 | `minPrice > maxPrice` หรือ `page < 1` หรือราคาติดลบ | 400 | `minPrice must not be greater than maxPrice` |
| E07 | `gameIds` ว่างหรือมี id ซ้ำ | 400 | `gameIds must not be empty or contain duplicates` |
| E07 | มี gameId ที่ไม่มีอยู่ | 404 | `Game 99 not found` |
| E07 | เกมไม่ได้ OnSale | 422 | `Game 7 is not on sale` |
| E07 | มีเกมอยู่ใน Game List แล้ว (รวม double click) | 409 | `Game 5 is already in your Game List` |
| E07 | บัญชี frozen / เงินไม่พอ | 422 | `Bank account is frozen` / `Insufficient funds: need 1748.00, balance 300.00` |
| E10, E11 | เกมไม่อยู่ใน Game List (รวม refund ครั้งที่สอง) | 404 | `Game 5 is not in your Game List` |
| E11 | ซื้อเกิน 14 วัน / เล่น ≥ 120 นาที (บันทึก Rejected แล้ว) | 422 | `Refund rejected: Played 150 minutes (must be < 120)` |
| E11 | บัญชี frozen ตอนคืนเงิน (ไม่บันทึกอะไร) | 422 | `Bank account is frozen` |
| E14, E15 | title ว่าง/ยาวเกิน, price ≤ 0 หรือทศนิยมเกิน 2 ตำแหน่ง, genreId ไม่มีจริง/ซ้ำ | 400 | `price must be greater than 0` |
| E15–E17 | เกมไม่มี หรือเป็นของ seller อื่น | 404 | `Game 9 not found for seller 2` |
| E16 | publish เกมที่ OnSale แล้ว หรือไม่มี genre | 422 | `Game is already on sale` |
| E17 | unlist เกมที่ไม่ได้ OnSale | 422 | `Only on-sale games can be unlisted` |
| E20 | amount ≤ 0 | 400 | `amount must be greater than 0` |
| E20 | บัญชี frozen | 422 | `Bank account is frozen` |

## 3. DTOs (request/response records)

| DTO | Fields |
|---|---|
| `GenreDto` | `id`, `name` |
| `GameSummaryDto` | `id`, `title`, `price`, `genres` (string[]), `sellerName` |
| `GameDetailDto` | `id`, `title`, `description`, `price`, `releaseDate`, `genres` (GenreDto[]), `sellerId`, `sellerName` |
| `CustomerDto` | `id`, `displayName`, `email`, `bankAccountNo`, `interestGenreIds` (int[]) |
| `BuyGamesRequest` | `gameIds` (int[]) |
| `OrderDto` | `orderId`, `orderedAt`, `totalAmount`, `items` (OrderItemDto[]), `balanceAfter` (ใส่เฉพาะตอนซื้อ, ประวัติเป็น null) |
| `OrderItemDto` | `orderItemId`, `gameId`, `title`, `unitPrice`, `refundedAt` (null = ยังไม่ refund) |
| `GameListEntryDto` | `gameId`, `title`, `addedAt`, `playtimeMinutes`, `refundDeadline` (= addedAt + 14 วัน), `isRefundable` |
| `PlayRequest` | `minutes` (int, 1–1440) |
| `RefundRequest` | `reason` (string, ไม่บังคับ, ≤ 500 ตัวอักษร) |
| `RefundResultDto` | `refundRequestId`, `status` ("Approved"), `amount`, `decisionNote`, `balanceAfter` |
| `RefundRequestDto` | `id`, `gameId`, `title`, `requestedAt`, `reason`, `playtimeMinutes`, `status` ("Approved"/"Rejected"), `decisionNote` |
| `SaveGameRequest` | `title`, `description` (null ได้), `price`, `releaseDate` (null ได้), `genreIds` (int[]) |
| `SellerGameDto` | `id`, `title`, `description`, `price`, `status` ("Draft"/"OnSale"/"Unlisted"), `releaseDate`, `genreIds`, `createdAt` |
| `GameSalesDto` | `gameId`, `title`, `status`, `unitsSold`, `unitsRefunded`, `revenue` (ผลรวม unit_price ที่ยังไม่ refund) |
| `DepositRequest` | `amount` (decimal > 0) |
| `BankAccountDto` | `accountNo`, `ownerName`, `balance`, `isFrozen`, `recentTransactions` (BankTransactionDto[], 10 ล่าสุด) |
| `BankTransactionDto` | `id`, `type` ("Debit"/"Credit"), `amount`, `reference`, `createdAt` |

ตัวอย่าง: `POST /api/customers/1/orders` body `{ "gameIds": [1, 5] }` → **201**
```json
{
  "orderId": 12,
  "orderedAt": "2026-12-03T06:15:00Z",
  "totalAmount": 1748.00,
  "items": [
    { "orderItemId": 20, "gameId": 1, "title": "Starfall Tactics", "unitPrice": 1289.00, "refundedAt": null },
    { "orderItemId": 21, "gameId": 5, "title": "Lantern Woods", "unitPrice": 459.00, "refundedAt": null }
  ],
  "balanceAfter": 3252.00
}
```

## 4. Controller-signature style (แบบตัวอย่างของอาจารย์)

ทุก controller มี `[ApiController]` และ `[Route("api")]`. ในโค้ดจริงจะเป็น `async Task<ActionResult<...>>` ที่นี่เขียนย่อให้อ่านง่าย. แต่ละบรรทัดติด use case ที่เรียกใช้

```csharp
// GenresController  (Services: GameSearchService)
[HttpGet("genres")]                                         // UC-01, UC-06, UC-11
public List<GenreDto> GetGenres()

// GamesController  (Services: GameSearchService)
[HttpGet("games")]                                          // UC-01
public List<GameSummaryDto> SearchGames(string? search, int? genreId, decimal? minPrice, decimal? maxPrice, int page = 1)

[HttpGet("games/{gameId}")]                                 // UC-01
public GameDetailDto GetGame(int gameId)

// CustomersController  (Services: GameSearchService, RefundService)
[HttpGet("customers/{customerId}")]                         // UC-06
public CustomerDto GetCustomer(int customerId)

[HttpPut("customers/{customerId}/interests")]               // UC-06
public List<GenreDto> SetInterests(int customerId, SetInterestsRequest request)

[HttpGet("customers/{customerId}/recommended-games")]       // UC-06
public List<GameSummaryDto> GetRecommendedGames(int customerId)

[HttpGet("customers/{customerId}/refund-requests")]         // UC-05
public List<RefundRequestDto> GetRefundRequests(int customerId)

// OrdersController  (Services: PurchaseService)
[HttpPost("customers/{customerId}/orders")]                 // UC-02
public OrderDto BuyGames(int customerId, BuyGamesRequest request)

[HttpGet("customers/{customerId}/orders")]                  // UC-07
public List<OrderDto> GetOrders(int customerId)

// GameListController  (Services: GameListService, RefundService)
[HttpGet("customers/{customerId}/game-list")]               // UC-03
public List<GameListEntryDto> GetGameList(int customerId)

[HttpPost("customers/{customerId}/game-list/{gameId}:play")]    // UC-04
public GameListEntryDto PlayGame(int customerId, int gameId, PlayRequest request)

[HttpPost("customers/{customerId}/game-list/{gameId}:refund")]  // UC-05
public RefundResultDto RefundGame(int customerId, int gameId, RefundRequest request)

// SellerGamesController  (Services: SellerGameService)
[HttpGet("sellers/{sellerId}/games")]                       // UC-11, UC-12
public List<SellerGameDto> GetSellerGames(int sellerId)

[HttpPost("sellers/{sellerId}/games")]                      // UC-11
public SellerGameDto AddGame(int sellerId, SaveGameRequest request)

[HttpPut("sellers/{sellerId}/games/{gameId}")]              // UC-12
public SellerGameDto EditGame(int sellerId, int gameId, SaveGameRequest request)

[HttpPost("sellers/{sellerId}/games/{gameId}:publish")]     // UC-12
public SellerGameDto PublishGame(int sellerId, int gameId)

[HttpPost("sellers/{sellerId}/games/{gameId}:unlist")]      // UC-12
public SellerGameDto UnlistGame(int sellerId, int gameId)

[HttpGet("sellers/{sellerId}/sales")]                       // UC-13
public List<GameSalesDto> GetSales(int sellerId)

// BankController  (Bank: IBankService)  -- demo support only
[HttpGet("bank/accounts/{accountNo}")]                      // UC-02 (demo)
public BankAccountDto GetAccount(string accountNo)

[HttpPost("bank/accounts/{accountNo}:deposit")]             // UC-02 (demo)
public BankAccountDto Deposit(string accountNo, DepositRequest request)
```

`SetInterestsRequest` = `{ genreIds: int[] }`

หมายเหตุสำหรับ backend-engineer: route แบบ `{gameId}:play` เป็น complex segment ของ ASP.NET Core ต้องทดสอบจริงตอน S2 ว่า match ได้ (รวมถึงเมื่อใส่ constraint `{gameId:int}:play`) ถ้าใช้ไม่ได้ต้องแจ้ง lead ก่อนเปลี่ยน route
