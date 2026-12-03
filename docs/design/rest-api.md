<!-- Design (Phase 2): REST API of GameStore (Domain Layer). Proposed by AI, approved by team 3 Dec 2026; changes need the team's OK through the lead. -->
# REST API: GameStore

> **สถานะ: ทีมอนุมัติแล้ว (3 Dec 2026)** ทั้งหมด **20 endpoints** การแก้ไขหลังจากนี้ต้องให้ทีมตกลงผ่าน lead ก่อน. รวม D21 (E20 วงเงินฝากสูงสุด) และ D22 (E15 เกม OnSale ต้องมี genre) ซึ่งทีมอนุมัติแล้ว (3 Dec 2026) ดูรายละเอียดใน `decisions.md`. **UI (D23, ทีมอนุมัติแล้ว 3 Dec 2026):** มี Web UI (Presentation Layer, static web ที่ `http://localhost:5090`) จึงเพิ่มคอลัมน์ **Screen** และตาราง screen → endpoints (ข้อ 2.1) โดย **ไม่เปลี่ยน endpoint ใด**. ไฟล์ `.http` และ Scalar UI (`/scalar`) ยังเรียกทุก endpoint ได้เหมือนเดิม

## 1. ข้อตกลงร่วม
- Base URL: `http://localhost:5080/api` ทุก request/response เป็น JSON (camelCase)
- CORS (D23): API อนุญาตเฉพาะ origin ใน config `Cors:AllowedOrigins` ใน `appsettings.json` ซึ่งเป็น**แหล่งเดียว** (ไม่มีค่า fallback ในโค้ด; ไม่ตั้งค่า = ไม่อนุญาต cross-origin เลย). dev: `["http://localhost:5090", "http://127.0.0.1:5090"]` (Web UI เปิดได้ทั้งสองแบบ). ไม่มี credentials และไม่ expose response header ใดเพิ่ม (UI อ่านแค่ JSON body)
- Route: resource URL + `:verb` สำหรับ action ที่ไม่ใช่ CRUD เช่น `game-list/{gameId}:refund`
- ไม่มี login (D1): id ของ customer / seller อยู่ใน URL
- เงินเป็น THB, ตัวเลขทศนิยม 2 ตำแหน่ง (เช่น `459.00`). เวลาเป็น ISO 8601 UTC (เช่น `2026-12-03T06:15:00Z`)
- enum ใน response เป็นชื่อ (`"OnSale"`, `"Approved"`) ส่วน DB เก็บเลข code (D19)
- Error เป็น **ProblemDetails** (`application/problem+json`, field `title`, `status`, `detail`)
- ตัวอย่างค่าในเอกสารนี้ (id, ชื่อเกม, ราคา, บัญชี, ยอดเงิน) มาจาก seed data (`SeedData.cs`) บน DB ที่เพิ่งสร้างใหม่

| Status | ใช้เมื่อ |
|---|---|
| 200 OK | อ่าน/แก้ไข/ทำ action สำเร็จ |
| 201 Created | สร้าง resource ใหม่ (order, game) พร้อม header `Location` (ดูหมายเหตุใต้ตาราง endpoint) |
| 400 Bad Request | ข้อมูลใน request ผิดรูปแบบ (ว่าง, ซ้ำ, ติดลบ, เกินขนาด, id ของ genre ไม่มีจริง) |
| 404 Not Found | customer / seller / game / account ไม่มี, เกมไม่อยู่ใน Game List, หรือเกมเป็นของ seller อื่น (D10) |
| 409 Conflict | ซื้อเกมที่มีอยู่แล้วใน Game List |
| 422 Unprocessable Entity | กฎธุรกิจไม่ผ่าน: เงินไม่พอ, บัญชี frozen, เกมไม่ได้ OnSale, refund ไม่ผ่านกฎ, เปลี่ยนสถานะเกมไม่ได้ |

## 2. Endpoint table

