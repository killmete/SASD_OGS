# Q&A prep: คำถามที่อาจารย์น่าจะถาม (GameStore, SASD 2026, Group 4, Problem B)

อ้างอิงเฉพาะสิ่งที่มีอยู่ในโค้ดจริงตอนนี้ (slice S0-S5 และ Web UI D23). เลขบรรทัดตรวจแล้วกับไฟล์ปัจจุบัน ถ้าโค้ดเลื่อน ให้ค้นด้วยชื่อ method.
รายละเอียดโค้ดอยู่ใน `docs/code-walkthrough.md` (หัวข้อที่อ้างเป็น "WT x.y"), เหตุผลการออกแบบอยู่ใน `docs/design/decisions.md` (D1-D20).
คำตอบสั้น ๆ พร้อมพูด; ถ้าถูกถามต่อ ให้เปิดไฟล์ที่อ้าง.

---

## A. สถาปัตยกรรมและการออกแบบ

**1. ทำไมแบ่งเป็นชั้นแบบนี้ (layers)?**
ใช้ classic layered architecture ตามที่วิชากำหนด: Domain Layer (`GameStore.DomainLayer`: Controller, Service, Bank, DTO) กับ Data Access Layer (`GameStore.DataAccessLayer`: Entity, `DbContext`, migration). Presentation Layer เป็น Web UI แบบ static (`GameStore.PresentationLayer`) ที่เรียกเฉพาะ REST API (D23); ไฟล์ `.http` เป็น client เดโมตัวที่สอง. ข้อดี: แต่ละชั้นมีหน้าที่เดียว ทุกคนในทีมหาโค้ดเจอ (Controller = HTTP, Service = กฎธุรกิจ, `DbContext` = ข้อมูล). กฎ: DomainLayer อ้าง DataAccessLayer ได้ ไม่ให้กลับกัน. ดู `CLAUDE.md` (Layer map), WT 1.

**2. ทำไมไม่ใช้ Repository, MediatR, AutoMapper, CQRS?**
เป็นกฎ Simplicity ของทีม: ทุกคนต้องอธิบายและแก้ทุกส่วนได้. `DbContext` ของ EF Core เป็นทั้ง unit of work และ repository อยู่แล้ว การห่ออีกชั้นไม่ได้ช่วยในขนาดโปรเจกต์นี้ (โค้ดเขียนเองไม่ถึง ~2,000 บรรทัด). Service ใช้ `DbContext` ตรง ๆ เช่น `PurchaseService.cs:14`. การแมป entity เป็น DTO ทำด้วยมือ เช่น `PurchaseService.cs:170-179`.

**3. Controller ทำอะไร และไม่ทำอะไร?**
ทำอย่างเดียว: อ่าน request, เรียก service ตัวเดียว, คืน DTO. ไม่ใช้ `DbContext`, ไม่มี try/catch, ไม่มีกฎธุรกิจ. ตัวอย่างที่สั้นที่สุด `GameListController.RefundGame` (`GameListController.cs:29-36`) ทำแค่เรียก `refundService.RefundAsync`. ถ้าต้องการหยุด use case จะโยน `ApiException` จาก service.

**4. ทำไมต้องมี DTO ทำไมไม่คืน entity ตรง ๆ?**
(1) entity มี navigation property วนกัน (Order <-> OrderItem) ทำให้ serialize แล้วไม่ปลอดภัย (2) ไม่ต้องรั่วคอลัมน์ภายใน และแยกรูปแบบ API (`rest-api.md`) ออกจากรูปแบบตาราง (3) request DTO ใช้ชนิด nullable (`List<int>?`, `int?`) เพื่อให้ค่าที่ขาดได้ 400 พร้อมข้อความของเราเอง. DTO เป็น `record` ล้วน ๆ อยู่ใน `Dtos/` (เช่น `RefundDtos.cs`). กฎ: Controller คืน DTO ไม่คืน entity. WT 2.6.

**5. ทำไมระบุตัวผู้ใช้ด้วย id ใน URL ทำไมไม่มี login?**
D1 (ทีมอนุมัติแล้ว): เฟสนี้ไม่มี login (Web UI ใช้ตัวเลือก Demo account แทน ดูข้อ 49) เพื่อให้เดโมง่ายและไม่มีโค้ด security ที่ทีมต้องอธิบาย และ login ไม่อยู่ใน R1/R2/O1-O3. เป็น limitation ที่รู้ตัว: ใครรู้ id ก็เรียกแทนคนอื่นได้. เฟสถัดไป (UC-20) เพิ่ม JWT แล้วเช็กว่า user ที่ login ตรงกับ id ใน URL โดย route ไม่ต้องเปลี่ยน. ส่วนการใช้ id ใน URL เองเป็นสไตล์ REST: ทรัพยากรอยู่ใต้เจ้าของ เช่น `customers/{customerId}/game-list`.

**6. ทำไม route แบบ `game-list/5:refund` (resource + `:verb`)?**
action ที่ไม่ใช่ CRUD (play, refund, publish, unlist, deposit) ไม่เหมาะกับ PUT/DELETE ตรง ๆ จึงใช้ `:verb` ต่อท้าย resource (รูปแบบเดียวกับ Google API design). ตกลงไว้ใน `CLAUDE.md` (Conventions) และ `rest-api.md`; พิสูจน์ว่า routing ใช้ได้จริงตั้งแต่ S0.

