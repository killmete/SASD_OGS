<!-- Design (Phase 2): decision log. The architect writes the proposals; only the lead sets the Status after the team decides. -->
# Decisions: GameStore design

> AI เสนอ ทีมตัดสินใจ. ทุกข้อเริ่มที่ **Status: Proposed by AI** ช่อง Status แก้ได้โดย lead เท่านั้น หลังทีมตอบ (Approved by team (วันที่) / Changed by team)
>
> ข้อที่มี **[เปลี่ยนจาก §8]** คือจุดที่ต่างจาก starting design ใน PROMPT.md §8

---
### D1. ระบุตัวผู้ใช้อย่างไรในเฟสนี้ (login)
- **คำถาม:** ต้องมี login ไหม หรือส่ง id มาใน URL
- **ทางเลือก:** (a) ไม่มี login, id อยู่ใน URL (`/api/customers/{customerId}/...`) (b) JWT login เต็มรูปแบบ (c) header `X-Customer-Id` แบบง่าย
- **ข้อเสนอ:** (a)
- **เหตุผล:** demo ผ่าน `.http` ง่าย ไม่มีโค้ด security ที่ทีมต้องอธิบาย และไม่อยู่ใน R1/R2/O1–O3. เป็น limitation ที่รู้ตัว: ใครรู้ id ก็เรียกแทนคนอื่นได้. Next phase (UC-20) เพิ่ม JWT แล้วเช็กว่า user ที่ login ตรงกับ id ใน URL โดย route ไม่ต้องเปลี่ยน
- **Status:** Approved by team (3 Dec 2026)

### D2. ธนาคารจำลองอยู่ที่ไหน
- **คำถาม:** การ "ตัดเงินจากบัญชีธนาคาร" (R1) จำลองอย่างไร
- **ทางเลือก:** (a) `IBankService` + ตาราง `bank_accounts`, `bank_transactions` ใน DB เดียวกัน (b) แยกเป็น Web API อีกตัว + DB อีกตัว (c) เก็บ balance ไว้ในตาราง customers เลย
- **ข้อเสนอ:** (a)
- **เหตุผล:** ง่ายที่สุดที่ยังแยก "ร้าน" กับ "ธนาคาร" ชัด (interface + ตารางแยก). เพราะอยู่ DB เดียวกัน การซื้อจึงเป็น database transaction เดียว all-or-nothing ได้จริง. Debit เป็น UPDATE แบบมีเงื่อนไข (`WHERE balance >= amount AND NOT is_frozen`) คำสั่งเดียว จึงเช็กและหักเงินแยกกันไม่ได้. **ถ้าเป็นธนาคารจริง** จะเปลี่ยน: (1) เรียกผ่าน network (HTTP) มี timeout/retry (2) ต้องมี idempotency key (เช่น order id) กันตัดเงินซ้ำตอน retry (3) DB transaction ครอบธนาคารไม่ได้ ต้องมี order สถานะ Pending และ compensation (ถ้าบันทึก order ไม่สำเร็จหลังตัดเงิน ต้องสั่ง refund/void) (4) โค้ดที่เปลี่ยนคือ class ที่ implement `IBankService` เท่านั้น. Endpoint `:deposit` มีไว้ demo เท่านั้น ระบบจริงไม่มี
- **Status:** Approved by team (3 Dec 2026)

### D3. ชนิดข้อมูลเงิน [เปลี่ยนจาก §8]
- **คำถาม:** §8 ให้ `games.price numeric(10,2)` แต่ `balance numeric(12,2)` ควรใช้แบบเดียวกันไหม
- **ทางเลือก:** (a) `numeric(12,2)` ทุกคอลัมน์เงิน (b) ตาม §8 (price 10,2 ที่เหลือ 12,2) (c) PostgreSQL `money` (d) เก็บเป็นสตางค์ (bigint)
- **ข้อเสนอ:** (a) `numeric(12,2)` ทุกที่ (`games.price`, `orders.total_amount`, `order_items.unit_price`, `bank_accounts.balance`, `bank_transactions.amount`) C# ใช้ `decimal`, สกุลเงิน THB
- **เหตุผล:** ชนิดเดียวทั้งระบบ อธิบายง่าย ไม่ต้องกังวลเรื่องค่าใหญ่ไม่พอเมื่อคัดลอก price ไป unit_price หรือรวมเป็น total. ไม่ใช้ `money` เพราะผลขึ้นกับ locale (`lc_monetary`) ของ server. ไม่ใช้ float/double เพราะทศนิยมเพี้ยน. API ปฏิเสธค่าที่มีทศนิยมเกิน 2 ตำแหน่ง (400)
- **Status:** Approved by team (3 Dec 2026)