| # | Method | URL | ความหมาย | Request body | Response (สำเร็จ) | Status codes | UC | Screen (Web UI) |
|---|---|---|---|---|---|---|---|---|
| E01 | GET | `/api/genres` | รายการแนวเกมทั้งหมด เรียงตาม id | — | `GenreDto[]` | 200 | UC-01, UC-06, UC-11 | Store (filter), For you, Seller: Add / Edit game |
| E02 | GET | `/api/games?search=&genreId=&minPrice=&maxPrice=&page=` | ค้นหาเกม **OnSale เท่านั้น** ทุก parameter ไม่บังคับ, search = substring match แบบไม่สนตัวพิมพ์ (ILIKE) บนชื่อ, หน้าละ 20 เรียงตามชื่อ, page เริ่ม 1 | — | `GameSummaryDto[]` | 200, 400 | UC-01 | Store |
| E03 | GET | `/api/games/{gameId}` | รายละเอียดเกมที่ OnSale | — | `GameDetailDto` | 200, 404 | UC-01 | Game detail |
| E04 | GET | `/api/customers/{customerId}` | ข้อมูลลูกค้า + เลขบัญชี + ความสนใจ | — | `CustomerDto` | 200, 404 | UC-06 | Header (หา `bankAccountNo` ไว้แสดงยอดเงิน); For you; Bank (หา `bankAccountNo`) |
| E05 | PUT | `/api/customers/{customerId}/interests` | ตั้งความสนใจใหม่ทั้งชุด | `{ "genreIds": [1, 3] }` (`[]` = ล้างทั้งหมด) | `GenreDto[]` | 200, 400, 404 | UC-06 | For you (ปุ่ม Save interests) |
| E06 | GET | `/api/customers/{customerId}/recommended-games` | เกมแนะนำ (OnSale, genre ตรงความสนใจ, ยังไม่มี) สูงสุด 10 (D9) | — | `GameSummaryDto[]` | 200, 404 | UC-06 | For you |
| E07 | POST | `/api/customers/{customerId}/orders` | **ซื้อเกม**: ตัดเงิน + สร้าง order + เพิ่มเข้า Game List แบบ all-or-nothing | `{ "gameIds": [5, 8] }` | `OrderDto` | 201, 400, 404, 409, 422 | UC-02 | Game detail (ปุ่ม Buy now, 1 เกม); Cart (ปุ่ม Buy all, หลายเกม); For you (ปุ่ม Buy บนเกมแนะนำ, 1 เกม) |
| E08 | GET | `/api/customers/{customerId}/orders` | ประวัติการซื้อ ใหม่ก่อน | — | `OrderDto[]` | 200, 404 | UC-07 | Orders; My Game List (หาราคาที่จ่ายไว้แสดงใน confirm dialog ของ Refund) |
| E09 | GET | `/api/customers/{customerId}/game-list` | **Game List** ของลูกค้า | — | `GameListEntryDto[]` | 200, 404 | UC-03 | My Game List; Game detail (แสดง badge "In your Game List" แทนปุ่มซื้อ) |
| E10 | POST | `/api/customers/{customerId}/game-list/{gameId}:play` | เล่นเกม (จำลอง) เพิ่มเวลาเล่น | `{ "minutes": 30 }` (1–1440) | `GameListEntryDto` | 200, 400, 404 | UC-04 | My Game List (ปุ่ม Play) |
| E11 | POST | `/api/customers/{customerId}/game-list/{gameId}:refund` | **ขอคืนเงิน** ตามกฎ ≤ 14 วัน และ < 120 นาที | `{ "reason": "..." }` (ไม่บังคับ, body ว่างได้) | `RefundResultDto` | 200, 400, 404, 422 | UC-05 | My Game List (ปุ่ม Refund) |
| E12 | GET | `/api/customers/{customerId}/refund-requests` | ประวัติคำขอคืนเงิน (ทั้งอนุมัติและปฏิเสธ) ใหม่ก่อน | — | `RefundRequestDto[]` | 200, 404 | UC-05 | Refunds |
| E13 | GET | `/api/sellers/{sellerId}/games` | เกมทั้งหมดของ seller ทุกสถานะ | — | `SellerGameDto[]` | 200, 404 | UC-11, UC-12 | Seller: My games; Seller: Add / Edit game (โหมด Edit: โหลดเกมที่จะแก้ เพราะไม่มี endpoint อ่านเกมเดี่ยวของ seller) |
| E14 | POST | `/api/sellers/{sellerId}/games` | เพิ่มเกมใหม่ (Draft) | `SaveGameRequest` | `SellerGameDto` | 201, 400, 404 | UC-11 | Seller: Add / Edit game (โหมด Add, ปุ่ม Save) |
| E15 | PUT | `/api/sellers/{sellerId}/games/{gameId}` | แก้ข้อมูลเกม (status ไม่เปลี่ยน) | `SaveGameRequest` | `SellerGameDto` | 200, 400, 404 | UC-12 | Seller: Add / Edit game (โหมด Edit, ปุ่ม Save) |
| E16 | POST | `/api/sellers/{sellerId}/games/{gameId}:publish` | Draft/Unlisted → OnSale | — | `SellerGameDto` | 200, 404, 422 | UC-12 | Seller: My games (ปุ่ม Publish) |
| E17 | POST | `/api/sellers/{sellerId}/games/{gameId}:unlist` | OnSale → Unlisted | — | `SellerGameDto` | 200, 404, 422 | UC-12 | Seller: My games (ปุ่ม Unlist) |
| E18 | GET | `/api/sellers/{sellerId}/sales` | ยอดขายต่อเกม | — | `GameSalesDto[]` | 200, 404 | UC-13 | Seller: Sales |
| E19 | GET | `/api/bank/accounts/{accountNo}` | (demo) ยอดเงิน + 10 รายการล่าสุด | — | `BankAccountDto` | 200, 404 | UC-02 (demo support) | Header (balance chip); Bank |
| E20 | POST | `/api/bank/accounts/{accountNo}:deposit` | (demo) เติมเงินเข้าบัญชีจำลอง | `{ "amount": 1000.00 }` (> 0, ≤ 1000000.00, ทศนิยม ≤ 2) | `BankAccountDto` | 200, 400, 404, 422 | UC-02 (demo support) | Bank (ปุ่ม Deposit) |