**7. ทำไมใช้ exception (`ApiException`) แทนการคืน Result?**
Service ยังเป็น method ธรรมดาที่คืน DTO และ error ทุกชนิดผ่านจุดเดียว: `ApiExceptionHandler` แปลงเป็น ProblemDetails (`ApiException.cs:20-29` มี factory 4 ตัว, `ApiExceptionHandler.cs`). ลงทะเบียนที่ `Program.cs:50-51`, `:75`. โค้ด controller เลยสั้น. WT 4.7.

**8. ทำไม error เป็น ProblemDetails และเลือก status code อย่างไร?**
ProblemDetails คือรูปแบบ JSON มาตรฐาน (RFC 9457: `title`, `status`, `detail`) client อ่านง่ายและเหมือนกันทุก endpoint. ใช้ 400 = input ไม่ถูก (เช่น gameIds ว่าง), 404 = ไม่พบ, 409 = ขัดแย้งกับสถานะปัจจุบัน (มีเกมแล้ว), 422 = ผิดกฎธุรกิจ (เงินไม่พอ, frozen, เกมไม่ได้ขาย, refund ไม่ผ่านกฎ). `rest-api.md` มีตาราง error.

**9. ทำไมเวลาใช้ `TimeProvider` ไม่ใช้ `DateTime.UtcNow`?**
ให้ "ตอนนี้" มาจากที่เดียวที่ inject ได้ (`Program.cs:31`) เพื่อให้ทดสอบกฎเวลา (14 วัน) ด้วยเวลาปลอมได้. กฎ refund ยิ่งเป็น pure: `RefundRule.Check(purchasedAt, now, playtime)` (`RefundRule.cs:23`) รับ `now` เข้ามา ไม่อ่านนาฬิกาเอง. เวลาเก็บเป็น `timestamptz` (UTC). WT 4.2.

---

## B. ฐานข้อมูล

**10. ทำไมเงินเป็น `numeric(12,2)` ไม่ใช้ `money`, `float`?**
D3. `float/double` ทศนิยมเพี้ยน (0.1 + 0.2). `money` ของ PostgreSQL ผลขึ้นกับ `lc_monetary` ของ server และแม่นยำจำกัดเฉพาะชนิด. `numeric(12,2)` + `decimal` ใน C# ถูกต้องตรงตัว ใช้ชนิดเดียวทั้งระบบ (สกุล THB) ทั้ง 5 คอลัมน์: `GameStoreDbContext.cs:36, 48, 100, 141, 153`. ตั้ง `CHECK` เช่น `balance >= 0` (`:32`), `price > 0` (`:94`). WT 4.1.

**11. Migration คืออะไร ทำงานอย่างไร?**
EF Core เทียบโมเดลปัจจุบันกับ `GameStoreDbContextModelSnapshot.cs` แล้ว generate ไฟล์โค้ดที่มี `Up` (อัปเดต schema) กับ `Down` (ย้อน). เรามี 1 migration `20261202181006_InitialCreate.cs` (`Up` `:15`, `Down` `:527`) สร้าง 12 ตาราง + index + seed. `dotnet ef database update` รัน migration ที่ยังไม่ถูกบันทึกใน `__EFMigrationsHistory`. ห้ามแก้ migration ที่ commit แล้ว ให้เพิ่มอันใหม่. สูตรเต็มอยู่ WT 5.1.

**12. Seed data ทำอย่างไร ทำไมเลือกวันที่คงที่?**
`HasData` ใน `SeedData.cs` (เรียกจาก `GameStoreDbContext.cs:194`) ถูกรวมใน migration จึงมีเหมือนกันทุกเครื่องที่ `database update`. ใช้ `Utc(...)` วันที่คงที่ ไม่ใช้ `DateTime.UtcNow` (`SeedData.cs:10-11`) เพื่อให้ seed ไม่เปลี่ยนทุกครั้งที่ generate. มีลูกค้า 3 คน (Somchai/Malee/Preecha frozen), seller 2, genre 8, เกม 18 (17 Unlisted, 18 Draft) และ "การซื้อเก่า" ของ Somchai เกม 1 เมื่อ 10 พ.ย. 2026 (`SeedData.cs:117-...`) ไว้เดโม "เกิน 14 วัน". Npgsql ตั้ง sequence ต่อจาก id ที่ seed ให้ จึงไม่ชน (WT 4.6).

**13. ทำไม enum เก็บเป็นตัวเลขใน DB แต่ JSON เป็นชื่อ?**
D19. DB เก็บ `smallint` ด้วย `HasConversion<short>()` (`GameStoreDbContext.cs:47, 101, 188`) ตามรหัสที่ระบุใน data dictionary ส่วน API คืนชื่อ (`"OnSale"`, `"Approved"`) ด้วย `JsonStringEnumConverter` (`Program.cs:53-55`) ให้อ่านง่าย.

**14. ทำไม FK เกือบทั้งหมดเป็น `Restrict` (ไม่ cascade)?**
กันลบข้อมูลที่มีประวัติผูกอยู่ (เช่น ลบเกมแล้ว order_items หาย). มี `Cascade` เฉพาะ `game_genres` กับ `customer_interests` (`GameStoreDbContext.cs:117, 129`) เพราะเป็นตารางที่เราแทนที่ทั้งชุดอยู่แล้ว.

