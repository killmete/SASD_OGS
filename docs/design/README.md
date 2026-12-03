<!-- Design (Phase 2): index of the design documents with short Thai explanations. Proposed by AI, approved by team 3 Dec 2026; changes need the team's OK through the lead. -->
# GameStore Design (Group 4, Problem B: Online Game Store)

> **สถานะ: ทีมอนุมัติแล้ว (3 Dec 2026)** ทีมเป็นเจ้าของ design (กติกา AI ของวิชา) การแก้ไขหลังจากนี้ต้องให้ทีมตกลงผ่าน lead. ทุกจุดที่ต้องตัดสินใจอยู่ใน `decisions.md` (D1–D22 ทีมอนุมัติแล้วทั้งหมด รวม D21–D22 เมื่อ 3 Dec 2026). **D23 (Presentation Layer = static web) ยังเป็น Proposed by AI รอทีมตัดสินใจ** ไม่เปลี่ยน endpoint ตาราง หรือกฎธุรกิจ

## 1. ไฟล์ในโฟลเดอร์นี้

| ไฟล์ | เนื้อหา | เปิดด้วย |
|---|---|---|
| `use-cases.md` | actors, ตาราง use case (Kite/Sea, priority, requirement), use case text ของทุก Must/Should | อ่านตรง |
| `use-case-diagram.puml` | Use case diagram สไตล์อาจารย์ (Kite = ส้ม, Sea = ฟ้า, Next phase = ขาวขอบฟ้า + legend) | PlantUML |
| `c4-container.dsl` | C4 system context + container diagram | https://playground.structurizr.com/ |
| `erd.dbml` | ตาราง 12 ตาราง (PK, FK, NN, unique, default, check ใน note) | https://dbdiagram.io |
| `erd.mmd` | ERD เดียวกันแบบ Mermaid (สำรองเวลา render) | Mermaid CLI / GitHub |
| `data-dictionary.md` | ความหมายและตัวอย่างของทุกคอลัมน์ เน้นจุดที่เข้าใจผิดได้ | อ่านตรง |
| `state-diagrams.md` | state diagram ของ games.status, owned game, refund_requests.status, bank is_frozen | Mermaid |
| `rest-api.md` | 20 endpoints: ตาราง (มีคอลัมน์ Screen) + ตาราง screen → endpoints + DTO + controller signature สไตล์อาจารย์ | อ่านตรง |
| `decisions.md` | การตัดสินใจ D1–D23 พร้อมทางเลือกและเหตุผล | อ่านตรง |

## 2. C4: กล่องแต่ละกล่องคืออะไร

| กล่อง | ประเภท | คำอธิบาย |
|---|---|---|
| Customer | Person | ลูกค้า ค้นหา ซื้อ เล่น (จำลอง) refund และดูเกมแนะนำ |
| Seller | Person | ผู้ขาย เพิ่ม/แก้ไข/publish/unlist เกม และดูยอดขาย |
| GameStore | Software System | ระบบร้านเกมทั้งหมดของเรา |
| Web UI (Presentation Layer) | Container (ใน GameStore) | **ใหม่ (D23, ทีมอนุมัติ 3 Dec 2026)** หน้าเว็บสำหรับ customer และ seller: HTML + CSS + JavaScript ธรรมดา (`fetch`, ไม่มี build step) อยู่ในโปรเจกต์ `src/GameStore.PresentationLayer` ซึ่งเป็น ASP.NET Core เล็กๆ ที่ทำหน้าที่เสิร์ฟไฟล์ static อย่างเดียว ที่ `http://localhost:5090`. JavaScript ทำงานใน browser แล้วเรียก REST API (`http://localhost:5080`) ด้วย JSON/HTTP เท่านั้น ไม่แตะ database และไม่มีกฎธุรกิจ (แสดง error จาก `detail` ของ ProblemDetails). API ต้องเปิด CORS ให้ origin นี้ (config `Cors:AllowedOrigins` เป็นแหล่งเดียว; dev อนุญาต `http://localhost:5090` และ `http://127.0.0.1:5090`). ไม่มี login (D1): เลือก "demo account" customer 1–3 / seller 1–2 แล้ว id ไปอยู่ใน URL. หน้าจอ: Header (ยอดเงิน), Store, Game detail, Cart, My Game List, Orders, Refunds, Bank, For you, Seller: My games / Add / Edit game / Sales (โยงกับ endpoint ใน `rest-api.md` ข้อ 2.1) |
| Demo Client (.http / Scalar) | Container (ใน GameStore) | demo client ตัวที่สอง ยังอยู่คู่กับ Web UI: ไฟล์ `.http` (Visual Studio / httpyac) และ Scalar UI (`/scalar`) ที่ API เปิดให้ตอน Development. ใช้ test และ demo กรณี error ที่ UI ไม่มีปุ่มให้กด |
| REST API (Domain Layer) | Container | ASP.NET Core Web API (.NET 10) ที่ `http://localhost:5080`: Controllers (HTTP เท่านั้น) → Services (กฎธุรกิจ) → DTOs. คือโปรเจกต์ `GameStore.DomainLayer` |
| Database | Container | PostgreSQL 18 ติดตั้งในเครื่อง (ไม่ใช้ Docker) เข้าถึงผ่าน EF Core 10 + Npgsql (`GameStore.DataAccessLayer`) เก็บทั้ง 12 ตาราง |
| Simulated Bank | Software System (External, สีเทา) | ธนาคารจำลอง วาดแยกเพื่อแสดงว่า "ในความเป็นจริงคือระบบภายนอก". เฟสนี้คือโค้ด `IBankService` + ตาราง `bank_accounts`, `bank_transactions` ใน DB เดียวกัน (D2) |

