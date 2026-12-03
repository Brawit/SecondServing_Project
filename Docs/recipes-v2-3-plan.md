# Recipes v2 งาน 3: Fine-dining แบบ Mastery — แผนลงมือ

> **สถานะ 29 พ.ย. คืน: งาน 3 จบ** — ขั้น 3A ✅ 3B ✅ 3C ✅ 3D ✅ ผู้ใช้ทดสอบผ่าน / 3E ✅ อัปเดตเอกสารแล้ว → ถัดไปเขียนแผนงาน 4
> **3D หมายเหตุ:** ทดสอบ 5 ในแผนเขียนว่า Console ของ CustomerManager แสดง satisfaction — โค้ดไม่มีบรรทัดนั้น ให้ดูเงิน/ทิปแทน
> **เปลี่ยนระหว่างทำ (ผู้ใช้):** ปุ่ม Wonderful! ไม่คล้ำช่วงรอ / ผัดกะเพรา = Pad Kra Pao รหัส `th_pad_kra_pao` (Fine-dining `fd_th_pad_kra_pao`) / Give Item By Id ค้นด้วยชื่อได้ (`Systems/DebugAssetLookup.cs`) — รายละเอียด HANDOFF หัวข้อ 10
> **ข้อมูลที่ใช้:** ชีต `Recipes v2` revision 386 (อ่านแล้ว 29 พ.ย.) = ตรงกับ CSV ที่ import ไว้แล้ว (สร้างจาก revision 386) → **งานนี้ไม่แก้ชีต ไม่สร้าง CSV ใหม่ ไม่ต้อง import ซ้ำ** (ถ้าผู้ใช้แก้ชีตก่อนเริ่ม Claude จะอ่านใหม่ก่อนเขียนทุก Task)

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** ทุกครั้งที่ลูกค้าในร้านได้จาน สูตรนั้น +1 / เมนูต้นทางของ Fine-dining (★4) ครบ ★1 = 400 · ★2 = 200 · ★3 = 100 จาน และร้านเลเวล 4 → **คืนที่นอน ก่อนหน้าสรุปวัน** ขึ้นหน้าต่าง "Fine Dining Invention!" ได้สูตรทันที ทำได้วันถัดไป (คืนละ 1 สูตร) / จานต้นทางแสดงบรรทัด `Fine dining Invention : 15/100` สีทอง + ไอคอนเงาดำ / ปรับตารางความยากมินิเกมเป็น 4 ระดับ (★1 ง่ายลง ★4 ยากกว่า ★3 พอประมาณ)

**Architecture:**
- สคริปต์ใหม่ `Cooking/MasteryTracker.cs` (บน Player ข้าง RecipeBook): นับจานที่เสิร์ฟ + คิวสูตรที่ครบเกณฑ์ + บอกความคืบหน้าให้ UI + Debug / ฟัง `CustomerManager.OnCustomerServed` จุดเดียว (เสิร์ฟจากกระเป๋าและจากมือผ่านจุดนี้ทั้งคู่ และส่งสูตรแม่มาให้อยู่แล้ว จานแบบ "Sushi (Salmon)" จึงนับเข้า Sushi)
- สคริปต์ใหม่ `Systems/DayEndScreens.cs`: **คิวหน้าจอก่อนหน้าสรุปวัน** แบบ Stardew (ลำดับ: ความชำนาญ (เฟส 3) = 100 → Fine-dining = 200) `DayEndManager` เล่นหน้าจอในคิวทีละอันก่อนเปิดหน้าสรุปวัน → เฟส 3 แค่เพิ่มหน้าจอเลือกสกิลเข้าคิวนี้
- สคริปต์ใหม่ `UI/FineDiningInventionPopup.cs`: หน้าต่างที่**สร้าง Canvas ของตัวเองตอนรัน** (แบบ ScreenFader) ไม่แก้ฉาก ไม่แก้ Canvas เดิม ไม่ต้องรัน Build ใดๆ
- ค่าเกณฑ์อยู่ใน `CookingSettings` หัวข้อใหม่ / ตัวเลขที่เสิร์ฟ + คิวเซฟลงเซฟ **v9 เดิม** (เพิ่มรายการต่อท้าย ไม่เพิ่มเลขเวอร์ชัน เซฟที่ไม่มีรายการนี้ = นับ 0)
- `SaveManager` หา MasteryTracker จาก RecipeBook ที่ผูกอยู่แล้ว (`GetComponent`) → **ไม่ต้องลากช่องใหม่ใน Inspector**

**Tech Stack:** Unity 6.3 LTS, C#, uGUI + TextMeshPro, Input System

**Spec:** `Docs/recipes-v2-code-design.md` หัวข้อ 6 และ 4.9 + `Docs/recipes-v2-design.md` หัวข้อ "Fine-dining 14 จาน", "ตัวคูณ ★4", "การปลดล็อค Fine-dining" + คำตอบผู้ใช้ 29 พ.ย. (ด้านล่าง)

## ข้อมูลจากชีต (revision 386)

สูตร Obtain = `Mastery` 14 สูตร ทุกสูตรมี Base Recipe และเกณฑ์ใน Obtain Note **ตรงกับกฎดาวทุกแถว** (ไม่มีแถวไหนต้องใช้ค่าพิเศษ):

| Fine-dining (★4) | เมนูต้นทาง | ดาวต้นทาง | เกณฑ์ |
|---|---|---|---|
| fd_us_lobster_mac | us_mac_cheese (แมคแอนด์ชีส) | ★1 | 400 |
| fd_th_pad_kra_pao | th_pad_kra_pao (ผัดกะเพรา) | ★2 | 200 |
| fd_jp_kaiseki_sushi | jp_sushi (ซูชิ) | ★2 | 200 |
| fd_house_parfait | house_rainbow_parfait (พาร์เฟต์) | ★2 | 200 |
| fd_house_fathers_chicken | house_fathers_chicken (ไก่ย่างของพ่อ) | ★2 | 200 |
| fd_th_bua_loy | th_bua_loy_egg (บัวลอยไข่หวาน) | ★3 | 100 |
| fd_jp_omurice | jp_omurice (โอมุไรซ์) | ★3 | 100 |
| fd_cn_peking_duck | cn_roast_duck (เป็ดย่างน้ำผึ้ง) | ★3 | 100 |
| fd_cn_truffle_xlb | cn_xiao_long_bao (เสี่ยวหลงเปา) | ★3 | 100 |
| fd_it_lobster_risotto | it_risotto (ริซอตโตเห็ด) | ★3 | 100 |
| fd_it_truffle_carbonara | it_carbonara (คาโบนารา) | ★3 | 100 |
| fd_us_pecan_pie | us_pecan_pie (พีแคนพาย) | ★3 | 100 |
| fd_mx_birria | mx_birria_tacos (เบอร์เรียทาโก้) | ★3 | 100 |
| fd_mx_duck_mole | mx_mole (ไก่ซอสโมเล่) | ★3 | 100 |