**15. ทำไม `genres.id` ไม่ใช่ identity?**
D8: genre เป็นข้อมูลอ้างอิงชุดเล็ก (8 แถว) ที่ผูกกับ seed จึงกรอก id เอง (`ValueGeneratedNever()`, `GameStoreDbContext.cs:86`) ไม่มี endpoint เพิ่ม genre. วิธีเพิ่ม genre: WT 5.4.

**16. ทำไมใช้ PostgreSQL เครื่องจริงแทน Docker?**
ทีมเลือกติดตั้ง PostgreSQL 18 ในเครื่อง (เครื่องไม่มี Docker) บันทึกไว้ใน `CLAUDE.md` และ `docs/ai-usage-log.md` แถว 2. connection string อยู่ใน `appsettings.Development.json` (placeholder) และรหัสจริงอยู่ในไฟล์ `appsettings.Development.local.json` ที่ git-ignore (`.gitignore:22`, `Program.cs:15`) รหัสผ่านจึงไม่เข้า git. WT 4.8.

---

## C. การซื้อและธนาคารจำลอง (R1)

**17. การซื้อแบบ all-or-nothing ทำงานอย่างไร?**
`PurchaseService.BuyGamesAsync` (`PurchaseService.cs:17-87`) validate ก่อน (400/404/422/409) แล้วเปิด transaction (`:39`): insert order -> debit `ORDER-{id}` -> insert order_items + game_list_entries -> commit (`:84`). ถ้าขั้นใดล้มเหลว `RollbackAsync` (`:50`, `:74`) ยกเลิกทั้งหมด เงินจึงไม่หายโดยไม่ได้เกม (D4). ราคามาจาก DB ไม่ใช่จาก request (`:33`). ตารางที่แตะอยู่ใน WT 3.1. เทสต์: `PurchaseApiTests.cs`, `RollbackAfterDebitTests.cs`.

**18. ถ้ากดซื้อซ้ำสองครั้ง (double-click) เกิดอะไรขึ้น?**
ได้ 1 order, 1 debit, 1 game list entry; request ที่สองได้ 409. เหตุผล: ทั้งคู่ผ่านการเช็ก "มีเกมหรือยัง" (`:30`) แต่ตอน insert `game_list_entries` ตัวที่สองชน unique index `(customer_id, game_id)` (`GameStoreDbContext.cs:175`) -> Npgsql โยน `23505` ถูกจับที่ `PurchaseService.cs:70` -> `RollbackAsync` ยกเลิก debit ของตัวที่สองด้วย -> 409. พิสูจน์ด้วยเทสต์ `Double_click_purchase_creates_one_order_one_debit_and_one_game_list_entry` (`PurchaseApiTests.cs:188`) ที่ยิง 2 request พร้อมกัน. ข้อสังเกตที่ทีมรู้: ถ้าเงินพอแค่ชุดเดียว ตัวที่สองอาจได้ 422 (เงินไม่พอ) แทน 409 แต่เงินปลอดภัยเสมอ (ข้อ T4 ใน `docs/progress.md`).

**19. ธนาคารจำลองอย่างไร และถ้าเป็นธนาคารจริงต้องเปลี่ยนอะไร?**
จำลองด้วย `IBankService` (`DebitAsync`, `CreditAsync`, `GetAccountAsync`) ที่ implement เป็น `SimulatedBankService` บนตาราง `bank_accounts` กับ `bank_transactions` ใน DB เดียวกัน (D2). debit เป็น UPDATE เงื่อนไขเดียว `WHERE balance >= amount AND NOT is_frozen` (`SimulatedBankService.cs:22-24`) จึงไม่มี race ของ "เช็กแล้วหัก". บัญชี frozen จ่ายและรับไม่ได้ (D13).
ถ้าเปลี่ยนเป็นธนาคารจริง: (1) เปลี่ยน class ที่ implement `IBankService` ที่เดียว (Controller/Service อื่นไม่แตะ) แต่ (2) ธนาคารจริงอยู่นอก DB ของเรา **rollback ของเราเรียกคืนเงินไม่ได้** ต้องมีขั้นตอนชดเชย (void/reverse) หรือสถานะ order แบบ Pending/Paid/Failed, (3) ต้องส่ง idempotency key (เราใช้ reference `ORDER-{id}`/`REFUND-{id}` เป็นต้นแบบ) เพื่อกัน debit ซ้ำเมื่อ retry, (4) ต้องมี timeout/retry และการยืนยันผลแบบ asynchronous, (5) เรื่อง authentication กับธนาคาร และเก็บเลขบัญชีอย่างปลอดภัย. ทั้งหมดนี้ไม่ได้ทำในเฟสนี้ (D2, WT 4.3).

**20. ทำไม bank ต้องให้ผู้เรียกเปิด transaction (`EnsureCallerTransaction`)?**
ถ้า bank เปิดและ commit เอง UPDATE จะ commit ไปก่อนแล้ว rollback พร้อม order ไม่ได้ -> เงินหายแต่ไม่ได้เกม. จึงให้ `PurchaseService`/`RefundService`/`BankDemoService` เป็นเจ้าของ transaction และ `SimulatedBankService.cs:82-88` throw `InvalidOperationException` ถ้าลืม (ข้อผิดพลาดของโปรแกรมเมอร์ ไม่ใช่ของผู้ใช้). WT 4.3.