### D4. order หนึ่งรายการคืออะไร และการจ่ายเงินที่ล้มเหลว
- **คำถาม:** ซื้อหลายเกมพร้อมกันเป็นกี่ order และถ้าตัดเงินไม่ผ่านต้องเก็บอะไรไหม
- **ทางเลือก:** (a) 1 checkout = 1 order, จ่ายไม่ผ่าน = ไม่มี order (rollback) (b) เก็บ order ทุกครั้งพร้อม status Paid/Failed (c) 1 เกม = 1 order
- **ข้อเสนอ:** (a)
- **เหตุผล:** ไม่ต้องมี status ของ order และ state diagram เพิ่ม. ทุกขั้นตอน (insert order → debit `ORDER-{id}` → insert order_items → insert game_list_entries → commit) อยู่ใน transaction เดียว ล้มที่ขั้นไหนก็ rollback ทั้งหมด จึงไม่มีทาง "เงินหายแต่ไม่ได้เกม". double click ถูกกันด้วย unique `(customer_id, game_id)` ทำให้ request ที่สองได้ 409 และไม่ตัดเงิน. ข้อเสีย: ไม่มีประวัติการจ่ายที่ล้มเหลว (ยอมรับได้ใน demo; ดู error ใน response แทน)
- **Status:** Approved by team (3 Dec 2026)

### D5. refund แล้วทำอย่างไรกับ Game List entry
- **คำถาม:** ลบแถว `game_list_entries` หรือ mark ว่า refunded
- **ทางเลือก:** (a) ลบแถว (ประวัติอยู่ที่ `order_items.refunded_at` + `refund_requests`) (b) เพิ่มคอลัมน์ status/removed_at แล้วกรองทุก query
- **ข้อเสนอ:** (a) ลบ
- **เหตุผล:** "Game List = เกมที่เป็นเจ้าของตอนนี้" ตรงตามความหมาย ทุก query ไม่ต้องกรอง status. refund ครั้งที่สองล้มเองเพราะหา entry ไม่เจอ (404). unique `(customer_id, game_id)` ยังใช้ได้เมื่อซื้อใหม่ (D14). playtime ที่หายไปพร้อมแถวถูกเก็บเป็น snapshot ใน refund_requests (D7). กันกดซ้ำพร้อมกันด้วยการ set `refunded_at` เฉพาะเมื่อยังเป็น NULL (แก้ได้ 0 แถว = rollback)
- **Status:** Approved by team (3 Dec 2026)

### D6. refund_requests เก็บคำขอที่ถูกปฏิเสธด้วยไหม
- **คำถาม:** บันทึกเฉพาะที่อนุมัติ หรือทุกครั้ง และต้องมีสถานะ Pending ไหม
- **ทางเลือก:** (a) บันทึกทุกครั้ง status 0-Approved / 1-Rejected ไม่มี Pending (b) บันทึกเฉพาะ Approved (c) มี Pending แล้วให้ Admin อนุมัติ
- **ข้อเสนอ:** (a)
- **เหตุผล:** กฎตัดสินอัตโนมัติทันที จึงไม่ต้องมี Pending. การเก็บที่ถูกปฏิเสธช่วย demo/audit ("ลูกค้าเคยขอแล้วถูกปฏิเสธเพราะอะไร", E12). ผลข้างเคียงที่ต้องเข้าใจ: response เป็น **422 แต่ยังมีแถวถูกบันทึก** (ตั้งใจ). ถ้า refund ล้มเพราะธนาคาร (frozen) ไม่บันทึกอะไร เพราะไม่ใช่การตัดสินตามกฎ. (c) เป็น next phase ได้
- **Status:** Approved by team (3 Dec 2026)