### 2.1 Screen → endpoints (Web UI, D23)
ทุกหน้าจอใช้ id จากตัวเลือก "demo account" (customer 1–3 / seller 1–2 จาก seed, เขียนตายตัวใน JavaScript เพราะไม่มี endpoint list และไม่มี login, D1). error แสดงจาก field `detail` ของ ProblemDetails. ชื่อหน้าจอและปุ่มใช้ตามที่ UI แสดงจริง (เมนูใน `app.js`, ปุ่มในไฟล์ `.js` ของแต่ละหน้า และ `src/GameStore.PresentationLayer/SCREEN-FLOW.md`). คำว่า "Seller:" นำหน้าเป็นแค่ป้ายบอกว่าเป็นหน้าของ seller (เมนูของ seller เขียนว่า "My games", "Add game", "Sales")

| Screen | ใครใช้ | Endpoints | UC |
|---|---|---|---|
| Header (แถบบนทุกหน้าของ customer: ตัวเลือก demo account + balance chip) โหลดตอนเปิดเว็บ, ตอนเปลี่ยน account และหลังซื้อสำเร็จ | Customer | E04 (หา `bankAccountNo`), E19 (ยอดเงิน) | UC-02 (demo support) |
| Store (ค้นหา, filter genre/ราคา, แบ่งหน้า) | Customer | E01, E02 | UC-01 |
| Game detail (ปุ่ม Buy now, Add to cart; ถ้ามีเกมแล้วแสดง badge "In your Game List" แทนปุ่ม) | Customer | E03, E09 (เช็คว่ามีเกมแล้ว), E07 (Buy now) | UC-01, UC-02, UC-03 |
| Cart (ตะกร้าเก็บใน browser `localStorage`, ปุ่ม Buy all ซื้อทุกเกมใน order เดียว) | Customer | E07 | UC-02 |
| My Game List (ปุ่ม Play + ช่องนาที, ปุ่ม Refund + ช่อง reason + confirm dialog แสดงราคาที่จ่าย) | Customer | E09, E08 (ราคาที่จ่าย เพราะ `GameListEntryDto` ไม่มีราคา), E10, E11 | UC-03, UC-04, UC-05 |
| Orders | Customer | E08 | UC-07 |
| Refunds (ประวัติคำขอคืนเงิน ทั้งอนุมัติและปฏิเสธ) | Customer | E12 | UC-05 |
| Bank (ยอดเงิน, รายการล่าสุด, ปุ่ม Deposit) | Customer | E04, E19, E20 | UC-02 (demo support) |
| For you (หัวข้อในหน้า "Interests and recommendations": ปุ่ม Save interests, ปุ่ม Buy บนเกมแนะนำ) | Customer | E04, E01, E05, E06, E07 (Buy) | UC-06, UC-02 |
| Seller: My games (ปุ่ม Publish, Unlist, Edit, Add game) | Seller | E13, E16, E17 | UC-11, UC-12 |
| Seller: Add / Edit game (ปุ่ม Save) | Seller | E01, E14 (Add), E15 (Edit), E13 (โหมด Edit: โหลดเกมที่จะแก้) | UC-11, UC-12 |
| Seller: Sales | Seller | E18 | UC-13 |

