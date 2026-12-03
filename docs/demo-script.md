# Demo script: เดโมสด 5 นาที (GameStore, SASD 2026, Group 4, Problem B)

**เดโมหลัก = Web UI** (`http://localhost:5090`, ส่วนที่ A) เพราะเห็นภาพชัดสำหรับผู้ฟัง; **แผนสำรอง = ไฟล์ `src/GameStore.DomainLayer/GameStore.DomainLayer.http`** (ส่วนที่ B, ใช้เมื่อ UI มีปัญหา หรืออยากโชว์ error ที่ UI ไม่เปิดให้กด เช่น 409 ซื้อซ้ำ, 400 input ผิด). เลขบรรทัดด้านล่างคือบรรทัด `GET/POST/PUT` ของแต่ละ request ในไฟล์นั้น (ตรวจกับไฟล์ปัจจุบันแล้ว: 73 request). ถ้าไฟล์ถูกแก้ ให้ค้นด้วยคำใน `###`.

# ส่วนที่ A: เดโมผ่าน Web UI (หลัก, ~5 นาที)

## A0. เตรียมก่อนขึ้นเวที (ไม่นับใน 5 นาที)

1. จาก repo root รัน **`run.cmd -Reset`** (PowerShell: `.\run.cmd -Reset`). สคริปต์ `run.ps1` ทำให้ทั้งหมด: ตรวจ .NET 10 SDK และ PostgreSQL (:5432) -> build -> **drop DB แล้ว migrate ใหม่กลับเป็น seed** -> เปิดหน้าต่าง "GameStore API (port 5080)" และ "GameStore UI (port 5090)"
   - ครั้งแรกบนเครื่องจะถามรหัสผ่านผู้ใช้ `postgres` (เก็บใน `appsettings.Development.local.json` ที่ git-ignore); ถ้าพิมพ์ผิดใช้ `run.cmd -SetPassword`
   - **ต้อง `-Reset` ทุกครั้งก่อนเดโม** เพราะ demo เปลี่ยน state (Malee เติมเงิน/ซื้อ/คืนเงิน) และตัวเลขที่คาดหวังคิดจาก seed ใหม่
   - ถ้าบอกว่า port 5080/5090 ถูกใช้: `stop.cmd` ก่อน (หยุดเฉพาะโปรเซสของ repo นี้)
2. เปิดเบราว์เซอร์ที่ `http://localhost:5090` (ถ้าเปิดแล้วให้ refresh หลัง reset). Header ต้องเห็น `Balance 20,000.00 THB` และ Demo account = `Somchai (20,000 THB)`
3. (สำรอง) เปิด `http://localhost:5080/scalar` ไว้อีกแท็บ

ข้อมูลตั้งต้น (seed): **Somchai** (customer 1) เงิน 20,000.00 เป็นเจ้าของ Starfall Tactics (เกม 1, ซื้อ 10 พ.ย. 2026, เล่น 45 นาที -> เกิน 14 วัน คืนไม่ได้); **Malee** (customer 2) เงิน **50.00**; **Preecha** (customer 3) บัญชี **frozen**. Seller 1 = Moonlit Pixel Studio, seller 2 = Copper Kettle Games. ไม่มี login (D1): ตัวเลือก Demo account ที่ header เป็นรายชื่อเขียนตายตัวใน `config.js` แล้วเอา id ไปใส่ URL ของ API

## A1. ลำดับเดโม (~5 นาที)

