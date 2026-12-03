<!-- Design (Phase 2): data dictionary for every table in erd.dbml. Proposed by AI, approved by team 3 Dec 2026; changes need the team's OK through the lead. -->
# Data Dictionary: GameStore

> **สถานะ: ทีมอนุมัติแล้ว (3 Dec 2026)** ตารางทั้งหมด 12 ตาราง ตรงกับ `erd.dbml`. ตัวอย่างค่าส่วนใหญ่มาจาก seed data (`SeedData.cs`)
>
> ข้อตกลงร่วม (ใช้กับทุกตาราง):
> - **NN** = NOT NULL. ถ้าไม่เขียน NN แปลว่า NULL ได้ และในคอลัมน์ความหมายจะบอกว่า NULL แปลว่าอะไร
> - **id แบบ identity** = PostgreSQL สร้างให้อัตโนมัติ (1, 2, 3, …) ห้ามส่งมาจาก request. ยกเว้น `genres.id` และ `bank_accounts.account_no` ที่ **กรอกเอง**
> - **เงิน** = `numeric(12,2)` หน่วยเป็น **บาท (THB)** ทศนิยม 2 ตำแหน่ง ไม่ใช้ type `money` (D3)
> - **เวลา** = `timestamptz` เก็บเป็น **UTC** ค่ามาจาก `TimeProvider` ของแอป (ไม่ใช่ DB default) ตอนแสดงผลไทยให้ +7 ชม.
> - **enum** = เก็บเป็นเลข `smallint` ตาม code ที่เขียนไว้ แต่ API ตอบกลับเป็นชื่อ เช่น `"OnSale"` (D19)

## 1. bank_accounts — บัญชีธนาคารจำลอง (D2)
| Column (type, NN) | ความหมาย / สิ่งที่อาจเข้าใจผิด | ตัวอย่าง |
|---|---|---|
| account_no (varchar(20), NN, PK) | เลขบัญชี **กรอกเอง** ไม่ได้ generate รูปแบบ `xxx-x-xxxxx-x` เป็นข้อความ (มีขีด) ไม่ใช่ตัวเลข | `123-4-56789-0` |
| owner_name (varchar(100), NN) | ชื่อเจ้าของบัญชีตามธนาคาร ไม่จำเป็นต้องตรงกับ `customers.display_name` | `Somchai Jaidee` |
| balance (numeric(12,2), NN, default 0) | ยอดเงินคงเหลือ (THB) ห้ามติดลบ (CHECK ≥ 0). เปลี่ยนได้ผ่าน IBankService เท่านั้น (Debit ใช้ UPDATE แบบมีเงื่อนไข `balance >= amount`). เติมเงิน demo (E20) ได้ครั้งละไม่เกิน 1,000,000.00 เพื่อไม่ให้เกินขนาด numeric(12,2) (D21) | `20000.00` |
| is_frozen (boolean, NN, default false) | `true` = บัญชีถูกอายัด **ห้ามทั้งเงินออกและเงินเข้า** (ซื้อไม่ได้, refund เข้าไม่ได้, เติมเงินไม่ได้) (D13). ไม่มี endpoint เปลี่ยนค่า ตั้งจาก seed data เท่านั้น | `false` |

## 2. bank_transactions — รายการเดินบัญชี (ทุกครั้งที่เงินเปลี่ยน)
| Column (type, NN) | ความหมาย / สิ่งที่อาจเข้าใจผิด | ตัวอย่าง |
|---|---|---|
| id (int, NN, PK) | identity สร้างอัตโนมัติ | `7` |
| account_no (varchar(20), NN, FK → bank_accounts) | บัญชีที่เงินเคลื่อนไหว | `123-4-56789-0` |
| type (smallint, NN) | ทิศทางเงิน: **0-Debit** (เงินออก, ตอนซื้อ), **1-Credit** (เงินเข้า, ตอน refund หรือเติมเงิน) | `0` |
| amount (numeric(12,2), NN) | จำนวนเงิน THB **เป็นบวกเสมอ** (CHECK > 0) ทิศทางดูจาก type ไม่ใช่เครื่องหมาย | `459.00` |
| reference (varchar(50), NN) | ที่มาของรายการ: `ORDER-{orders.id}`, `REFUND-{refund_requests.id}` หรือ `DEPOSIT` (เติมเงินตอน demo). เป็นข้อความ ไม่ใช่ FK | `ORDER-1` |
| created_at (timestamptz, NN) | เวลาที่เงินเคลื่อนไหว (UTC) | `2026-12-03T06:15:00Z` |