**21. ทำไมเงินไม่พอได้ 422 ไม่ใช่ 400 หรือ 409?**
input ถูกต้องและ resource มีจริง แต่ผิด "กฎธุรกิจ" จึงเป็น 422. 400 ใช้กับรูปแบบ input ผิด, 409 ใช้เมื่อสถานะซ้ำ/ขัดแย้ง (เช่น มีเกมอยู่แล้ว). ข้อความ `Insufficient funds: need 890.00, balance 50.00` (`PurchaseService.cs:162-163`) และ `.http:95-101`.

**22. ถ้าซื้อหลายเกมในรอบเดียวและเกมหนึ่งใช้ไม่ได้?**
ทั้ง order ล้ม ไม่มีอะไรถูกบันทึก (1 checkout = 1 order, D4): ตรวจก่อนเปิด transaction ว่าทุกเกมมีจริง (404) และ OnSale (422) (`PurchaseService.cs:90-109`) และไม่ซ้ำกับที่มี (409, `:112-119`).

**22a. ทำไมเติมเงินต้องมีเพดาน 1,000,000.00 ต่อครั้ง (D21)?**
คอลัมน์เงินเป็น `numeric(12,2)` รับได้สูงสุด 9,999,999,999.99; ถ้าไม่จำกัด ผู้เรียกส่ง `amount` ใหญ่มากแล้วยอดบัญชีล้น ทำให้ฐานข้อมูล error และผู้ใช้ได้ 500 แทนที่จะเป็นข้อผิดพลาดของ input. จึงเช็กที่ `BankDemoService.cs:38-41` (`MaxDeposit` `:17`): เกินเพดาน = 400 `amount must not be greater than 1000000.00`, เท่ากับ 1,000,000.00 พอดียังผ่าน. เป็น endpoint สำหรับเดโมเท่านั้น (ธนาคารจริงมีวงเงินของตัวเอง). เทสต์ `BankDepositApiTests.cs:53` และ `:71`, `.http:111-119`. WT 2.4, 4.1, `docs/design/decisions.md` D21.

---

## D. Refund (O3)

**23. กฎ refund คืออะไร และขอบเขตเป็นอย่างไร?**
Steam-style: ซื้อมาไม่เกิน 14 วัน **และ** เล่นน้อยกว่า 120 นาที. อยู่ใน `RefundRule.cs` เป็น pure method ที่เดียว (`RefundWindowDays = 14` `:14`, `PlaytimeLimitMinutes = 120` `:17`). ขอบเขต: ครบ 14 วัน**พอดี ยังคืนได้** (`now > Deadline` ถึงจะปฏิเสธ, `:25`) แต่เล่น **120 นาทีพอดี คืนไม่ได้** (`>=`, `:31`). ตรวจเวลาก่อนเงื่อนไขเวลาเล่น. เทสต์ขอบเขต: `RefundRuleTests.cs` (14 วันลบ 1 นาที / พอดี / บวก 1 นาที; 119 / 120 / เกิน 120). ใช้กฎเดียวกันทั้งโชว์ `isRefundable` ใน Game List (`GameListService.cs:85`) และตัดสิน refund จริง (`RefundService.cs:57`).

**24. ขั้นตอน refund ทำอะไรบ้าง และถ้าล้มกลางทาง?**
ใน transaction เดียว (`RefundService.cs:22-150`): ล็อกแถว Game List (`FOR UPDATE`) -> เช็กกฎ -> insert `refund_requests` (Approved) -> `bank.CreditAsync(..., "REFUND-{id}")` -> ตั้ง `order_items.refunded_at` -> ลบ `game_list_entries` -> commit. ถ้า credit ล้ม (บัญชี frozen) -> rollback ทั้งหมด 422 ไม่มีแถวใน `refund_requests`, เกมยังอยู่, ไม่มีเงินขยับ (`:117-125`, เทสต์ `RefundApiTests.cs:138`). ถ้ากฎไม่ผ่าน: บันทึกแถว Rejected + commit แล้วตอบ 422 (`:58-67`, D6). WT 3.6.

**25. ถ้า refund กับ play เกิดพร้อมกัน (race) ป้องกันอย่างไร?**
`SELECT ... FOR UPDATE` (`RefundService.cs:37-40`) ล็อกแถว `game_list_entries` จน commit. `:play` ที่ทำ `UPDATE playtime_minutes = playtime_minutes + @m` (`GameListService.cs:54-56`) ต้องรอ. ผลคือเล่นเกิน 120 แล้วยังได้เงินคืนไม่ได้: ถ้า refund ได้ล็อกก่อน -> play หลังนั้น UPDATE ได้ 0 แถว -> 404; ถ้า play เสร็จก่อน (ถึง 130) -> refund เห็น 130 -> Rejected 422. เทสต์ `RefundConcurrencyTests.cs:34-68`. ตั้งใจใช้ SQL ตรง (`FromSql`) ไม่ต่อ LINQ เพื่อให้ `FOR UPDATE` ถูกส่งตามที่เขียน (`:34-36`). `FromSql` ใช้ interpolated string ที่ EF แปลงเป็น parameter จึงไม่เสี่ยง SQL injection. ข้อควรรู้: PostgreSQL default เป็น READ COMMITTED ซึ่งเราไม่ได้เปลี่ยน.