### D7. เพิ่ม `refund_requests.playtime_minutes` (snapshot) [เปลี่ยนจาก §8]
- **คำถาม:** ต้องเก็บเวลาเล่นตอนขอ refund ไหม
- **ทางเลือก:** (a) เพิ่มคอลัมน์ snapshot (b) ไม่เก็บ ใช้ decision_note อย่างเดียว
- **ข้อเสนอ:** (a)
- **เหตุผล:** entry ถูกลบเมื่อ refund สำเร็จ (D5) ถ้าไม่เก็บ จะพิสูจน์ย้อนหลังไม่ได้ว่าทำไมถึงอนุมัติ. เพิ่มแค่ 1 คอลัมน์ int
- **Status:** Approved by team (3 Dec 2026)

### D8. genre id กรอกเอง
- **คำถาม:** `genres.id` เป็น identity หรือกรอกเอง
- **ทางเลือก:** (a) กรอกเอง (1, 2, 3, …) (b) identity
- **ข้อเสนอ:** (a)
- **เหตุผล:** genre เป็นข้อมูลอ้างอิงที่ไม่ค่อยเปลี่ยน มาจาก seed data. id คงที่ทำให้ `.http`, test และ request ตัวอย่าง (`genreIds: [1, 3]`) ไม่เพี้ยนเมื่อสร้าง DB ใหม่. ไม่มี endpoint เพิ่ม genre ในเฟสนี้ (เพิ่มผ่าน seed + migration; จะมีสูตรใน code walkthrough)
- **Status:** Approved by team (3 Dec 2026)

### D9. ลำดับเกมแนะนำ
- **คำถาม:** เกมแนะนำ (UC-06) คำนวณและเรียงอย่างไร
- **ทางเลือก:** (a) genre ตรงความสนใจ ≥ 1, ไม่รวมเกมที่มีแล้ว, เรียงตามจำนวน genre ที่ตรง ↓ แล้วยอดขาย (ไม่นับ refund) ↓ แล้วชื่อ ↑, สูงสุด 10 (b) แนะนำจาก genre ของเกมใน Game List (แบบที่ background research เขียน) (c) แค่สุ่ม
- **ข้อเสนอ:** (a); ถ้ายังไม่ตั้งความสนใจ คืนรายการว่าง
- **เหตุผล:** ตรงกับ O2 "ค้นหาตามความสนใจ" ตรงไปตรงมา อธิบายได้ใน 1 นาที ผลลัพธ์คงที่ทดสอบได้ (มีชื่อเป็นตัวตัดสินสุดท้าย). (b) เพิ่มได้ภายหลังโดยไม่ต้องเปลี่ยนตาราง. หมายเหตุ: background-research ส่วน O2 เสนอ "tag ตรงกับเกมใน Game List" แต่ §8 ใช้ customer_interests จึงเสนอตาม §8 (ทีมเลือกได้)
- **Status:** Approved by team (3 Dec 2026)

### D10. seller แก้เกมของ seller อื่น
- **คำถาม:** ตอบ 403 หรือ 404
- **ทางเลือก:** (a) 404 Not Found (b) 403 Forbidden
- **ข้อเสนอ:** (a) 404
- **เหตุผล:** query เดียว `WHERE id = gameId AND seller_id = sellerId` ไม่เจอก็ 404 โค้ดสั้น และไม่บอกคนอื่นว่ามีเกม id นี้อยู่. ไม่มี login (D1) การแยก 403 จึงไม่มีความหมายมากนัก
- **Status:** Approved by team (3 Dec 2026)

### D11. หลัง publish แล้ว seller แก้อะไรได้บ้าง
- **คำถาม:** แก้ข้อมูลเกมที่ขายอยู่ได้ไหม และเปลี่ยนราคาแล้วกระทบการซื้อเก่าไหม
- **ทางเลือก:** (a) แก้ title, description, price, release_date, genres ได้ทุกสถานะ; status เปลี่ยนผ่าน `:publish`/`:unlist` เท่านั้น; seller_id แก้ไม่ได้ (b) แก้ได้เฉพาะตอน Draft (c) ห้ามเปลี่ยนราคาหลัง publish
- **ข้อเสนอ:** (a)
- **เหตุผล:** เหมือนร้านจริงที่ปรับราคาได้. ราคาที่ลูกค้าจ่ายเก็บใน `order_items.unit_price` จึงไม่มีผลย้อนหลัง: ยอดขายเก่าและเงิน refund ยังถูกต้อง. ราคาใหม่มีผลกับการซื้อครั้งถัดไปเท่านั้น
- **Status:** Approved by team (3 Dec 2026)