## 3. customers — ลูกค้า
| Column (type, NN) | ความหมาย / สิ่งที่อาจเข้าใจผิด | ตัวอย่าง |
|---|---|---|
| id (int, NN, PK) | identity สร้างอัตโนมัติ. ในเฟสนี้ไม่มี login จึงใช้ id นี้ใน URL (D1) | `1` |
| display_name (varchar(100), NN) | ชื่อที่แสดงในร้าน | `Somchai` |
| email (varchar(200), NN, unique) | อีเมล ห้ามซ้ำ. ยังไม่ใช้ login (เตรียมไว้ next phase) | `somchai@example.com` |
| bank_account_no (varchar(20), NN, FK → bank_accounts) | บัญชีธนาคารจำลองที่ใช้ **ตัดเงินตอนซื้อและรับเงินคืน** ลูกค้า 1 คนมี 1 บัญชี | `123-4-56789-0` |
| created_at (timestamptz, NN) | วันที่สมัคร (UTC) | `2026-11-01T03:00:00Z` |

## 4. sellers — ผู้ขาย
| Column (type, NN) | ความหมาย / สิ่งที่อาจเข้าใจผิด | ตัวอย่าง |
|---|---|---|
| id (int, NN, PK) | identity สร้างอัตโนมัติ ใช้ใน URL `/api/sellers/{sellerId}` | `1` |
| display_name (varchar(100), NN) | ชื่อสตูดิโอ/ผู้ขาย ที่แสดงในหน้าเกม | `Moonlit Pixel Studio` |
| email (varchar(200), NN, unique) | อีเมลติดต่อ ห้ามซ้ำ | `hello@moonlitpixel.example` |
| created_at (timestamptz, NN) | วันที่ลงทะเบียน (UTC) | `2026-10-15T03:00:00Z` |

ไม่มีบัญชีรับเงินของผู้ขายในเฟสนี้ รายได้ดูจาก UC-13 เท่านั้น (D18)

## 5. genres — แนวเกม
| Column (type, NN) | ความหมาย / สิ่งที่อาจเข้าใจผิด | ตัวอย่าง |
|---|---|---|
| id (int, NN, PK) | **กรอกเอง ไม่ใช่ identity** (1, 2, 3, …) เพื่อให้ seed data และ `.http` อ้างอิงเลขคงที่ได้ (D8) | `3` |
| name (varchar(50), NN, unique) | ชื่อแนวเกม (ภาษาอังกฤษ) ห้ามซ้ำ | `RPG` |

## 6. games — เกม
| Column (type, NN) | ความหมาย / สิ่งที่อาจเข้าใจผิด | ตัวอย่าง |
|---|---|---|
| id (int, NN, PK) | identity สร้างอัตโนมัติ | `5` |
| seller_id (int, NN, FK → sellers) | ผู้ขายเจ้าของเกม. แก้ได้เฉพาะ seller คนนี้ (คนอื่นได้ 404, D10) และเปลี่ยนเจ้าของไม่ได้ | `1` |
| title (varchar(150), NN) | ชื่อเกม (ชื่อสมมติ ไม่ใช้เครื่องหมายการค้าจริง). ค้นหาด้วย ILIKE แบบ substring (ไม่สนตัวพิมพ์; `%` `_` ที่ผู้ใช้พิมพ์เป็นตัวอักษรธรรมดา, D20) | `Starfall Tactics` |
| description (text) | คำอธิบายเกม. **NULL = ผู้ขายยังไม่ได้เขียน** | `Turn-based strategy in space.` |
| price (numeric(12,2), NN) | **ราคาปัจจุบัน** (THB) ต้อง > 0 (D16). เปลี่ยนได้ทุกเมื่อ แต่ **ไม่กระทบราคาที่ลูกค้าจ่ายไปแล้ว** ซึ่งเก็บใน `order_items.unit_price` (D11) | `459.00` |
| status (smallint, NN, default 0) | **0-Draft** (ร่าง ยังไม่ขาย), **1-OnSale** (ขายอยู่ ค้นหาและซื้อได้), **2-Unlisted** (ถอนจากร้าน ซื้อไม่ได้ แต่ผู้ที่ซื้อแล้วยังมีใน Game List). เปลี่ยนผ่าน `:publish` / `:unlist` เท่านั้น. เกม OnSale ต้องมี `game_genres` อย่างน้อย 1 แถวเสมอ (ตอน publish D12 และตอนแก้ไข D22) | `1` |
| release_date (date) | วันวางจำหน่าย (ข้อมูลแสดงผลเท่านั้น **ไม่ได้ใช้บล็อกการซื้อ**). NULL = ยังไม่ประกาศ | `2026-11-20` |
| created_at (timestamptz, NN) | วันที่ผู้ขายเพิ่มเกม (UTC) ไม่ใช่วันวางขาย | `2026-11-01T04:00:00Z` |