**26. ถ้ากด refund ซ้ำสองครั้ง?**
ครั้งที่ 2 ได้ 404 `Game N is not in your Game List` และไม่คืนเงินซ้ำ (D5: เกมถูกลบออกจาก Game List ตอนอนุมัติ). ถ้ายิงพร้อมกัน: ตัวที่สองรอล็อก แล้วไม่พบแถวที่ถูกลบ -> 404 (`:42-47`) และมีตาข่ายอีกชั้น `UPDATE order_items SET refunded_at ... WHERE refunded_at IS NULL` ได้ 0 แถว -> rollback (`:128-135`). เทสต์ `RefundConcurrencyTests.cs:10-31`: 200 หนึ่ง 404 หนึ่ง เครดิตครั้งเดียว. `.http:481-487`.

**27. คืนเงินเท่าไร ถ้า seller เปลี่ยนราคาหรือเลิกขายเกมไปแล้ว?**
คืนเท่า `order_items.unit_price` คือราคาที่จ่ายจริง (`RefundService.cs:105-108`) ไม่ใช่ราคาปัจจุบัน (D11). เกม Unlisted ยังคืนได้ถ้าเข้ากฎ เพราะยังอยู่ใน Game List (D12): `.http:570-578` คืน 99.00 ของเกมที่ unlist แล้ว.

**28. ทำไมเก็บคำขอที่ถูกปฏิเสธ (Rejected) ด้วย และทำไมเก็บ playtime ไว้ในคำขอ?**
D6: ใช้เป็นประวัติ/audit และโชว์ใน E12 (`GET customers/{id}/refund-requests`). ไม่มีสถานะ Pending เพราะกฎตัดสินทันที. D7: `refund_requests.playtime_minutes` เป็น snapshot ตอนขอ (`RefundService.cs:54`) เพราะแถว Game List ถูกลบเมื่ออนุมัติ.

**29. ทำไมข้อผิดพลาด "ไม่พบบัญชีธนาคาร" ตอน refund เป็น 422 ไม่ใช่ 404?**
ลูกค้าและเกมใน URL พบแล้ว ที่ผิดคือบัญชีที่ผูกกับลูกค้า ซึ่งปกติเกิดไม่ได้เพราะ `customers.bank_account_no` เป็น FK. ถ้าเกิดขึ้นถือว่า "รับเงินคืนไม่ได้" = กฎธุรกิจไม่ผ่าน (422) การตอบ 404 จะทำให้ client เข้าใจผิดว่าไม่มีเกม. `RefundService.cs:122-124`, เหมือน `PurchaseService.cs:166`.

**30. ทำไมใน `RefundService` มีชื่อเล่น `RefundRequestBody` / `RefundRequestRow`?**
มี 2 อย่างชื่อ `RefundRequest`: DTO ของ body (`RefundDtos.cs:7`) กับ entity ของตาราง `refund_requests`. ถ้า `using` ตรง ๆ จะคลุมเครือ จึงตั้ง alias ไว้ที่ `RefundService.cs:10-11` ให้อ่านออกว่าอันไหนคือ request body อันไหนคือแถวในตาราง.

**31. ซื้อ-เล่น-คืน วนซ้ำได้ไหม?**
ได้ (D14: ซื้อเกมเดิมใหม่หลัง refund ได้ entry ใหม่ playtime เริ่ม 0). เรารู้ว่าเป็นช่องโหว่และยอมรับในเดโม Steam แก้ด้วยการตรวจพฤติกรรมซึ่งอยู่นอกขอบเขต. เทสต์ `A_refunded_game_can_be_bought_again_as_a_new_entry`.

---

## E. Seller และ Game List

**32. ทำไม seller แก้เกมของ seller อื่นแล้วได้ 404 ไม่ใช่ 403?**
D10: เราหาเกมด้วย `g.Id == gameId && g.SellerId == sellerId` ใน query เดียว (`SellerGameService.cs:131-137`) เกมของคนอื่นจึงได้ข้อความ 404 เดียวกับเกมที่ไม่มีจริง ไม่รั่วว่า id นั้นมีอยู่. (ยังไม่มี login จึงไม่มี 403; seller id มาจาก URL ตาม D1.) เทสต์ `Another_seller_cannot_publish_unlist_or_edit_a_game_and_gets_404`, `.http:346-349`.

**33. สถานะเกม Draft/OnSale/Unlisted ทำงานอย่างไร?**
D12: เกมใหม่เป็น Draft เสมอ (`SellerGameService.cs:45`) -> `:publish` เป็น OnSale (ต้องมีอย่างน้อย 1 genre ไม่งั้น 422 `:95-98`) -> `:unlist` เป็น Unlisted (ต้องเป็น OnSale อยู่ `:110-113`) -> publish กลับได้. ลูกค้าเห็นเฉพาะ OnSale ในร้าน (D15) แต่คนที่ซื้อแล้วยังเก็บเกม Unlisted ใน Game List ได้ (`GameListService.cs:24`). ดู state diagram ใน `docs/design/state-diagrams.md`.

**33a. ทำไมแก้เกมที่ OnSale แล้วเอา genre ออกหมดไม่ได้ (D22) และทำไมเป็น 400 ไม่ใช่ 422?**
กฎเดียวกับ publish (D12): เกมที่ขายอยู่ต้องค้นหาตาม genre และถูกแนะนำตาม interests ได้ ถ้าไม่มี genre เกมจะหลุดจากทั้งสองอย่างโดยเงียบ ๆ. `EditGameAsync` เช็กที่ `SellerGameService.cs:69-72` -> 400 `An on-sale game needs at least one genre`. Draft/Unlisted ไม่มี genre ได้ เพราะยังไม่อยู่ในร้าน. ที่เป็น 400: นี่คือ request ที่ผิดในตัวเอง (body ที่ส่งมาใช้ไม่ได้) ส่วน publish เป็น 422 เพราะ request ถูกแต่สถานะปัจจุบันของเกมไม่ผ่านกฎธุรกิจ. เทสต์ `SellerGenreRuleApiTests.cs:15`, `.http:295-303`. WT 2.9.

