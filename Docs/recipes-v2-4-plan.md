# Recipes v2 งาน 4: เศรษฐกิจ + ร้านขึ้นเลเวล + ของป่า — แผนลงมือ

> **สถานะ 3 ธ.ค.: งาน 4 จบ** — 4A ✅ 4B ✅ 4C ✅ 4D ✅ ผู้ใช้ทดสอบผ่าน / 4E ✅ เอกสาร
> **เพิ่มระหว่างทาง (ผู้ใช้ขอ):** เมนูนิยมเซฟได้ + แจ้งตอนเข้าเกม (`PopularDishes`, `SaveData`, `SaveManager`) / แจ้งเตือนหายตอนเปิดเกม (`NotificationUI` จำกัดนับถอยหลังต่อเฟรม) / ลบ seasonal_fruit ออกจากเครื่องมือ Build + แยก prefab ของป่าเป็นโฟลเดอร์ย่อยตามประเภท (เมนู Organize Forage Prefabs By Type) / ผู้ใช้ลบ `Pickup_seasonal_fruit` เอง
> **ไม่ได้ทำตามแผน:** Task 8 Step 2 (ปรับจำนวนงอก) = ไม่บังคับ ผู้ใช้ยังไม่ได้บอกค่า → เลื่อนไปเล่นทดสอบทั้งวงจร
> **ข้อมูลที่ใช้:** ชีต revision 390 (อ่าน 30 พ.ย.) = ตรงกับ CSV ที่ import ไว้ → **งานนี้ไม่แก้ชีต ไม่สร้าง CSV ใหม่ ไม่ต้อง import ซ้ำ** (ถ้าผู้ใช้แก้ชีตก่อนเริ่ม Task 7 Claude อ่านใหม่ก่อน)

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** ขึ้นราคาอัปเกรด (กระเป๋า 5,000 / 50,000 · ร้าน 60,000 / 180,000 / 500,000) / ตัวนับ Fine-dining เริ่มเมื่อร้าน Lv 3 / ร้านขึ้นเลเวลทุกครั้ง = หน้าต่างใหญ่คืนที่ก่อสร้างเสร็จ ก่อนหน้าสรุปวัน (ขึ้นเลเวลคืนนั้นเลย) / ป่าทดลองมีของป่า v2 19 ชนิด + กะเพรา

**Architecture:**
- ราคา = ค่าในไฟล์ asset (`Assets/Construction/shop_upgrade_2/3/4.asset` ช่อง `money`, `Assets/Shops/BagShop.asset` ช่อง `priceOverride`) + ค่าตั้งต้นในเครื่องมือ Build ให้ตรงกัน
- ตัวนับ Fine-dining แยกจากตัวนับจานที่เสิร์ฟ: `servedCounts` นับทุกสูตรตั้งแต่ต้นเกมเหมือนเดิม (ไว้ใช้ Quick Cook เฟส 3) / ตัวนับใหม่ `masteryCounts` นับเฉพาะเมื่อร้าน ≥ Lv 3 → ใช้ตัวใหม่ตัดสินเกณฑ์ บรรทัดในกระเป๋า และหน้าค้นพบ
- `ConstructionManager` เป็น `IDayEndScreen` ลำดับ 150 (ระหว่างความชำนาญ 100 กับ Fine-dining 200) → คืนที่งานจะเสร็จ: ขึ้นเลเวลตอน PrepareTonight (ก่อนเซฟ) แล้วโชว์หน้าต่าง / `DayEndScreens` เรียก PrepareTonight ตามลำดับ → MasteryTracker เห็นร้าน Lv 4 แล้วในคืนเดียวกัน → ปลดสูตรแรกต่อทันที (ผู้ใช้เลือก)
- หน้าต่างใช้ `FineDiningInventionPopup` ตัวเดิม เพิ่มทางเรียกแบบข้อความทั่วไป (ไม่สร้างหน้าต่างใหม่อีกชุด)
- ของป่า: เครื่องมือใหม่ `Tools > Second Serving > Update Forage Zones (v2)` สร้าง prefab ที่ขาด + เพิ่ม/ลบรายการของในโซนเดิม 3 โซน **ไม่ทาสี tile ไม่แตะจำนวนงอกที่จูนไว้** (ต่างจาก Build Forest Test Area)

**Tech Stack:** Unity 6.3 LTS, C#, uGUI + TextMeshPro, Input System

**Spec:** `Docs/recipes-v2-code-design.md` หัวข้อ 7 + `Docs/remaining-work.md` หัวข้อ A + คำตอบผู้ใช้ 30 พ.ย. (ด้านล่าง และ HANDOFF หัวข้อ 10)

## การตัดสินใจ