ความสัมพันธ์: Customer/Seller —Uses→ Web UI —Calls [JSON/HTTP]→ REST API; Customer/Seller —Uses (demo and tests)→ Demo Client —Calls [JSON/HTTP]→ REST API —Reads from and writes to [EF Core 10 + Npgsql]→ Database; REST API —Debits and credits customer accounts [IBankService]→ Simulated Bank

## 3. ตารางแต่ละตารางคืออะไร (12 ตาราง)

| ตาราง | หน้าที่ | Requirement |
|---|---|---|
| `bank_accounts` | บัญชีธนาคารจำลอง: เลขบัญชี (กรอกเอง), ยอดเงิน, อายัดหรือไม่ | R1 |
| `bank_transactions` | ทุกครั้งที่เงินเข้า/ออก (Debit ตอนซื้อ, Credit ตอน refund/เติมเงิน) | R1, O3 |
| `customers` | ลูกค้า ผูกกับบัญชีธนาคารจำลอง 1 บัญชี | R1, R2 |
| `sellers` | ผู้ขาย เจ้าของเกม | O1 |
| `genres` | แนวเกม (id กรอกเอง) | O2 |
| `games` | เกมในร้าน ราคาปัจจุบัน และสถานะ Draft/OnSale/Unlisted | R1, O1 |
| `game_genres` | เกมไหนอยู่แนวไหน (many-to-many) | O2 |
| `customer_interests` | ลูกค้าสนใจแนวไหน ใช้หาเกมแนะนำ (many-to-many) | O2 |
| `orders` | การ checkout ที่จ่ายเงินสำเร็จ 1 ครั้ง (จ่ายไม่ผ่าน = ไม่มีแถว) | R1 |
| `order_items` | เกมแต่ละเกมใน order พร้อมราคาที่จ่ายจริง และเวลาที่ถูก refund | R1, O3 |
| `game_list_entries` | **Game List**: ลูกค้ามีเกมอะไร ซื้อเมื่อไร เล่นไปกี่นาที | R2 |
| `refund_requests` | คำขอคืนเงินทุกครั้ง ทั้งอนุมัติและปฏิเสธ พร้อมเหตุผล | O3 |

## 4. ตัวเลขสรุป
- Use cases: Kite 2, Sea 10 ในเฟสนี้ (Must 3, Should 5, Could 2) + Next phase 5
- ตาราง 12 (เพดาน ~12), endpoints 20 (เพดาน ~25)
- ความต่างจาก starting design (PROMPT.md §8): D3 (เงิน numeric(12,2) ทุกที่), D7 (playtime snapshot), D12 (publish ต้องมี genre), D16 (price > 0), D17 (เพิ่ม E12). หลังอนุมัติ: D21 (deposit ≤ 1,000,000.00), D22 (เกม OnSale แก้ให้ไม่มี genre ไม่ได้). เสนอเพิ่ม: D23 (Web UI static web บน :5090 + CORS, รอทีม)
- หน้าจอ Web UI 11 หน้า (D23) ใช้ endpoint เดิมทั้ง 20 ตัว ไม่มี endpoint หรือตารางใหม่