**34. ถ้า seller แก้ราคาหลังมีคนซื้อไปแล้ว ประวัติเปลี่ยนไหม?**
ไม่เปลี่ยน (D11): `order_items.unit_price` เป็นสำเนาราคาที่จ่ายจริง (`PurchaseService.cs:57`). พิสูจน์ใน `.http:278-293` (แก้ 99 -> 79 ประวัติยังเห็น 99) และ `SellerSalesApiTests.cs:19`.

**35. Game List รู้ได้อย่างไรว่า refund ได้?**
`GameListService.ToDto` เรียก `RefundRule.Check(...)` (`GameListService.cs:85`) คืน `isRefundable` และ `refundDeadline = addedAt + 14 วัน` (`:91`). เป็นค่าที่ "ณ ตอนที่ดู" ระหว่างนั้นเวลาผ่านไปหรือมีการเล่นเพิ่มได้ ตอน refund จริงจึงตรวจซ้ำอีกครั้งภายใต้ล็อก.

**36. เล่นเกม (simulated play) บวกเวลาอย่างไรให้ไม่ทับกัน?**
`ExecuteUpdateAsync` เป็น `UPDATE ... SET playtime_minutes = playtime_minutes + @m` คำสั่งเดียว (`GameListService.cs:54-56`) ให้ DB เป็นผู้บวก ไม่ใช่อ่านมาบวกใน C#. เทสต์ `Ten_parallel_plays_of_10_minutes_add_up_to_100` (`GameListApiTests.cs:137`).

**37. เกมแนะนำ (recommendation) เรียงอย่างไร?**
D9: เกม OnSale ที่มี genre ตรง interest อย่างน้อย 1 อัน และลูกค้ายังไม่มี เรียงตาม (1) จำนวน genre ที่ตรงมาก->น้อย (2) ยอดขายที่ไม่ถูก refund มาก->น้อย (3) ชื่อ A->Z (4) id; เอา 10 อันดับแรก. เขียนเป็น C# ธรรมดาเพื่ออธิบายง่าย (`RecommendationService.cs:23-75`). ไม่มี interest = list ว่าง. เทสต์ `RecommendationApiTests.cs`.

**38. รายได้ seller คิดอย่างไร มีการจ่ายเงินให้ seller ไหม?**
D18: คำนวณอย่างเดียว ไม่มีการจ่ายเงินให้ seller. `revenue` = ผลรวม `unit_price` ของรายการที่ยังไม่ถูก refund (`SellerSalesService.cs:35`). หลัง refund `unitsRefunded` เพิ่ม รายได้ลด (`.http:580-587`).

---

## F. การทดสอบ

**39. ทดสอบอย่างไร ทั้งที่ไม่มี Docker?**
ใช้ PostgreSQL ที่ติดตั้งในเครื่อง: `TestDatabase.cs` สร้าง DB แยกชื่อ `gamestore_test` (`:16`) drop แล้ว migrate ใหม่หนึ่งครั้งต่อรอบ (`:58-59`) และยก API ผ่าน `WebApplicationFactory<Program>` (`:33`) ให้ชี้ DB นั้น (ไม่แตะ DB เดโม). ถ้าเชื่อมต่อ PostgreSQL ไม่ได้ เทสต์ที่ใช้ DB จะ skip พร้อมข้อความ (`SkipIfUnavailable`, `:26`) แทนที่จะล้ม. เทสต์ที่ใช้ DB รันทีละตัว (`DbCollection.cs`). ไม่ได้ใช้ Testcontainers เพราะไม่มี Docker. รวม 86 test (`dotnet test` 86/86).

**40. เทสต์ครอบคลุมอะไร และทดสอบ race จริงหรือ?**
unit test ของกฎ (`RefundRuleTests.cs`, ไม่ใช้ DB) + API test บน DB จริงของทุก UC. race ที่ทดสอบจริง: double-click ซื้อ (`PurchaseApiTests.cs:188`), 10 play พร้อมกัน, refund 2 ตัวพร้อมกัน, refund ชน play (`RefundConcurrencyTests.cs`). การ rollback หลัง debit พิสูจน์ด้วย fake bank ที่บังคับให้เกิด unique violation (`RollbackAfterDebitTests.cs`). นอกจากนี้ `.http` 73 request ผ่านบน DB ที่ migrate ใหม่ (README, `docs/ai-usage-log.md`).

**41. `.http` เดโมรันซ้ำได้ไหม?**
ต้องรันบน DB ที่เพิ่ง migrate เพราะ state เปลี่ยน (Malee เติมเงิน/ซื้อ/คืนเงิน). จึงมีคำสั่ง reset อยู่หัวไฟล์ `.http:7-10` และใน `docs/demo-script.md`. หลัง reset ต้อง restart API.

---

## G. AI