**ผู้ใช้ (30 พ.ย.):**
- ราคาจานพอดีแล้ว (ไม่แตะชีต) แต่ถูกเมื่อเทียบอัปเกรด → **กระเป๋า 5,000 / 50,000 · ร้าน 60,000 / 180,000 / 500,000** (ในไฟล์ตอนนี้ 20,000 / 75,000 / 150,000 และ 2,500 / 20,000) / เงินเริ่มต้น 500 เท่าเดิม
- **ตัวนับ Fine-dining เริ่มเมื่อร้าน Lv 3** (เดิมตั้งแต่ต้นเกม) ปลดยังต้อง Lv 4 + 400/200/100 เหมือนเดิม / **บรรทัดทองในกระเป๋าซ่อนจนร้านถึง Lv 3**
- **ร้านขึ้นเลเวลทุกครั้ง (Lv 2, 3, 4) = หน้าต่างใหญ่แบบหน้า Fine Dining Invention!** ตอนนอนคืนที่ก่อสร้างเสร็จ ก่อนหน้าสรุปวัน / **ขึ้นเลเวลจริงคืนนั้น** (เซฟคืนนั้นเป็นเลเวลใหม่ ตอนเช้าไม่มีแจ้งเตือนเล็กซ้ำ) / เฟส 3 ทำหน้าตาให้ cozy ขึ้น
- **คืนที่ถึง Lv 4 ปลด Fine-dining ตัวแรกคืนเดียวกัน** ต่อจากหน้าต่างเลเวล (ถ้ามีในคิว)
- **ของป่า:** พืชปลูก (พริก มะเขือเทศ ถั่วลิสง กะหล่ำ ข้าวโพด มะละกอดิบ) **เก็บไว้ในป่าไปก่อน** (เฟส 3 ย้ายไปแปลงปลูก) / ของป่า v2 **ทุกชนิด ยกเว้นของ Fine-dining** (ไม่ใส่ truffle, morel) = 19 ชนิด / ยังไม่มีฤดู งอกทั้งปี

**Claude (ผู้ใช้แก้ได้):**
- **ข้อความหน้าต่างร้าน** (อังกฤษ ตั้งใน Inspector ของ ConstructionManager): หัวข้อ `Shop Upgraded!` / ชื่อ `Level 3` / บรรทัดสิ่งที่ได้ = `unlockText` ของเลเวลนั้นใน ShopProgress (เช่น `+1 popular dish, +5% chance customers love their meal`) + บรรทัดเสริมอัตโนมัติ: เลเวลที่เริ่มนับ = `Regulars' favorite dishes now inspire Fine dining inventions.` / เลเวลที่ปลดได้ = `You can now invent Fine dining dishes.` / ปุ่ม `Wonderful!` / ไอคอน = สี่เหลี่ยมทอง (ยังไม่มีภาพ)
- งานก่อสร้างชนิดอื่น (เฟส 3) เสร็จตอนกลางคืนเหมือนกัน แต่ยังใช้แจ้งเตือนเล็กตอนเช้า (หน้าต่างใหญ่เฉพาะร้านขึ้นเลเวล)
- ถ้าคืนนั้นไม่มีหน้าจอในคิว (เช่น ConstructionManager ไม่อยู่ในฉาก) = ตอนเช้าเสร็จแบบเดิม + แจ้งเตือนเล็ก (ทางสำรอง ไม่ค้าง)
- เซฟเก่าที่ยังไม่มีตัวนับใหม่ = Fine-dining นับ 0 (ตัวนับจานที่เสิร์ฟเดิมยังอยู่ แต่ไม่ใช้ตัดสินเกณฑ์) / คิวที่ค้างในเซฟเก่า: ตัวที่ตัวนับใหม่ยังไม่ครบ = ตัดออกจากคิว
- ปุ่ม Debug `Add Servings To Debug Recipe` และ `Fill All Bases To Threshold` บวกทั้งสองตัวนับ **ไม่สนเลเวลร้าน** (ไว้ทดสอบเร็ว) / การนับจริงจากลูกค้าเท่านั้นที่ดูเลเวล
- **จัดของป่าเข้าโซนเดิม** (น้ำหนักใหม่ = 1 / เห็ดหอมกับเกาลัดราคาสูง = 0.5 / ของเดิมคงน้ำหนักที่จูนไว้):
  - `Zone_Field` ทุ่ง: + `holy_basil` กะเพรา, `lemongrass` ตะไคร้, `morning_glory` ผักบุ้ง (รวม 9: พริก มะเขือเทศ ถั่วลิสง กะหล่ำ ข้าวโพด โหระพา + 3)
  - `Zone_Orchard` สวนผลไม้: − `seasonal_fruit` (ของ v1 ไม่มีแล้ว) + `pomelo` ส้มโอ, `berry` เบอร์รี่, `mulberry` หม่อน (รวม 8)
  - `Zone_MushroomForest` ป่าลึก: + `shiitake` เห็ดหอม, `bamboo_shoot` หน่อไม้, `fiddlehead` ผักกูด, `taro` เผือก, `chestnut` เกาลัด, `ginger` ขิง, `pandan` ใบเตย (รวม 8 กับเห็ดเดิม)
  - `Zone_EggNest` ไม่แตะ / `Zone_CornForest` (ปิดอยู่) ไม่แตะ
  - ของในโซนมากขึ้น = แต่ละชนิดเจอน้อยลง → **เครื่องมือไม่แก้จำนวนงอก** (ผู้ใช้จูนเองใน Inspector ขั้นทดสอบเสนอค่าให้)