## 7. game_genres — เกมอยู่ในแนวไหนบ้าง (many-to-many)
| Column (type, NN) | ความหมาย / สิ่งที่อาจเข้าใจผิด | ตัวอย่าง |
|---|---|---|
| game_id (int, NN, PK, FK → games) | ส่วนหนึ่งของ composite PK `(game_id, genre_id)` เกมหนึ่งมีได้หลายแนว | `5` |
| genre_id (int, NN, PK, FK → genres) | ส่วนหนึ่งของ composite PK. ตอนแก้เกม (PUT) แถวของเกมนั้น **ถูกแทนที่ทั้งชุด**. เกม Draft/Unlisted ไม่มีแถวเลยได้ แต่เกม OnSale ต้องมี ≥ 1 แถว (D12, D22) | `3` |

## 8. customer_interests — แนวเกมที่ลูกค้าสนใจ (many-to-many)
| Column (type, NN) | ความหมาย / สิ่งที่อาจเข้าใจผิด | ตัวอย่าง |
|---|---|---|
| customer_id (int, NN, PK, FK → customers) | ส่วนหนึ่งของ composite PK `(customer_id, genre_id)` | `1` |
| genre_id (int, NN, PK, FK → genres) | แนวที่สนใจ ใช้คำนวณเกมแนะนำ (D9). `PUT .../interests` **แทนที่ทั้งชุด**; ไม่มีแถวเลย = ยังไม่ตั้งความสนใจ → ไม่มีเกมแนะนำ | `3` |

## 9. orders — การชำระเงินที่สำเร็จ 1 ครั้ง (checkout)
| Column (type, NN) | ความหมาย / สิ่งที่อาจเข้าใจผิด | ตัวอย่าง |
|---|---|---|
| id (int, NN, PK) | identity สร้างอัตโนมัติ. ใช้เป็น reference ใน bank `ORDER-{id}` | `12` |
| customer_id (int, NN, FK → customers) | ลูกค้าที่ซื้อ | `1` |
| ordered_at (timestamptz, NN) | เวลาที่ชำระเงินสำเร็จ (UTC) | `2026-12-03T06:15:00Z` |
| total_amount (numeric(12,2), NN) | ยอดรวมที่ตัดเงินจริง (THB) = ผลรวม `order_items.unit_price`. **ไม่ลดลงเมื่อมี refund** (ดู refunded_at ของแต่ละ item แทน) | `1139.00` |

> **ไม่มีคอลัมน์ status**: order มีเฉพาะการจ่ายเงินที่สำเร็จเท่านั้น ถ้าตัดเงินไม่ผ่านจะไม่มีแถวใน orders เลย (D4)

## 10. order_items — เกมแต่ละเกมใน order
| Column (type, NN) | ความหมาย / สิ่งที่อาจเข้าใจผิด | ตัวอย่าง |
|---|---|---|
| id (int, NN, PK) | identity สร้างอัตโนมัติ | `20` |
| order_id (int, NN, FK → orders) | order ที่รายการนี้อยู่. unique `(order_id, game_id)` = เกมเดียวกันซ้ำใน order เดียวไม่ได้ | `12` |
| game_id (int, NN, FK → games) | เกมที่ซื้อ | `5` |
| unit_price (numeric(12,2), NN) | **ราคาที่จ่ายจริง** (THB) คัดลอกจาก `games.price` ตอนซื้อ. ถ้าภายหลังผู้ขายเปลี่ยนราคา ค่านี้ไม่เปลี่ยน; refund คืนเงินเท่าค่านี้ | `459.00` |
| refunded_at (timestamptz) | เวลาที่ refund สำเร็จ. **NULL = ยังไม่ถูก refund**. set ได้ครั้งเดียว | `NULL` |