### D12. การเปลี่ยนสถานะเกม และเกมที่ Unlisted
- **คำถาม:** เปลี่ยนสถานะอย่างไร ลบเกมได้ไหม เกม Unlisted เป็นอย่างไรกับคนที่ซื้อแล้ว
- **ทางเลือก:** (a) Draft → OnSale ⇄ Unlisted; publish ต้องมี genre ≥ 1; เปลี่ยนผิดลำดับ = 422; ไม่มีลบ; Unlisted ยังอยู่ใน Game List เล่นและ refund ได้ (b) เพิ่ม Deleted/ลบจริง (c) publish ไม่ต้องมี genre
- **ข้อเสนอ:** (a)
- **เหตุผล:** ลบเกมไม่ได้เพราะ order_items อ้างถึง (FK) Unlisted ทำหน้าที่แทน. เงื่อนไข genre ≥ 1 ทำให้เกมที่ขายค้นหาตาม genre และถูกแนะนำได้ (O2) [เงื่อนไข genre เพิ่มจาก §8]. ลูกค้าที่ซื้อแล้วยังเป็นเจ้าของ แม้ร้านเลิกขาย (แบบ Steam)
- **Status:** Approved by team (3 Dec 2026)

### D13. บัญชี frozen ทำอะไรได้บ้าง
- **คำถาม:** frozen ห้ามแค่เงินออก หรือห้ามทั้งเข้าและออก
- **ทางเลือก:** (a) ห้ามทั้ง Debit และ Credit (ซื้อ, refund, deposit ได้ 422) (b) ห้ามแค่ Debit
- **ข้อเสนอ:** (a)
- **เหตุผล:** กฎเดียว "frozen = เงินไม่เคลื่อนไหว" อธิบายง่าย ทั้ง Debit และ Credit เช็กเงื่อนไขเดียวกัน. ผลคือ refund ของบัญชี frozen ได้ 422 และไม่มีอะไรเปลี่ยน (ลูกค้ายังมีเกมอยู่ ขอใหม่ได้เมื่อปลดอายัด ถ้ายังอยู่ในกรอบเวลา)
- **Status:** Approved by team (3 Dec 2026)

### D14. ซื้อเกมเดิมใหม่หลัง refund
- **คำถาม:** หลัง refund ซื้อเกมเดิมได้อีกไหม
- **ทางเลือก:** (a) ได้ (เป็น order item ใหม่ entry ใหม่ เวลาเล่นเริ่ม 0) (b) ไม่ได้
- **ข้อเสนอ:** (a)
- **เหตุผล:** ไม่ต้องมีโค้ดเพิ่ม (entry ถูกลบแล้ว unique ไม่ชน). ช่องโหว่ "ซื้อ-เล่น-คืน" วนซ้ำยอมรับได้ใน demo (Steam เองแก้ด้วยการตรวจพฤติกรรม ซึ่งอยู่นอกขอบเขต)
- **Status:** Approved by team (3 Dec 2026)

### D15. เกมที่ไม่ได้ OnSale ในหน้าร้าน
- **คำถาม:** `GET /api/games/{gameId}` ของเกม Draft/Unlisted และการซื้อเกมเหล่านี้ ตอบอะไร
- **ทางเลือก:** (a) หน้าร้าน (E02, E03) แสดงเฉพาะ OnSale อื่นๆ 404; ตอนซื้อ (E07) เกมที่มีอยู่แต่ไม่ OnSale ได้ 422, ไม่มีอยู่ได้ 404 (b) ทุกกรณี 404
- **ข้อเสนอ:** (a)
- **เหตุผล:** หน้าร้านไม่เปิดเผยเกมร่าง. ตอนซื้อแยก 422 ให้ demo/test กฎ "เกมที่ไม่ได้ขายซื้อไม่ได้" ได้ชัด. seller ดูเกมทุกสถานะของตัวเองผ่าน E13; ลูกค้าดูเกมที่ตัวเองมีผ่าน Game List
- **Status:** Approved by team (3 Dec 2026)

