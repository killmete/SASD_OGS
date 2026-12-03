<!-- Design (Phase 2): use cases of GameStore. Proposed by AI, approved by team 3 Dec 2026; changes need the team's OK through the lead. -->
# Use Cases: GameStore (Group 4, Problem B)

> **สถานะ: ทีมอนุมัติแล้ว (3 Dec 2026)** ทีมเป็นเจ้าของ design และเป็นผู้ตัดสินใจ การแก้ไขหลังจากนี้ต้องให้ทีมตกลงผ่าน lead. ทุกจุดที่ต่างจาก starting design ใน PROMPT.md §8 มีบันทึกใน `decisions.md`

## 1. Actors

| Actor | ประเภท | คำอธิบาย |
|---|---|---|
| Customer | Primary (คน) | ลูกค้าที่ค้นหา ซื้อ เล่น (จำลอง) และขอคืนเงินเกม มีบัญชีธนาคารจำลอง 1 บัญชี |
| Seller | Primary (คน) | ผู้ขายที่เพิ่มเกม แก้ไข เผยแพร่ (publish) / ถอนออกจากร้าน (unlist) และดูยอดขาย |
| Simulated Bank | Secondary (ระบบ) | ธนาคารจำลอง ตัดเงิน (Debit) ตอนซื้อ และคืนเงิน (Credit) ตอน refund ในเฟสนี้อยู่ใน DB เดียวกัน (ดู D2) |
| Admin | Primary (คน), **Next phase** | ผู้ดูแลระบบที่อนุมัติเกมใหม่ ยังไม่ทำในเฟสนี้ |

ไม่มี login ในเฟสนี้ (D1) จึงระบุตัวผู้ใช้ด้วย id ใน URL เช่น `/api/customers/1/...`. ใน Web UI (D23) ผู้ใช้เลือก "demo account" (customer 1–3 / seller 1–2 จาก seed) แล้ว UI เอา id นั้นใส่ใน URL. แต่ละ use case ด้านล่างมีแถว "Screen" บอกหน้าจอที่ใช้ (รายละเอียดใน `rest-api.md` ข้อ 2.1)

## 2. Use-case table

| ID | Use case | Level | Actor | Requirement | Priority |
|---|---|---|---|---|---|
| UC-00 | Shop for and own games | Kite | Customer | R1, R2 | — |
| UC-01 | Browse and search games | Sea | Customer | R1, O2 | Must |
| UC-02 | Buy games | Sea | Customer, Simulated Bank | R1 | Must |
| UC-03 | View Game List | Sea | Customer | R2 | Must |
| UC-04 | Play a game (simulated playtime) | Sea | Customer | R2 (supports O3) | Should |
| UC-05 | Request a refund | Sea | Customer, Simulated Bank | O3 | Should |
| UC-06 | Set interests and see recommended games | Sea | Customer | O2 | Should |
| UC-07 | View order history | Sea | Customer | R1 | Could |
| UC-10 | Sell games | Kite | Seller | O1 | — |
| UC-11 | Add a game | Sea | Seller | O1 | Should |
| UC-12 | Edit, publish or unlist a game | Sea | Seller | O1 | Should |
| UC-13 | View sales | Sea | Seller | O1 | Could |
| UC-20 | Register / log in (JWT) | Sea | Customer, Seller | — | Next phase |
| UC-21 | Manage wishlist | Sea | Customer | — | Next phase |
| UC-22 | Write a game review | Sea | Customer | — | Next phase |
| UC-23 | Approve new games | Sea | Admin | O1 | Next phase |
| UC-24 | Set discounts | Sea | Seller | — | Next phase |

- Kite level (summary): UC-00 รวม UC-01 ถึง UC-07, UC-10 รวม UC-11 ถึง UC-13
- Demo support (ไม่ใช่ use case ของร้าน แต่ต้องใช้ตอน demo): ดูยอดเงินและเติมเงินบัญชีธนาคารจำลอง (`GET /api/bank/accounts/{accountNo}`, `:deposit`) ผูกกับ UC-02. เติมเงินได้ครั้งละ > 0 ถึง 1,000,000.00 บาท ทศนิยมไม่เกิน 2 ตำแหน่ง (D21)

## 3. Use case text (Must และ Should, Sea level)