- เมนูต้นทาง 1 จาน = Fine-dining 1 จาน (ไม่มีต้นทางซ้ำ)
- **รู้ไว้:** วัตถุดิบ Fine-dining หลายชนิดยังหาไม่ได้ในเกมตอนนี้ (ร้านไม่ขาย: truffle, lobster, sea_urchin, wasabi, saffron, vanilla, venison, dates, parmesan, crab, morel ฯลฯ รอเฟส 3 เรือนกระจก/ตกปลา/ล่า) — ที่ซื้อครบได้ตอนนี้มีแค่ Peking Duck กับ Father's Full Table → ทดสอบการทำอาหาร ★4 ใช้ Debug ให้วัตถุดิบ
- ข้อความ "ต้องมีเรือนกระจก" ใน Obtain Note เป็นแค่หมายเหตุ **ไม่ใช่เงื่อนไขในโค้ด** (ยังไม่มีเรือนกระจก)

## การตัดสินใจ

**ผู้ใช้ (ก่อนหน้า, ใน recipes-v2-design.md):** นับเฉพาะจานที่เสิร์ฟลูกค้าในร้าน / ทำในบ้าน กล่องขาย ไม่นับ / นับตั้งแต่ต้นเกม (แม้ร้านยังไม่ถึง Lv4) / เกณฑ์ 400 / 200 / 100 + ร้าน Lv4 / ความคืบหน้าแสดงตั้งแต่ต้นเกม ไม่บอกชื่อจาน ★4 / ทำได้วันถัดไป

**ผู้ใช้ (29 พ.ย. — เปลี่ยนจากสเปกเดิม):**
- **ไม่ขึ้นตอนเช้า → ขึ้นหลังเข้านอน ก่อนหน้าสรุปวัน แบบ Stardew** (เดิมสเปกเขียนว่าปลดตอน OnDayStarted แล้ว pop-up ตอนเช้า)
- เฟส 3 ความชำนาญ (proficiency) ก็ขึ้นช่วงเดียวกัน / **คืนไหนมีทั้งสองอย่าง = ความชำนาญขึ้นก่อน (ให้เลือกสกิล) แล้วค่อยหน้าค้นพบสูตร** → งานนี้ทำคิวหน้าจอที่มีช่องลำดับรอไว้
- **ความยากมินิเกม 4 ระดับ:** ★1 ง่ายลงกว่าตอนนี้อีกหน่อย (ให้ผู้เล่นใหม่ปรับตัว) / ★2 ★3 ปรับตามสมควรหลังลด ★1 / ★4 ยากกว่า ★3 พอประมาณ — ไม่ต้องกลัวยากเกิน เพราะเฟส 3 มี proficiency ทำอาหาร เลเวล 1–10 แต่ละเลเวลทำให้มินิเกมง่ายขึ้น

**Claude (ผู้ใช้แก้ได้):**
- **หน้าตาหน้าจอค้นพบ:** หน้าต่างกลางจอบนพื้นมืด: หัวข้อสีทอง `Fine Dining Invention!` / ไอคอนจาน (ยังไม่มีภาพ = สี่เหลี่ยมสีทอง) / ชื่อจาน / ดาว `****` / `Inspired by 200 servings of Pad Kra Pao.` / ปุ่ม `Wonderful!` / ปิดด้วย คลิกปุ่ม, E, Enter, Space, Esc / ปิดแล้วหน้าสรุปวันขึ้นตามปกติ (นาฬิกาหยุดอยู่แล้วระหว่างจบวัน)
- **กันปุ่ม E ที่ใช้กดเตียงปิดหน้าต่างทันที:** รับปุ่มหลังเปิด 0.5 วินาที (ช่อง `Input Delay`) + ต้องเป็นการกดใหม่
- **ได้สูตรตอนหน้าจอขึ้น (ก่อนเซฟ)** → เซฟคืนนั้นมีสูตรแล้ว / เรียนแบบเงียบ (ไม่ขึ้นแจ้งเตือน `New recipe: ...` ซ้อน)
- **สลบตอนตี 3 (รวมสลบเพราะ Stamina จนเลยตี 3) ก็ขึ้นด้วย** เหมือน Stardew ที่ขึ้นเลเวลอัปทั้งตอนนอนและตอนสลบ
- **คืนละ 1 สูตร** เรียงตามลำดับที่ครบเกณฑ์ก่อน (คิวเซฟลงเซฟ) / ร้านยังไม่ถึง Lv4 = ไม่ขึ้น คิวรอไว้ / คืนแรกที่ร้านเป็น Lv4 (ช่างสร้างเสร็จตอนเช้า → คืนนั้น) ปลดตัวแรก
- **ระหว่างวันไม่มีข้อความตอนนับครบ** (ให้เป็นเซอร์ไพรส์ตอนนอน) เห็นได้จากบรรทัดความคืบหน้าเท่านั้น
- **นับทุกสูตร** (ไม่ใช่แค่ 14 เมนูต้นทาง) เผื่อเฟส 3 ใช้กับ Quick Cook / ความชำนาญรายสูตร (ไม่มีผลอะไรตอนนี้) / นับต่อหลังปลดแล้ว
- **บรรทัดความคืบหน้า** แสดงที่จานต้นทางในแท็บ Dishes ของกระเป๋า ทั้งกล่องตอนวางเมาส์บนช่อง และแผงรายละเอียดตอนคลิก (สมุดสูตรแยกไม่มีแล้ว สูตรย้ายมาแท็บ Dishes ตั้งแต่งาน 1) / แสดงเฉพาะเมื่อรู้สูตรต้นทางแล้ว / ไม่แสดงในหน้าต่างทำอาหาร
  - ยังไม่ครบ: `Fine dining Invention : 15/100`
  - ครบแล้วแต่ร้านยังไม่ถึง Lv4: `Fine dining Invention : 100/100 · Shop Lv 4` (ตัวเลขไม่เกินเกณฑ์)
  - ครบแล้วและร้าน Lv4 รอคืนนี้: `Fine dining Invention : 100/100 · Ready!`
  - ปลดแล้ว: `Fine dining : Morel Omurice` (บอกชื่อได้แล้ว ไอคอนสีจริง)
  - กล่องตอนวางเมาส์ = ตัวหนังสือสีทอง / แผงรายละเอียด = ไอคอนจาน ★4 สีดำ (เงา) + ตัวหนังสือสีทองกะพริบเบาๆ (ความสว่าง 70–100% รอบละ 1.6 วินาที) — ไล่สีแบบ TMP `<gradient>` ต้องสร้างไฟล์ preset เพิ่ม จึงใช้แบบกะพริบก่อน ขัดเกลาเฟส 4