- prefab ใหม่ 13 ชิ้นแบบเดิม `Assets/Prefabs/Forage/Pickup_<itemId>.prefab` (โคลนจาก Corn_Pickup สีต่างกัน) / `Pickup_seasonal_fruit.prefab` ไม่ลบ (ผู้ใช้ลบเองได้)

## Global Constraints

- ไฟล์ .cs: UTF-8 with BOM + CRLF / ชื่อคลาส ตัวแปร [Header] Debug.Log ข้อความในเกม เป็นอังกฤษ / คอมเมนต์อธิบายเป็นไทย
- เขียนโค้ดเต็มไฟล์ / แก้ไฟล์ด้วย python read-modify-write บนเครื่องผู้ใช้ แล้วเทียบ md5 / บอกรายชื่อไฟล์ที่แก้ทุกครั้ง (ผู้ใช้ reload ใน Visual Studio)
- **สคริปต์ชั่วคราวเขียนที่ `$HOME/work/` เท่านั้น** ห้ามวางในโฟลเดอร์โปรเจกต์
- ไม่แก้ฉาก (`SampleScene.unity`) ด้วยโค้ด / แก้ไฟล์ asset ด้วยข้อความได้เฉพาะช่องที่ระบุในแผน (ราคา) ตอน Unity ไม่ได้กด Play
- **ห้ามรัน** Build Inventory Window Layout / Build Stats HUD / Build Hotbar HUD / Build Day Summary Layout / Reset Cooking Tuning / **Build Forest Test Area** (ทาสีทับ) — ใช้เครื่องมือใหม่แทน
- ห้ามคลิกขวาหัวคอมโพเนนต์แล้วเลือก **Reset**
- ข้อมูลวัตถุดิบ: อ่านชีตก่อนเขียน Task 7 ห้ามคำนวณทับค่าที่ผู้ใช้จูน / งานนี้ไม่แก้ชีต
- โค้ดยังไม่ได้คอมไพล์ฝั่ง Claude จนกว่าผู้ใช้เปิด Unity / ห้ามเตือนผู้ใช้ให้ commit
- อธิบายขั้นทดสอบแบบละเอียด ไม่ใช้คำย่อ

## Review Focus

1. **ร้านขึ้นเลเวลซ้ำ 2 ครั้ง** (คืนนั้นขึ้น แล้วเช้าขึ้นอีก) → ตอนเช้าต้องไม่นับวันก่อสร้างต่อ / ทดสอบ 4C ข้อ 2 ดูเลเวลหลังเช้า
2. **ปิดเกมระหว่างหน้าต่างร้าน (ยังไม่เซฟ)** → โหลดเซฟเช้าวันเดิม งานก่อสร้างยังค้าง 1 วัน คืนถัดไปขึ้นใหม่ ไม่หาย
3. **ลูกค้าเสิร์ฟตอนร้าน Lv 2 ไม่นับ Fine-dining** แต่ตัวนับจานที่เสิร์ฟยังนับ → ทดสอบ 4B ข้อ 2
4. **เครื่องมือของป่ากดซ้ำ** = ไม่เพิ่มรายการซ้ำ ไม่ทับน้ำหนักที่ผู้ใช้แก้ ไม่ทาสี tile → ทดสอบ 4D ข้อ 3
5. **สลบตอนตี 3 คืนที่ก่อสร้างเสร็จ** → หน้าต่างร้านขึ้นเหมือนนอน → ทดสอบ 4C ข้อ 5

> **Ruling (Claude):** ไม่มีเทสต์อัตโนมัติ → ตรวจด้วย (1) คอมไพล์ผ่าน (2) เมนู Debug (3) ขั้นเล่นทดสอบที่ผู้ใช้ทำได้ประมาณ 10–15 นาทีต่อขั้น

---