**42. ส่วนไหนที่ AI เขียน และตรวจอย่างไร?**
บันทึกครบใน `docs/ai-usage-log.md` (หนึ่งแถวต่อ phase/slice): AI (Claude Code, agent หลายบทบาท: architect, data-engineer, backend-engineer, qa-engineer, reviewer, presenter, lead) เสนอและเขียนโค้ด/เอกสาร; **ทีมเป็นเจ้าของ design** ทีมอนุมัติ D1-D20 เมื่อ 3 ธ.ค. 2026 (AI เสนอ ทีมตัดสิน). การตรวจ: `dotnet build` 0 warnings, `dotnet test` (82), `.http` รันบน DB ใหม่ (71), reviewer agent ตรวจแยกทุก slice (รวม explainability และ hallucination check), package/ API ตรวจกับ registry จริงก่อนใช้. ตัวอย่างปัญหาที่เจอและแก้: reviewer พบว่า S5 ใส่ endpoint ผิด controller จาก `rest-api.md` -> ย้ายกลับ; double-click ไม่มีเทสต์ -> เพิ่ม; AI เสนอ NuGet 11.x (.NET 11) -> pin 10.x. ช่อง "Team check" ในบันทึกให้สมาชิกกรอกเอง (ยังต้องกรอกให้ครบก่อนส่ง).