- **เมนูนิยมรายวันไม่สุ่ม Fine-dining ที่ยังไม่รู้** (ตอนนี้สุ่มสูตรที่ไม่รู้และไม่ใช่สูตรลับได้ 25% → Fine-dining 7 จานที่ไม่ใช่สูตรลับอาจขึ้นเป็น `??? (Thai main)` ทั้งที่ยังหาไม่ได้) / Fine-dining ที่รู้แล้วเป็นเมนูนิยมได้ตามปกติ
- **หน้าสรุปวันไม่เพิ่มบรรทัด** (ไม่แตะหน้าสรุป ไม่ต้องรัน Build Day Summary Layout)
- **ตารางความยากที่เสนอ** (คูณค่าที่ผู้ใช้จูนไว้ ไม่แตะค่าฐานของมินิเกม):

  | ช่องใน CookingSettings | ความหมาย | ★1 | ★2 | ★3 | ★4 | เดิม ★1/★2/★3 |
  |---|---|---|---|---|---|---|
  | Difficulty Speed | ความเร็วเข็ม/โซน/อาหารใน Stir (มาก = ยาก) | 0.85 | 1.05 | 1.2 | 1.35 | 1 / 1.12 / 1.25 |
  | Difficulty Zone | ความกว้างโซน (น้อย = ยาก) | 1.2 | 0.95 | 0.82 | 0.7 | 1 / 0.9 / 0.78 |
  | Difficulty Presses | จำนวนกด Mash Whisk Shake (มาก = ยาก) | 0.8 | 1.0 | 1.15 | 1.3 | 1 / 1.15 / 1.3 |
  | Difficulty Time | เวลาที่มี (น้อย = ยาก) | 1.15 | 1.0 | 0.92 | 0.85 | 1 / 0.95 / 0.88 |
  | Difficulty Extra Keys | ปุ่มเพิ่มใน Sequence | 0 | 0 | 1 | 2 | 0 / 0 / 1 |
  | Difficulty Satisfaction | ความพอใจลูกค้า | 1.0 | 1.1 | 1.25 | 1.4 | 1 / 1.1 / 1.25 |

  - ★1 ง่ายกว่าเดิมประมาณ 15–20% / ★2 ใกล้ค่าที่ผู้ใช้จูนไว้เดิม (ง่ายกว่า ★2 เดิมเล็กน้อย) / ★3 ง่ายกว่า ★3 เดิมเล็กน้อย / ★4 ยากกว่า ★3 ใหม่ประมาณ 1 ขั้น
  - จำนวนกดปัดเป็นจำนวนเต็มตามโค้ดเดิม (เช่น Mash 8 ครั้ง × 0.8 = 6)
  - ค่าในไฟล์ CookingSettings ทับค่าในโค้ด → เพิ่มเมนูคลิกขวา `Apply Difficulty Table (1-4 stars)` ที่**เขียนเฉพาะ 6 ช่องนี้** (ไม่แตะค่ามินิเกมอื่น ไม่แตะชุดท่า ต่างจาก Reset Cooking Tuning) กด Ctrl+Z ย้อนได้ / หรือผู้ใช้พิมพ์เองใน Inspector ก็ได้
  - proficiency เฟส 3 จะคูณเพิ่มจากตารางนี้ (ยังไม่ทำ)

## Global Constraints

- ไฟล์ .cs: UTF-8 with BOM + CRLF / ชื่อคลาส ตัวแปร [Header] Debug.Log ข้อความในเกม เป็นอังกฤษ / คอมเมนต์อธิบายเป็นไทย
- เขียนโค้ดเต็มไฟล์ / แก้ไฟล์ด้วย python read-modify-write บนเครื่องผู้ใช้ แล้วเทียบ md5 / บอกรายชื่อไฟล์ที่แก้ทุกครั้ง (ผู้ใช้ reload ใน Visual Studio)
- **สคริปต์ชั่วคราวเขียนที่ `$HOME/work/` เท่านั้น** ห้ามวางในโฟลเดอร์โปรเจกต์
- ไม่แก้ฉาก (`SampleScene.unity`) ด้วยโค้ด ผู้ใช้เพิ่มคอมโพเนนต์/แก้ค่าใน Inspector เอง
- **ห้ามรัน** Build Inventory Window Layout / Build Stats HUD / Build Hotbar HUD / Build Day Summary Layout / Reset Cooking Tuning
- ห้ามคลิกขวาหัวคอมโพเนนต์แล้วเลือก **Reset**
- ข้อมูลสูตร: อ่านชีต `Recipes v2` ก่อนเขียน Task ที่ใช้ข้อมูล (Task 1, 2) ห้ามคำนวณทับค่าที่ผู้ใช้จูน / งานนี้ไม่แก้ชีต
- โค้ดยังไม่ได้คอมไพล์ฝั่ง Claude จนกว่าผู้ใช้เปิด Unity
- ห้ามเตือนผู้ใช้ให้ commit

## Review Focus

1. **ปุ่ม E จากการกดเตียง** — หน้าต่างค้นพบต้องไม่ปิดเองทันที (Input Delay + ต้องกดใหม่)
2. **ลำดับคืนนั้น:** นอน → (หน้าจอในคิว) → หน้าสรุปวัน → เซฟ → เช้า / ไม่มีหน้าสรุปซ้อน 2 อัน / ไม่มีอะไรในคิว = เหมือนเดิมทุกอย่าง
3. **ได้สูตรก่อนเซฟ** → โหลดเซฟแล้วยังรู้สูตร / ปิดเกมระหว่างหน้าต่างค้นพบ (ยังไม่เซฟ) = คืนถัดไปขึ้นใหม่ (ตัวเลขนับเซฟไว้แล้ว) ไม่หาย
4. **คืนละ 1 สูตร** และลำดับคิวไม่เปลี่ยนหลังโหลดเซฟ
5. **ร้าน < Lv4** ไม่ขึ้น คิวยังอยู่ / ร้านเป็น Lv4 แล้ว คืนนั้นขึ้น
6. **นับจานแบบเข้าสูตรแม่** (Sushi (Salmon) → jp_sushi) / เสิร์ฟจากมือและจากกระเป๋านับเท่ากัน / เสิร์ฟช่วง Last call นับ / ทำในบ้าน ขายกล่อง ขายร้านของชำ ไม่นับ
7. **รู้สูตร ★4 ด้วยทางอื่นแล้ว** (เช่น `Debug: Learn All Recipes`) → ไม่ขึ้นหน้าค้นพบ บรรทัดแสดงว่าปลดแล้ว
8. **ไฟล์ CookingSettings ที่ยังไม่มีช่องใหม่** → Unity ใช้ค่าตั้งต้นในโค้ด (400/200/100, Lv4) โดยไม่ต้องกด Reset
9. **เมนูนิยม** ไม่สุ่ม Fine-dining ที่ยังไม่รู้
10. **เมนู Apply Difficulty Table** เขียนแค่ 6 ช่อง (ตรวจด้วย Ctrl+Z / ค่ามินิเกมอื่นไม่เปลี่ยน)

> **Ruling (Claude):** ไม่มีเทสต์อัตโนมัติ → ตรวจด้วย (1) คอมไพล์ผ่าน (2) เมนู Debug (3) ขั้นเล่นทดสอบที่ผู้ใช้ทำได้ประมาณ 10–15 นาทีต่อขั้น