## ขั้น 4A — ราคาอัปเกรด (Task 1) → ผู้ใช้ทดสอบ

### Task 1: ราคาในไฟล์ asset + ค่าตั้งต้นในเครื่องมือ Build

**Files:** Modify `Assets/Construction/shop_upgrade_2.asset`, `shop_upgrade_3.asset`, `shop_upgrade_4.asset` (บรรทัด `money:`), `Assets/Shops/BagShop.asset` (บรรทัด `priceOverride:` 2 แถว), `Assets/Scripts/Editor/EconomySetupBuilder.cs` (ค่า 20000 / 75000 / 150000 ใน CreateUpgrade), `Assets/Scripts/Editor/ShopSetupBuilder.cs` (priceOverride 2500 / 20000)

- [x] **Step 1:** ผู้ใช้หยุด Play + เซฟฉาก (Ctrl+S) ก่อน แล้ว Claude แก้เฉพาะตัวเลข: 60000 / 180000 / 500000 และ 5000 / 50000 (ไฟล์ asset แก้ในที่เดิม ไม่สร้างไฟล์ใหม่)
- [x] **Step 2:** บอกรายชื่อไฟล์ → ผู้ใช้กลับ Unity (Unity โหลด asset ใหม่เอง)
  Expected: Console ไม่มี error

### ผู้ใช้ทดสอบขั้น 4A
- [x] **ทดสอบ 1 — ไฟล์:** หน้าต่าง Project → `Assets/Construction/shop_upgrade_2` → Inspector ช่อง Money = 60000 (ไฟล์ 3 = 180000, 4 = 500000) / `Assets/Shops/BagShop` → Entries สองแถว Price Override = 5000 และ 50000
- [x] **ทดสอบ 2 — ในเกม:** กด Play → ร้านกระเป๋า (เปิด 09:00–17:00) ดูราคา / เคาน์เตอร์ช่าง (09:00–16:00) ดูราคาอัปเกรดขั้นถัดไป
  Expected: ราคาตรงกับใหม่ / เงินไม่พอ = ข้อความ `Need ... more.` ตามส่วนต่างใหม่

---

## ขั้น 4B — Fine-dining นับจากร้าน Lv 3 (Task 2–4) → ผู้ใช้ทดสอบ

### Task 2: CookingSettings — เลเวลเริ่มนับ

**Files:** Modify `Assets/Scripts/Cooking/CookingSettings.cs`

**Interfaces:**
- Produces: ในหัวข้อ Fine Dining Mastery: `[Min(1)] public int masteryCountStartShopLevel = DefaultMasteryCountStartShopLevel;` (+ Tooltip) / `public const int DefaultMasteryCountStartShopLevel = 3;` / `public static int MasteryCountStartShopLevelActive` (Active ไม่มี = ค่าตั้งต้น) แบบเดียวกับ `MasteryRequiredShopLevelActive`

- [x] **Step 1:** แก้ไฟล์ (ไฟล์ settings ที่ยังไม่มีช่อง = Unity ใส่ 3 ให้เอง)

### Task 3: MasteryTracker ตัวนับใหม่ + เซฟ

**Files:** Modify `Assets/Scripts/Cooking/MasteryTracker.cs`, `Assets/Scripts/Systems/Save/SaveData.cs`

**Interfaces:**
- Consumes: `CookingSettings.MasteryCountStartShopLevelActive`, `ShopProgress.Instance.Level`
- Produces:
  - `private readonly Dictionary<RecipeData, int> masteryCounts` / `public int GetMasteryCount(RecipeData recipe)` / `public static bool CountingStarted` (ร้าน ≥ เลเวลเริ่มนับ)
  - `HandleCustomerServed`: servedCounts +1 เสมอ / masteryCounts +1 เฉพาะเมื่อ `CountingStarted` / เกณฑ์ คิว และ `TryGetProgress` ใช้ masteryCounts
  - `MasteryProgress` เพิ่ม `bool countingStarted; int countStartShopLevel;` / `served` = ค่าจาก masteryCounts
  - `RebuildQueue` (ตอน Start และหลังโหลด) ตัดตัวที่ masteryCounts ยังไม่ครบออกจากคิว
  - SaveData (ต่อท้าย v9 คอมเมนต์ `[v2 งาน 4]`): `masteryCountRecipeIds` (List<string>), `masteryCounts` (List<int>) เก็บเฉพาะ > 0 / CaptureState + RestoreState แบบเดียวกับ servedCounts (รหัสไม่รู้จัก = ข้าม + เตือน)
  - Debug: `Print Mastery Status` แสดง `mastery x/y (served total z)` ต่อแถว + บรรทัด `Counting starts at Shop Lv 3 (now Lv n: started/not yet)` / `Add Servings To Debug Recipe` และ `Fill All Bases To Threshold` บวกทั้งสองตัวนับไม่สนเลเวล / `Clear Served Counts` ล้างทั้งสอง
  - FineDiningInventionPopup ยังได้ `served` = masteryCounts (บรรทัด `Inspired by ...`)