ทุก endpoint (E01–E20) มีอย่างน้อย 1 หน้าจอเรียก. ตะกร้า (Cart) ไม่มีตารางหรือ endpoint ของตัวเอง: เป็นแค่รายการ gameId ในหน้าเว็บ แล้วส่งครั้งเดียวผ่าน E07 (ไม่เปลี่ยน design)

**Header `Location` ของ 201:** ไม่มี endpoint อ่าน order เดี่ยว หรือเกมของ seller เดี่ยว จึงชี้ไปที่ collection ที่มี resource ใหม่อยู่
- E07 → `Location: /api/customers/{customerId}/orders` (ประวัติการซื้อ E08)
- E14 → `Location: /api/sellers/{sellerId}/games` (เกมของ seller E13)

**การค้นหา E02 (D20):** `search` เป็น substring match ไม่สนตัวพิมพ์เล็กใหญ่ (`ILIKE '%คำค้น%'`, ตัดช่องว่างหน้าหลังก่อน) ตัวอักษร `%` และ `_` ที่ผู้ใช้พิมพ์ถือเป็น **ตัวอักษรธรรมดา** (escape แล้ว ไม่ใช่ wildcard) เช่น `search=100%` หาเกมที่ชื่อมีคำว่า "100%" จริงๆ. `genreId` ที่ไม่มีอยู่ = ผลว่าง (200) ไม่ใช่ error

**ลำดับการตรวจของ E07 (ซื้อเกม):** ตรวจตามลำดับนี้ เจอข้อแรกที่ไม่ผ่านก็ตอบทันที และยังไม่มีเงินเคลื่อนไหวจนถึงขั้นธนาคาร
1. 400: `gameIds` ว่าง / ไม่ส่งมา / มี id ซ้ำ
2. 404: customer ไม่มี แล้วจึง gameId ที่ไม่มี (ตามลำดับใน request)
3. 422: เกมที่ไม่ได้ OnSale
4. 409: เกมที่อยู่ใน Game List แล้ว
5. 422: ธนาคาร (บัญชี frozen / เงินไม่พอ) ภายใน transaction แล้ว rollback