---

## ขั้น 3A — นับจานที่เสิร์ฟ + เกณฑ์ + เซฟ (Task 1–4) → ผู้ใช้ทดสอบ

### Task 1: CookingSettings — เกณฑ์ Mastery

**Files:** Modify `Assets/Scripts/Cooking/CookingSettings.cs`

**Interfaces:**
- Produces:
  - `[Header("Fine Dining Mastery (v2 task 3)")]`
  - `public int[] masteryServingsByStar = { 400, 200, 100 };` (index 0 = เมนูต้นทาง ★1) + Tooltip
  - `[Min(1)] public int masteryRequiredShopLevel = 4;`
  - ค่าคงที่ `DefaultMasteryServingsByStar`, `DefaultMasteryRequiredShopLevel`
  - `public int MasteryServingsFor(int baseStars)` (ดาวเกินอาร์เรย์ = ใช้ตัวสุดท้าย / อาร์เรย์ว่าง = ค่าตั้งต้น) + `static` แบบไม่มีไฟล์ settings (ใช้ `CookingSettings.Active` เหมือน DishPricing)

- [x] **Step 1:** เพิ่มช่อง + เมธอด (ไม่แตะช่องเดิม)

### Task 2: MasteryTracker (ใหม่)

**Files:** Create `Assets/Scripts/Cooking/MasteryTracker.cs`

**Interfaces:**
- Consumes: `RecipeBook` (บน GameObject เดียวกัน: `Knows`, `Database`, `OnChanged`), `RecipeDatabase.Recipes`, `RecipeData.obtainSource == RecipeSource.Mastery`, `RecipeData.baseRecipe`, `RecipeData.Difficulty`, `CustomerManager.Instance.OnCustomerServed(Customer, RecipeData)`, `ShopProgress.Instance.Level`, `CookingSettings.Active`
- Produces:
  - `public class MasteryTracker : MonoBehaviour` (`[RequireComponent(typeof(RecipeBook))]`) / `public static MasteryTracker Instance`
  - ตาราง `เมนูต้นทาง → Fine-dining` สร้างตอน Start จาก RecipeDatabase (Fine-dining ไม่มี Base Recipe = `LogWarning` / ต้นทางซ้ำ = `LogWarning` ใช้ตัวแรก)
  - `public int GetServed(RecipeData recipe)`
  - `public RecipeData GetFineDiningFor(RecipeData baseRecipe)` (ไม่มี = null)
  - `public int GetRequired(RecipeData fineDining)` (จากดาวของต้นทาง)
  - `public struct MasteryProgress { RecipeData fineDining; int served; int required; bool countDone; bool shopLevelDone; int requiredShopLevel; bool invented; }` + `public bool TryGetProgress(RecipeData baseRecipe, out MasteryProgress progress)`
  - นับ: ฟัง OnCustomerServed → `+1` ให้สูตรที่ส่งมา (สูตรแม่ของจานที่สั่ง) / ถ้าเป็นต้นทางและเพิ่งครบเกณฑ์ และยังไม่รู้ ยังไม่อยู่ในคิว → เข้าคิวท้าย + `Debug.Log` (ไม่ขึ้นข้อความบนจอ)
  - คิว: `List<RecipeData>` ตามลำดับที่ครบ / ตอน Start และหลังโหลดเซฟ เติมตัวที่ครบแล้วแต่ไม่อยู่ในคิว (เรียงตามลำดับใน database) และตัดตัวที่รู้แล้วออก
  - `public bool TryTakeTonightUnlock(out RecipeData fineDining)` = ร้าน ≥ เลเวลเกณฑ์ → เอาตัวแรกที่ยังไม่รู้ออกจากคิว (ขั้น 3B ใช้)
  - `public void CaptureState(SaveData data)` / `public void RestoreState(SaveData data)`
  - ฟัง CustomerManager ตอน Start (ถ้ายังไม่มีตอนนั้น ลองใหม่เฟรมถัดไปแบบระบบอื่น) / เลิกฟังตอน OnDestroy
  - Inspector `[Header("Debug")]`: `debugRecipeId` (เช่น `th_pad_kra_pao`), `debugAmount` (ค่าเริ่ม 10)
  - `[ContextMenu]`:
    - `Debug: Print Mastery Status` — 14 แถว: Fine-dining ← ต้นทาง (★) served/required · ร้าน Lv · รู้ต้นทางไหม · ปลดแล้วไหม · ลำดับในคิว + บรรทัดเกณฑ์จาก CookingSettings
    - `Debug: Add Servings To Debug Recipe` — บวก `debugAmount` ให้ `debugRecipeId` ผ่านเส้นทางเดียวกับการนับจริง (เข้าคิวได้)
    - `Debug: Fill All Bases To Threshold` — ทุกต้นทางครบเกณฑ์ (เข้าคิวตามลำดับ database)
    - `Debug: Clear Served Counts` — ล้างตัวเลขและคิว (ไม่ลบสูตรที่รู้แล้ว)

- [x] **Step 1:** เขียนไฟล์ใหม่ (อ่านชีตอีกครั้งก่อนเขียน เทียบเกณฑ์ใน Obtain Note กับกฎดาว)

### Task 3: เซฟ (v9 ต่อท้าย) + SaveManager

**Files:** Modify `Assets/Scripts/Systems/Save/SaveData.cs`, `Assets/Scripts/Systems/Save/SaveManager.cs`

**Interfaces:**
- Produces:
  - SaveData (คอมเมนต์ใต้ v9): `servedCountRecipeIds` (List<string>), `servedCounts` (List<int>) ลำดับเดียวกัน เก็บเฉพาะที่ > 0 / `pendingMasteryUnlocks` (List<string> รหัส Fine-dining ตามลำดับคิว) / `CurrentVersion` ยัง 9 (เซฟที่ไม่มีรายการ = ว่าง = นับ 0)
  - SaveManager: เซฟ = `playerRecipeBook.GetComponent<MasteryTracker>()?.CaptureState(data)` / โหลด = `RestoreState(data)` **หลัง** RestoreKnownRecipes (คิวต้องรู้ว่าสูตรไหนรู้แล้ว) / ไม่มี MasteryTracker = `LogWarning` ครั้งเดียว ไม่ error / รหัสสูตรที่ไม่รู้จัก = ข้าม + เตือน (แบบเดิม)

- [x] **Step 1:** แก้สองไฟล์
- [x] **Step 2:** บอกรายชื่อไฟล์ที่แก้ทั้งขั้น: `Cooking/CookingSettings.cs`, ใหม่ `Cooking/MasteryTracker.cs`, `Systems/Save/SaveData.cs`, `Systems/Save/SaveManager.cs` → ผู้ใช้ reload ใน Visual Studio แล้วกลับ Unity รอคอมไพล์
  Expected: Console ไม่มี error สีแดง

### Task 4 (ผู้ใช้): เพิ่มคอมโพเนนต์

> ทำตอน**ไม่ได้กด Play**