### D16. ราคาต้องมากกว่า 0 [เปลี่ยนจาก §8]
- **คำถาม:** §8 ให้ price ≥ 0 (มีเกมฟรีได้) แต่ `bank_transactions.amount > 0`
- **ทางเลือก:** (a) price > 0 (ไม่มีเกมฟรีในเฟสนี้) (b) price ≥ 0 แล้วข้ามการตัดเงินเมื่อยอดรวมเป็น 0
- **ข้อเสนอ:** (a)
- **เหตุผล:** ตัด edge case ออก (ไม่มี order ยอด 0, ไม่มี refund 0 บาท, ไม่ต้องมี if พิเศษใน PurchaseService). เกมฟรี/free-to-play เป็น next phase
- **Status:** Approved by team (3 Dec 2026)

### D17. endpoint ที่ต่างจาก §8 [เปลี่ยนจาก §8]
- **คำถาม:** endpoint ครบพอไหม
- **ทางเลือก/ข้อเสนอ:** (1) **เพิ่ม** `GET /api/customers/{customerId}/refund-requests` (E12) เพื่อแสดงคำขอที่ถูกปฏิเสธ (D6) ใน demo (2) **ไม่เพิ่ม** `GET .../interests` แยก ให้ `GET /api/customers/{customerId}` คืน `interestGenreIds` แทน (3) ไม่มี endpoint ลบเกม (D12) หรือเพิ่ม genre (D8). รวม 20 endpoints (เพดาน 25)
- **เหตุผล:** ทุก endpoint โยงกับ use case และ requirement ได้ ไม่มีตัวที่ไม่มีคนเรียก
- **Status:** Approved by team (3 Dec 2026)

### D18. รายได้ของ seller
- **คำถาม:** ต้องโอนเงินให้ seller เมื่อขายได้ไหม
- **ทางเลือก:** (a) ไม่โอน รายได้คำนวณจาก order_items (UC-13) (b) seller มีบัญชีธนาคารและ Credit ทุกการขาย
- **ข้อเสนอ:** (a)
- **เหตุผล:** O1 ขอแค่ "seller เพิ่มเกมขาย". (b) เพิ่มตาราง/คอลัมน์ และทำให้ refund ต้องดึงเงินคืนจาก seller (ซับซ้อน). เป็น next phase
- **Status:** Approved by team (3 Dec 2026)

### D19. enum ใน DB และใน API
- **คำถาม:** เก็บ enum อย่างไร และ API ส่งอะไร
- **ทางเลือก:** (a) DB เก็บ smallint ตาม code ใน data dictionary, API ส่งเป็นชื่อ (`"OnSale"`) (b) API ส่งเลข (c) DB เก็บข้อความ
- **ข้อเสนอ:** (a)
- **เหตุผล:** เก็บเป็นเลขตามกติกาวิชา (และตามตัวอย่างอาจารย์ "0-Available, 1-Occupied"). ส่งเป็นชื่อทำให้ผลใน `.http` อ่านออกตอน demo โดยไม่ต้องเปิดตาราง code. C# enum กำหนดเลขชัดเจน (`Draft = 0, OnSale = 1, Unlisted = 2`)
- **Status:** Approved by team (3 Dec 2026)

### D20. รายละเอียดการค้นหา
- **คำถาม:** ค้นหาอะไร แบ่งหน้าอย่างไร
- **ทางเลือก:** (a) search = ILIKE บน title เท่านั้น, filter genreId/minPrice/maxPrice, หน้าละ 20 คงที่, เรียงตามชื่อ, คืน array (ไม่มี totalCount) (b) full-text search + เลือก pageSize/sort ได้
- **ข้อเสนอ:** (a)
- **เหตุผล:** พอสำหรับ O2/R1 และอธิบายได้ทุกบรรทัด. ข้อมูล seed มี 15–20 เกม การแบ่งหน้าแทบไม่ถูกใช้แต่มีไว้แสดงหลักการ
- **Status:** Approved by team (3 Dec 2026)