### รายละเอียด error
| Endpoint | กรณี | Status | `detail` (ข้อความจริงจากโค้ด / ตัวอย่างจาก seed data) |
|---|---|---|---|
| E02 | `page < 1` | 400 | `page must be 1 or greater` |
| E02 | `minPrice` หรือ `maxPrice` ติดลบ | 400 | `minPrice and maxPrice must not be negative` |
| E02 | `minPrice > maxPrice` | 400 | `minPrice must not be greater than maxPrice` |
| E03 | เกมไม่มี หรือไม่ได้ OnSale (เช่น 17 Unlisted, 18 Draft) | 404 | `Game 18 not found` |
| E04–E12 | customer ไม่มี | 404 | `Customer 99 not found` |
| E05 | ไม่ส่ง `genreIds` (missing/null) | 400 | `genreIds is required (use [] to clear all interests)` |
| E05 | `genreIds` มี id ซ้ำ | 400 | `genreIds must not contain duplicates` |
| E05 | genre id ไม่มีจริง | 400 | `Genre 99 does not exist` |
| E07 | `gameIds` ว่างหรือมี id ซ้ำ | 400 | `gameIds must not be empty or contain duplicates` |
| E07 | มี gameId ที่ไม่มีอยู่ | 404 | `Game 99 not found` |
| E07 | เกมไม่ได้ OnSale | 422 | `Game 17 is not on sale` |
| E07 | มีเกมอยู่ใน Game List แล้ว (customer 1 มีเกม 1 จาก seed) | 409 | `Game 1 is already in your Game List` |
| E07 | บัญชี frozen (customer 3) | 422 | `Bank account is frozen` |
| E07 | เงินไม่พอ (customer 2 ยอด 50.00 ซื้อเกม 5) | 422 | `Insufficient funds: need 890.00, balance 50.00` |
| E10 | `minutes` ไม่ส่งมา, < 1 หรือ > 1440 (ตรวจก่อน 404) | 400 | `minutes must be between 1 and 1440` |
| E10, E11 | เกมไม่อยู่ใน Game List (รวม refund ครั้งที่สอง) | 404 | `Game 5 is not in your Game List` |
| E11 | `reason` ยาวเกิน 500 ตัวอักษร (หลังตัดช่องว่าง, ตรวจก่อน 404) | 400 | `reason must be at most 500 characters` |
| E11 | ซื้อเกิน 14 วัน / เล่น ≥ 120 นาที (บันทึก Rejected แล้ว) | 422 | `Refund rejected: Played 150 minutes (must be < 120)` |
| E11 | บัญชี frozen ตอนคืนเงิน (ไม่บันทึกอะไร) | 422 | `Bank account is frozen` |
| E13, E14, E18 | seller ไม่มี | 404 | `Seller 99 not found` |
| E14, E15 | title ว่าง (หลังตัดช่องว่าง) | 400 | `title must not be empty` |
| E14, E15 | title ยาวเกิน 150 ตัวอักษร | 400 | `title must be at most 150 characters` |
| E14, E15 | price ≤ 0 | 400 | `price must be greater than 0` |
| E14, E15 | price ทศนิยมเกิน 2 ตำแหน่ง | 400 | `price must have at most 2 decimal places` |
| E14, E15 | price เกินขนาด numeric(12,2) | 400 | `price must be at most 9999999999.99` |
| E14, E15 | `genreIds` มี id ซ้ำ | 400 | `genreIds must not contain duplicates` |
| E14, E15 | genre id ไม่มีจริง | 400 | `Genre 99 does not exist` |
| E15 | แก้เกมที่ **OnSale** ให้ไม่มี genre (`genreIds` เป็น `[]` หรือไม่ส่งมา) (D22) | 400 | `An on-sale game needs at least one genre` |
| E15–E17 | เกมไม่มี หรือเป็นของ seller อื่น (เกม 9 เป็นของ seller 1) | 404 | `Game 9 not found for seller 2` |
| E16 | publish เกมที่ OnSale แล้ว | 422 | `Game is already on sale` |
| E16 | publish เกมที่ไม่มี genre | 422 | `A game needs at least one genre before publishing` |
| E17 | unlist เกมที่ไม่ได้ OnSale | 422 | `Only on-sale games can be unlisted` |
| E19, E20 | บัญชีไม่มี | 404 | `Bank account 999-9-99999-9 not found` |
| E20 | amount ≤ 0 | 400 | `amount must be greater than 0` |
| E20 | amount ทศนิยมเกิน 2 ตำแหน่ง | 400 | `amount must have at most 2 decimal places` |
| E20 | amount > 1,000,000.00 (D21: กัน numeric(12,2) overflow ที่จะกลายเป็น 500) | 400 | `amount must not be greater than 1000000.00` |
| E20 | บัญชี frozen (`345-6-78901-2`) | 422 | `Bank account is frozen` |