- [x] **Step 1:** หน้าต่าง Hierarchy → คลิก `Player` → ปุ่ม **Add Component** ล่างสุดของ Inspector → พิมพ์ `Mastery Tracker` → คลิกเพื่อเพิ่ม
- [x] **Step 2:** กด Ctrl+S เซฟฉาก

### ผู้ใช้ทดสอบขั้น 3A

ก่อนเริ่ม: กด Play (โหลดเซฟเดิมได้)

- [x] **ทดสอบ 1 — ข้อมูลครบ:** ระหว่าง Play คลิก `Player` ใน Hierarchy → คลิกขวาที่แถบหัวของคอมโพเนนต์ **Mastery Tracker** → `Debug: Print Mastery Status` → ดูหน้าต่าง Console
  Expected: 14 แถวตามตารางด้านบน (ต้นทางและเกณฑ์ตรง) / บรรทัดเกณฑ์ `400 / 200 / 100, Shop Lv 4` / ทุกแถว `0/...` (เซฟเดิมยังไม่เคยนับ) / ไม่มีบรรทัดเตือนสีเหลืองเรื่อง Base Recipe หาย (ถ้ามี = ต้องกด Import Recipes & Ingredients ใหม่ บอก Claude ก่อน)
- [x] **ทดสอบ 2 — นับจากลูกค้าจริง:** เปิดร้านตามปกติ (ใส่ผัดกะเพราหรือซูชิในเมนูวันนี้) เสิร์ฟลูกค้า 3 คน: คนแรกเสิร์ฟจานที่ถือในมือ (ทำที่เตาตอนเปิดร้าน) / คนที่สองเสิร์ฟจากกระเป๋า / ถ้าเป็นซูชิ ให้เสิร์ฟแบบปลาคนละชนิดกัน → ระหว่างร้านเปิดหรือหลังปิด กด `Debug: Print Mastery Status` อีกครั้ง
  Expected: แถวของเมนูที่เสิร์ฟ เพิ่มเท่าจำนวนจานที่ลูกค้าได้จริง (ซูชิทุกชนิดปลานับรวมที่ jp_sushi) / Console มีบรรทัดนับทุกครั้งที่เสิร์ฟ
- [x] **ทดสอบ 3 — ทางที่ไม่นับ:** ทำผัดกะเพราที่เตานอกเวลาร้าน 1 จาน / ใส่จานลงกล่องขายข้ามคืน 1 จาน / ขายจานที่ร้านของชำ 1 จาน → Print อีกครั้ง
  Expected: ตัวเลขไม่เปลี่ยน
- [x] **ทดสอบ 4 — ปุ่ม Debug:** ที่คอมโพเนนต์ Mastery Tracker ช่อง `Debug Recipe Id` กรอก `th_pad_kra_pao` ช่อง `Debug Amount` กรอก `199` → คลิกขวาหัว → `Debug: Add Servings To Debug Recipe` → Print
  Expected: ผัดกะเพรา = (ตัวเลขเดิม + 199) ถ้าถึง 200 = Console เขียนว่าเข้าคิว และ Print แสดงลำดับคิว 1
- [x] **ทดสอบ 5 — เซฟแล้วโหลด:** ไปนอน → หน้าสรุปวัน → เช้าวันใหม่ → หยุด Play → กด Play ใหม่ → Print
  Expected: ตัวเลขทุกแถวและคิวเหมือนก่อนหยุด Play / ยังไม่มีหน้าค้นพบ (ขั้น 3B) / Console ไม่มี error

---

## ขั้น 3B — หน้าค้นพบคืนที่นอน (Task 5–8) → ผู้ใช้ทดสอบ

### Task 5: คิวหน้าจอก่อนหน้าสรุปวัน (ใหม่) + DayEndManager

**Files:** Create `Assets/Scripts/Systems/DayEndScreens.cs` / Modify `Assets/Scripts/Systems/DayEndManager.cs`

**Interfaces:**
- Produces:
  - `public interface IDayEndScreen { int Order { get; } bool PrepareTonight(DayEndReason reason); void Show(Action done); }` (PrepareTonight คืน false = คืนนี้ไม่มีอะไรแสดง)
  - `public static class DayEndScreens` — `Register(IDayEndScreen)`, `Unregister(...)`, `const int OrderProficiency = 100` (เฟส 3), `const int OrderFineDining = 200` / ลำดับน้อยขึ้นก่อน
  - DayEndManager.StartDayEnd: คำนวณข้อมูลสรุปเหมือนเดิม → **เล่นหน้าจอในคิวทีละอัน (รอ done)** → เปิดหน้าสรุปวัน / หน้าจอไหน error หรือไม่เรียก done ภายในเวลา = ไม่ให้เกมค้าง: ถ้า Show โยน exception = ข้ามไปอันถัดไป + LogError
  - ใช้ทั้งนอน (Slept) และสลบตอนตี 3 (PassedOut)

- [x] **Step 1:** เขียนไฟล์ใหม่ + แก้ DayEndManager (ไม่มีหน้าจอในคิว = ไหลแบบเดิมทุกอย่าง)

### Task 6: หน้าต่าง Fine Dining Invention (ใหม่)

**Files:** Create `Assets/Scripts/UI/FineDiningInventionPopup.cs`

**Interfaces:**
- Produces:
  - `public class FineDiningInventionPopup : MonoBehaviour` / `public static void Show(RecipeData fineDining, RecipeData baseRecipe, int served, Action closed)` (ไม่มีในฉาก = สร้าง GameObject เองครั้งแรก แบบ ScreenFader)
  - สร้าง Canvas ลูกเอง (Screen Space Overlay, sortingOrder 900 = ใต้ ScreenFader 1000) + CanvasScaler 1920x1080 Match 0.5 + GraphicRaycaster (ให้คลิกปุ่มได้)
  - พื้นมืดเต็มจอ (ดำ alpha 0.85) / แผงกลาง 760x480 / หัวข้อทอง / ไอคอน 160x160 (ไอคอนจาน ไม่มี = สี่เหลี่ยมทอง) / ชื่อจาน / ดาวจาก `CookingSettings.Stars(4)` / บรรทัดแรงบันดาลใจ / ปุ่ม `Wonderful!` / ฟอนต์ = `TMP_Settings.defaultFontAsset`
  - Inspector: `titleText = "Fine Dining Invention!"`, `inspiredFormat = "Inspired by {0} servings of {1}."`, `buttonText = "Wonderful!"`, `inputDelay = 0.5`, `goldColor`
  - ปิด: คลิกปุ่ม / E / Enter / Space / Esc (หลัง inputDelay และเป็นการกดใหม่) → ซ่อน → เรียก closed
  - ใช้ `Time.unscaledDeltaTime`

- [x] **Step 1:** เขียนไฟล์ใหม่

### Task 7: MasteryTracker เข้าคิว + RecipeBook เรียนแบบเงียบ

**Files:** Modify `Assets/Scripts/Cooking/MasteryTracker.cs`, `Assets/Scripts/Cooking/RecipeBook.cs`