---
### UC-01 Browse and search games
| หัวข้อ | รายละเอียด |
|---|---|
| Level | Sea (user goal) |
| Primary actor | Customer |
| Secondary actors | — |
| Requirement | R1, O2 |
| Preconditions | มีเกมสถานะ OnSale อย่างน้อย 1 เกม (มีใน seed data) |
| Trigger | Customer ต้องการหาเกมที่จะซื้อ |
| Screen (Web UI, D23) | Store (ค้นหา/filter/แบ่งหน้า) → Game detail (ถ้ามีเกมแล้วแสดง badge "In your Game List" โดยเรียก E09 เพิ่ม) |

**Main success scenario**
1. Customer ขอรายการ genre ทั้งหมด (`GET /api/genres`)
2. Customer ค้นหาเกมด้วยคำในชื่อเกม และ/หรือ genre และ/หรือ ช่วงราคา (`GET /api/games?search=&genreId=&minPrice=&maxPrice=&page=`)
3. ระบบคืนรายการเกมที่ **OnSale เท่านั้น** ที่ตรงเงื่อนไข เรียงตามชื่อ หน้าละ 20 รายการ (ค้นหาชื่อแบบ substring ไม่สนตัวพิมพ์เล็กใหญ่ ด้วย ILIKE; `%` และ `_` ที่พิมพ์มาถือเป็นตัวอักษรธรรมดา ไม่ใช่ wildcard, D20)
4. Customer เลือกเกม แล้วขอดูรายละเอียด (`GET /api/games/{gameId}`)
5. ระบบคืนรายละเอียดเกม: ชื่อ คำอธิบาย ราคา (THB) genre ชื่อผู้ขาย วันวางขาย

**Extensions**
- 2a. `page < 1`, `minPrice`/`maxPrice` ติดลบ หรือ `minPrice > maxPrice` → 400 Bad Request
- 2b. `genreId` ไม่มีอยู่จริง → คืนรายการว่าง (200) ไม่ถือเป็น error
- 3a. ไม่มีเกมตรงเงื่อนไข → คืนรายการว่าง (200)
- 4a. เกมไม่มีอยู่ หรือไม่ได้ OnSale (Draft/Unlisted) → 404 Not Found (หน้าร้านไม่แสดงเกมที่ไม่ได้ขาย, D15)

**Postconditions** ไม่มีข้อมูลเปลี่ยน (read-only)

**Endpoints used** `GET /api/genres`, `GET /api/games`, `GET /api/games/{gameId}`

---
### UC-02 Buy games
| หัวข้อ | รายละเอียด |
|---|---|
| Level | Sea (user goal) |
| Primary actor | Customer |
| Secondary actors | Simulated Bank |
| Requirement | R1 |
| Preconditions | Customer มีอยู่และผูกกับบัญชีธนาคารจำลอง; เกมที่จะซื้อเป็น OnSale |
| Trigger | Customer สั่งซื้อเกม 1 เกมหรือมากกว่าในครั้งเดียว (checkout) |
| Screen (Web UI, D23) | Game detail (ปุ่ม Buy now, 1 เกม), Cart (ปุ่ม Buy all, หลายเกม) หรือ For you (ปุ่ม Buy บนเกมแนะนำ); ยอดเงินแสดงที่ Header (E04 + E19) และดู/เติมเงินที่ Bank (ปุ่ม Deposit) |

**Main success scenario**
1. Customer ส่งคำสั่งซื้อ `POST /api/customers/{customerId}/orders` body `{ "gameIds": [5, 8] }`
2. ระบบตรวจตามลำดับ: รายการ gameIds ไม่ว่างและไม่ซ้ำ → customer มีอยู่ → ทุกเกมมีอยู่ → ทุกเกม OnSale → ยังไม่อยู่ใน Game List ของ customer (ลำดับ extension: 2b, 2a, 2c, 2d, 2e)
3. ระบบคำนวณยอดรวม = ผลรวม **ราคาปัจจุบันจาก database** (ไม่เชื่อราคาจาก request)
4. ระบบเริ่ม database transaction เดียว (all-or-nothing):
   1. insert `orders` (ได้ order id)
   2. เรียก Simulated Bank ให้ Debit ยอดรวม จากบัญชีของ customer, reference `ORDER-{orderId}` (bank เขียน `bank_transactions` 1 แถว)
   3. insert `order_items` ทีละเกม เก็บ `unit_price` = ราคาที่จ่ายจริง
   4. insert `game_list_entries` ทีละเกม (playtime 0)
   5. commit
5. ระบบคืน 201 Created (`Location: /api/customers/{customerId}/orders`) พร้อมใบสั่งซื้อ (order id, รายการเกม, ราคาที่จ่าย, ยอดรวม, ยอดเงินคงเหลือในบัญชี)