| เวลา | ทำอะไรใน UI | พูดว่าอะไร | ผลที่คาดหวัง |
|---|---|---|---|
| 0:00 | เปิด Store ในฐานะ Somchai พิมพ์ `lantern` กด Search | "Presentation Layer เป็น static HTML/JS เรียกเฉพาะ REST API; ค้นหาไม่สนตัวพิมพ์ ลูกค้าเห็นเฉพาะเกม OnSale" | การ์ด Lantern Keeper และ Hollow Lantern Inn (เกม Draft ไม่โผล่) |
| 0:30 | สลับ Demo account เป็น **Malee** (Role Customer) เปิดเกม **Ember Blade Chronicles** (890.00) กด **Buy now** | "Malee มี 50 บาท; ธนาคารจำลองผ่าน `IBankService`" | toast แดง **`Error 422: ...`** (เงินไม่พอ) ไม่มี order, Balance ยัง 50.00 |
| 1:00 | ไปหน้า **Bank** กด Deposit `1000` | "เติมเงินเฉพาะเดโม (E20)" | Balance **1,050.00 THB** |
| 1:15 | กลับเกม Ember Blade Chronicles กด **Buy now** | "ซื้อ = transaction เดียว: order -> debit -> order_items -> Game List; ถ้าขั้นไหนพัง rollback ทั้งหมด" | กล่องเขียว Purchased for 890.00 THB, Balance after **160.00** |
| 1:40 | ไปหน้า **My Game List** | "R2 Game List เห็นกำหนดคืนเงิน = วันซื้อ + 14 วัน" | เกม 1 แถว, Played 0 min, ป้าย **Refundable** |
| 1:50 | ช่อง Play ใส่ 30 กด **Play** | "เล่นจำลอง; ค่านี้ใช้ตัดสิน refund" | toast `Played ... 30 minutes`, Played **30 min** |
| 2:10 | สลับเป็น **Preecha** (frozen) เปิดเกมใดก็ได้ กด Buy now | "บัญชี frozen ห้ามทั้งเงินออกและเข้า (D13)" | **`Error 422`** บัญชี frozen; Header แสดง `(frozen)` |
| 2:25 | กลับเป็น **Malee** > My Game List > ใส่เหตุผล "เกมไม่ถูกใจ" กด **Refund** > OK ใน confirm | "**จุดเด่น O3**: ซื้อวันนี้ เล่น 30 นาที ผ่านกฎ <= 14 วัน และ < 120 นาที; ธุรกรรมเดียว: insert refund_requests -> Credit -> set refunded_at -> ลบออกจาก Game List" | toast เขียว `Refunded 890.00 THB ...`, แถวหายไป, Balance **1,050.00** (160 + 890) |
| 3:00 | หน้า **Bank** | "รายการ Credit `REFUND-n`" | เห็น Credit ล่าสุด reference `REFUND-...` |
| 3:10 | หน้า **Refunds** | "ประวัติคำขอ (E12)" | แถว Approved |
| 3:20 | สลับเป็น **Somchai** > My Game List: Starfall Tactics ป้าย **Not refundable** กด **Refund** > OK | "ซื้อ 10 พ.ย. เกิน 14 วัน แม้ UI เตือน เรายังกดได้ เพื่อให้เห็นว่า **ตัดสินที่ API ที่เดียว** UI ไม่ตัดสินเอง; ปฏิเสธแต่บันทึกเป็น Rejected (D6)" | toast **`Error 422`** + เหตุผล "Bought N days ago"; หน้า Refunds มีแถว **Rejected**; Balance ไม่เปลี่ยน |
| 3:50 | สลับ Role เป็น **Seller** (Moonlit Pixel Studio หรือ Copper Kettle Games) > **Add game**: ใส่ชื่อ, ราคา 99, เลือก genre >= 1 > Save | "O1 seller เพิ่มเกม: เป็น Draft เสมอ ลูกค้ายังไม่เห็น" | ใน My games สถานะ **Draft** |
| 4:15 | กด **Publish** | "publish -> OnSale ต้องมีอย่างน้อย 1 genre" | สถานะ **OnSale** (ปุ่มเปลี่ยนเป็น Unlist) |
| 4:25 | หน้า **Sales** | "Revenue นับเฉพาะรายการที่ไม่ถูก refund (D18)" | ตาราง Units sold / Units refunded / Revenue ต่อเกม + Total revenue (เกมใหม่ยังเป็น 0) |
| 4:40 | ปิดท้าย | "ทดสอบ xUnit 86 test บนฐานข้อมูลจริง และมีไฟล์ .http 73 request เป็น client ตัวที่สอง; ข้อจำกัด: ไม่มี login" | - |

