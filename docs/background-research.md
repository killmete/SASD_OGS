<!-- Background research (Phase 1): how Steam and GOG work, only the parts that affect GameStore requirements R1, R2, O1-O3. -->
# Background Research: Steam และ GOG (GameStore, SASD 2026 Group 4)

วันที่เข้าถึงแหล่งอ้างอิงทั้งหมด: 2 ธ.ค. 2026. เอกสารนี้ครอบคลุมเฉพาะเรื่องที่กระทบ requirement: การซื้อ, Game List, ผู้ขายเพิ่มเกม, ค้นหาตามความสนใจ, และ refund. ข้อความใดที่ตรวจกับหน้า official ไม่ได้จะระบุว่า **unverified**.

## 1. การซื้อเกม (R1)
- Steam และ GOG ขายเกมผ่านหน้า store แล้วจ่ายด้วย payment method ของผู้ใช้ หรือเงินใน wallet ของร้าน (Steam Wallet, GOG Wallet) [1][7]. การคืนเงินก็ออกได้ทั้งเข้า wallet หรือกลับช่องทางเดิม [1][7].
- ขั้นตอนภายในของระบบชำระเงิน (payment gateway, ภาษี, การตรวจ fraud): **unverified** เพราะหน้า official ที่เปิดอ่านไม่ได้อธิบายไว้. GameStore ไม่ต้องใช้ข้อมูลนี้ เพราะโจทย์กำหนดให้จำลองการตัดเงินจากบัญชีธนาคาร.

## 2. Game List / Library (R2)
- Steam: หน้า refund ระบุว่าเกมที่ซื้อแล้วคืนได้ และมีกรณี gift ที่ผู้รับ redeem แล้ว ซึ่งเงินคืนไปที่ผู้ซื้อเดิม [1]. นี่บอกเป็นนัยว่าการเป็นเจ้าของผูกกับบัญชีผู้ใช้ แต่หน้าที่อ่านไม่ได้อธิบายโครงสร้าง library โดยตรง.
- GOG: หน้า store แสดงป้าย "Owned" บนสินค้า และตัวนับ "Games" ของบัญชี [8]. รายละเอียดการจัดการ library: **unverified**.
- สรุปที่ใช้ได้: library คือรายการ "ผู้ใช้ X เป็นเจ้าของเกม Y ตั้งแต่เมื่อไร" และต้องผูกกับการซื้อเพื่อใช้ตัดสิน refund (วันที่ซื้อ). รายละเอียด library ของทั้งสองร้าน (เช่น หมวดหมู่ส่วนตัว, family sharing): **unverified**.

## 3. ผู้ขายเผยแพร่เกม (O1)
- **Steam (Steamworks)**: เส้นทางคือสร้างบัญชี Steamworks, เซ็นสัญญาดิจิทัล, จ่ายค่าธรรมเนียมต่อ 1 product, ยืนยันข้อมูลธนาคาร/ภาษี/ตัวตน, สร้าง store page, อัปโหลด build, แล้วตั้งราคา [2][11]. ค่าธรรมเนียมคือ 100 USD ต่อ product ไม่คืน แต่ขอ recoup ได้เมื่อ product ทำรายได้ถึง 1,000 USD [3]. Valve ตรวจ store page และ build ก่อนขึ้นขาย ใช้เวลา 1-5 วัน [2]. เกมแรกๆ ต้องรอ 21 วันหลังจ่ายค่าธรรมเนียม และต้องมีหน้า "coming soon" สาธารณะอย่างน้อย 2 สัปดาห์ [2].
- **GOG**: ร้านเป็นแบบ curated (คัดเลือกเกมด้วยตนเอง) [9]. ผู้พัฒนาส่งเกมผ่านลิงก์ "Submit your game" [9]. เงื่อนไขเฉพาะ (เวลาตอบกลับ, สัดส่วนรายได้, ข้อกำหนด DRM-free, Dreamlist): **unverified**, เพราะหน้า GOG support FAQ เปิดไม่ได้ (HTTP 403) [10] และเรื่องเหล่านี้เจอแต่ในกระทู้ฟอรัม/ข่าว ซึ่งไม่ใช้เป็นหลักฐาน.
- สิ่งที่เหมือนกัน: ทั้งสองร้านมี **สถานะของเกม** ก่อนขาย (ร่าง/รอตรวจ/เผยแพร่) ซึ่งสนับสนุนให้ GameStore มี status ของเกม (Draft/Published).

