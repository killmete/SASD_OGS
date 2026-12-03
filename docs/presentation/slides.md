---
marp: true
paginate: true
size: 16:9
title: GameStore (SASD 2026 Group 4)
style: |
  section {
    font-family: 'Leelawadee UI', 'Tahoma', 'Segoe UI', sans-serif;
    font-size: 24px;
    padding: 36px 52px;
    color: #1f2933;
  }
  h1 { font-size: 38px; color: #0b4f8a; margin: 0 0 12px 0; }
  h2 { font-size: 28px; color: #0b4f8a; }
  section.small { font-size: 19px; }
  section.small h1 { font-size: 32px; }
  section.tiny { font-size: 18px; }
  section.tiny pre { font-size: 0.82em; }
  section.tiny h1 { font-size: 28px; }
  table { font-size: 0.82em; border-collapse: collapse; }
  th { background: #0b4f8a; color: #fff; }
  th, td { padding: 3px 8px; }
  code { font-family: Consolas, 'Cascadia Mono', monospace; font-size: 0.9em; background: #eef2f6; }
  pre { font-size: 0.72em; line-height: 1.25; margin: 6px 0; }
  .cols { display: flex; gap: 24px; align-items: flex-start; }
  .cols > div { flex: 1; }
  .center { text-align: center; }
  .side { font-size: 18px; line-height: 1.3; }
  .side li { margin: 0; }
  .side h2, .side strong { font-size: 1em; }
  img.fit { max-height: 520px; }
  section.title { text-align: center; justify-content: center; }
  section.title h1 { font-size: 56px; }
---

<!-- _class: title -->
<!-- _paginate: false -->

# GameStore
## ร้านขายเกมออนไลน์ (Online Game Store)

SASD 2026 · **Group 4** · Problem B

| | |
|---|---|
| นายกฤชตฤณ บุญสู่ | 67102010157 |
| นายอานัส มีสัตย์ | 67102010180 |
| นายโกวิทย์ เพชรนิล | 67102010509 |
| นายธนภูมิ ด้วงมาก | 67102010515 |
| นายพณพัฒน์ เขื่อนข่ายแก้ว | 67102010522 |

Presentation Layer (Web UI) · Domain Layer (ASP.NET Core Web API, .NET 10) · Data Access Layer (EF Core 10) · PostgreSQL 18

---

<!-- _class: small -->
# 1. โจทย์และขอบเขต (Problem and scope)

ร้านขายเกมออนไลน์ แบบ Steam / GOG: ลูกค้าซื้อเกม (จำลองการตัดเงินจากบัญชีธนาคาร) มี Game List และขอคืนเงินได้, ผู้ขายเพิ่มเกม. มี **Web UI** (static HTML/JS) ที่เรียกเฉพาะ REST API; ไฟล์ `.http` เป็น client เดโมที่สอง

| Requirement | สิ่งที่โจทย์ต้องการ | สถานะ | Use case | Endpoint |
|---|---|---|---|---|
| **R1** (must) | ลูกค้าเลือกและซื้อเกม, จำลองตัดเงินจากบัญชีธนาคาร | **done** | UC-01, 02, 07 | E01-E04, E07, E08, E19, E20 |
| **R2** (must) | Game List: เกมที่ลูกค้าเป็นเจ้าของ | **done** | UC-03, 04 | E09, E10 |
| **O1** | Seller เพิ่มเกมเพื่อขาย | **done** | UC-11, 12, 13 | E13-E18 |
| **O2** | ค้นหาเกมตามความสนใจ | **done** | UC-01, 06 | E02, E05, E06 |
| **O3** | Refund | **done** | UC-05 | E11, E12 |

**Next phase (ยังไม่ทำ):** UC-20 Register/login (JWT), UC-21 Wishlist, UC-22 Review, UC-23 Admin อนุมัติเกม, UC-24 ส่วนลด

ทีมเป็นเจ้าของ design: AI เสนอ ทีมอนุมัติ (D1-D23 อนุมัติเมื่อ 3 ธ.ค. 2026)

---

<!-- _class: small -->
# 2. Background: Steam vs GOG และสิ่งที่เรานำมาใช้

| หัวข้อ | Steam | GOG | GameStore |
|---|---|---|---|
| ซื้อ/จ่ายเงิน | payment method หรือ Steam Wallet | payment method หรือ GOG Wallet (unverified) | ตัดเงินผ่าน `IBankService` จำลอง ไม่มี wallet |
| ผู้ขาย | เปิดกว้าง, 100 USD/product, ตรวจ 1-5 วัน | curated, ส่งผ่านฟอร์ม | seller สร้างเกมเป็น **Draft** แล้ว **publish** (ไม่มีขั้นตรวจ) |
| ค้นหา | tags + genre | genre + tags + filter ราคา | genre + ชื่อ + ช่วงราคา |
| Recommendation | Discovery Queue (อัลกอริทึม unverified) | "similar games" (unverified) | กฎง่ายๆ: genre ตรงความสนใจ, ยังไม่มี, สูงสุด 10 |
| **Refund** | **14 วัน และ เล่น < 2 ชม.** | 30 วัน, เล่นแล้วก็คืนได้ | **แบบ Steam**: <= 14 วัน **และ** < 120 นาที |

- เหตุที่เลือกกฎ Steam: มี 2 เงื่อนไขที่ทดสอบขอบเขตได้ชัด (วันที่ 14 / นาทีที่ 120)
- ส่วนที่ตรวจกับหน้า official ไม่ได้ (GOG support ตอบ HTTP 403) ระบุว่า **unverified** ใน `docs/background-research.md` ไม่ได้ใช้เป็นหลักฐาน
- ข้ามไป: gateway จริง, ภาษี, gift, DLC, ตรวจการใช้ในทางที่ผิด

---

# 3. Use case diagram

<div class="cols">
<div class="center">

![h:500](img/use-case-diagram.png)

</div>
<div class="side">

**Actors**
- Customer (primary)
- Seller (primary)
- Simulated Bank (secondary): Debit ตอนซื้อ, Credit ตอน refund
- Admin: next phase

**Use case ที่ทำแล้ว 10 รายการ**
- UC-01 ค้นหา/ดูเกม
- **UC-02 ซื้อเกม**
- **UC-03 Game List**
- UC-04 เล่นเกม (จำลอง)
- **UC-05 Refund**
- UC-06 ความสนใจ + เกมแนะนำ
- UC-07 ประวัติการซื้อ
- **UC-11 เพิ่มเกม**
- UC-12 แก้ไข / publish / unlist
- UC-13 ดูยอดขาย

ไม่มี login: ระบุผู้ใช้ด้วย id ใน URL (D1)

</div>
</div>

---

<!-- _class: small -->
# 4. UC-02 Buy games (R1)

**Actor:** Customer · Secondary: Simulated Bank · **Pre:** customer มีบัญชีจำลอง, เกมเป็น OnSale

**Main scenario**
1. `POST /api/customers/{customerId}/orders` body `{ "gameIds": [1, 5] }`
2. ตรวจ: customer มี, gameIds ไม่ว่าง/ไม่ซ้ำ, ทุกเกมมีและ OnSale, ยังไม่อยู่ใน Game List
3. ยอดรวม = ผลรวม **ราคาจาก database** (ไม่เชื่อราคาจาก request)
4. **transaction เดียว (all-or-nothing):** insert `orders` → Bank **Debit** (`ORDER-{id}`) → insert `order_items` (`unit_price` = ราคาที่จ่าย) → insert `game_list_entries` → commit
5. ตอบ **201** พร้อม order และ `balanceAfter`

| Extension | ผล |
|---|---|
| gameIds ว่าง/ซ้ำ | 400 |
| customer / game ไม่มี | 404 |
| เกมไม่ได้ OnSale | 422 |
| มีเกมใน Game List แล้ว | 409 ไม่ตัดเงิน |
| บัญชี frozen / เงินไม่พอ | 422 rollback ทั้งหมด ไม่มี order |
| **double click** | transaction ที่สองชน unique `(customer_id, game_id)` → rollback → 409 ตัดเงินครั้งเดียว |

---

<!-- _class: small -->
# 5. UC-03 View Game List (R2)

**Actor:** Customer · **Pre:** customer มีอยู่ · **Post:** read-only ไม่มีข้อมูลเปลี่ยน

**Main scenario**
1. `GET /api/customers/{customerId}/game-list`
2. ระบบอ่าน `game_list_entries` ของ customer พร้อมชื่อเกม
3. ตอบรายการเรียงตาม `addedAt` ล่าสุดก่อน แต่ละรายการมี
   - `gameId`, `title`, `addedAt` (วันที่ซื้อ), `playtimeMinutes`
   - `refundDeadline` = `addedAt` + 14 วัน
   - `isRefundable` = คำนวณด้วย `RefundRule` ณ เวลาปัจจุบัน (ใช้กฎเดียวกับตอน refund จริง)

| Extension | ผล |
|---|---|
| customer ไม่มี | 404 |
| ยังไม่มีเกม | 200 รายการว่าง |
| เกมที่ seller **unlist** แล้ว | ยังอยู่ใน Game List ตามปกติ (เป็นเจ้าของแล้ว, D12) |

**UC-04 Play (ประกอบ):** `POST .../game-list/{gameId}:play` `{ "minutes": 30 }` (1-1440) บวกเข้า `playtime_minutes` เพราะไม่มีตัวเกมจริง ใช้เป็นข้อมูลของกฎ refund

---

<!-- _class: small -->
# 6. UC-05 Request a refund (O3)

**กฎ (แบบ Steam):** ซื้อมา <= 14 วัน **และ** เล่น < 120 นาที: `RefundRule.Check(purchasedAt, now, playtimeMinutes)` เป็น pure method, `now` มาจาก `TimeProvider`

**Main scenario**
1. `POST /api/customers/{customerId}/game-list/{gameId}:refund` body `{ "reason": "..." }` (ไม่บังคับ)
2. หา Game List entry + order item → ตรวจกฎ: ผ่าน
3. **transaction เดียว:** insert `refund_requests` (Approved) → Bank **Credit** เท่า `unit_price` ที่จ่ายจริง (`REFUND-{id}`) → set `order_items.refunded_at` (เฉพาะที่ยัง NULL) → **ลบ** entry ออกจาก Game List → commit
4. ตอบ **200**: `refundRequestId`, `status`, `amount`, `balanceAfter`

| Extension | ผล |
|---|---|
| ไม่มี entry (รวม refund ซ้ำ) | 404 |
| เกิน 14 วัน / เล่น >= 120 นาที | บันทึก `refund_requests` **Rejected** + 422 พร้อมเหตุผล เงินไม่เปลี่ยน (D6) |
| บัญชี frozen | rollback ไม่บันทึกอะไร 422 (D13) |
| กดซ้ำพร้อมกัน | อีก request แก้ `refunded_at` ไม่ได้ (0 แถว) / ถูก lock → เงินคืนครั้งเดียว |

---

<!-- _class: small -->
# 7. UC-11 Add a game (O1)

**Actor:** Seller · **Pre:** seller มีอยู่ · **Post:** มีเกมใหม่สถานะ **Draft** (ยังไม่แสดงในร้าน)

**Main scenario**
1. `POST /api/sellers/{sellerId}/games` body `{ title, description, price, releaseDate, genreIds }`
2. ตรวจข้อมูล: `title` ไม่ว่าง (<= 150), `price` > 0 (D16) และทศนิยมไม่เกิน 2 ตำแหน่ง, `genreIds` มีจริงและไม่ซ้ำ
3. insert `games` (status 0-Draft) ผูกกับ seller + insert `game_genres`
4. ตอบ **201** พร้อมข้อมูลเกม

| Extension | ผล |
|---|---|
| seller ไม่มี | 404 |
| title ว่าง, price <= 0, genreId ไม่มีจริง/ซ้ำ | 400 |

**ต่อจากนี้ (UC-12):** `PUT` แก้ข้อมูล (status ไม่เปลี่ยน) · `:publish` Draft/Unlisted → OnSale (ต้องมี genre >= 1, D12) · `:unlist` OnSale → Unlisted · เกมของ seller อื่นได้ 404 (D10) · เปลี่ยนราคาไม่กระทบ `order_items.unit_price` ที่จ่ายไปแล้ว (D11)

---

# 8. C4 Container diagram

<!-- TODO: img/Containers.png ที่ export ไว้ก่อนมี Web UI (ยังเขียนว่า "No UI in this phase"). หลังทีม re-export จาก docs/design/c4-container.dsl (มี container Web UI แล้ว) ให้เปลี่ยนภาพด้านล่างเป็น img/Containers.png -->

![w:1130](img/c4-container-fallback.png)

- ภาพนี้เป็น **fallback** (Mermaid) ของ `docs/design/c4-container.dsl` ที่มี **Web UI** (static, :5090) → REST API (:5080) ผ่าน HTTP/JSON
- **รอทีม re-export ภาพจริงจาก Structurizr** (ไฟล์เดิมทำก่อนเพิ่ม UI) แล้วนำมาแทนที่
- Web UI เรียกเฉพาะ REST API (ไม่แตะ DB); browser ข้าม origin ได้เพราะ CORS ที่ API
- Domain Layer เรียกได้เฉพาะ Data Access Layer (ไม่ย้อนกลับ); ธนาคารจำลองอยู่ใน DB เดียวกัน (D2)

---

# 9. ER diagram (12 ตาราง)

<div class="cols">
<div class="center">

![h:560](img/dbdiagram.png)

</div>
<div class="side">

- ภาพจาก dbdiagram.io (`erd.dbml`)
- 12 ตาราง ชื่อ snake_case
- **Many-to-many:** `game_genres`, `customer_interests` (composite PK)
- **Game List** = `game_list_entries`, unique `(customer_id, game_id)`
- `order_items` เก็บ `unit_price` ที่จ่ายจริง
- `refund_requests` เก็บทั้ง Approved/Rejected
- `bank_accounts` + `bank_transactions` = ธนาคารจำลอง

</div>
</div>

---

<!-- _class: tiny -->
# 10. Data dictionary (1/2): คอลัมน์ที่เข้าใจผิดง่าย

| ตาราง.คอลัมน์ | สิ่งที่ต้องรู้ |
|---|---|
| `genres.id` | **กรอกเอง ไม่ใช่ identity** เพื่อให้ seed และ `.http` อ้างเลขคงที่ได้ (D8) |
| `bank_accounts.account_no` | **กรอกเอง**, `varchar(20)` เป็นข้อความมีขีด เช่น `123-4-56789-0` ไม่ใช่ตัวเลข |
| id อื่นทุกตาราง | identity: PostgreSQL สร้างให้ **ห้ามส่งมาจาก request** |
| ทุกคอลัมน์เงิน (`balance`, `price`, `unit_price`, `amount`, `total_amount`) | **`numeric(12,2)`** หน่วย THB ไม่ใช้ type `money` (D3) เพื่อไม่ให้ทศนิยมคลาดเคลื่อน; `price` > 0 (D16) |
| ทุกคอลัมน์เวลา | `timestamptz` เก็บ **UTC** ค่ามาจาก `TimeProvider` ของแอป (ไม่ใช่ DB default) |
| `games.status` | **0-Draft, 1-OnSale, 2-Unlisted** (smallint) API ตอบเป็นชื่อ เช่น `"OnSale"` (D19) |
| `games.price` vs `order_items.unit_price` | ราคาปัจจุบัน vs **ราคาที่จ่ายจริง** ผู้ขายเปลี่ยนราคาทีหลังไม่กระทบ refund (D11) |
| `games.description` / `release_date` | NULL = ยังไม่เขียน / ยังไม่ประกาศ; `release_date` แสดงผลเท่านั้น **ไม่บล็อกการซื้อ** |
| `bank_accounts.is_frozen` | `true` = **ห้ามทั้งเงินออกและเงินเข้า** (ซื้อ, refund, เติมเงิน) ตั้งจาก seed เท่านั้น (D13) |
| `bank_transactions.type` / `amount` | **0-Debit, 1-Credit**; `amount` เป็นบวกเสมอ (CHECK > 0) ทิศทางดูที่ `type` |
| `bank_transactions.reference` | ข้อความ `ORDER-12` / `REFUND-3` / `DEPOSIT` **ไม่ใช่ FK** |

---

<!-- _class: tiny -->
# 11. Data dictionary (2/2): NULL, enum และ constraint

| ตาราง.คอลัมน์ | สิ่งที่ต้องรู้ |
|---|---|
| `order_items.refunded_at` | **NULL = ยังไม่ถูก refund**; set ได้ครั้งเดียว (เงื่อนไข `refunded_at IS NULL` กัน refund ซ้ำ) |
| `orders.total_amount` | ยอดที่ตัดจริง **ไม่ลดเมื่อ refund** (ดู `refunded_at` ของแต่ละ item); **ไม่มีคอลัมน์ status** เพราะ order ที่ตัดเงินไม่ผ่านจะไม่มีแถว (D4) |
| `order_items (order_id, game_id)` | unique: เกมเดียวกันซ้ำใน order เดียวไม่ได้ |
| `game_list_entries (customer_id, game_id)` | **unique = มีเกมเดียวกันได้ครั้งเดียว** กันซื้อซ้ำและ double click |
| `game_list_entries.order_item_id` | unique FK: 1 order item ↔ 1 entry ใช้หาราคาที่จ่ายตอน refund |
| `game_list_entries.added_at` | = เวลาซื้อ **กรอบ 14 วันของ refund นับจากค่านี้** |
| `game_list_entries.playtime_minutes` | หน่วย **นาที**, ห้ามติดลบ, refund ได้เมื่อ **< 120**; แถวนี้ **ถูกลบ** เมื่อ refund สำเร็จ (D5) |
| `refund_requests.status` | **0-Approved, 1-Rejected** ไม่มี Pending เพราะระบบตัดสินทันที (D6) |
| `refund_requests.playtime_minutes` | **snapshot** ณ ตอนขอ เพราะ entry อาจถูกลบไปแล้ว (D7) |
| `refund_requests.reason` | NULL = ไม่ได้ให้เหตุผล (ไม่บังคับ ไม่มีผลต่อการตัดสิน) |
| `refund_requests.decision_note` | เหตุผลที่ระบบตัดสิน เช่น `Played 150 minutes (must be < 120)` |
| `customers.email` / `sellers.email` | unique; ยังไม่ใช้ login (เตรียมไว้ next phase) |

---

<!-- _class: small -->
# 12. State diagrams (1/2)

<div class="cols">
<div class="center">

**games.status**

![h:430](img/state-games-status.png)

</div>
<div class="center">

**Owned game** (ดูจากข้อมูล ไม่ใช่คอลัมน์)

![h:430](img/state-owned-game.png)

</div>
</div>

- publish ต้องมี genre >= 1; เปลี่ยนสถานะผิดลำดับได้ **422**; ไม่มีสถานะ Deleted (order_items อ้างถึงเกม)
- Owned = มีแถวใน `game_list_entries`; Refunded = `refunded_at` ไม่ NULL และไม่มี entry; ซื้อใหม่หลัง refund ได้ (D14)

---

<!-- _class: small -->
# 13. State diagrams (2/2)

<div class="cols">
<div class="center">

**refund_requests.status**

![h:400](img/state-refund-request.png)

</div>
<div class="center">

**bank_accounts.is_frozen**

![h:300](img/state-bank-frozen.png)

</div>
</div>

- Requested เป็นสถานะชั่วคราวใน request เดียว **ไม่ถูกบันทึก**; Approved / Rejected เป็นสถานะสุดท้าย (ขอใหม่ = แถวใหม่)
- Frozen: ทุกการเคลื่อนไหวเงินได้ **422**; ไม่มี endpoint เปลี่ยนค่า (มาจาก seed เท่านั้น, D13)

---

<!-- _class: small -->
# 14. Web UI (Presentation Layer) 1/2: screen flow

หน้าเดียว (single page) + hash routing ไม่มี login (D1): มุมขวาบนเลือก **Demo account** (customer 1-3 / seller 1-2) แล้วเอา id ไปใส่ URL ของ API

| Screen | Route | Endpoint | ทำอะไร |
|---|---|---|---|
| Store | `#/store` | E01, E02 | ค้นหา: ชื่อ + genre + ช่วงราคา + หน้า |
| Game detail | `#/game/{id}` | E03, E09, E07 | ป้าย "owned", **Buy now** หรือ Add to cart |
| Cart | `#/cart` | E07 | Buy all (ตะกร้าเก็บใน `localStorage` ของ browser) |
| My Game List | `#/library` | E09, E08, E10, E11 | เล่น (+นาที), **Refund** (confirm dialog + เหตุผล) |
| Orders / Refunds | `#/orders` `#/refunds` | E08 / E12 | ประวัติซื้อ / ประวัติคำขอคืนเงิน |
| Bank | `#/bank` | E19, E20 | ดูยอด, เติมเงิน (demo) |
| For you | `#/interests` | E04, E01, E05, E06 | ตั้ง interest + เกมแนะนำ |
| Seller | `#/seller-games` `#/seller-form` `#/seller-sales` | E13-E18 | เพิ่ม/แก้, **Publish / Unlist**, ยอดขาย |

- error จาก API (400/404/409/422) แสดงเป็น **toast**: `Error 422: ...` โดยใช้ `detail` ของ ProblemDetails ตรง ๆ: **กฎธุรกิจอยู่ที่ Domain Layer ที่เดียว** UI ไม่เขียนกฎซ้ำ
- UI เรียกเฉพาะ REST API (`fetch`) ไม่แตะ DB; แสดงข้อความด้วย `textContent` (ไม่ใช้ `innerHTML`) กัน XSS

---

<!-- _class: small -->
# 15. Web UI 2/2: ตัวอย่างหน้าจอ

<div class="cols">
<div class="center">

**Store** (Somchai)

![h:330](img/ui-store.jpg)

</div>
<div class="center">

**My Game List**: เกม 1 เล่น 45 นาที, เกินกำหนด 14 วัน = Not refundable

![h:330](img/ui-game-list.jpg)

</div>
</div>

- โครงโค้ด: `wwwroot/js/` 15 ไฟล์ (~670 บรรทัด) ไม่มี framework / build step: `api.js` (fetch + ProblemDetails), `ui.js` (helper `Ui.h` / `Ui.show` / `Ui.toast`), `app.js` (header + routing), ไฟล์ละหนึ่งหน้า
- API อนุญาต origin ของ UI ด้วย **CORS** (`Cors:AllowedOrigins`, `Program.cs:59-68`, `UseCors` :73) เพราะ UI :5090 กับ API :5080 คนละ origin

---

<!-- _class: tiny -->
# 16. REST API (1/2): controller signature + use case

20 endpoints · `[ApiController]` `[Route("api")]` · ทุกเมธอดจริงเป็น `async Task<ActionResult<...>>` (ย่อให้อ่านง่าย)

```csharp
// GenresController (GameSearchService)
[HttpGet("genres")]                                      // E01  UC-01, 06, 11
List<GenreDto> GetGenres()
// GamesController (GameSearchService)
[HttpGet("games")]                                       // E02  UC-01
List<GameSummaryDto> SearchGames(string? search, int? genreId, decimal? minPrice, decimal? maxPrice, int page = 1)
[HttpGet("games/{gameId}")]                              // E03  UC-01
GameDetailDto GetGame(int gameId)
// CustomersController (GameSearchService, InterestService, RecommendationService, RefundService)
[HttpGet("customers/{customerId}")]                      // E04  UC-06
CustomerDto GetCustomer(int customerId)
[HttpPut("customers/{customerId}/interests")]            // E05  UC-06
List<GenreDto> SetInterests(int customerId, SetInterestsRequest request)
[HttpGet("customers/{customerId}/recommended-games")]    // E06  UC-06
List<GameSummaryDto> GetRecommendedGames(int customerId)
[HttpGet("customers/{customerId}/refund-requests")]      // E12  UC-05
List<RefundRequestDto> GetRefundRequests(int customerId)
// OrdersController (PurchaseService, OrderHistoryService)
[HttpPost("customers/{customerId}/orders")]              // E07  UC-02  -> 201
OrderDto BuyGames(int customerId, BuyGamesRequest request)
[HttpGet("customers/{customerId}/orders")]               // E08  UC-07
List<OrderDto> GetOrders(int customerId)
```

---

<!-- _class: tiny -->
# 17. REST API (2/2): controller signature + use case

```csharp
// GameListController (GameListService, RefundService)
[HttpGet("customers/{customerId}/game-list")]                   // E09  UC-03
List<GameListEntryDto> GetGameList(int customerId)
[HttpPost("customers/{customerId}/game-list/{gameId}:play")]    // E10  UC-04
GameListEntryDto PlayGame(int customerId, int gameId, PlayRequest request)
[HttpPost("customers/{customerId}/game-list/{gameId}:refund")]  // E11  UC-05  (body ว่างได้)
RefundResultDto RefundGame(int customerId, int gameId, RefundRequest? request)
// SellerGamesController (SellerGameService, SellerSalesService)
[HttpGet("sellers/{sellerId}/games")]                           // E13  UC-11, 12
List<SellerGameDto> GetSellerGames(int sellerId)
[HttpPost("sellers/{sellerId}/games")]                          // E14  UC-11  -> 201
SellerGameDto AddGame(int sellerId, SaveGameRequest request)
[HttpPut("sellers/{sellerId}/games/{gameId}")]                  // E15  UC-12
SellerGameDto EditGame(int sellerId, int gameId, SaveGameRequest request)
[HttpPost("sellers/{sellerId}/games/{gameId}:publish")]         // E16  UC-12
SellerGameDto PublishGame(int sellerId, int gameId)
[HttpPost("sellers/{sellerId}/games/{gameId}:unlist")]          // E17  UC-12
SellerGameDto UnlistGame(int sellerId, int gameId)
[HttpGet("sellers/{sellerId}/sales")]                           // E18  UC-13
List<GameSalesDto> GetSales(int sellerId)
// BankController (BankDemoService; demo support only)
[HttpGet("bank/accounts/{accountNo}")]                          // E19  UC-02 (demo)
BankAccountDto GetAccount(string accountNo)
[HttpPost("bank/accounts/{accountNo}:deposit")]                 // E20  UC-02 (demo)
BankAccountDto Deposit(string accountNo, DepositRequest request)
```

Error ทุกตัวเป็น **ProblemDetails**: 400 input ผิด · 404 ไม่พบ · 409 ซ้ำ · 422 ผิดกฎธุรกิจ

---

<!-- _class: small -->
# 18. Architecture: layers, projects, folders

| Layer | Project / folder | หน้าที่ |
|---|---|---|
| **Presentation** | `GameStore.PresentationLayer` (`wwwroot`: HTML/CSS/JS, :5090) | หน้าจอลูกค้า/ผู้ขาย: เรียก **เฉพาะ REST API** ด้วย `fetch` ไม่อ้าง project อื่น |
| Domain (REST API) | `GameStore.DomainLayer/Controllers` | HTTP เท่านั้น: อ่าน request → เรียก service 1 ตัว → คืน DTO; เปิด CORS ให้ UI |
| Domain | `.../Services` | กฎธุรกิจ: `PurchaseService`, `RefundService`, `RefundRule`, `GameListService` ฯลฯ |
| Domain | `.../Bank` | `IBankService` + `SimulatedBankService` (ธนาคารจำลอง) |
| Domain | `.../Dtos`, `.../Errors` | request/response records, `ApiException` → ProblemDetails |
| Data Access | `GameStore.DataAccessLayer/Entities` + `GameStoreDbContext.cs` | 1 class ต่อ 1 ตาราง; mapping, constraint, seed; **DbContext คือ data access layer** (ไม่มี repository) |
| Tests | `tests/GameStore.Tests` | xUnit |

กฎ: Presentation → REST API เท่านั้น · Domain → Data Access เท่านั้น · Controller ไม่แตะ `DbContext` · Controller คืน DTO ไม่คืน entity

**ตาม 1 request: UC-02 ซื้อเกม**
Web UI (หรือ `.http`) `POST /api/customers/2/orders` → `OrdersController.BuyGames` (OrdersController.cs:13) → `PurchaseService.BuyGamesAsync` (PurchaseService.cs:17): validate → `BeginTransaction` (:39) → `bank.DebitAsync` (:47) → `db.SaveChangesAsync` ใส่ `order_items` + `game_list_entries` → `Commit` (:84) → `OrderDto` **201**
ตารางที่แตะ: `orders`, `bank_accounts`, `bank_transactions`, `order_items`, `game_list_entries`

---

<!-- _class: small -->
# 19. Testing

**xUnit: 86 tests** (`tests/GameStore.Tests`) รันบน DB แยก `gamestore_test` (drop + migrate ใหม่ทุกครั้งที่รัน)

- **Business rule:** `RefundRuleTests` ทดสอบ **ขอบเขต** ของกฎ refund (วันที่ 14 / นาทีที่ 120 / 119 vs 120)
- **API tests:** Browse, Purchase, GameList, SellerGames, SellerSales, Recommendation, Refund
- **Rollback:** `RollbackAfterDebitTests` ใช้ bank ปลอมที่บังคับให้ชน unique หลัง debit → ต้องไม่มี order และเงินไม่หาย
- **Concurrency:** ซื้อซ้ำพร้อมกัน (double click) → ได้ 201 เพียงหนึ่งเดียว; `RefundConcurrencyTests` refund พร้อมกัน → เงินคืนครั้งเดียว (ใช้ `FOR UPDATE` lock)

**`.http` demo: 73 requests** รันด้วย httpyac บน DB ที่เพิ่ง migrate ใหม่ ผ่านครบ 73/73

```
npx -y httpyac@6.16.7 send src/GameStore.DomainLayer/GameStore.DomainLayer.http --all
```

เรื่องราวใน demo: ค้นหา/ดูรายละเอียด → ซื้อ (400/404/422/409/201) → Game List + เล่น → Seller เพิ่ม/publish/unlist/ยอดขาย → ความสนใจ + เกมแนะนำ → Refund (อนุมัติ, ซ้ำ, เกิน 14 วัน, เล่นเกิน 120 นาที)

`dotnet build` ไม่มี warning · migration apply กับ DB ใหม่ได้ · reviewer verdict ทุก slice

---

<!-- _class: tiny -->
# 20. การใช้ AI: ใช้ส่วนไหน ผลเป็นอย่างไร

เครื่องมือ: Claude Code (lead + subagents) · บันทึกทุกครั้งใน `docs/ai-usage-log.md` · **ทีมเป็นเจ้าของ design: AI เสนอ ทีมอนุมัติ**

| ช่วง | AI ทำอะไร (agent) | ตรวจอย่างไร |
|---|---|---|
| Plan, Phase 0 | แผนโครงการและ prompt, setup repo, agent files, เวอร์ชันแพ็กเกจ (lead) | ทีมอ่านก่อนใช้; เวอร์ชันอ่านจาก NuGet/npm registry ไม่เดา |
| Phase 1 | background study Steam vs GOG (researcher) | ทุก claim มี reference; ที่ยืนยันไม่ได้ ระบุ unverified |
| Phase 2 | use case, ERD, data dictionary, state, REST API, D1-D22 (architect) | วาดภาพแล้วตรวจเป็นรูป; **ทีมอนุมัติ ("approve all")** ก่อนเขียนโค้ด |
| S0-S5 | โค้ด DAL + Domain (data-engineer, backend-engineer), tests + `.http` (qa-engineer) | build 0 warnings, `dotnet test` 86/86, httpyac 73/73, **reviewer** ตรวจทุก slice |
| UI | Web UI (frontend-engineer) | ดู D23; ตรวจว่าเรียกเฉพาะ API และใช้ `textContent`; Team check รอทีมกรอก |
| ตลอดโครงการ | code-walkthrough, slides (presenter) | เทียบกับโค้ดจริง |

**ปัญหาที่เจอและแก้**
- **Design drift (reviewer จับได้, S5):** endpoint ไปอยู่ใน controller ใหม่แทนที่จะเป็นตาม `rest-api.md` → ย้ายกลับ (รวม E05/E06)
- S1 reviewer: ไม่มี test ของ double-click/rollback → เพิ่ม test (รวม fake bank)
- เครื่องไม่มี NuGet source → เพิ่ม `nuget.config` · xunit.v3 บน SDK 10 ต้องใช้ `global.json` เลือก Microsoft.Testing.Platform
- subagent ทิ้ง API process ค้าง ทำให้ `bin/` ถูกล็อก → เพิ่มกฎใน `CLAUDE.md`
- Phase 2: architect เสนอแก้ 5 จุดจากแผนเดิม (D3, D7, D12, D16, D17) บันทึกให้ทีมตัดสิน

**Team check:** คอลัมน์ "Team check" ทุกแถว **ยังรอทีมกรอก**

---

<!-- _class: small -->
# 21. ข้อจำกัดและเฟสถัดไป (Limitations and next phase)

**ข้อจำกัดของเฟสนี้**
- **ไม่มี login/JWT**: ระบุผู้ใช้ด้วย `customerId` / `sellerId` ใน URL (D1) ใครก็เรียกแทนกันได้
- **ธนาคารจำลองอยู่ใน DB เดียวกัน** (D2) และไม่มีธนาคารจริง; บัญชี frozen ตั้งจาก seed เท่านั้น
- **ไม่มีเกมฟรี** (`price` > 0, D16), ไม่มีส่วนลด, ไม่มี Admin อนุมัติเกม (seller publish เองได้)
- UI เป็น static JS แบบง่าย: ไม่มี login (เลือก demo account ที่เขียนตายตัวใน `config.js`), ไม่มี test อัตโนมัติของ UI (ทดสอบมือ), ตะกร้าอยู่ใน `localStorage`
- การเล่นเกมเป็นค่าที่กรอกให้ (`:play`) ไม่ใช่การเล่นจริง
- เงินคืนเข้าบัญชีเดิมเท่านั้น ไม่มี wallet; ไม่มี wishlist / review
- Recommendation เป็นกฎง่ายๆ (genre ตรงความสนใจ) ไม่ใช่ ML

**ทีมตัดสินแล้วหลังรีวิว** (บันทึกใน `docs/design/decisions.md`)
- D21: เติมเงิน (E20) เกิน 1,000,000.00 ต่อครั้ง = 400 (กัน `numeric(12,2)` overflow ที่เคยเป็น 500)
- D22: แก้เกม OnSale (E15) โดยไม่เหลือ genre = 400; เพิ่ม 400 ของ E11 (reason > 500 ตัว) ใน `rest-api.md` แล้ว

**Next phase:** UC-20 Register/login (JWT), UC-21 Wishlist, UC-22 Review, UC-23 Admin approve, UC-24 Discount, ธนาคารจริง/แยก service, re-export ภาพ C4 (มี Web UI) จาก Structurizr

---

<!-- _class: small -->
# 22. Demo

**หลัก: Web UI** · เปิดด้วย `run.cmd -Reset` (DB กลับเป็น seed แล้วเปิด API :5080 + UI :5090) → เปิด `http://localhost:5090`
**สำรอง:** ไฟล์ `.http` (httpyac) หรือ Scalar UI `http://localhost:5080/scalar`

| ลำดับ | สิ่งที่แสดงใน UI | ผลที่คาดหวัง |
|---|---|---|
| 1 | Store: ค้นหา `lantern` | เห็นเฉพาะเกม OnSale |
| 2 | เลือก **Malee** (เงิน 50.00) ซื้อ Ember Blade Chronicles (890.00) | toast **422** เงินไม่พอ ไม่มี order |
| 3 | Bank: เติมเงิน 1000.00 แล้วซื้อใหม่ | ซื้อสำเร็จ (201) ยอดลดลง |
| 4 | **Preecha** (frozen) ซื้อเกมใดก็ได้ (409 ซื้อซ้ำ UI ซ่อนปุ่มไว้ ดูใน `.http`) | **422** บัญชี frozen |
| 5 | My Game List: Play +30 นาที | ยังคืนเงินได้ (Refundable) |
| 6 | **Refund** (confirm) แล้วดู Bank / Refunds | เงินคืนเต็ม (890.00); เกมออกจาก Game List กดซ้ำไม่ได้ |
| 7 | Somchai: Refund Starfall Tactics (เกิน 14 วัน, ปุ่มเตือน Not refundable) | **422** ถูกบันทึก Rejected ใน Refunds |
| 8 | Seller: Add game → Publish → ดู Sales | Draft → OnSale; ลูกค้าเห็นในร้าน |

**ขอบคุณครับ/ค่ะ** · Q&A