ถ้าเวลาไม่พอ ข้ามแถว Preecha (2:10), Play (1:50), Bank/Refunds (3:00-3:10) ก่อน; **ควรเก็บ**: ซื้อเงินไม่พอ (422) -> เติมเงิน -> ซื้อ -> Refund สำเร็จ -> Refund ถูกปฏิเสธ.

**หมายเหตุ**: UI ซ่อนปุ่ม Buy ของเกมที่มีอยู่แล้ว จึงโชว์ 409 (ซื้อซ้ำ/double click) ผ่าน UI ไม่ได้ ให้ใช้ `.http` (ส่วนที่ B, บรรทัด `:190`). ปุ่ม Refund ไม่ถูกปิดแม้ Not refundable โดยตั้งใจ (ดู Q&A ข้อ 51 ใน `qa-prep.md`).

## A2. ถ้า UI มีปัญหา

| อาการ | สาเหตุที่น่าจะเป็น | วิธีแก้ |
|---|---|---|
| ขึ้น `Cannot reach the API at http://localhost:5080. Is it running?` | API ไม่ได้รัน หรือ origin ถูก CORS บล็อก (เปิด UI ผ่าน host/port อื่นที่ไม่อยู่ใน `Cors:AllowedOrigins`) | ดูหน้าต่าง "GameStore API"; เปิด UI ที่ `http://localhost:5090` หรือ `http://127.0.0.1:5090` เท่านั้น |
| Balance/ข้อมูลไม่ตรงกับที่คาด | ไม่ได้ `-Reset` หรือเคยกดทดลองก่อนเดโม | `stop.cmd` แล้ว `run.cmd -Reset`, refresh หน้าเว็บ |
| ตะกร้า (Cart) มีของค้าง | cart เก็บใน `localStorage` ของ browser ตาม customer id | ลบรายการในหน้า Cart หรือล้าง localStorage |
| Header ไม่โหลดยอดเงิน | API ล่มกลางทาง / ยัง reset ไม่เสร็จ | refresh; ถ้ายังไม่ได้ใช้ส่วนที่ B |
| `run.cmd` ฟ้องว่า port ถูกใช้ | โปรเซสเก่าค้าง | `stop.cmd` แล้วรันใหม่ |

---

# ส่วนที่ B: แผนสำรอง: เดโมผ่านไฟล์ `.http` (~5 นาที)

ส่วนนี้คือสคริปต์เดิม (ใช้เมื่อไม่ใช้ UI). **การเตรียม** (B0) ใช้ `run.cmd -Reset` แทนคำสั่ง drop/update ด้วยมือได้ (รีเซ็ต DB และเปิด API ให้ครบ), แล้วใช้ไฟล์ `.http` ส่ง request ไปที่ API :5080 ตามเดิม. ถ้าเปิด API ด้วยมือตามด้านล่างให้ทำตามขั้นตอนเดิมได้เลย.

## B0. เตรียมก่อนขึ้นเวที (ทำก่อนเริ่มเวลา ไม่นับใน 5 นาที)

รันจาก repo root. **ต้องรีเซ็ต DB ทุกครั้งก่อนเดโม** เพราะ request ชุดนี้เปลี่ยน state (Malee เติมเงิน ซื้อ และขอคืนเงิน) และตัวเลขที่คาดหวังคิดจาก seed ใหม่.

1. หยุดโปรเซสเก่าที่ค้างอยู่ที่ port 5080 (ถ้ามี API เก่าอยู่ `bin/` จะถูกล็อกและ build ไม่ผ่าน)
   - PowerShell: `Get-NetTCPConnection -LocalPort 5080 -ErrorAction SilentlyContinue | ForEach-Object { Stop-Process -Id $_.OwningProcess -Force }`
   - หรือดู PID ด้วย `netstat -ano | findstr :5080` แล้ว `taskkill /PID <pid> /F`