หมายเหตุลำดับการตรวจ: E14 ตรวจ seller (404) ก่อนข้อมูล (400); E15 ตรวจว่าเกมเป็นของ seller (404) ก่อน แล้วจึงตรวจข้อมูล (400) โดยเงื่อนไข D22 ตรวจหลังสุด; E05 ตรวจ customer (404) ก่อน genreIds (400); E10 และ E11 ตรวจ body (400) ก่อน customer/Game List (404); E20 ตรวจ amount (400 ตามลำดับในตาราง) ก่อนบัญชี (404/422). เกม Draft และ Unlisted ไม่มี genre ได้ (D22 ใช้เฉพาะ OnSale)

## 3. DTOs (request/response records)

| DTO | Fields |
|---|---|
| `GenreDto` | `id`, `name` |
| `GameSummaryDto` | `id`, `title`, `price`, `genres` (string[]), `sellerName` |
| `GameDetailDto` | `id`, `title`, `description`, `price`, `releaseDate`, `genres` (GenreDto[]), `sellerId`, `sellerName` |
| `CustomerDto` | `id`, `displayName`, `email`, `bankAccountNo`, `interestGenreIds` (int[]) |
| `SetInterestsRequest` | `genreIds` (int[], ต้องส่ง; `[]` = ล้างความสนใจทั้งหมด) |
| `BuyGamesRequest` | `gameIds` (int[]) |
| `OrderDto` | `orderId`, `orderedAt`, `totalAmount`, `items` (OrderItemDto[]), `balanceAfter` (ใส่เฉพาะตอนซื้อ, ประวัติเป็น null) |
| `OrderItemDto` | `orderItemId`, `gameId`, `title`, `unitPrice`, `refundedAt` (null = ยังไม่ refund) |
| `GameListEntryDto` | `gameId`, `title`, `addedAt`, `playtimeMinutes`, `refundDeadline` (= addedAt + 14 วัน), `isRefundable` |
| `PlayRequest` | `minutes` (int, 1–1440; ไม่ส่ง = 400 เหมือน 0) |
| `RefundRequest` | `reason` (string, ไม่บังคับ, ≤ 500 ตัวอักษร; ว่าง/มีแต่ช่องว่าง = เก็บเป็น NULL; ส่ง body ว่างได้) |
| `RefundResultDto` | `refundRequestId`, `status` ("Approved"), `amount`, `decisionNote`, `balanceAfter` |
| `RefundRequestDto` | `id`, `gameId`, `title`, `requestedAt`, `reason`, `playtimeMinutes`, `status` ("Approved"/"Rejected"), `decisionNote` |
| `SaveGameRequest` | `title` (≤ 150), `description` (null ได้), `price` (> 0, ≤ 9999999999.99, ทศนิยม ≤ 2), `releaseDate` (null ได้), `genreIds` (int[]; ไม่ส่ง = `[]`; เกม OnSale ต้องมี ≥ 1, D22) |
| `SellerGameDto` | `id`, `title`, `description`, `price`, `status` ("Draft"/"OnSale"/"Unlisted"), `releaseDate`, `genreIds`, `createdAt` |
| `GameSalesDto` | `gameId`, `title`, `status`, `unitsSold`, `unitsRefunded`, `revenue` (ผลรวม unit_price ที่ยังไม่ refund) |
| `DepositRequest` | `amount` (decimal > 0, ≤ 1000000.00, ทศนิยม ≤ 2) |
| `BankAccountDto` | `accountNo`, `ownerName`, `balance`, `isFrozen`, `recentTransactions` (BankTransactionDto[], 10 ล่าสุด) |
| `BankTransactionDto` | `id`, `type` ("Debit"/"Credit"), `amount`, `reference`, `createdAt` |