- [x] **Step 1:** แก้สองไฟล์ (SaveManager ไม่ต้องแก้: เรียก Capture/RestoreState อยู่แล้ว)

### Task 4: InventoryUI ซ่อนบรรทัดก่อน Lv 3

**Files:** Modify `Assets/Scripts/UI/InventoryUI.cs`

- [x] **Step 1:** บรรทัดสีทองทั้งกล่องตอนวางเมาส์และแถว `MasteryLine` แสดงเมื่อ `progress.invented || progress.countingStarted` (ปลดแล้วด้วยทางอื่นก่อน Lv 3 = ยังแสดง `Fine dining : ชื่อ`)
- [x] **Step 2:** บอกรายชื่อไฟล์ทั้งขั้น: `Cooking/CookingSettings.cs`, `Cooking/MasteryTracker.cs`, `Systems/Save/SaveData.cs`, `UI/InventoryUI.cs` → reload แล้วรอคอมไพล์
  Expected: Console ไม่มี error สีแดง

### ผู้ใช้ทดสอบขั้น 4B
ก่อนเริ่ม: กด F9 ลบเซฟ (ร้านกลับเป็น Lv 1) แล้วกด Play
- [x] **ทดสอบ 1 — ซ่อนก่อน Lv 3:** เปิดกระเป๋า (I) → แท็บ Dishes → วางเมาส์และคลิกผัดกะเพรา
  Expected: ไม่มีบรรทัดสีทอง ไม่มีแถวไอคอนเงาในแผงขวา
- [x] **ทดสอบ 2 — ร้าน Lv 1–2 ไม่นับ:** ใส่ผัดกะเพราในเมนู เปิดร้าน เสิร์ฟลูกค้า 2 คน → Player → คลิกขวาหัว Mastery Tracker → `Debug: Print Mastery Status`
  Expected: ผัดกะเพรา `mastery 0/200 (served total 2)` / บรรทัด `Counting starts at Shop Lv 3 (now Lv 1: not yet)`
- [x] **ทดสอบ 3 — Lv 3 เริ่มนับ:** ShopManager → คลิกขวาหัว Shop Progress → `Debug: Level +1` สองครั้ง (Lv 3) → เปิดร้าน เสิร์ฟผัดกะเพรา 2 คน → Print
  Expected: `mastery 2/200 (served total 4)` / กระเป๋าขึ้นบรรทัด `Fine dining Invention : 2/200`
- [x] **ทดสอบ 4 — Debug ไม่สนเลเวล:** F9 ลบเซฟ Play ใหม่ (Lv 1) → Mastery Tracker `Debug Recipe Id` = `pad kra pao`, `Debug Amount` = `200` → `Debug: Add Servings To Debug Recipe` → Print
  Expected: `mastery 200/200` + เข้าคิว / กระเป๋ายังไม่แสดงบรรทัด (ร้านยังไม่ถึง Lv 3)
- [x] **ทดสอบ 5 — เซฟ:** (ต่อจากทดสอบ 3) นอน → เช้า → หยุด Play → Play → Print
  Expected: ตัวเลขทั้งสองตัวนับเหมือนก่อนหยุด

---

## ขั้น 4C — หน้าต่างร้านขึ้นเลเวลคืนที่ก่อสร้างเสร็จ (Task 5–6) → ผู้ใช้ทดสอบ

### Task 5: หน้าต่างแบบข้อความทั่วไป

**Files:** Modify `Assets/Scripts/UI/FineDiningInventionPopup.cs`

**Interfaces:**
- Produces: `public static void ShowMessage(string title, string headline, string body, Sprite icon, Action closed)` — หน้าตาเดียวกับหน้า Fine-dining (พื้นมืด แผงกลาง หัวข้อทอง ไอคอน/สี่เหลี่ยมทอง ชื่อ ปุ่ม `Wonderful!` Input Delay กดใหม่) / `body` หลายบรรทัด (`\n`) ในพื้นที่ของบรรทัด Inspired (ขยายความสูง ข้อความยาว = ตัวเล็กลงอัตโนมัติ) / ไม่มีบรรทัดดาว / `Show(...)` เดิมทำงานเหมือนเดิม (ไม่เปลี่ยนหน้าตา Fine-dining)

- [x] **Step 1:** แก้ไฟล์

### Task 6: ConstructionManager เป็นหน้าจอในคิว