**Interfaces:**
- Produces:
  - MasteryTracker implements `IDayEndScreen` (Order = `DayEndScreens.OrderFineDining`) / Register ตอน OnEnable, Unregister ตอน OnDisable
  - `PrepareTonight` = `TryTakeTonightUnlock` → ได้ = `RecipeBook.Learn(recipe, notify: false)` ทันที (ก่อนเซฟ) + `Debug.Log("MasteryTracker: Invented ...")`
  - `Show` = `FineDiningInventionPopup.Show(fd, base, served, done)`
  - RecipeBook: `public bool Learn(RecipeData recipe, bool notify)` (notify false = ไม่ขึ้น `New recipe: ...`) / `Learn(recipe)` เดิม = notify true / OnRecipeLearned + OnChanged ยิงเหมือนเดิม
  - `[ContextMenu("Debug: Show Invention Popup (Preview)")]` บน MasteryTracker = เปิดหน้าต่างด้วย Fine-dining ตัวแรกในคิว (หรือตัวแรกใน database) **ไม่เรียนสูตร** ไว้ดูหน้าตา

- [x] **Step 1:** แก้สองไฟล์

### Task 8: เมนูนิยมไม่สุ่ม Fine-dining ที่ยังไม่รู้

**Files:** Modify `Assets/Scripts/Cooking/PopularDishes.cs`

- [x] **Step 1:** ตอนสร้างรายการสูตรที่ยังไม่รู้ ข้ามสูตร `obtainSource == RecipeSource.Mastery` (สูตรที่รู้แล้วไม่เปลี่ยน)
- [x] **Step 2:** บอกรายชื่อไฟล์ที่แก้ทั้งขั้น: ใหม่ `Systems/DayEndScreens.cs`, `Systems/DayEndManager.cs`, ใหม่ `UI/FineDiningInventionPopup.cs`, `Cooking/MasteryTracker.cs`, `Cooking/RecipeBook.cs`, `Cooking/PopularDishes.cs` → ผู้ใช้ reload แล้วรอคอมไพล์
  Expected: Console ไม่มี error สีแดง

### ผู้ใช้ทดสอบขั้น 3B

> ⚠️ การทดสอบนี้ตั้งเลเวลร้านเป็น 4 ด้วยปุ่ม Debug แล้วนอน = **เลเวล 4 ติดไปในเซฟ** (เหมือนเรื่องระดับกระเป๋า) ถ้าไม่อยากได้ ให้กด F9 ลบเซฟหลังทดสอบเสร็จ

- [x] **ทดสอบ 1 — หน้าตา:** กด Play → คลิกขวาหัว **Mastery Tracker** → `Debug: Show Invention Popup (Preview)`
  Expected: จอมืด หน้าต่างกลางจอ หัวข้อสีทอง ชื่อจาน ดาว 4 ดวง บรรทัด `Inspired by ...` ปุ่ม `Wonderful!` / กดปุ่มหรือ E แล้วปิด / ไม่ได้สูตร (Print แล้วยังไม่ปลด)
- [x] **ทดสอบ 2 — ร้านยังไม่ถึง Lv4 ไม่ขึ้น:** ทำทดสอบ 4 ของขั้น 3A ให้ผัดกะเพราเข้าคิว (หรือ `Debug: Fill All Bases To Threshold`) → เช็กเลเวลร้าน: คลิก `ShopManager` ใน Hierarchy → คลิกขวาหัว **Shop Progress** → `Debug: Print Progress` (ต้องต่ำกว่า 4) → ไปนอน
  Expected: ขึ้นหน้าสรุปวันตามปกติ ไม่มีหน้าค้นพบ / เช้าแล้ว Print Mastery Status คิวยังอยู่ครบ
- [x] **ทดสอบ 3 — ปลดคืนแรก:** Shop Progress → `Debug: Level +1` จนเลเวล 4 (Print Progress ยืนยัน) → ไปนอน (กด E ที่เตียงสองครั้งตามปกติ)
  Expected: ก่อนหน้าสรุปวัน ขึ้นหน้าต่าง `Fine Dining Invention!` เป็นสูตรตัวแรกในคิว (`Duck Kra Pao with Truffle Egg` ถ้าเข้าคิวจากทดสอบ 4 ของ 3A) **ไม่ปิดเองจาก E ที่กดเตียง** / กดปุ่มปิด → หน้าสรุปวันขึ้น → เช้าวันใหม่ / ไม่มีแจ้งเตือน `New recipe:` ซ้อน
- [x] **ทดสอบ 4 — ได้สูตรจริง:** เปิดกระเป๋า (I) → แท็บ Dishes
  Expected: เห็นจาน Fine-dining ที่เพิ่งได้ / กล่องตอนวางเมาส์มีส่วนสูตร 5 วัตถุดิบ / ไปที่หน้าต่างทำอาหารนอกเวลาร้าน มีสูตรนี้ (ดาว `****`)
- [x] **ทดสอบ 5 — คืนละ 1 สูตร:** ถ้าใช้ `Debug: Fill All Bases To Threshold` → นอนอีกคืน
  Expected: ขึ้นสูตรถัดไปในคิว 1 สูตรเท่านั้น / Print แล้วคิวลดทีละ 1
- [x] **ทดสอบ 6 — โหลดเซฟ:** หยุด Play → Play ใหม่ → Print Mastery Status
  Expected: สูตรที่ปลดแล้วยังรู้ / คิวที่เหลือลำดับเดิม
- [x] **ทดสอบ 7 — สลบตอนตี 3 ก็ขึ้น:** (ต้องมีของในคิวและร้าน Lv4) กด F7 ค้างเร่งเวลาจนถึงตี 3 โดยไม่นอน
  Expected: หน้าค้นพบขึ้นก่อนหน้าสรุปวันแบบสลบ → ตื่นที่จุดตื่นหลังสลบ
- [x] **ทดสอบ 8 — รู้สูตรด้วยทางอื่นแล้ว:** RecipeBook → `Debug: Learn All Recipes` → นอน
  Expected: ไม่มีหน้าค้นพบ (สูตรในคิวรู้หมดแล้ว) / Print แสดงว่าปลดแล้วทุกแถว คิวว่าง
- [x] **ทดสอบ 9 — เมนูนิยม:** (เซฟที่ยังไม่รู้ Fine-dining) คลิก `DailyMenu` → คอมโพเนนต์ **Popular Dishes** ตั้ง `Unknown Recipe Chance` = 1 ชั่วคราว → คลิกขวาหัว → `Debug: Reroll Popular Dishes` 5 ครั้ง → `Debug: Print Popular Dishes`
  Expected: ไม่มีจาน Fine-dining (รหัสขึ้นต้น `fd_`) ในรายการเลย (ค่าที่แก้ระหว่าง Play จะหายเองตอนหยุด Play)
- [x] **ทดสอบ 10 — คืนที่ไม่มีอะไร:** คิวว่าง → นอน
  Expected: หน้าสรุปวันขึ้นทันทีเหมือนเดิม