ตัวอย่าง (DB ใหม่จาก seed): customer 1 (Somchai, บัญชี `123-4-56789-0` ยอด 20000.00) ซื้อเกม 5 (Ember Blade Chronicles 890.00) และเกม 8 (Tidal Cipher 249.00)

`POST /api/customers/1/orders` body `{ "gameIds": [5, 8] }` → **201**, `Location: /api/customers/1/orders`
```json
{
  "orderId": 2,
  "orderedAt": "2026-12-03T06:15:00Z",
  "totalAmount": 1139.00,
  "items": [
    { "orderItemId": 2, "gameId": 5, "title": "Ember Blade Chronicles", "unitPrice": 890.00, "refundedAt": null },
    { "orderItemId": 3, "gameId": 8, "title": "Tidal Cipher", "unitPrice": 249.00, "refundedAt": null }
  ],
  "balanceAfter": 18861.00
}
```
(order 1 และ order item 1 เป็นของ seed: customer 1 ซื้อเกม 1 Starfall Tactics 459.00 เมื่อ 10 Nov 2026 จึงเป็นตัวอย่าง "refund เกิน 14 วัน")

ตัวอย่าง refund ที่อนุมัติ: หลังซื้อข้างบนแล้วเล่นเกม 5 ไป 30 นาที `POST /api/customers/1/game-list/5:refund` body `{ "reason": "Not my style" }` → **200**
```json
{
  "refundRequestId": 1,
  "status": "Approved",
  "amount": 890.00,
  "decisionNote": "Bought within 14 days and played 30 minutes (< 120)",
  "balanceAfter": 19751.00
}
```

## 4. Controller-signature style (แบบตัวอย่างของอาจารย์)

ทุก controller มี `[ApiController]` และ `[Route("api")]` และรับ service ผ่าน constructor. ในโค้ดจริงจะเป็น `async Task<ActionResult<...>>` ที่นี่เขียนย่อให้อ่านง่าย. แต่ละบรรทัดติด endpoint และ use case

| Controller | Endpoints | Services ที่ใช้ |
|---|---|---|
| `GenresController` | E01 | `GameSearchService` |
| `GamesController` | E02, E03 | `GameSearchService` |
| `CustomersController` | E04, E05, E06, E12 | `GameSearchService`, `InterestService`, `RecommendationService`, `RefundService` |
| `OrdersController` | E07, E08 | `PurchaseService`, `OrderHistoryService` |
| `GameListController` | E09, E10, E11 | `GameListService`, `RefundService` |
| `SellerGamesController` | E13–E18 | `SellerGameService`, `SellerSalesService` |
| `BankController` | E19, E20 | `BankDemoService` (ซึ่งเรียก `IBankService`) |