**Files:** Modify `Assets/Scripts/Systems/DayEndScreens.cs`, `Assets/Scripts/Construction/ConstructionManager.cs`

**Interfaces:**
- Consumes: `DayEndScreens`, `IDayEndScreen`, `ShopProgress.Instance.GetInfo(level).unlockText`, `CookingSettings.MasteryCountStartShopLevelActive`, `CookingSettings.MasteryRequiredShopLevelActive`, `FineDiningInventionPopup.ShowMessage`
- Produces:
  - DayEndScreens: `public const int OrderShopUpgrade = 150;` (คอมเมนต์ลำดับ: ความชำนาญ 100 → ร้านขึ้นเลเวล 150 → Fine-dining 200)
  - ConstructionManager implements `IDayEndScreen` (Register ใน OnEnable / Unregister ใน OnDisable) / `Order => DayEndScreens.OrderShopUpgrade`
  - `PrepareTonight(reason)`: ถ้า `IsBuilding && !StartsTomorrow && DaysLeft <= 1` → เสร็จคืนนี้ (Current = null, DaysLeft 0, ApplyEffect แบบไม่โพสต์แจ้งเตือนเล็กสำหรับ ShopLevelUp + Log) → ShopLevelUp คืน true (เก็บเลเวลใหม่ไว้แสดง) / ชนิดอื่น = แจ้งเตือนเล็กแบบเดิม คืน false
  - `Show(done)` = `ShowMessage(levelUpTitle, string.Format(levelUpHeadlineFormat, level), body, null, done)` / body = unlockText (ว่าง = ข้าม) + บรรทัด `masteryStartText` ถ้าเลเวล == เลเวลเริ่มนับ + บรรทัด `masteryUnlockText` ถ้าเลเวล == เลเวลปลด
  - Inspector `[Header("Level Up Screen (v2 task 4)")]`: `levelUpTitle = "Shop Upgraded!"`, `levelUpHeadlineFormat = "Level {0}"`, `masteryStartText = "Regulars' favorite dishes now inspire Fine dining inventions."`, `masteryUnlockText = "You can now invent Fine dining dishes."`
  - `HandleDayStarted` ตอนเช้า: ไม่เปลี่ยน (งานที่เสร็จตอนกลางคืนแล้ว `IsBuilding` = false ไม่นับซ้ำ / ถ้าไม่ได้ผ่านคืนนี้ = เสร็จตอนเช้าแบบเดิม)
  - `[ContextMenu("Debug: Preview Level Up Screen")]` = แสดงหน้าต่างด้วยเลเวลปัจจุบัน ไม่เปลี่ยนเลเวล

- [x] **Step 1:** แก้สองไฟล์
- [x] **Step 2:** บอกรายชื่อไฟล์ทั้งขั้น: `UI/FineDiningInventionPopup.cs`, `Systems/DayEndScreens.cs`, `Construction/ConstructionManager.cs` → reload แล้วรอคอมไพล์
  Expected: Console ไม่มี error สีแดง

### ผู้ใช้ทดสอบขั้น 4C
ก่อนเริ่ม: F9 ลบเซฟ → Play (Lv 1) / เงิน: Player → PlayerWallet → `Debug: Money +100,000` ตามต้องการ / หลอดชื่อเสียง: Shop Progress → `Debug: Fill Reputation Bar`
- [x] **ทดสอบ 1 — หน้าตา:** คลิกวัตถุที่มี ConstructionManager ใน Hierarchy → คลิกขวาหัวคอมโพเนนต์ → `Debug: Preview Level Up Screen`
  Expected: หน้าต่างกลางจอ หัวข้อ `Shop Upgraded!` / `Level 1` / ปุ่ม `Wonderful!` ปิดได้ด้วยปุ่มหรือ E
- [x] **ทดสอบ 2 — Lv 2 คืนที่เสร็จ:** เติมเงิน + หลอดชื่อเสียง → จ้างช่างอัปเกรดร้าน (60,000 สร้าง 1 วัน) → นอนคืนแรก (คืนนี้ช่างยังไม่เริ่ม ต้องไม่มีหน้าต่าง) → เช้า (แจ้งเตือนช่างเริ่มงาน) → นอนคืนที่สอง
  Expected: ก่อนหน้าสรุปวัน ขึ้น `Shop Upgraded!` / `Level 2` / `+1 menu slot` → ปิด → หน้าสรุปวัน → เช้า **ไม่มีแจ้งเตือนเล็ก** `Your shop is now level 2!` / Shop Progress → `Debug: Print Progress` = Lv 2 (ไม่ใช่ 3)