2. รีเซ็ต DB (คำสั่งเดียวกับที่เขียนไว้ที่ `.http:7-10` และ README):
   ```
   dotnet ef database drop --force --project src/GameStore.DataAccessLayer --startup-project src/GameStore.DomainLayer
   dotnet ef database update --project src/GameStore.DataAccessLayer --startup-project src/GameStore.DomainLayer
   ```
   (ครั้งแรกบนเครื่องต้อง `dotnet tool restore` ก่อน และต้องมี `src/GameStore.DomainLayer/appsettings.Development.local.json` ที่ใส่รหัสผ่าน PostgreSQL ของเครื่อง)
3. เปิด API ในโหมด Development (ต้องเป็น Development เพื่ออ่านไฟล์ `.local.json` และเปิด Scalar `/scalar`):
   - PowerShell: `$env:ASPNETCORE_ENVIRONMENT="Development"; dotnet run --project src/GameStore.DomainLayer`
   - bash: `ASPNETCORE_ENVIRONMENT=Development dotnet run --project src/GameStore.DomainLayer`
   - ฟังที่ `http://localhost:5080` (profile ใน `launchSettings.json` ตั้ง `ASPNETCORE_ENVIRONMENT=Development` ให้อยู่แล้ว แต่ตั้งซ้ำไว้ไม่เสียหาย)
4. **ถ้าเคยรีเซ็ต DB หลังเปิด API ไว้แล้ว ให้ restart API** (connection ค้างเก่า)
5. เปิดไฟล์ `.http` ใน Visual Studio (หรือใช้ httpyac: `npx -y httpyac@6.16.7 send src/GameStore.DomainLayer/GameStore.DomainLayer.http --line <บรรทัด>`; `--line` ส่งเฉพาะ request ที่บรรทัดนั้น)
6. เช็กว่าพร้อม: `GET http://localhost:5080/openapi/v1.json` ได้ 200 (`.http:14`)

ข้อมูลตั้งต้น (seed): Somchai id 1 เงิน 20,000.00 มีเกม 1 ซื้อเมื่อ 10 พ.ย. 2026; Malee id 2 เงิน 50.00 (บัญชี `234-5-67890-1`); Preecha id 3 บัญชี frozen; Seller 2 = Copper Kettle Games.

> **หมายเหตุสำคัญเรื่องลำดับ**: ตัวเลขที่คาดหวังข้างล่าง (160.00 / 61.00 / 951.00) ถูกต้องเมื่อส่งตามลำดับในตาราง. ถ้าข้าม request ใดที่เปลี่ยนยอดเงิน (เติมเงิน, ซื้อเกม) ตัวเลขจะเปลี่ยน แต่ระบบยังทำงานถูกต้อง.

## B1. ลำดับเดโม (รวม ~5 นาที)