**Extensions**
- 2a. Customer ไม่มีอยู่ → 404
- 2b. `gameIds` ว่าง หรือมี id ซ้ำกัน → 400
- 2c. มี gameId ที่ไม่มีอยู่จริง → 404 (บอก id ที่ไม่พบ)
- 2d. มีเกมที่ไม่ได้ OnSale (Draft/Unlisted) → 422 `Game {gameId} is not on sale`
- 2e. มีเกมที่อยู่ใน Game List แล้ว → 409 Conflict ไม่ตัดเงิน
- 4.2a. บัญชีถูกอายัด (frozen) → rollback ทั้งหมด → 422 "Bank account is frozen" ไม่มี order เกิดขึ้น (D4)
- 4.2b. ยอดเงินไม่พอ → rollback ทั้งหมด → 422 "Insufficient funds" ยอดเงินไม่เปลี่ยน ไม่มี order
- 4.4a. กดซื้อซ้ำพร้อมกัน (double click) → transaction ที่สองชน unique `(customer_id, game_id)` ของ `game_list_entries` → rollback → 409 (ตัดเงินครั้งเดียว). ถ้ายอดเงินพอซื้อได้แค่ชุดเดียว request ที่สองอาจล้มตั้งแต่ขั้น Debit (4.2b) และได้ **422 "Insufficient funds"** แทน 409; ไม่ว่ากรณีไหน **เงินถูกตัดครั้งเดียว** และได้ order เดียว

**Postconditions** (สำเร็จ) มี 1 order, order_items ตามจำนวนเกม, เกมทั้งหมดอยู่ใน Game List, ยอดเงินลดลงเท่ายอดรวม และมี bank_transactions ประเภท Debit 1 แถว. (ล้มเหลว) ไม่มีอะไรเปลี่ยนเลย

**Endpoints used** `POST /api/customers/{customerId}/orders`; demo support: `GET /api/bank/accounts/{accountNo}`, `POST /api/bank/accounts/{accountNo}:deposit`

---
### UC-03 View Game List
| หัวข้อ | รายละเอียด |
|---|---|
| Level | Sea (user goal) |
| Primary actor | Customer |
| Secondary actors | — |
| Requirement | R2 |
| Preconditions | Customer มีอยู่ |
| Trigger | Customer ต้องการดูเกมที่ตัวเองเป็นเจ้าของ |
| Screen (Web UI, D23) | My Game List |

**Main success scenario**
1. Customer ขอ `GET /api/customers/{customerId}/game-list`
2. ระบบอ่าน `game_list_entries` ของ customer พร้อมชื่อเกม
3. ระบบคืนรายการ: gameId, title, addedAt (วันที่ซื้อ), playtimeMinutes, refundDeadline (= addedAt + 14 วัน) และ isRefundable (คำนวณด้วยกฎ refund ณ เวลาปัจจุบัน) เรียงตาม addedAt ล่าสุดก่อน

**Extensions**
- 1a. Customer ไม่มีอยู่ → 404
- 3a. ยังไม่มีเกม → รายการว่าง (200)
- 3b. เกมที่ seller unlist แล้วยังอยู่ใน Game List ตามปกติ (เป็นเจ้าของแล้ว, D12)

**Postconditions** ไม่มีข้อมูลเปลี่ยน

**Endpoints used** `GET /api/customers/{customerId}/game-list`

---
### UC-04 Play a game (simulated playtime)
| หัวข้อ | รายละเอียด |
|---|---|
| Level | Sea (user goal) |
| Primary actor | Customer |
| Secondary actors | — |
| Requirement | R2 (และใช้ประกอบกฎ refund O3) |
| Preconditions | เกมอยู่ใน Game List ของ customer |
| Trigger | Customer "เล่น" เกม (ไม่มีตัวเกมจริง จึงส่งจำนวนนาทีที่เล่นมาแทน) |
| Screen (Web UI, D23) | My Game List (ปุ่ม Play + ช่องจำนวนนาที) |

**Main success scenario**
1. Customer ส่ง `POST /api/customers/{customerId}/game-list/{gameId}:play` body `{ "minutes": 30 }`
2. ระบบตรวจว่า minutes อยู่ระหว่าง 1 ถึง 1440 (1 วัน)
3. ระบบบวก minutes เข้า `game_list_entries.playtime_minutes`
4. ระบบคืน 200 พร้อม entry ที่อัปเดตแล้ว (playtime ใหม่, isRefundable)