```csharp
// GenresController  (Services: GameSearchService)
[HttpGet("genres")]                                         // E01  UC-01, UC-06, UC-11
public List<GenreDto> GetGenres()

// GamesController  (Services: GameSearchService)
[HttpGet("games")]                                          // E02  UC-01
public List<GameSummaryDto> SearchGames(string? search, int? genreId, decimal? minPrice, decimal? maxPrice, int page = 1)

[HttpGet("games/{gameId}")]                                 // E03  UC-01
public GameDetailDto GetGame(int gameId)

// CustomersController  (Services: GameSearchService, InterestService, RecommendationService, RefundService)
[HttpGet("customers/{customerId}")]                         // E04  UC-06  -> GameSearchService
public CustomerDto GetCustomer(int customerId)

[HttpPut("customers/{customerId}/interests")]               // E05  UC-06  -> InterestService
public List<GenreDto> SetInterests(int customerId, SetInterestsRequest request)

[HttpGet("customers/{customerId}/recommended-games")]       // E06  UC-06  -> RecommendationService
public List<GameSummaryDto> GetRecommendedGames(int customerId)

[HttpGet("customers/{customerId}/refund-requests")]         // E12  UC-05  -> RefundService
public List<RefundRequestDto> GetRefundRequests(int customerId)

// OrdersController  (Services: PurchaseService, OrderHistoryService)
[HttpPost("customers/{customerId}/orders")]                 // E07  UC-02  -> PurchaseService; 201 + Location
public OrderDto BuyGames(int customerId, BuyGamesRequest request)

[HttpGet("customers/{customerId}/orders")]                  // E08  UC-07  -> OrderHistoryService
public List<OrderDto> GetOrders(int customerId)

// GameListController  (Services: GameListService, RefundService)
[HttpGet("customers/{customerId}/game-list")]               // E09  UC-03  -> GameListService
public List<GameListEntryDto> GetGameList(int customerId)

[HttpPost("customers/{customerId}/game-list/{gameId}:play")]    // E10  UC-04  -> GameListService
public GameListEntryDto PlayGame(int customerId, int gameId, PlayRequest request)

[HttpPost("customers/{customerId}/game-list/{gameId}:refund")]  // E11  UC-05  -> RefundService
public RefundResultDto RefundGame(int customerId, int gameId,
    [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] RefundRequest? request)  // empty body allowed

// SellerGamesController  (Services: SellerGameService, SellerSalesService)
[HttpGet("sellers/{sellerId}/games")]                       // E13  UC-11, UC-12  -> SellerGameService
public List<SellerGameDto> GetSellerGames(int sellerId)

[HttpPost("sellers/{sellerId}/games")]                      // E14  UC-11  -> SellerGameService; 201 + Location
public SellerGameDto AddGame(int sellerId, SaveGameRequest request)

[HttpPut("sellers/{sellerId}/games/{gameId}")]              // E15  UC-12  -> SellerGameService
public SellerGameDto EditGame(int sellerId, int gameId, SaveGameRequest request)

[HttpPost("sellers/{sellerId}/games/{gameId}:publish")]     // E16  UC-12  -> SellerGameService
public SellerGameDto PublishGame(int sellerId, int gameId)

[HttpPost("sellers/{sellerId}/games/{gameId}:unlist")]      // E17  UC-12  -> SellerGameService
public SellerGameDto UnlistGame(int sellerId, int gameId)

[HttpGet("sellers/{sellerId}/sales")]                       // E18  UC-13  -> SellerSalesService
public List<GameSalesDto> GetSales(int sellerId)

// BankController  (Services: BankDemoService -> IBankService)  -- demo support only
[HttpGet("bank/accounts/{accountNo}")]                      // E19  UC-02 (demo)
public BankAccountDto GetAccount(string accountNo)

[HttpPost("bank/accounts/{accountNo}:deposit")]             // E20  UC-02 (demo)
public BankAccountDto Deposit(string accountNo, DepositRequest request)
```

หมายเหตุ: route แบบ `{gameId}:play` เป็น complex segment ของ ASP.NET Core โค้ดจริงใช้ `{gameId}:play` / `{gameId}:refund` / `{gameId}:publish` / `{gameId}:unlist` และ `{accountNo}:deposit` โดยไม่มี route constraint