### D21. วงเงินฝากสูงสุดของ E20 deposit (demo)
- **คำถาม:** `POST /api/bank/accounts/{accountNo}:deposit` รับ amount ได้ใหญ่แค่ไหน. ตอนนี้ถ้า amount (หรือ balance หลังบวก) เกินขนาด `numeric(12,2)` (สูงสุด 9,999,999,999.99) PostgreSQL จะ error และ API ตอบ **500** แทนที่จะเป็น 400
- **ทางเลือก:** (a) จำกัด amount ต่อครั้ง ≤ 1,000,000.00 → 400 `amount must not be greater than 1000000.00` (b) จำกัดที่ขนาดสูงสุดของ numeric(12,2) แบบเดียวกับ `price` (c) ตรวจ balance + amount ไม่ให้เกิน 9,999,999,999.99 (ต้องอ่าน balance ก่อน หรือเพิ่มเงื่อนไขใน UPDATE ของ bank) (d) ไม่ทำอะไร ปล่อย 500
- **ข้อเสนอ:** (a) ตรวจต่อจาก 400 ที่มีอยู่แล้ว: amount ≤ 0 → `amount must be greater than 0`, ทศนิยมเกิน 2 ตำแหน่ง → `amount must have at most 2 decimal places`, แล้วจึง > 1,000,000.00
- **เหตุผล:** if เดียวใน `BankDemoService` อธิบายง่าย ตัวเลขกลมจำง่ายตอน demo และพอสำหรับเติมเงินซื้อเกม (เกมแพงสุดใน seed 890.00). ป้องกัน 500 จากการส่งค่าใหญ่ครั้งเดียว ซึ่งเป็นกรณีที่ทดสอบ/ถูกถามบ่อยที่สุด. ข้อจำกัดที่รู้ตัว: ถ้าฝาก 1,000,000.00 ซ้ำเกือบหมื่นครั้ง balance ยังล้นได้ (ยอมรับได้ใน demo; ทางแก้คือ (c)). deposit เป็น endpoint demo เท่านั้น ระบบจริงไม่มี (D2). requirement: R1 (demo support ของ UC-02)
- **Status:** Approved by team (3 Dec 2026)

### D22. เกม OnSale ต้องมี genre อย่างน้อย 1 เสมอ (E15)
- **คำถาม:** D12 บังคับว่า publish ต้องมี genre ≥ 1 แต่ `PUT /api/sellers/{sellerId}/games/{gameId}` ยังแก้เกมที่ OnSale ให้ `genreIds: []` (หรือไม่ส่ง genreIds) ได้ ทำให้มีเกมที่ขายอยู่แต่หาตาม genre ไม่เจอและไม่ถูกแนะนำ
- **ทางเลือก:** (a) E15 บนเกม **OnSale** ที่ genreIds ว่างหรือไม่ส่งมา → 400 `An on-sale game needs at least one genre`; Draft/Unlisted ไม่มี genre ได้เหมือนเดิม (b) ยอมให้ว่าง แล้ว unlist ให้อัตโนมัติ (c) ไม่ทำอะไร (เงื่อนไข D12 ใช้แค่ตอน publish)
- **ข้อเสนอ:** (a) ตรวจหลังการตรวจข้อมูลอื่นของ E15 (title, price, genre ซ้ำ/ไม่มีจริง) และหลัง 404 ของเกม
- **เหตุผล:** ทำให้กฎของ D12 เป็นจริง "ตลอดเวลา" ไม่ใช่แค่ตอน publish: เกมที่ขายอยู่ค้นหาตาม genre และถูกแนะนำได้เสมอ (O2). เป็น if เดียวใน `SellerGameService` ไม่ต้องเปลี่ยนตาราง. ใช้ 400 (ไม่ใช่ 422) เพราะเป็นข้อมูลใน request ที่ไม่ครบสำหรับเกมสถานะนี้ แก้ได้โดยส่ง genreIds ให้ถูก. (b) เปลี่ยนสถานะแบบแอบๆ ผ่าน PUT ขัดกับ D11 ที่ว่า status เปลี่ยนผ่าน `:publish`/`:unlist` เท่านั้น. requirement: O1, O2
- **Status:** Approved by team (3 Dec 2026)

### D23. Presentation Layer: static web (HTML + CSS + JavaScript) ในโปรเจกต์ ASP.NET Core เล็กๆ ของตัวเอง
- **คำถาม:** ทีมขอให้มี UI (PROMPT.md §0 ตัวเลือก `static-web`) จะทำ UI แบบไหน เสิร์ฟจากที่ไหน และ browser จะเรียก API ข้าม port ได้อย่างไร
- **ทางเลือก:**
  (a) **static-web** (HTML + CSS + JavaScript ธรรมดา ใช้ `fetch`, ไม่มี build step) เสิร์ฟโดยโปรเจกต์ `src/GameStore.PresentationLayer` (ASP.NET Core ที่ทำแค่ `UseDefaultFiles` + `UseStaticFiles`) ที่ `http://localhost:5090`; API ที่ `http://localhost:5080` เปิด CORS ให้ origin นี้
  (b) React / SPA ที่มี build step (npm, Vite, JSX, bundler)
  (c) วางไฟล์ static ใน `wwwroot` ของโปรเจกต์ API (`GameStore.DomainLayer`) เลย (origin เดียวกัน ไม่ต้องมี CORS)
  (d) ไม่มี UI ต่อ (demo ด้วย `.http` อย่างเดียว เหมือนเดิม)