| เวลา | บรรทัด `.http` | Request | พูดว่าอะไร | ผลที่คาดหวัง |
|---|---|---|---|---|
| 0:00 | - | เปิด Scalar `http://localhost:5080/scalar` สั้น ๆ (5 วินาที) | "ระบบเป็น REST API; Web UI เป็น client ตัวหนึ่ง ส่วนนี้เดโมด้วยไฟล์ `.http` ซึ่งเป็น client ตัวที่สอง" | หน้า Scalar แสดง 20 endpoint |
| 0:15 | `:32` | `GET /api/games?search=LANTERN` | "ค้นหาไม่สนตัวพิมพ์; ลูกค้าเห็นเฉพาะเกม OnSale (D15)" | 200 เจอ Lantern Keeper และ Hollow Lantern Inn |
| 0:30 | `:68` | `GET /api/bank/accounts/234-5-67890-1` | "Malee มี 50.00 บาท ธนาคารเป็นของจำลองอยู่ใน DB เดียวกัน เรียกผ่าน `IBankService`" | 200 balance 50.00 |
| 0:45 | `:96` | `POST /api/customers/2/orders` body `{ "gameIds": [5] }` | "เกม 5 ราคา 890 เงินไม่พอ -> ทั้งหมด rollback ไม่มี order เกิด (R1 all-or-nothing)" | **422** `Insufficient funds: need 890.00, balance 50.00` |
| 1:05 | `:129` | `POST /api/bank/accounts/234-5-67890-1:deposit` `{ "amount": 1000.00 }` | "เติมเงินเฉพาะเดโม" | 200 balance 1050.00 |
| 1:15 | `:137` | `POST /api/customers/2/orders` `{ "gameIds": [5] }` | "ซื้ออีกครั้ง: transaction เดียว insert order -> debit `ORDER-n` -> order_items -> game_list_entries -> commit; ราคามาจาก DB ไม่ใช่จาก request" | **201** totalAmount 890.00, `balanceAfter` 160.00 |
| 1:40 | `:145` | `GET /api/customers/2/game-list` | "R2 Game List: เห็นกำหนดคืนเงิน = วันซื้อ + 14 วัน" | 200 เกม 5, `playtimeMinutes` 0, `isRefundable` true |
| 1:50 | `:152` | `POST /api/customers/2/game-list/5:play` `{ "minutes": 30 }` | "จำลองเล่น 30 นาที (บวกที่ DB คำสั่งเดียว ไม่ทับกัน)" | 200 `playtimeMinutes` 30, `isRefundable` true |
| 2:00 | `:190` | `POST /api/customers/1/orders` `{ "gameIds": [1] }` | "Somchai มีเกม 1 แล้ว ซื้อซ้ำไม่ได้; double-click ก็ลงเอยที่ 409 ผ่าน unique index โดยเงินไม่หลุด" | **409** `Game 1 is already in your Game List` |
| 2:15 | `:240` | `POST /api/sellers/2/games` (Tinker Teapot Tales ราคา 99.00 genre [4, 6]) | "O1 seller เพิ่มเกม: เป็น Draft เสมอ ลูกค้ายังไม่เห็น" | **201** `status` "Draft" |
| 2:30 | `:256` | `POST /api/sellers/2/games/{{addGame.id}}:publish` | "publish -> OnSale ต้องมีอย่างน้อย 1 genre" | 200 `status` "OnSale" |
| 2:40 | `:271` | `POST /api/customers/2/orders` `{ "gameIds": [{{addGame.id}}] }` | "Malee ซื้อเกมใหม่ 99.00 (ทำให้ตัวเลขต่อไปตรงกับไฟล์ `.http`)" | 201 totalAmount 99 (เหลือ 61.00) |
| 2:50 | `:384` แล้ว `:394` | `PUT /api/customers/2/interests` `{ "genreIds": [1, 2] }` แล้ว `GET .../recommended-games` | "O2 เกมแนะนำตาม interest: เกม OnSale ที่ตรง genre และยังไม่ได้ซื้อ เรียงตามจำนวน genre ที่ตรง, ยอดขาย, ชื่อ (D9)" | 200 / 200 มีเกม ไม่เกิน 10 และไม่มีเกม 5 |
| 3:20 | `:464` | `POST /api/customers/2/game-list/5:refund` `{ "reason": "เกมไม่ถูกใจ" }` | "**จุดเด่น O3**: ซื้อวันนี้ เล่น 30 นาที ผ่านกฎ (<= 14 วัน และ < 120 นาที) -> ใน transaction เดียว: ล็อกแถว (FOR UPDATE) -> insert `refund_requests` -> credit `REFUND-n` -> ตั้ง `refunded_at` -> ลบออกจาก Game List -> commit" | **200** `status` "Approved", `amount` 890, `balanceAfter` 951 |
| 3:45 | `:475` | `GET /api/bank/accounts/234-5-67890-1` | "รายการ Credit `REFUND-n` โผล่ในบัญชี" | 200 balance 951.00 |
| 3:55 | `:482` | `POST .../5:refund` อีกครั้ง | "กดซ้ำไม่ได้เงินซ้ำ: เกมออกจาก Game List แล้ว (D5)" | **404** `Game 5 is not in your Game List` |
| 4:05 | `:498` | `POST /api/customers/1/game-list/1:refund` | "Somchai ซื้อเมื่อ 10 พ.ย. เกิน 14 วัน -> ปฏิเสธ แต่**บันทึกเป็น Rejected** (D6) เงินและเกมไม่เปลี่ยน" | **422** `Refund rejected: Bought 23 days ago (limit 14 days)` (จำนวนวันขึ้นกับวันที่เดโม) |
| 4:25 | `:561` | `GET /api/customers/1/refund-requests` | "ประวัติคำขอ (E12) เห็นรายการ Rejected" | 200 มี Rejected เกม 1 (ถ้าไม่ได้ส่ง request `:507-:525` จะมี 1 รายการ) |
| 4:35 | - | (ถ้ามีเวลา) ส่ง `:507` ซื้อเกม 3, `:515` เล่น 120 นาที, `:525` refund | "กฎอีกข้อ: เล่นครบ 120 นาทีพอดีคืนไม่ได้" | 201 / 200 `isRefundable` false / **422** `Refund rejected: Played 120 minutes (must be < 120)` |
| 4:45 | - | ปิดท้ายสั้น ๆ | "ทดสอบด้วย xUnit 86 test บน PostgreSQL จริง รวม race ของ double-click และ refund กับ play; ส่วนข้อจำกัด: ยังไม่มี login (D1) และธนาคารเป็นของจำลอง" | - |