---

## ขั้น 3C — บรรทัดความคืบหน้าในกระเป๋า (Task 9) → ผู้ใช้ทดสอบ

### Task 9: InventoryUI

**Files:** Modify `Assets/Scripts/UI/InventoryUI.cs`

**Interfaces:**
- Consumes: `MasteryTracker.Instance.TryGetProgress(recipe, out progress)`
- Produces:
  - Inspector `[Header("Fine Dining Progress (v2 task 3)")]`: `masteryProgressFormat = "Fine dining Invention : {0}/{1}"`, `masteryNeedsShopFormat = " · Shop Lv {0}"`, `masteryReadyText = " · Ready!"`, `masteryInventedFormat = "Fine dining : {0}"`, `masteryColor` (ทอง `#FFD54A`), `masteryPulseSeconds = 1.6`, `masteryPulseMinAlpha = 0.7`, `masteryIconSize = 48`
  - กล่องตอนวางเมาส์บนช่องจาน (BuildDishSlotTooltipText) และกล่องเดิมของจาน: ต่อบรรทัดสีทองท้ายส่วนสูตร เมื่อจานนี้เป็นเมนูต้นทาง + รู้สูตรต้นทางแล้ว (ข้อความตาม 4 สถานะในหัวข้อการตัดสินใจ)
  - แผงรายละเอียด (ShowDishDetails): แถวใหม่ `MasteryLine` สร้างด้วยโค้ดใต้ DetailPanel (แบบ DishVariantList) = ไอคอน Fine-dining (ยังไม่ปลด = สีดำ = เงา / ปลดแล้ว = สีจริง / ไม่มีภาพ = สี่เหลี่ยม) + ข้อความทองกะพริบเบาๆ / วางเหนือรายการแถวจานแบบ และดันขอบล่างของข้อความรายละเอียดขึ้นเท่าความสูงแถว / จานที่ไม่ใช่ต้นทาง = ซ่อนแถว
  - ไม่แตะ prefab ไม่แตะฉาก **ไม่รัน Build Inventory Window Layout**

- [x] **Step 1:** แก้ไฟล์
- [x] **Step 2:** บอกรายชื่อไฟล์ที่แก้: `UI/InventoryUI.cs` → ผู้ใช้ reload แล้วรอคอมไพล์
  Expected: Console ไม่มี error สีแดง

### ผู้ใช้ทดสอบขั้น 3C

ก่อนเริ่ม: ใช้เซฟที่ยังไม่รู้ Fine-dining ส่วนใหญ่ (กด F9 ลบเซฟแล้วกด Play ใหม่ได้ ถ้าเซฟปลดหมดแล้วจากทดสอบ 3B)

- [x] **ทดสอบ 1 — ยังไม่ครบ:** เปิดกระเป๋า (I) → แท็บ Dishes → วางเมาส์บนช่องผัดกะเพรา (สูตรเริ่มต้น)
  Expected: ท้ายส่วนสูตรมีบรรทัดสีทอง `Fine dining Invention : 0/200` (หรือตัวเลขที่นับไว้) / ไม่มีชื่อจาน Fine-dining
- [x] **ทดสอบ 2 — แผงรายละเอียด:** คลิกช่องผัดกะเพรา
  Expected: แผงขวามีแถวไอคอนสีดำ (เงา) + ข้อความเดียวกันสีทองกะพริบเบาๆ อยู่เหนือรายการแถวจาน / ข้อความรายละเอียดไม่ทับแถว / คลิกจานที่ไม่ใช่ต้นทาง (เช่น ส้มตำ) แถวนี้หายไป
- [x] **ทดสอบ 3 — ครบแต่ร้านยังไม่ถึง Lv4:** Mastery Tracker ช่อง `Debug Recipe Id` = `jp_sushi`, `Debug Amount` = `200` → `Debug: Add Servings To Debug Recipe` → ปิดเปิดกระเป๋าใหม่ → ดูช่องซูชิ
  Expected: `Fine dining Invention : 200/200 · Shop Lv 4` (ตัวเลขไม่เกิน 200 แม้นับเกิน)
- [x] **ทดสอบ 4 — ครบและร้าน Lv4:** Shop Progress → `Debug: Level +1` จนเลเวล 4 → เปิดกระเป๋าดูซูชิ
  Expected: `Fine dining Invention : 200/200 · Ready!`
- [x] **ทดสอบ 5 — ปลดแล้ว:** นอน → ผ่านหน้าค้นพบ → เช้า → ดูช่องซูชิ
  Expected: `Fine dining : Kaiseki Sushi` ไอคอนในแผงรายละเอียดไม่เป็นสีดำแล้ว
- [x] **ทดสอบ 6 — ต้นทางที่ยังไม่รู้สูตร:** สูตรลับ เช่น โอมุไรซ์ (ยังไม่ได้สูตร) ไม่ขึ้นในแท็บ Dishes อยู่แล้ว / ถ้าเคยได้จานมา (เช่น Debug) แต่ยังไม่รู้สูตร = ไม่มีบรรทัด Fine-dining
- [x] **ทดสอบ 7 — กรอบไฮไลท์และของเดิม:** วางเมาส์ คลิก กิน ลากลง Hotbar จากแถวจานในแผงรายละเอียด ยังทำงานเหมือนเดิม

---

## ขั้น 3D — ความยากมินิเกม 4 ระดับ (Task 10–11) → ผู้ใช้ทดสอบ

### Task 10: CookingSettings — ตาราง ★1–4

**Files:** Modify `Assets/Scripts/Cooking/CookingSettings.cs`

**Interfaces:**
- Produces:
  - ค่าตั้งต้นในโค้ดของ 6 ช่องเป็น 4 ค่าตามตารางในหัวข้อการตัดสินใจ / Header เป็น `Difficulty — index 0 = 1 star ... 3 = 4 stars` / Tooltip บอกว่าเฟส 3 proficiency จะคูณเพิ่ม
  - `[ContextMenu("Apply Difficulty Table (1-4 stars)")]` (เฉพาะใน Editor) เขียนทับ**แค่ 6 ช่องนี้** จากค่าในโค้ด + `Undo.RecordObject` (Ctrl+Z ได้) + SetDirty + Log ตารางที่เขียน
  - `[ContextMenu("Debug: Print Difficulty Table")]` พิมพ์ค่าจริงในไฟล์ทีละดาว
  - Reset Cooking Tuning (ห้ามกดอยู่แล้ว) คัดลอกค่าตั้งต้นในโค้ด → ถ้าวันหน้ากด ก็ได้ตารางใหม่นี้ ไม่ย้อนไปตารางเก่า (ไม่ต้องแก้ไฟล์นั้น)

- [x] **Step 1:** แก้ไฟล์
- [x] **Step 2:** บอกรายชื่อไฟล์ที่แก้: `Cooking/CookingSettings.cs` → ผู้ใช้ reload แล้วรอคอมไพล์
  Expected: Console ไม่มี error สีแดง