- **ข้อเสนอ:** (a)
- **เหตุผล:**
  - **ง่ายและอธิบายได้ทุกบรรทัด** (กฎ AI ข้อ 2): ไม่มี npm, bundler, JSX, state library. เปิดไฟล์ `.js` อ่านแล้วเห็นเลยว่าปุ่มไหนเรียก endpoint ไหน. (b) เพิ่มเครื่องมือและแนวคิดที่ทีมต้องอธิบายตอนถูกถาม โดยไม่ได้ช่วย requirement R1/R2/O1–O3 เพิ่ม
  - **แยก layer ชัด** ตรงกับ layer map ใน CLAUDE.md: Presentation Layer เป็นโปรเจกต์ของตัวเองและคุยกับระบบผ่าน REST API เท่านั้น. (c) ทำให้ไฟล์ UI ไปอยู่ในโปรเจกต์ Domain Layer ซึ่งปนกัน (และปนความเป็นเจ้าของไฟล์ของ backend-engineer กับ frontend-engineer) แม้จะไม่ต้องมี CORS
  - ใช้ ASP.NET Core เป็นตัวเสิร์ฟไฟล์ จึงรันด้วย `dotnet run` แบบเดียวกับ API ไม่ต้องติดตั้งอะไรเพิ่ม
  - **CORS:** UI (5090) กับ API (5080) คนละ origin browser จึงบล็อก `fetch` ถ้า API ไม่อนุญาต. API อ่านรายการ origin จาก config key `Cors:AllowedOrigins` ใน `appsettings.json` ซึ่งเป็น**แหล่งเดียว** (ไม่มีค่า fallback เขียนตายตัวในโค้ด; ถ้าไม่ตั้งค่า = ไม่อนุญาต cross-origin เลย) dev: `["http://localhost:5090", "http://127.0.0.1:5090"]` (เปิด UI ด้วย `localhost` หรือ `127.0.0.1` ก็ได้ เพราะ browser ถือเป็นคนละ origin) แล้วอนุญาตเฉพาะ origin เหล่านั้น ไม่ใช้ `AllowAnyOrigin`, ไม่ต้องส่ง credentials (ไม่มี login, D1) และไม่ expose response header ใดเพิ่ม (UI อ่านแค่ JSON body). เป็น config ที่ API เท่านั้น ไม่เปลี่ยน endpoint
  - **Port:** API `5080` (เดิม), UI `5090`. ต้องรันทั้งสองโปรเจกต์ตอน demo
  - **ไม่มี login (D1 ไม่เปลี่ยน):** UI มีตัวเลือก "demo account" (customer 1–3 / seller 1–2 จาก seed) แล้วเอา id ไปใส่ใน URL ของ API. รายการนี้เขียนตายตัวใน JavaScript เพราะไม่มี endpoint list customers/sellers และไม่เพิ่ม (คง 20 endpoints). เป็น limitation เดิมของ D1 ที่ตอนนี้เห็นชัดบนหน้าจอ
  - error จาก API เป็น ProblemDetails, UI แสดงข้อความจาก field `detail` ตรงๆ จึงไม่ต้องเขียนกฎซ้ำฝั่ง UI (กฎธุรกิจอยู่ใน Domain Layer ที่เดียว)
  - `.http` file และ Scalar UI ยังอยู่ เป็น demo client ตัวที่สอง (ใช้ test และ demo กรณี error ที่ UI ไม่ได้เปิดให้กด)
  - ไม่เปลี่ยน endpoint, ตาราง หรือกฎธุรกิจใดๆ. ทุกหน้าจอโยงกับ endpoint และ use case เดิม (ดูคอลัมน์ Screen ใน `rest-api.md`). requirement: ช่วย demo R1, R2, O1–O3 (ไม่มี requirement ใหม่)
- **Status:** Approved by team (3 Dec 2026)