ถ้าเวลาไม่พอ ให้ข้ามแถว `:152` (play), `:190` (409) หรือ `:384-:394` (แนะนำเกม) ก่อน แต่**ควรเก็บ refund (`:464`, `:482`, `:498`) ไว้เสมอ** เพราะเป็นจุดที่ใช้กฎธุรกิจและ transaction มากที่สุด.

## B2. ตัวเลือกเสริม: รันทั้งไฟล์ในครั้งเดียว

บน DB ที่ **เพิ่งรีเซ็ตและยังไม่ได้ส่ง request ใดเลย**:
```
npx -y httpyac@6.16.7 send src/GameStore.DomainLayer/GameStore.DomainLayer.http --all
```
ผลที่คาดหวัง: ทุก request ผ่านทุก assertion (`?? status == ...`, `?? js ...`) รวม 73 request (ตามที่บันทึกใน README และ `docs/ai-usage-log.md`). ใช้เป็นฉากจบ หรือแสดงว่า "สคริปต์เดโมรันอัตโนมัติได้" ถ้าเคยส่งบาง request ไปแล้ว ต้องรีเซ็ต DB (และ restart API) ใหม่ก่อน ไม่งั้นบาง assertion จะไม่ตรง.

## B3. แผนสำรองของแผนสำรอง

- **ถ้า Visual Studio/VS Code ส่ง `.http` ไม่ได้**: ใช้ httpyac ส่งทีละ request ด้วย `--line <บรรทัด>` (เลขบรรทัดในตารางด้านบน). request ที่ใช้ `{{addGame.id}}` (`:247`, `:262`) ต้องมี `addGame` จาก request `:231` ในรอบเดียวกัน; `--line` ส่งทีละอัน อาจหาตัวแปรไม่เจอ ให้ใช้ `--all` หรือแทน id ด้วยค่าจริงที่ได้จาก response ของ `:231`
- **ถ้าไฟล์ `.http` ใช้ไม่ได้ทั้งหมด**: เปิด Scalar UI ที่ `http://localhost:5080/scalar` (เฉพาะ Development) เลือก endpoint แล้วกด "Send" ทำตามลำดับเดียวกัน body เหมือนในตาราง; หรือดู spec ที่ `http://localhost:5080/openapi/v1.json`
- **ถ้า API ไม่ขึ้นเลย**: แสดงเทสต์แทน `dotnet test` (86 test; ใช้ DB แยก `gamestore_test` จึงไม่แตะ DB เดโม) และเปิด `docs/code-walkthrough.md` หัวข้อ 3.1 (UC-02) และ 3.6 (UC-05) อธิบายเส้นทางของ request

