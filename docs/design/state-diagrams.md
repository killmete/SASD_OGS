<!-- Design (Phase 2): state diagrams for every status field. Proposed by AI, approved by team 3 Dec 2026; changes need the team's OK through the lead. -->
# State Diagrams: GameStore

> **สถานะ: ทีมอนุมัติแล้ว (3 Dec 2026)** ป้ายบนลูกศรเขียนสั้นๆ (Mermaid ไม่ชอบเครื่องหมาย `:` และ `{}` ในป้าย) endpoint เต็มอยู่ในตารางใต้แต่ละ diagram

## 1. Game status: `games.status` (0-Draft, 1-OnSale, 2-Unlisted)

```mermaid
stateDiagram-v2
    [*] --> Draft : POST add game
    Draft --> Draft : PUT edit
    Draft --> OnSale : POST publish
    OnSale --> OnSale : PUT edit
    OnSale --> Unlisted : POST unlist
    Unlisted --> OnSale : POST publish
    Unlisted --> Unlisted : PUT edit
```

| จาก → ไป | Endpoint | เงื่อนไข / หมายเหตุ |
|---|---|---|
| [*] → Draft (0) | `POST /api/sellers/{sellerId}/games` (UC-11) | เกมใหม่เป็น Draft เสมอ |
| Draft → OnSale (1) | `POST /api/sellers/{sellerId}/games/{gameId}:publish` (UC-12) | ต้องมี genre อย่างน้อย 1 (D12) |
| OnSale → Unlisted (2) | `POST /api/sellers/{sellerId}/games/{gameId}:unlist` (UC-12) | ผู้ที่ซื้อแล้วยังมีเกมใน Game List |
| Unlisted → OnSale (1) | `POST /api/sellers/{sellerId}/games/{gameId}:publish` (UC-12) | ต้องมี genre อย่างน้อย 1 |
| self-loop | `PUT /api/sellers/{sellerId}/games/{gameId}` (UC-12) | แก้ข้อมูลได้ทุกสถานะ status ไม่เปลี่ยน (D11). ถ้าเกม OnSale แล้ว genreIds ว่าง → **400** `An on-sale game needs at least one genre` (D22); Draft/Unlisted ไม่มี genre ได้ |
| อื่นๆ (เช่น publish ตอน OnSale, unlist ตอน Draft) | — | **422** invalid status change |

ไม่มีการลบเกม (ไม่มีสถานะ Deleted) เพราะ order_items อ้างถึงเกม ใช้ Unlisted แทน (D12)

## 2. Owned game (สถานะที่ได้จากข้อมูล ไม่ใช่คอลัมน์เดียว)

สถานะนี้ **ไม่ได้เก็บเป็นคอลัมน์ status** แต่ดูจาก: มีแถวใน `game_list_entries` = Owned; `order_items.refunded_at` ไม่เป็น NULL และไม่มี entry = Refunded

```mermaid
stateDiagram-v2
    [*] --> Owned : POST buy (order)
    Owned --> Owned : POST play
    Owned --> Owned : POST refund (rejected)
    Owned --> Refunded : POST refund (approved)
    Refunded --> [*]
```

| จาก → ไป | Endpoint | ผลต่อข้อมูล |
|---|---|---|
| [*] → Owned | `POST /api/customers/{customerId}/orders` (UC-02) | insert order_items (refunded_at NULL) + game_list_entries |
| Owned → Owned (play) | `POST /api/customers/{customerId}/game-list/{gameId}:play` (UC-04) | playtime_minutes += minutes |
| Owned → Owned (refund rejected) | `POST /api/customers/{customerId}/game-list/{gameId}:refund` (UC-05) | insert refund_requests (1-Rejected) เท่านั้น, ตอบ 422 |
| Owned → Refunded | `POST /api/customers/{customerId}/game-list/{gameId}:refund` (UC-05) | ซื้อ ≤ 14 วัน **และ** เล่น < 120 นาที: credit เงิน, set refunded_at, delete entry, insert refund_requests (0-Approved) |

หลัง Refunded ลูกค้าซื้อเกมเดิมใหม่ได้ ซึ่งจะเป็น order item ใหม่และเริ่ม Owned ใหม่ (D14)

## 3. Refund request: `refund_requests.status` (0-Approved, 1-Rejected)

```mermaid
stateDiagram-v2
    [*] --> Requested : POST refund
    Requested --> Approved : rule passed
    Requested --> Rejected : rule failed
    Approved --> [*]
    Rejected --> [*]
```

| จาก → ไป | Endpoint | เงื่อนไข |
|---|---|---|
| [*] → Requested | `POST /api/customers/{customerId}/game-list/{gameId}:refund` (UC-05) | Requested เป็นสถานะชั่วคราวภายใน request เดียว **ไม่ถูกบันทึก** (D6) |
| Requested → Approved (0) | (request เดียวกัน) | `now - added_at <= 14 วัน` และ `playtime_minutes < 120` → 200 |
| Requested → Rejected (1) | (request เดียวกัน) | ไม่ผ่านข้อใดข้อหนึ่ง → 422 แต่ **ยังบันทึกแถว** Rejected |

Approved และ Rejected เป็นสถานะสุดท้าย ไม่เปลี่ยนอีก ถ้าถูกปฏิเสธแล้วขอใหม่ จะเป็นแถวใหม่

## 4. Bank account: `bank_accounts.is_frozen` (false = Active, true = Frozen)

```mermaid
stateDiagram-v2
    [*] --> Active : seed data
    [*] --> Frozen : seed data
```

| สถานะ | ผล |
|---|---|
| Active (`false`) | Debit (ซื้อ), Credit (refund), deposit ทำได้ตามปกติ (deposit ครั้งละ ≤ 1,000,000.00, D21) |
| Frozen (`true`) | ทุกการเคลื่อนไหวเงินได้ **422** "Bank account is frozen" (D13) |

ในเฟสนี้ **ไม่มี endpoint เปลี่ยน is_frozen** ค่ามาจาก seed data (ลูกค้า demo 1 คนมีบัญชี frozen) การอายัด/ปลดอายัดเป็นงานของธนาคารจริง