**Extensions**
- 1a. Customer ไม่มีอยู่ หรือเกมไม่อยู่ใน Game List → 404
- 2a. ไม่ส่ง minutes, minutes ≤ 0 หรือ > 1440 → 400 `minutes must be between 1 and 1440` (ตรวจก่อน 1a)

**Postconditions** playtime_minutes เพิ่มขึ้นตาม minutes

**Endpoints used** `POST /api/customers/{customerId}/game-list/{gameId}:play`

---
### UC-05 Request a refund
| หัวข้อ | รายละเอียด |
|---|---|
| Level | Sea (user goal) |
| Primary actor | Customer |
| Secondary actors | Simulated Bank |
| Requirement | O3 |
| Preconditions | เกมอยู่ใน Game List ของ customer |
| Trigger | Customer ขอคืนเงินเกม |
| Screen (Web UI, D23) | My Game List (ช่อง reason + ปุ่ม Refund → confirm dialog แสดงราคาที่จ่าย ซึ่ง UI หาจาก E08 เพราะ Game List ไม่มีราคา) → ผลดูได้ที่ Refunds |

**กฎ refund (แบบ Steam):** อนุมัติเมื่อ **ซื้อมาไม่เกิน 14 วัน** (`now - added_at <= 14 วัน`) **และ** **เล่นน้อยกว่า 120 นาที** (`playtime_minutes < 120`). เป็น pure method เดียว `RefundRule.Check(purchasedAt, now, playtimeMinutes)`, เวลา "now" มาจาก `TimeProvider`

**Main success scenario**
1. Customer ส่ง `POST /api/customers/{customerId}/game-list/{gameId}:refund` body `{ "reason": "ไม่ชอบ" }` (reason ไม่บังคับ, ส่ง body ว่างได้; reason ว่างหรือมีแต่ช่องว่าง เก็บเป็น NULL)
2. ระบบหา Game List entry และ order item ที่ผูกอยู่
3. ระบบตรวจกฎ refund → ผ่าน
4. ระบบเริ่ม database transaction เดียว:
   1. insert `refund_requests` status 0-Approved พร้อม snapshot playtime (ได้ refund id)
   2. เรียก Simulated Bank ให้ Credit เท่ากับ `order_items.unit_price` (ราคาที่จ่ายจริง) reference `REFUND-{refundId}`
   3. set `order_items.refunded_at = now` เฉพาะเมื่อยังเป็น NULL (ถ้าแก้ได้ 0 แถว แปลว่าถูก refund ไปแล้ว → rollback)
   4. delete `game_list_entries` แถวนั้น (เกมออกจาก Game List, D5)
   5. commit
5. ระบบคืน 200 พร้อมผล: refundRequestId, status Approved, amount, decisionNote (เช่น "Bought within 14 days and played 30 minutes (< 120)"), ยอดเงินคงเหลือ

**Extensions**
- 1a. reason ยาวเกิน 500 ตัวอักษร → 400 `reason must be at most 500 characters` (ตรวจก่อน 2a ไม่บันทึกอะไร)
- 2a. Customer ไม่มีอยู่ หรือเกมไม่อยู่ใน Game List (รวมถึงกรณี refund ซ้ำ เพราะ entry ถูกลบแล้ว) → 404
- 3a. ซื้อมาเกิน 14 วัน → insert `refund_requests` status 1-Rejected พร้อม decision_note (เช่น "Bought 20 days ago (limit 14 days)") → คืน 422 พร้อมเหตุผล; เงินและ Game List ไม่เปลี่ยน (D6)
- 3b. เล่น 120 นาทีขึ้นไป → เหมือน 3a, decision_note เช่น "Played 150 minutes (must be < 120)"
- 4.2a. บัญชีถูกอายัด → rollback ทั้งหมด (ไม่บันทึก refund_requests) → 422 "Bank account is frozen" (D13)
- 4.3a. กดซ้ำพร้อมกัน → request ที่สองแก้ refunded_at ไม่ได้ (0 แถว) → rollback → 404 เหมือนเกมไม่อยู่ใน Game List; เงินคืนครั้งเดียว

**Postconditions** (อนุมัติ) เงินคืนเข้าบัญชี 1 ครั้ง, bank_transactions ประเภท Credit 1 แถว, order item มี refunded_at, เกมออกจาก Game List, มี refund_requests (Approved). (ปฏิเสธ) มีแค่ refund_requests (Rejected) เพิ่ม 1 แถว