## 4. ค้นหาตามความสนใจ (O2)
- **Steam** ใช้ **tags** (รวม genre) อธิบายเกม. tag มาจาก 3 แหล่ง: ผู้พัฒนา (Tag Wizard), ผู้เล่นที่ไม่ใช่ limited account, และ moderator; แสดงเพียง 20 tag แรกที่มีผลต่อ visibility และ recommendation [5]. ผู้ใช้เปิดดูได้ทั้ง Popular tags, tag ของตนเอง, ของเพื่อน และ Recommended tags ที่แนะนำจากเกมที่เพิ่งเล่น [4].
- **Steam recommendations / Discovery Queue**: ใช้ tag มีผลต่อ recommendation [5] แต่อัลกอริทึมและสัญญาณที่ใช้: **unverified** (หน้าที่อ่านไม่อธิบาย) [6].
- **GOG** มีตัวกรองตาม genre (8 หมวด เช่น Action, RPG, Strategy), tags (เช่น Indie, Story Rich), ราคา, ระบบปฏิบัติการ, features และเรียงตาม bestselling/ราคา/rating ได้ [8]. มีส่วน "similar games you might like" และ "Recommended games from our store" แต่วิธีคำนวณ: **unverified** [8].

## 5. นโยบาย Refund (O3)
- **Steam**: ขอคืนได้เกือบทุกเหตุผลภายใน 14 วันหลังซื้อ และเล่นน้อยกว่า 2 ชั่วโมง. DLC/ไอเทมต้องยังไม่ใช้. เงินคืนภายในประมาณ 1 สัปดาห์ เข้า payment method เดิมหรือ Steam Wallet. Valve อาจหยุดให้ refund กับผู้ที่ดูเหมือนใช้ระบบในทางที่ผิด [1].
- **GOG**: ตั้งแต่ ก.พ. 2020 ขอ refund แบบสมัครใจได้ภายใน 30 วันหลังซื้อ แม้ดาวน์โหลด/เปิด/เล่นแล้ว [6]. (ปีของข่าว: หน้าข่าวระบุวันที่ 26 ก.พ. แต่ไม่ระบุปี; ปี 2020 มาจากชื่อ/ผลค้นหาเอกสารของ GOG ไม่ใช่ตัวหน้าเอง, จึงจัดเป็นค่อนข้างแน่ใจแต่ไม่ได้ยืนยันตรงๆ.) รายละเอียดอื่น (ช่องทางคืนเงิน, เวลาประมวลผล, pre-order, DLC) เห็นในผลค้นหาของหน้า support ที่เปิดอ่านตรงไม่ได้ [7]: **unverified**.
- ข้อสังเกต: ทั้งสองร้านใช้ "เวลานับจากวันซื้อ" เหมือนกัน; Steam เพิ่มเงื่อนไข "เวลาเล่น", GOG ไม่ใช้เวลาเล่น.

## 6. ตารางเปรียบเทียบ Steam vs GOG
| หัวข้อ | Steam | GOG |
|---|---|---|
| ซื้อ/จ่ายเงิน | payment method หรือ Steam Wallet [1] | payment method หรือ GOG Wallet [7] (unverified) |
| Library | ผูกกับบัญชี; รายละเอียด unverified | ป้าย "Owned" และตัวนับ Games [8]; รายละเอียด unverified |
| ผู้ขายเผยแพร่ | เปิดกว้าง: จ่าย 100 USD/product, ตรวจ 1-5 วัน [2][3] | curated, ส่งผ่านฟอร์ม [9]; เงื่อนไขอื่น unverified |
| ค้นหา | tags + genre จาก dev/ผู้เล่น [4][5] | genre + tags + filter [8] |
| Recommendation | Discovery Queue, Recommended tags [4]; อัลกอริทึม unverified | "similar games" [8]; อัลกอริทึม unverified |
| Refund: เวลา | 14 วัน [1] | 30 วัน [6] |
| Refund: เวลาเล่น | ต้อง < 2 ชม. [1] | ไม่จำกัด (เล่นแล้วก็คืนได้) [6] |
| Refund: เงินคืนไปที่ | วิธีจ่ายเดิม หรือ Wallet [1] | Wallet หรือวิธีจ่ายเดิม [7] (unverified) |