### Task 11 (ผู้ใช้): เขียนตารางลงไฟล์ CookingSettings

> ทำตอน**ไม่ได้กด Play**

- [x] **Step 1:** หน้าต่าง Project → `Assets/Cooking/CookingSettings.asset` (ไฟล์ตั้งค่าทำอาหาร) → คลิกหนึ่งครั้งให้ขึ้นใน Inspector
- [x] **Step 2:** คลิกขวาที่แถบหัวของ Inspector (ชื่อ Cooking Settings) → `Apply Difficulty Table (1-4 stars)` (ถ้าไม่เห็นในเมนูคลิกขวา ให้ลองปุ่มจุดสามจุด ⋮ มุมขวาบนของ Inspector — ไม่แน่ใจว่า Unity 6.3 แสดงเมนูนี้ที่ไหน บอก Claude ได้)
  Expected: Console มีตาราง 4 ดาว / หัวข้อ Difficulty ใน Inspector แต่ละช่องมี 4 ค่า
- [x] **Step 3:** กด Ctrl+S

### ผู้ใช้ทดสอบขั้น 3D

- [x] **ทดสอบ 1 — ตาราง:** คลิกขวาหัว Cooking Settings → `Debug: Print Difficulty Table`
  Expected: ตรงกับตารางในแผน / ค่ามินิเกมอื่นในหัวข้อ Timing Mash ฯลฯ ไม่เปลี่ยน (เทียบกับก่อนกด)
- [x] **ทดสอบ 2 — ★1 ง่ายลง:** ทำเลมอนเนด / มันฝรั่งอบ / ปลาเผา (★1) ที่เตานอกเวลาร้าน 3 ครั้ง
  Expected: เข็มช้ากว่าเดิม โซนกว้างกว่าเดิม จำนวนกดน้อยกว่าเดิม (เช่น Mash เหลือประมาณ 6 ครั้ง)
- [x] **ทดสอบ 3 — ★2 ★3:** ทำผัดกะเพรา (★2) และ ผัดไทย หรือ คาโบนารา (★3) อย่างละ 2 ครั้ง
  Expected: ★2 ใกล้กับ ★1 เดิมที่เคยจูนไว้ / ★3 ยากกว่า ★2 ชัดเจน
- [x] **ทดสอบ 4 — ★4:** (ต้องรู้สูตร Fine-dining อย่างน้อย 1 สูตรจากขั้น 3B หรือ `Debug: Learn All Recipes`) RecipeBook → `Debug: Give Ingredients For Known Recipes` → ทำจาน ★4 ที่เตา 2 ครั้ง
  Expected: ยากกว่า ★3 พอประมาณ / Sequence มีปุ่มมากกว่า ★3 1 ปุ่ม / ได้จานคุณภาพตามผล
- [x] **ทดสอบ 5 — ความพอใจ ★4:** ใส่จาน ★4 ในเมนูวันนี้ เปิดร้าน เสิร์ฟลูกค้า 1 คน
  Expected: ลูกค้าจ่ายตามตัวคูณ ★4 (ราคาจาน × 1.30 / 1.625 / 2.00 ตามคุณภาพ) + ทิปเยอะกว่าจานทั่วไป / Console ของ CustomerManager แสดง satisfaction สูงกว่า ★3 ในอารมณ์เดียวกัน
- [x] **ถ้าอยากปรับ:** แก้ตัวเลขใน Inspector ได้เลย เล่นจนพอใจแล้วบอก Claude → Claude ย้ายค่าที่จูนไปเป็นค่าตั้งต้นในโค้ด (บทเรียนจาก 2.5b)

---

## ขั้น 3E — ปิดงาน (Task 12)

### Task 12: อัปเดตเอกสาร

**Files:** Modify `Docs/HANDOFF.md` (หัวข้อ 6 การตัดสินใจ Fine-dining + คิวหน้าจอก่อนสรุปวัน + ตารางความยาก, 7 สคริปต์ใหม่ 4 ไฟล์, 8 ฉาก (Player มี MasteryTracker), 9 Roadmap, 10 ขั้นถัดไป = งาน 4), `Docs/remaining-work.md` (ติ๊ก Fine-dining + เพิ่มงานเฟส 3: proficiency ทำอาหารเลเวล 1–10 ลดความยากมินิเกม + หน้าเลือกสกิลก่อนหน้าสรุปวัน ลำดับก่อน Fine-dining / cutscene และจดหมายปลด Fine-dining แทนหน้าต่างเดียว), `Docs/recipes-v2-code-design.md` หัวข้อ 6 (เปลี่ยนเป็นคืนที่นอน) + 4.9, `Docs/recipes-v2-design.md` หัวข้อการปลดล็อค, แผนนี้ (สถานะ)

- [x] **Step 1:** อัปเดตเอกสาร + บอกรายชื่อไฟล์ที่แก้ทั้งหมด → ถัดไปเขียนแผนงาน 4 (ราคาอัปเกรด / ร้านของชำ / ของป่า)

---

## Self-review (Claude)
- สเปกหัวข้อ 6: นับตอน TryServe สำเร็จ รวมทุกแบบทุกคุณภาพ → T2 (ผ่าน OnCustomerServed ที่ส่งสูตรแม่) · ทำในบ้าน/กล่องไม่นับ → ไม่มีจุดนับอื่น (ทดสอบ 3A ข้อ 3) · นับตั้งแต่ต้นเกม → T2/T3 · เกณฑ์ใน CookingSettings + Lv4 → T1 · คืนละ 1 เรียงตามครบก่อน → T2 คิว + T7 · ทำได้วันถัดไป → เรียนก่อนเซฟคืนนั้น · บรรทัด `x/y` + เงาดำ + ตัวหนังสือพิเศษ + ไม่บอกชื่อ → T9 · ร้านไม่ถึง Lv4 แต่ครบ → T9 สถานะ Shop Lv 4
- สเปก 4.9: `servedCounts` + `pendingMasteryUnlocks` ในเซฟ v9 → T3 (ชื่อรายการตามเอกสาร + รายการรหัสสูตรคู่กัน)
- คำตอบผู้ใช้ 29 พ.ย.: ขึ้นก่อนหน้าสรุปวัน แบบ Stardew → T5 · proficiency ขึ้นก่อน Fine-dining → ช่องลำดับ 100 / 200 ใน T5 · ★1 ง่ายลง ★2 ★3 ปรับ ★4 ยากกว่า → T10–T11
- เปลี่ยนจากสเปกเดิม (ต้องแก้เอกสาร T12): ปลดตอนเช้า (OnDayStarted) → คืนที่นอน
- ไม่แตะ: ชีต, CSV, ฉาก, prefab, เครื่องมือ Build UI, Reset Cooking Tuning, เลขเวอร์ชันเซฟ
- ขนาดงาน: 3A ครึ่งวัน / 3B 1 วัน / 3C ครึ่งวัน / 3D ครึ่งวัน (รวมผู้ใช้จูน) / ผู้ใช้ทดสอบประมาณ 10–15 นาทีต่อขั้น