**Endpoints used** `POST /api/customers/{customerId}/game-list/{gameId}:refund`, `GET /api/customers/{customerId}/refund-requests`

---
### UC-06 Set interests and see recommended games
| หัวข้อ | รายละเอียด |
|---|---|
| Level | Sea (user goal) |
| Primary actor | Customer |
| Secondary actors | — |
| Requirement | O2 |
| Preconditions | Customer มีอยู่ |
| Trigger | Customer อยากได้เกมแนะนำตามแนวที่สนใจ |
| Screen (Web UI, D23) | For you (หัวข้อในหน้า "Interests and recommendations": ปุ่ม Save interests; เกมแนะนำแต่ละเกมมีปุ่ม Buy ซึ่งเป็น UC-02) |

**Main success scenario**
1. Customer ดู genre ที่มี (`GET /api/genres`) และดูความสนใจปัจจุบัน (`GET /api/customers/{customerId}`, field `interestGenreIds`)
2. Customer ตั้งความสนใจ `PUT /api/customers/{customerId}/interests` body `{ "genreIds": [1, 3] }` (แทนที่ของเดิมทั้งชุด)
3. ระบบลบ `customer_interests` เดิมแล้ว insert ชุดใหม่ คืน 200 พร้อมรายการ genre
4. Customer ขอ `GET /api/customers/{customerId}/recommended-games`
5. ระบบคืนเกม OnSale ที่มี genre ตรงกับความสนใจอย่างน้อย 1 genre และ customer ยังไม่มีใน Game List เรียงตาม (1) จำนวน genre ที่ตรงมากก่อน (2) จำนวนที่ขายได้ (ไม่นับที่ refund) มากก่อน (3) ชื่อเกม สูงสุด 10 เกม (D9)

**Extensions**
- 2a. ไม่ส่ง genreIds → 400 `genreIds is required (use [] to clear all interests)`; มี id ซ้ำกัน → 400; มี id ที่ไม่มีอยู่ → 400 เช่น `Genre 99 does not exist`
- 2b. genreIds เป็น `[]` → ล้างความสนใจทั้งหมด (200)
- 5a. ยังไม่ตั้งความสนใจ → คืนรายการว่าง (200)
- 1a/4a. Customer ไม่มีอยู่ → 404

**Postconditions** customer_interests ตรงกับ genreIds ล่าสุด

**Endpoints used** `GET /api/genres`, `GET /api/customers/{customerId}`, `PUT /api/customers/{customerId}/interests`, `GET /api/customers/{customerId}/recommended-games`

---
### UC-11 Add a game
| หัวข้อ | รายละเอียด |
|---|---|
| Level | Sea (user goal) |
| Primary actor | Seller |
| Secondary actors | — |
| Requirement | O1 |
| Preconditions | Seller มีอยู่ |
| Trigger | Seller ต้องการนำเกมใหม่มาขาย |
| Screen (Web UI, D23) | Seller: Add / Edit game (โหมด Add, เมนู "Add game", ปุ่ม Save) → กลับไป Seller: My games |

**Main success scenario**
1. Seller ส่ง `POST /api/sellers/{sellerId}/games` body `{ "title", "description", "price", "releaseDate", "genreIds" }`
2. ระบบตรวจข้อมูล: title ไม่ว่าง (≤ 150 ตัวอักษร), price > 0 (D16) ทศนิยมไม่เกิน 2 ตำแหน่ง (D3) และไม่เกิน 9999999999.99, genreIds มีอยู่จริงและไม่ซ้ำ (genreIds ว่างได้ เพราะเกมใหม่เป็น Draft)
3. ระบบ insert `games` สถานะ **0-Draft** ผูกกับ seller และ insert `game_genres`
4. ระบบคืน 201 Created (`Location: /api/sellers/{sellerId}/games`) พร้อมข้อมูลเกม (ยังไม่แสดงในร้านจนกว่าจะ publish)

**Extensions**
- 1a. Seller ไม่มีอยู่ → 404
- 2a. ข้อมูลไม่ถูกต้อง (title ว่าง/ยาวเกิน, price ≤ 0/ทศนิยมเกิน/เกินขนาด, genreId ซ้ำหรือไม่มีจริง) → 400 (ข้อความตาม `rest-api.md`)

**Postconditions** มีเกมใหม่สถานะ Draft ของ seller นี้

**Endpoints used** `POST /api/sellers/{sellerId}/games`, `GET /api/sellers/{sellerId}/games`, `GET /api/genres`