## 7. What GameStore adopts / simplifies / skips, and why
| Req | Adopts | Simplifies | Skips | เหตุผล |
|---|---|---|---|---|
| **R1** ซื้อ | ซื้อเกมแล้วเกิดรายการซื้อที่มีวันที่และราคา (THB) | ตัดเงินผ่าน `IBankService` จำลอง (ไม่มี gateway จริง), ไม่มี wallet | ภาษี, fraud check, gift, bundle | โจทย์กำหนดให้จำลองธนาคาร; ข้อมูล payment ภายในของร้านจริง unverified |
| **R2** Game List | library ผูกกับผู้ใช้ + เกม + วันที่ซื้อ | ตารางเดียว เก็บ playtime เป็นตัวเลขที่กรอกให้ (ไม่มี client จริง) | หมวดหมู่ส่วนตัว, family sharing, wishlist | ต้องมีวันที่ซื้อและ playtime เพื่อตัดสิน refund; รายละเอียด library ของร้านจริง unverified |
| **O1** ผู้ขายเพิ่มเกม | seller สร้างเกมแล้ว publish (Draft -> Published) ตามแนวคิดสถานะของ Steam/GOG | ไม่มีขั้นตอนตรวจสอบ, ไม่มีค่าธรรมเนียม, ไม่มี build upload | Steam Direct fee 100 USD, ตรวจ 1-5 วัน, ยืนยันภาษี, curation ของ GOG | เกินขอบเขตวิชา; ตรรกะที่ต้องมีคือเกมต้อง Published ก่อนถึงซื้อได้ |
| **O2** ค้นหา | genre + tags ต่อเกม และค้นหาตามชื่อ/tag (แบบ GOG filter และ Steam tags) | tag กำหนดโดย seller เท่านั้น (ไม่มี user tag); recommendation = เกมที่ tag ตรงกับเกมใน Game List ที่ยังไม่ได้ซื้อ | Discovery Queue, น้ำหนัก tag จากผู้เล่น, ML | อัลกอริทึมจริง unverified และอธิบายไม่ได้ทุกบรรทัด; กฎง่ายๆ อธิบายได้ |
| **O3** Refund | กฎแบบ Steam: <= 14 วัน **และ** < 120 นาที [1] | คืนเงินกลับบัญชีเดิมผ่าน `IBankService` เท่านั้น; เกมออกจาก Game List | เงื่อนไข DLC/in-game/gift/pre-order, ตรวจการใช้ในทางที่ผิด, refund แบบ GOG 30 วัน [6] | ทีมเลือกกฎ Steam เพราะมีเงื่อนไข 2 ข้อที่เทสต์ขอบเขตได้ชัด (วันที่ 14 / นาทีที่ 120) |

## References
1. Valve, "Steam Refunds", https://store.steampowered.com/steam_refunds/ (เข้าถึง 2 ธ.ค. 2026)
2. Valve, Steamworks "Onboarding", https://partner.steamgames.com/doc/gettingstarted/onboarding (เข้าถึง 2 ธ.ค. 2026)
3. Valve, Steamworks "Steam Direct", https://partner.steamgames.com/steamdirect (เข้าถึง 2 ธ.ค. 2026)
4. Valve, "Browse by Tag", https://store.steampowered.com/tag/browse/ (เข้าถึง 2 ธ.ค. 2026)
5. Valve, Steamworks "Steam Tags", https://partner.steamgames.com/doc/store/tags (เข้าถึง 2 ธ.ค. 2026)
6. GOG, "GOG's Updated Refund Policy has your back (even more)", https://www.gog.com/news/gogs_updated_refund_policy_has_your_back_even_more (เข้าถึง 2 ธ.ค. 2026; หน้าไม่ระบุปี)
7. GOG Support, "How does your updated Voluntary Refund Policy work?", https://support.gog.com/hc/en-us/articles/360006129837-GOG-Refund-Policy (2 ธ.ค. 2026; เปิดตรงไม่ได้ HTTP 403, เห็นเฉพาะ title/สรุปจากผลค้นหา จึงไม่ใช้เป็นหลักฐานเดี่ยว)
8. GOG, "Games" catalog page, https://www.gog.com/en/games (เข้าถึง 2 ธ.ค. 2026)
9. GOG, "Indie / Submit your game", https://www.gog.com/indie (เข้าถึง 2 ธ.ค. 2026; หน้าได้เพียงข้อความว่าร้านคัดเลือกเกม และลิงก์ส่งเกม)
10. GOG Support, "Releasing your game on GOG FAQ", https://support.gog.com/hc/en-us/articles/11382878039197-Releasing-your-game-on-GOG-FAQ (ความพยายามเข้าถึง 2 ธ.ค. 2026; HTTP 403, อ่านเนื้อหาไม่ได้)
11. Valve, Steamworks "Getting Started", https://partner.steamgames.com/doc/store/getting_started (เข้าถึง 2 ธ.ค. 2026; เป็นหน้าสารบัญ ใช้ยืนยันลำดับขั้นตอนทั่วไปเท่านั้น)