- [x] **ทดสอบ 3 — Lv 3 บอกเริ่มนับ:** ทำแบบเดิมจนเสร็จ Lv 3 (180,000 สร้าง 2 วัน = หน้าต่างขึ้นคืนที่ 3 หลังจ้าง)
  Expected: บรรทัด unlockText ของ Lv 3 + `Regulars' favorite dishes now inspire Fine dining inventions.` / เช้าเปิดกระเป๋า ผัดกะเพรามีบรรทัด `Fine dining Invention : 0/200`
- [x] **ทดสอบ 4 — Lv 4 + Fine-dining คืนเดียวกัน:** ก่อนจ้าง Lv 4: Mastery Tracker `Debug: Add Servings To Debug Recipe` ผัดกะเพรา 200 → จ้าง Lv 4 (500,000 สร้าง 3 วัน) → นอนจนคืนที่เสร็จ
  Expected: `Shop Upgraded!` / `Level 4` / `You can now invent Fine dining dishes.` → ปิด → ต่อด้วย `Fine Dining Invention!` Duck Kra Pao with Truffle Egg → หน้าสรุปวัน
- [x] **ทดสอบ 5 — สลบคืนที่เสร็จ:** (ใช้งานก่อสร้างอันไหนก็ได้ที่จะเสร็จคืนนี้) กด F7 ค้างจนถึงตี 3 โดยไม่นอน
  Expected: หน้าต่างร้านขึ้นก่อนหน้าสรุปวันแบบสลบ
- [x] **ทดสอบ 6 — ปิดเกมระหว่างหน้าต่าง:** คืนที่จะเสร็จ นอน → หน้าต่างร้านขึ้น → หยุด Play (ไม่กดปิด) → Play ใหม่
  Expected: เช้าวันเดิม เลเวลเดิม งานก่อสร้างยังค้าง (เคาน์เตอร์ช่างบอกเหลือ 1 วัน) → นอนคืนนั้น หน้าต่างขึ้นใหม่

---

## ขั้น 4D — ของป่า v2 (Task 7–8) → ผู้ใช้ทดสอบ

### Task 7: เครื่องมือ Update Forage Zones (v2)

**Files:** Modify `Assets/Scripts/Editor/ForestAreaBuilder.cs` / Create `Assets/Scripts/Editor/ForageZoneSync.cs`

**Interfaces:**
- Produces:
  - ForestAreaBuilder: `ForageDefs` เพิ่ม 13 ชนิด (holy_basil, lemongrass, morning_glory, pomelo, berry, mulberry, shiitake, bamboo_shoot, fiddlehead, taro, chestnut, ginger, pandan) สีต่างกัน / `EnsurePrefabs` เปลี่ยนเป็น `internal static` (Build Forest Test Area ยังทำงานเหมือนเดิม)
  - ForageZoneSync: `[MenuItem("Tools/Second Serving/Update Forage Zones (v2)")]` → EnsurePrefabs → หาโซนในฉากตามชื่อ (`Zone_Field`, `Zone_Orchard`, `Zone_MushroomForest`) → เพิ่มรายการที่ยังไม่มี (หาตาม itemId ของ prefab ในรายการ ไม่ใช่ชื่อไฟล์ = Mushroom_Pickup นับเป็น mushroom) น้ำหนักตามหัวข้อการตัดสินใจ / ลบรายการ `seasonal_fruit` และรายการที่ prefab หาย / ไม่แตะน้ำหนักเดิม จำนวนงอก tile / แก้ผ่าน SerializedObject + Undo (Ctrl+Z ได้) + MarkSceneDirty / Log รายงานต่อโซน: เพิ่ม ลบ คงเดิม + จำนวนงอกปัจจุบัน / โซนหาไม่เจอ = เตือน ไม่สร้าง

- [x] **Step 1:** อ่านชีต Ingredients v2 อีกครั้ง ยืนยัน 19 ชนิด (Source = Forage, ไม่ใช่ truffle/morel) มี ItemData ครบ
- [x] **Step 2:** แก้/สร้างไฟล์ → บอกรายชื่อไฟล์: `Editor/ForestAreaBuilder.cs`, ใหม่ `Editor/ForageZoneSync.cs` → reload รอคอมไพล์
  Expected: Console ไม่มี error สีแดง

### Task 8 (ผู้ใช้): กดเครื่องมือ (ไม่ได้กด Play)
- [x] **Step 1:** เมนูบน Unity → `Tools` → `Second Serving` → `Update Forage Zones (v2)`
  Expected: Console รายงาน prefab ใหม่ 13 ชิ้น + Zone_Field เพิ่ม 3 / Zone_Orchard เพิ่ม 3 ลบ 1 / Zone_MushroomForest เพิ่ม 7