## 11. game_list_entries — Game List (เกมที่ลูกค้าเป็นเจ้าของ, R2)
| Column (type, NN) | ความหมาย / สิ่งที่อาจเข้าใจผิด | ตัวอย่าง |
|---|---|---|
| id (int, NN, PK) | identity สร้างอัตโนมัติ (API ใช้ gameId ใน URL ไม่ใช้ id นี้) | `31` |
| customer_id (int, NN, FK → customers) | เจ้าของ. เก็บซ้ำกับ order เพื่อให้ทำ unique `(customer_id, game_id)` ได้ = **มีเกมเดียวกันได้ครั้งเดียว** (กันซื้อซ้ำ/double click) | `1` |
| game_id (int, NN, FK → games) | เกมที่เป็นเจ้าของ | `5` |
| order_item_id (int, NN, unique, FK → order_items) | รายการซื้อที่ทำให้ได้เกมนี้ ใช้หาราคาที่จ่ายตอน refund. 1 order item ↔ 1 entry | `20` |
| added_at (timestamptz, NN) | เวลาที่ได้เกม = เวลาซื้อ (เท่ากับ `orders.ordered_at`). **กรอบ 14 วันของ refund นับจากค่านี้** | `2026-12-03T06:15:00Z` |
| playtime_minutes (int, NN, default 0) | เวลาเล่นสะสม **หน่วยนาที** (จำลองผ่าน `:play`) ห้ามติดลบ. refund ได้เมื่อ **< 120** | `45` |

> แถวนี้ **ถูกลบ** เมื่อ refund สำเร็จ (D5) ประวัติยังอยู่ที่ `order_items.refunded_at` และ `refund_requests`. ซื้อใหม่หลัง refund ได้ (D14)

## 12. refund_requests — คำขอคืนเงินทุกครั้ง (ทั้งอนุมัติและปฏิเสธ)
| Column (type, NN) | ความหมาย / สิ่งที่อาจเข้าใจผิด | ตัวอย่าง |
|---|---|---|
| id (int, NN, PK) | identity สร้างอัตโนมัติ. ใช้เป็น reference ใน bank `REFUND-{id}` | `3` |
| order_item_id (int, NN, FK → order_items) | รายการซื้อที่ขอคืน (ลูกค้าและเกมหาได้จาก order item). 1 order item มีคำขอได้หลายครั้ง (ถูกปฏิเสธแล้วขอใหม่ได้) แต่อนุมัติได้ครั้งเดียว | `20` |
| requested_at (timestamptz, NN) | เวลาที่ขอ (UTC) = "now" ที่ใช้ตัดสินกฎ | `2026-12-04T02:00:00Z` |
| reason (varchar(500)) | เหตุผลจากลูกค้า (ตัดช่องว่างหน้าหลังแล้ว, ยาวเกิน 500 → 400). **NULL = ไม่ได้ให้เหตุผล** (ไม่ส่ง, body ว่าง หรือมีแต่ช่องว่าง) ไม่บังคับ และไม่มีผลต่อการตัดสิน | `Game crashes on start` |
| playtime_minutes (int, NN) | **snapshot** เวลาเล่น ณ ตอนขอ (เพราะ Game List entry อาจถูกลบไปแล้ว) (D7) | `45` |
| status (smallint, NN) | **0-Approved** (คืนเงินแล้ว), **1-Rejected** (ไม่ผ่านกฎ ไม่มีเงินเคลื่อนไหว). ไม่มีสถานะ "Pending" เพราะระบบตัดสินทันที (D6) | `0` |
| decision_note (varchar(200), NN) | เหตุผลที่ระบบตัดสิน (ภาษาอังกฤษ ข้อความเดียวกับที่ API ตอบ). Approved: `Bought within 14 days and played {n} minutes (< 120)`; Rejected: `Bought {n} days ago (limit 14 days)` หรือ `Played {n} minutes (must be < 120)` | `Bought within 14 days and played 30 minutes (< 120)` |