---
### UC-12 Edit, publish or unlist a game
| หัวข้อ | รายละเอียด |
|---|---|
| Level | Sea (user goal) |
| Primary actor | Seller |
| Secondary actors | — |
| Requirement | O1 |
| Preconditions | เกมเป็นของ seller คนนี้ |
| Trigger | Seller ต้องการแก้ข้อมูล เปิดขาย หรือถอนเกมออกจากร้าน |
| Screen (Web UI, D23) | Seller: My games (ปุ่ม Edit → Seller: Add / Edit game โหมด Edit ซึ่งโหลดเกมจาก E13 แล้วกด Save; ปุ่ม Publish / Unlist) |

**Main success scenario (แก้ไข)**
1. Seller ส่ง `PUT /api/sellers/{sellerId}/games/{gameId}` body เหมือนตอนเพิ่ม (title, description, price, releaseDate, genreIds)
2. ระบบตรวจว่าเกมเป็นของ seller นี้ และข้อมูลถูกต้อง
3. ระบบอัปเดต `games` และแทนที่ `game_genres` ทั้งชุด; **status ไม่เปลี่ยน**
4. ระบบคืน 200 พร้อมข้อมูลเกม. การเปลี่ยนราคามีผลกับการซื้อครั้งต่อไปเท่านั้น `order_items.unit_price` เดิมไม่เปลี่ยน (D11)

**Main success scenario (publish / unlist)**
1. Seller ส่ง `POST /api/sellers/{sellerId}/games/{gameId}:publish` (Draft หรือ Unlisted → OnSale) หรือ `:unlist` (OnSale → Unlisted)
2. ระบบตรวจว่าเกมเป็นของ seller นี้ และการเปลี่ยนสถานะถูกต้องตาม state diagram
3. ระบบอัปเดต `games.status` คืน 200 พร้อมข้อมูลเกม

**Extensions**
- 2a. เกมไม่มีอยู่ หรือเป็นของ seller อื่น → 404 (ไม่บอกว่าเกมมีอยู่, D10)
- 2b. ข้อมูลแก้ไขไม่ถูกต้อง (กฎเดียวกับ UC-11 ขั้น 2) → 400
- 2b1. แก้เกมที่ **OnSale** ให้ไม่มี genre (genreIds `[]` หรือไม่ส่งมา) → 400 `An on-sale game needs at least one genre` (D22). เกม Draft/Unlisted ไม่มี genre ได้
- 2c. เปลี่ยนสถานะไม่ได้ (เช่น publish เกมที่ OnSale อยู่แล้ว, unlist เกม Draft) → 422 (D12)
- 2d. publish เกมที่ไม่มี genre เลย → 422 "A game needs at least one genre before publishing" (D12)

**Postconditions** ข้อมูลหรือสถานะเกมเปลี่ยนตามคำขอ; เกม OnSale ค้นหาและซื้อได้, เกม Unlisted ไม่แสดงในร้านแต่ยังอยู่ใน Game List ของผู้ที่ซื้อแล้ว

**Endpoints used** `PUT /api/sellers/{sellerId}/games/{gameId}`, `POST /api/sellers/{sellerId}/games/{gameId}:publish`, `POST /api/sellers/{sellerId}/games/{gameId}:unlist`

---

## 4. Could use cases (สรุปสั้น)

| ID | Use case | สรุป | Endpoint | Screen (Web UI) |
|---|---|---|---|---|
| UC-07 | View order history | Customer ดูคำสั่งซื้อทั้งหมด (ใหม่ก่อน) พร้อมรายการเกม ราคาที่จ่าย และ refundedAt ของแต่ละรายการ. Customer ไม่มี → 404 | `GET /api/customers/{customerId}/orders` | Orders |
| UC-13 | View sales | Seller ดูยอดขายต่อเกม: unitsSold (รายการขายทั้งหมด), unitsRefunded, revenue (ผลรวม unit_price ที่ยังไม่ถูก refund, THB). Seller ไม่มี → 404 | `GET /api/sellers/{sellerId}/sales` | Seller: Sales |

## 5. Traceability (requirement → use case)

| Requirement | Use cases |
|---|---|
| R1 ซื้อเกม (จำลองตัดเงิน) | UC-01, UC-02, UC-07 |
| R2 Game List | UC-03, UC-04 |
| O1 Seller เพิ่มเกม | UC-11, UC-12, UC-13 |
| O2 ค้นหาตามความสนใจ | UC-01, UC-06 |
| O3 Refund | UC-05 (ใช้ playtime จาก UC-04) |