**43. ถ้า AI เขียนให้ แล้วทีมอธิบายโค้ดได้จริงไหม?**
กฎ AI ข้อ 2 ของวิชา: ทุกคนต้องอธิบายและแก้ได้ทุกส่วน จึงบังคับ simplicity (plain C#, ไฟล์ละไม่เกิน ~200 บรรทัด, คอมเมนต์ "why", ไม่ใช้ pattern ซับซ้อน) และมี `docs/code-walkthrough.md` (trace ของ UC-02/03/05, สูตรแก้โค้ด 4 แบบ). มีโหมด `quiz me` ให้ซ้อมตอบจากโค้ดจริง.

**44. AI เคยเขียนอะไรผิดหรือแต่งขึ้นเอง (hallucination) ไหม?**
กฎของทีม: ใช้เฉพาะ package/API ที่ตรวจว่ามีจริง (NuGet/npm แล้ว build). ที่ผ่านมาจุดที่ต้องแก้คือ (1) เวอร์ชัน NuGet 11.x ที่ไม่ตรง .NET 10 (2) endpoint ผิด controller เทียบกับ `rest-api.md` (3) test/`xunit.v3` บน SDK 10 ต้องมี `global.json`. ปัญหาและวิธีแก้ทั้งหมดอยู่ในคอลัมน์ "Problems found" ของ `docs/ai-usage-log.md`.

---

## H. ข้อจำกัดและเฟสถัดไป

**45. ระบบนี้ยังขาดอะไร (limitations) ที่ควรบอกตรง ๆ?**
(1) ไม่มี login/authorization (D1) ใครรู้ id ก็เรียกแทนได้ (2) ธนาคารเป็นการจำลองใน DB เดียว (3) E20 เติมเงินเกิน 1,000,000.00 ต่อครั้งได้ 400 (D21 กัน `numeric(12,2)` overflow) (4) UI เป็น static JS แบบง่าย: ไม่มี test อัตโนมัติ, รายชื่อ demo account เขียนตายตัว (5) seller ได้รับการคำนวณรายได้แต่ไม่มีการจ่ายเงิน (D18) (6) T5 ตัดสินแล้วเป็น D22 (แก้เกม OnSale แล้วไม่เหลือ genre = 400); คำถามเปิดอื่นดู `docs/progress.md`.

**46. ถ้ามีเวลาเพิ่มจะทำอะไรต่อ?**
JWT login (UC-20) โดยเช็ก user กับ id ใน URL (D1), ธนาคารจริงผ่าน `IBankService` (ดูข้อ 19), test อัตโนมัติของ UI, และการตรวจพฤติกรรมซื้อ-เล่น-คืน (ข้อ 31).

---

## I. Web UI (Presentation Layer, D23)

**47. ทำไม UI เป็น static HTML/JS ธรรมดา ไม่ใช้ React/Angular?**
กฎข้อ 2 ของวิชา: ทุกคนต้องอธิบายและแก้ได้ทุกบรรทัด และกฎ Simplicity ใน `CLAUDE.md`. ไม่มี npm/bundler/JSX/state library; เปิดไฟล์ `.js` อ่านแล้วเห็นว่าปุ่มไหนเรียก endpoint ไหน (`wwwroot/js` 15 ไฟล์ ~670 บรรทัด, ไฟล์ละหนึ่งหน้า). เสิร์ฟด้วย ASP.NET Core ตัวเล็ก (`PresentationLayer/Program.cs` มีแค่ `UseDefaultFiles` + `UseStaticFiles`) จึงรันด้วย `dotnet run` เหมือน API. ข้อเสีย: ไม่มี component/type check, หน้าจอเยอะขึ้นจะดูแลยาก; เฟสนี้จุดประสงค์คือโชว์ layer และเรียก API ไม่ใช่ UI ที่ซับซ้อน. ดู D23 ทางเลือก (a)-(d), WT 2.12.

**48. ทำไมต้องมี CORS และตั้งไว้อย่างไร?**
UI อยู่ `http://localhost:5090` ส่วน API อยู่ `:5080`: ต่าง port = ต่าง origin เบราว์เซอร์จึงบล็อกไม่ให้ JavaScript อ่านผลของ `fetch` เว้นแต่ API อนุญาต. เราอนุญาตเฉพาะ origin ใน `Cors:AllowedOrigins` ของ `appsettings.json` (ไม่ใช้ `AllowAnyOrigin`) ที่ `Program.cs:59-68` และเรียก `app.UseCors` เป็น middleware ตัวแรก (`:73`) เพื่อให้ตอบ preflight `OPTIONS` ได้ และให้ ProblemDetails ของ 404/422 ก็มี CORS header (UI อ่านข้อความ error ได้). ไม่มี config = ไม่อนุญาตใครเลย (`?? []`). `.http` ไม่ใช่เบราว์เซอร์ จึงไม่ต้องใช้ CORS. อาการเมื่อพลาด: UI ขึ้น `Cannot reach the API...` ทั้งที่ API รันอยู่ (`api.js:13-16`).

**49. ไม่มี login แล้ว UI รู้ได้อย่างไรว่าเป็นใคร (demo account)?**
D1 ไม่เปลี่ยน: ที่ header มีตัวเลือก Demo account (customer 1-3 / seller 1-2) เติมจาก `Config.customers` / `Config.sellers` ใน `config.js` ซึ่งเขียนตายตัวให้ตรงกับ `SeedData.cs` เพราะ API ไม่มี endpoint list ผู้ใช้. ค่าที่เลือก (`App.role`, `App.id`) เก็บใน `localStorage` แล้วต่อเข้า URL เช่น `/api/customers/2/orders`. ไม่มี token จึงไม่ปลอดภัยเชิงจริง (ใครแก้ id ก็ได้) เป็นข้อจำกัดที่บอกตรง ๆ; UC-20 JWT login เป็นเฟสถัดไป. ดู `app.js` `switchAccount`.

**50. UI ป้องกัน XSS อย่างไร?**
ไม่ใช้ `innerHTML` เลย (ค้นแล้วไม่พบใน `wwwroot`). ข้อความทุกอย่างที่มาจากข้อมูล (ชื่อเกม, description, เหตุผล refund) ถูกสร้างเป็น text node ผ่าน `Ui.h` (`ui.js:4-16`) / `Ui.show` (`ui.js:21-24`) และ `textContent` (`app.js:39`) ดังนั้น `<script>` ในชื่อเกมถูกแสดงเป็นตัวอักษร ไม่ถูกรัน. event handler ผูกด้วย `addEventListener` ไม่ใช่สตริง `onclick="..."`. ฝั่ง API ไม่ได้ sanitize ข้อความ (เก็บตามที่ส่งมา) เราพึ่งการ escape ตอนแสดงผลที่ UI. ข้อจำกัด: ยังไม่มี Content-Security-Policy.

**51. ทำไมปุ่ม Refund ยังกดได้ทั้งที่ป้าย Not refundable? UI ตรวจกฎเองไหม?**
ไม่ตรวจเอง: ป้าย Refundable/Not refundable มาจาก `isRefundable` ที่ API คำนวณด้วย `RefundRule` (E09) ส่วนการตัดสินจริงทำที่ `POST ...:refund` (E11) ฝั่ง API ที่เดียว ผลลัพธ์ปฏิเสธแสดงเป็น toast `Error 422` พร้อมเหตุผล และบันทึกเป็น Rejected (D6). เหตุผลที่ไม่เขียนกฎซ้ำใน JavaScript: กฎจะมีสองที่แล้วคลาดกันได้ และเดโมได้เห็นว่ากฎอยู่ที่ Domain Layer. ดู `library.js` และ D23.

**52. UI เรียกฐานข้อมูลโดยตรงหรือเปล่า และมีกฎธุรกิจอยู่ใน UI ไหม?**
ไม่. `PresentationLayer.csproj` ไม่มี `ProjectReference` ใด ๆ และไม่มีโค้ดต่อ DB; UI เรียกผ่าน `Api.request` (`api.js:4`) ไปที่ `Config.apiBase` เท่านั้น. ส่วนที่ UI เก็บเองมีแค่ตะกร้า (`localStorage`) และ demo account. จำนวนเงินทุกอย่างคำนวณที่ API (UI แค่แสดงยอดรวมในตะกร้า แต่ราคาที่ตัดจริงมาจาก DB ตอนซื้อ ดู หมวด C).

**53. เปิดระบบทั้งหมดและรีเซ็ตข้อมูลเดโมอย่างไร?**
`run.cmd -Reset` (เรียก `run.ps1`): ตรวจ .NET 10 และ PostgreSQL :5432 -> build -> drop แล้ว migrate DB กลับเป็น seed -> เปิด API :5080 กับ UI :5090 ในสองหน้าต่าง; `stop.cmd` หยุดเฉพาะ process ของ repo นี้. ดู WT 2.13 และ `docs/demo-script.md`.

---

## Quick reference: ตัวเลขที่ควรจำ
- Endpoint 20 รายการ, ตาราง 12, service 10 ตัว (`Program.cs:37-46`), controller 7 ตัว (`Genres`, `Games`, `Customers`, `Orders`, `GameList`, `Bank`, `SellerGames`)
- เทสต์ 86, `.http` 73 request, design decision D1-D22
- Refund: 14 วัน (ครบพอดีคืนได้) และ < 120 นาที (120 พอดีคืนไม่ได้)
- Port API 5080, Web UI 5090, Scalar `/scalar`, DB `gamestore` (เดโม) และ `gamestore_test` (เทสต์)