- [~] **Step 2:** (แนะนำ ปรับได้) จำนวนงอกให้พอกับของที่มากขึ้น: คลิกโซนใน Hierarchy (อยู่ใต้ ForageSpawner) แก้ใน Inspector — Zone_MushroomForest: Max Items 10 / Initial Items 6 / Max New Per Day 4 / Grow Chance 0.7 (เดิม 6/3/2/0.5) / Zone_Field กับ Zone_Orchard คงเดิม
- [x] **Step 3:** Ctrl+S

### ผู้ใช้ทดสอบขั้น 4D
- [x] **ทดสอบ 1 — prefab:** หน้าต่าง Project → `Assets/Prefabs/Forage` มี `Pickup_holy_basil` ฯลฯ ครบ 13 ชิ้นใหม่ / คลิกชิ้นหนึ่ง ช่อง Item Data ไม่ว่าง
- [x] **ทดสอบ 2 — ในเกม:** F9 ลบเซฟ → Play → เดินลงป่าทดลองใต้บ้าน (ทุ่ง สวนผลไม้ ป่าลึก) เก็บของ 2–3 วันในเกม (นอนให้งอกใหม่)
  Expected: เจอของใหม่ในโซนที่จัดไว้ / เก็บแล้วเข้ากระเป๋า แท็บวัตถุดิบ ชื่อถูก / ไม่เจอ seasonal fruit / ไข่ยังหายากเหมือนเดิม
- [x] **ทดสอบ 3 — กดซ้ำ:** หยุด Play → กด `Update Forage Zones (v2)` อีกครั้ง
  Expected: Console บอกไม่มีการเพิ่ม/ลบ (ทุกอย่างคงเดิม) / น้ำหนักที่แก้เองยังอยู่ / พื้นป่าไม่เปลี่ยน
- [x] **ถ้าอยากปรับ:** แก้ Weight ของแต่ละรายการใน Inspector ได้เลย

---

## ขั้น 4E — ปิดงาน (Task 9)

### Task 9: อัปเดตเอกสาร
**Files:** Modify `Docs/HANDOFF.md` (หัวข้อ 4 เครื่องมือใหม่ + ห้ามกด Build Forest Test Area ซ้ำ, 6 ราคา/ตัวนับ/หน้าต่างร้าน/ของป่า, 7 ไฟล์ที่แก้, 9 Roadmap งาน 4 ✅, 10 ขั้นถัดไป), `Docs/remaining-work.md` (ติ๊กราคาอัปเกรด โซนของป่า ร้านของชำ + เพิ่มเฟส 3: หน้าต่างเลเวลแบบ cozy / ย้ายพืชปลูกออกจากป่าไปแปลงปลูก / ของป่าตามฤดู), `Docs/recipes-v2-code-design.md` หัวข้อ 6–7, แผนนี้ (สถานะ)
- [x] **Step 1:** อัปเดต + บอกรายชื่อไฟล์ → ถัดไป: งานค้างเฟส 2 (2.7 หน้าสรุปวัน, Last call, ทดสอบที่ยังค้าง, เล่นทดสอบทั้งวงจร)

---

## Self-review (Claude)
- ผู้ใช้ 30 พ.ย.: ราคา → T1 · นับจาก Lv 3 + ซ่อนบรรทัด → T2–T4 · หน้าต่างทุกเลเวล คืนที่เสร็จ ขึ้นเลเวลคืนนั้น → T5–T6 · Lv 4 ปลดคืนเดียวกัน → ลำดับ 150 < 200 + PrepareTonight ตามลำดับ (T6 / ทดสอบ 4C ข้อ 4) · พืชปลูกคงไว้ + ของป่า 19 ชนิดไม่รวม truffle/morel → T7–T8
- สเปก 7 เดิม: ราคาอัปเกรด (ค่าใหม่แทน) · เงินเริ่มต้น 500 (มีแล้ว ไม่ต้องทำ) · ร้านของชำ ×2 (Sync Shop Catalogs ทำแล้ว 28 พ.ย. / buyMultiplier 2 อยู่แล้ว / นอกฤดู ×5 = เฟส 3) · โซนของป่า + กะเพรา → T7–T8
- ไม่แตะ: ชีต, CSV, ฉากด้วยโค้ด (เครื่องมือ T7 แก้ฉากผ่าน Editor ตอนผู้ใช้กด), เครื่องมือ Build UI, Build Forest Test Area, เลขเวอร์ชันเซฟ
- ขนาดงาน: 4A 15 นาที / 4B ครึ่งวัน / 4C ครึ่งวัน / 4D ครึ่งวัน / ผู้ใช้ทดสอบประมาณ 10–20 นาทีต่อขั้น (4C ใช้เวลานอนหลายคืน)