## B4. ถ้ามีอะไรผิดพลาด (troubleshooting)

| อาการ | สาเหตุที่น่าจะเป็น | วิธีแก้ |
|---|---|---|
| `dotnet run`/`dotnet build` ขึ้นว่าไฟล์ถูกใช้งานอยู่ หรือ port 5080 ถูกใช้ | มี API ตัวเก่าค้างอยู่ | หยุดโปรเซสที่ port 5080 (ขั้น 0.1) แล้วเปิดใหม่ |
| ผลลัพธ์ไม่ตรง เช่น ยอดเงินเป็น 1050/951 ต่างจากที่คาด, `409` ที่ไม่ควรเจอ, Malee มีเกมอยู่แล้ว | เคยส่ง request มาก่อนแล้ว DB ไม่ใช่สถานะตั้งต้น | รีเซ็ต DB (ขั้น 0.2) แล้ว **restart API** แล้วเริ่มใหม่ |
| API ตอบ 500 หลังรีเซ็ต DB | API เปิดค้างไว้ก่อน drop/migrate | restart API |
| `Connection string 'GameStore' is missing` หรือ login ฐานข้อมูลไม่ผ่าน | ไม่มี `appsettings.Development.local.json` หรือรหัสผ่านผิด, ไม่ได้รันในโหมด Development | สร้างไฟล์ตาม README ข้อ 1 และตั้ง `ASPNETCORE_ENVIRONMENT=Development` |
| ไม่มีหน้า Scalar (`/scalar` ได้ 404) | ไม่ได้รันโหมด Development | ตั้ง `ASPNETCORE_ENVIRONMENT=Development` แล้วเปิด API ใหม่ |
| `dotnet ef` ไม่พบคำสั่ง | ยังไม่ restore tool | `dotnet tool restore` |
| PostgreSQL ไม่ตอบ | service ไม่ทำงาน | เปิด service PostgreSQL 18 (localhost:5432) แล้วเริ่มใหม่ |
| request `:247`/`:262` ได้ 404 | ไม่ได้ส่ง `:231` ก่อน (ไม่มี `addGame.id`) หรือส่งแล้วรีเซ็ต DB กลางทาง | ส่ง `:231` ใหม่ในรอบเดียวกัน |
| refund เกม 5 ได้ `balanceAfter` ไม่ใช่ 951 | ข้ามการซื้อเกมใหม่ (`:262`) หรือเติมเงินไม่ครบ | ไม่ใช่บั๊ก: ยอด = ยอดก่อนหน้า + 890.00. อธิบายตามจริง |
| refund เกม 1 ของ Somchai ข้อความ "Bought N days ago" ไม่ใช่ 23 | วันที่เครื่องเดโมไม่ใช่ 3 ธ.ค. 2026 | ไม่ใช่บั๊ก: N = จำนวนวันนับจาก 10 พ.ย. 2026 ถึงวันนี้ |

## B5. ประโยคเตรียมไว้ตอบสั้น ๆ ระหว่างเดโม

- **ทำไม 422 ไม่ใช่ 400**: input ถูกรูปแบบ แต่ผิดกฎธุรกิจ (400 = input ผิด, 409 = ขัดแย้งกับสถานะ, 422 = กฎธุรกิจไม่ผ่าน)
- **ทำไมไม่มี login**: D1 เฟสนี้ระบุตัวผู้ใช้ด้วย id ใน URL เพื่อลดโค้ด security ที่ไม่อยู่ใน R1/R2/O1-O3; เฟสต่อไปเพิ่ม JWT
- **ธนาคารจริงต่างอย่างไร**: เปลี่ยนที่ class ที่ implement `IBankService`; แต่ rollback ของเราเรียกเงินคืนจากธนาคารจริงไม่ได้ ต้องมีขั้นตอนชดเชยและ idempotency key (รายละเอียดใน `docs/qa-prep.md` ข้อ 19)
- คำถามอื่น ๆ: `docs/qa-prep.md` (53 ข้อ) และ `docs/code-walkthrough.md`
