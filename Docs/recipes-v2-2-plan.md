# Recipes v2 งาน 2: Stamina แบบ Stardew — แผนลงมือ

> **สถานะ 29 พ.ย.:** ✅ **งาน 2 จบ** ผู้ใช้ทดสอบผ่านทั้ง 2A และ 2B
> **เปลี่ยนจากแผนระหว่างทำ (ผู้ใช้):**
> - หลังทดสอบ 2A ขอเพิ่ม: วิ่งแล้วหยุดยืนนิ่ง = กลับเป็นเดิน (0.15 วิ / กด Shift ตอนยืน = ยังไม่ล้างจนเริ่มเดิน) / กล่องค่าฟื้นพลังตอนวางเมาส์บน Hotbar / วัตถุดิบในกระเป๋า: กล่องตอนวางเมาส์ + ส่วน `When eaten:` ในแผงรายละเอียด (ใหม่ `UI/RestoreText.cs`, `UI/FloatingTooltip.cs`)
> - หลังทดสอบ 2B: **เอาข้อความเหนื่อยตอน Stamina ถึง 0 ออก** (ลบช่อง Too Tired Message → Task 7 ข้อ 2 ไม่ต้องทำ) / **"ติดลบ" เปลี่ยนเป็น "แรงฮึดสุดท้าย"**: เหลือ 1 ใช้ 2 = เหลือ 0 ไม่สลบ / เหลือ 0 แล้วฝืนใช้ = สลบ (เพิ่ม `Debug: Set Stamina To 1`)

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Stamina ไม่ฟื้นเอง ฟื้นจากการกินกับการนอนเท่านั้น / วิ่งและอาวุธไม่ใช้ Stamina / เพดานเริ่มเกม Health 100 · Stamina 250 · Mana 200 / ค่าเครื่องมือตั้งใหม่ / Stamina เหลือ 0 ยังทำกิจกรรมได้ แต่ถ้าทำจน **ติดลบ = สลบ** จอค่อยๆ มืด ตื่นที่เดิม ได้ Stamina 10% ของเพดาน เวลาผ่านไป 2 ชั่วโมง

**Architecture:**
- แก้ 3 สคริปต์เดิม (`PlayerStats`, `PlayerController`, `PlayerActionController`) + สคริปต์ใหม่ 2 ไฟล์: `UI/ScreenFader.cs` (จอมืด/สว่าง สร้าง Canvas ของตัวเองตอนรัน ไม่แก้ฉาก ไม่แก้ Canvas เดิม) และ `Player/ExhaustionCollapse.cs` (ลำดับการสลบ)
- `PlayerStats` แค่บอกว่า "Stamina ติดลบแล้ว" ผ่าน event / `ExhaustionCollapse` เป็นคนจัดการทั้งหมด (จอมืด หยุดเวลา ข้ามเวลา เติม Stamina ตื่น)
- เตรียมจุดต่อสำหรับ NPC พาไปส่งในเฟส 3 ไว้ใน `ExhaustionCollapse` (ตอนนี้ไม่มี NPC = สลบคนเดียวเสมอ)
- **ค่าที่บันทึกในฉากทับค่าในโค้ด** → ต้องแก้ค่าใน Inspector ด้วย (Task 3, Task 7) ไม่งั้นเกมยังทำงานแบบเดิม
- ไม่แก้เซฟ (`SaveData.CurrentVersion` ยังเป็น 9)

**Tech Stack:** Unity 6.3 LTS, C#, uGUI, Input System

**Spec:** `Docs/recipes-v2-code-design.md` หัวข้อ 5 + `Docs/recipes-v2-design.md` หัวข้อ "Stamina แบบ Stardew" + คำตอบผู้ใช้ 29 พ.ย. (ด้านล่าง)

**ไม่ต้องใช้ข้อมูลสูตร:** งานนี้ไม่อ่านและไม่แก้ชีต `Ingredients v2` / `Recipes v2` ค่า Stamina ของอาหารที่ผู้ใช้จูนไว้ใช้ตามเดิมทั้งหมด

## การตัดสินใจ

**ผู้ใช้ (29 พ.ย.):**
- ตอนนี้ไม่เพิ่มอะไรที่ใช้ Stamina → **รอเครื่องมือจริงในเฟส 3** (ปลูกพืช ตกปลา ขุด) / ระหว่างนี้มีแค่จอบทดสอบ (TestHoe) ที่ใช้ Stamina / เก็บของป่าไม่ใช้ Stamina
- **Stamina เหลือ 0 = ยังไม่เกิดอะไร** ทำกิจกรรมได้เหมือนเดิม
- **ทำต่อจน Stamina ติดลบ = สลบ (คนเดียว):** ผู้เล่นล้มลง จอค่อยๆ มืด แล้วค่อยๆ สว่าง ผู้เล่นลุกขึ้น / ได้ Stamina **10% ของเพดาน** / เวลาในเกมผ่านไป **2 ชั่วโมง** (ถือเป็นการพักสั้นๆ + บทลงโทษที่บริหาร Stamina ไม่ดี)
- การสลบแบบนี้**ต่างจาก**สลบเพราะ Health หมด และสลบเพราะไม่นอนจนถึงตี 3
- **มี NPC อยู่แถวนั้น (เฟส 3 ตอนมี NPC):** NPC พาไปส่ง**คลินิก/สถานพยาบาล** / NPC ทั่วไปที่สุ่มตามแผนที่ = "ผู้ไม่ประสงค์ออกนาม" พามา / NPC ที่มีชื่อและเนื้อเรื่อง = บอกชื่อคนที่พามา / ได้ Stamina **30%** + เวลาผ่านไป **4 ชั่วโมง** / ถ้าสลบ**หลัง 18:00** = ตื่นที่คลินิกตอน**เช้าวันถัดไป**แทน
  - งาน 2 ทำแค่จุดต่อ + จดแบบนี้ไว้ในเอกสาร (ผู้ใช้เลือกทำตอนมี NPC)

**Claude (ผู้ใช้แก้ได้):**
- **นับว่า "ติดลบ" ยังไง:** ทุกการกระทำที่ใช้ Stamina ทำได้เสมอ (ไม่ปฏิเสธอีกแล้ว) / หักแล้วผลต่ำกว่า 0 = สลบ / เช่น เหลือ 1 ใช้จอบ (2) → -1 → สลบ / เหลือ 0 ใช้จอบ → -2 → สลบ / เหลือ 2 ใช้จอบ → 0 → ยังไม่สลบ
- หลอดบนจอไม่แสดงค่าติดลบ (ตัดที่ 0) เพราะสลบทันทีอยู่แล้ว
- **เตือนตอนถึง 0:** ข้อความครั้งเดียว `You're exhausted... one more push and you'll collapse.` (ใช้ช่อง `Too Tired Message` เดิม) เตือนใหม่ได้อีกหลังกินหรือนอนจนมากกว่า 0
- ข้อความตอนตื่น: `You collapsed from exhaustion. 2 hours have passed.` (ช่องใน Inspector `{0}` = จำนวนชั่วโมง)
- ตื่นที่จุดเดิม / Health Mana FEVER ไม่เปลี่ยน / ของในกระเป๋าไม่หาย / 10% ของเพดาน = ปัดลง (250 → 25 / ถ้ามีโบนัสเพดานก็คิดจากเพดานรวม)
- **เวลา 2 ชั่วโมงข้ามตี 3:** ใช้ `GameClock.AdvanceTo` ที่มีอยู่ ซึ่งหยุดที่ตี 3 แล้วเรียกการสลบตอนดึกตามปกติ (หน้าสรุปวัน → วันใหม่) → ไม่ทำลำดับตื่นของตัวเอง ล้างจอมืดทันทีให้หน้าสรุปวันแสดงได้
- **เวลา 2 ชั่วโมงข้าม 17:00:** เวลาเปลี่ยนช่วงตามปกติเหมือนกด F7 เร่งเวลา (ทดสอบใน Review Focus 5)
- ระหว่างจอมืด: หยุดนาฬิกา ห้ามเดิน ห้ามใช้ Hotbar ห้ามเปิดกระเป๋า / ระยะเวลา มืดลง 1.0 วินาที · ค้างมืด 1.0 วินาที · สว่าง 1.0 วินาที (ปรับได้)
- "ผู้เล่นล้มลง": ยังไม่มีสไปรต์/แอนิเมชัน → ตอนนี้ใช้การหมุนตัวสี่เหลี่ยมผู้เล่น 90° ระหว่างสลบ (ติ๊กปิดได้ `Tilt Player While Collapsed`) แล้วหมุนกลับตอนลุก / แอนิเมชันจริงเฟส 4
- `ScreenFader` ใช้ซ้ำได้ (เช่นฉากนอน ประตูเข้าออกในเฟส 3) / สร้าง Canvas ของตัวเองแบบ Screen Space Overlay ลำดับวาด 1000 (อยู่บนสุด) ตอนรัน
- ผู้เล่นต้องเพิ่มคอมโพเนนต์ `Exhaustion Collapse` บน Player เอง (Task 7) — ไม่ให้โค้ดเพิ่มเองแบบซ่อน / ถ้าไม่มี = Stamina ติดลบแล้ว PlayerStats เตือนใน Console และตั้ง Stamina เป็น 0 (ไม่ค้าง)
- ข้อความตอนใช้ Mana ไม่พอยังเหมือนเดิม (ปฏิเสธ + เตือน) เปลี่ยนแค่ Stamina
- ค่าเครื่องมือ 4 → **2 ต่อครั้ง** (Stardew ใช้ 2 จากเพดาน 270) ปรับจริงตอนทำเครื่องมือเฟส 3
- Skill ของอาวุธยังใช้ Mana 20 เหมือนเดิม
- ช่อง `staminaRegenPerSecond` และโค้ดฟื้นเอง **เก็บไว้** ตั้งเป็น 0 (เผื่อบ่อน้ำร้อนเฟส 3)
- ไม่ลบโค้ดหัก Stamina ตอนวิ่งและตอนใช้อาวุธ ตั้งค่าเป็น 0 แทน
- นอน / สลบตอนตี 3 ยังเติมเต็มทุกค่าเหมือนเดิม (บทลงโทษสลบตอนดึกแบบ Stardew = เฟส 3)
- สลบเพราะ Stamina ไม่เซฟเกม และไม่ส่งจดหมาย (จดหมาย PassOut ใช้กับสลบตอนตี 3 เท่านั้น) / ค่าปัจจุบันไม่ได้เซฟ โหลดเซฟ = เต็ม

## Global Constraints

- ไฟล์ .cs: UTF-8 with BOM + CRLF / ชื่อคลาส ตัวแปร [Header] Debug.Log ข้อความในเกม เป็นอังกฤษ / คอมเมนต์อธิบายเป็นไทย
- เขียนโค้ดเต็มไฟล์ / แก้ไฟล์ด้วย python read-modify-write บนเครื่องผู้ใช้ แล้วเทียบ md5 / บอกรายชื่อไฟล์ที่แก้ทุกครั้ง (ผู้ใช้ reload ใน Visual Studio)
- ไม่แก้ฉาก (`SampleScene.unity`) ด้วยโค้ด ผู้ใช้แก้ค่าใน Inspector เอง
- **ห้ามรัน** Build Inventory Window Layout / Build Stats HUD / Build Hotbar HUD / Build Day Summary Layout / Reset Cooking Tuning
- ห้ามคลิกขวาหัวคอมโพเนนต์แล้วเลือก **Reset** (ล้างค่าที่ผู้ใช้จูนไว้ เช่น `Run Stamina Interval`)
- โค้ดยังไม่ได้คอมไพล์ฝั่ง Claude จนกว่าผู้ใช้เปิด Unity
- ห้ามเตือนผู้ใช้ให้ commit

## Review Focus

1. **ค่าในฉากทับค่าในโค้ด** — ลืมแก้ใน Inspector = เหมือนเดิม → เมนู `Debug: Print Stamina Setup` พิมพ์ค่าจริงพร้อมเตือนค่าที่ไม่ใช่แบบ Stardew และเตือนถ้าไม่มีคอมโพเนนต์ Exhaustion Collapse (Task 1)
2. **สลบซ้อน** — ใช้จอบรัวๆ ตอนติดลบ หรือ Stamina ติดลบซ้ำระหว่างจอมืด → สลบครั้งเดียว (ระหว่างสลบไม่รับปุ่ม + มีตัวบอกว่ากำลังสลบอยู่)
3. **2 ชั่วโมงข้ามตี 3** — ต้องเข้าหน้าสรุปวันตามปกติ จอไม่ค้างมืดทับหน้าสรุปวัน ผู้เล่นขยับได้หลังวันใหม่ (Task 5)
4. **ระหว่างจอมืดมีระบบอื่นอยากหยุด/เดินนาฬิกา** — สลบต้องคืนสภาพนาฬิกาตามที่เป็นก่อนสลบ (ถ้าก่อนสลบหยุดอยู่ ก็หยุดต่อ) ไม่ทำให้นาฬิกาค้าง
5. **2 ชั่วโมงข้าม 17:00** — เวลาเปลี่ยนเป็นช่วงเย็น ร้านเปิดได้ตามปกติ ไม่มี error
6. **ป้องกัน (ค้าง F) และวิ่งที่ค่า 0** — ไม่ขึ้นข้อความเตือน ไม่สลบ ไม่ถูกบังคับกลับเป็นเดิน
7. **เพดานใหม่กับโบนัสถาวรในเซฟ** — ค่าสูงสุด = 250 + โบนัส / 10% คิดจากเพดานรวม

> **Ruling (Claude):** ไม่มีเทสต์อัตโนมัติ (ผู้ใช้ไม่ได้ตอบเรื่องเทสต์ 2 ครั้ง) → ตรวจด้วย (1) คอมไพล์ผ่าน (2) เมนู Debug (3) ขั้นเล่นทดสอบที่ผู้ใช้ทำได้ในประมาณ 10 นาทีต่อขั้น

---

## ขั้น 2A — ไม่ฟื้นเอง + เพดานใหม่ + วิ่งและอาวุธฟรี (Task 1–3) → ผู้ใช้ทดสอบ

### Task 1: PlayerStats (ส่วนที่ 1)

**Files:** Modify `Assets/Scripts/Player/PlayerStats.cs`

**Interfaces:**
- Produces:
  - ค่าตั้งต้นในโค้ด: `baseMaxStamina = 250`, `baseMaxMana = 200`, `staminaRegenPerSecond = 0f`
  - `[Header("Stamina Regen (Stardew style = 0)")]` + Tooltip: 0 = ฟื้นจากการกินและนอนเท่านั้น
  - คอมเมนต์หัวคลาส: Stamina ไม่ฟื้นเอง / ใช้กับเครื่องมือ (วิ่งและอาวุธไม่ใช้) / ติดลบ = สลบ (ขั้น 2B)
  - `[ContextMenu("Debug: Print Stamina Setup")]` พิมพ์: Max H/S/M, Stamina regen, ค่าวิ่ง, ค่าอาวุธ 3 ท่า, ค่าเครื่องมือ, มี Exhaustion Collapse ไหม / ค่าที่ไม่ใช่แบบ Stardew (regen > 0, วิ่ง > 0, อาวุธ > 0) และไม่มี Exhaustion Collapse (ตั้งแต่ขั้น 2B) = `Debug.LogWarning` แยกบรรทัด
  - `[ContextMenu("Debug: Set Stamina To 0")]` และ `[ContextMenu("Debug: Set Stamina To 4")]` (ตั้งค่าตรงๆ ใช้ทดสอบ ไม่ผ่านการสลบ)

- [ ] **Step 1:** แก้ค่าตั้งต้น Header Tooltip คอมเมนต์ (ตรรกะเดิมไม่เปลี่ยนในขั้นนี้)
- [ ] **Step 2:** เพิ่มเมนู Debug 2 ตัว (อ่านค่าคอมโพเนนต์อื่นผ่าน property ใน Task 2)

### Task 2: PlayerController + PlayerActionController

**Files:** Modify `Assets/Scripts/PlayerController.cs`, `Assets/Scripts/Player/PlayerActionController.cs`

**Interfaces:**
- Produces:
  - PlayerController: `runStaminaCost = 0f` + Tooltip "แบบ Stardew = 0 (วิ่งฟรี)" / `public float RunStaminaCost => runStaminaCost;`
  - PlayerActionController: `attackStaminaCost = 0f`, `heavyAttackStaminaCost = 0f`, `blockStaminaCost = 0f` (Header `Weapon Costs (Stardew style: no Stamina)`) / `toolStaminaCost = 2f` / property อ่านอย่างเดียว `AttackStaminaCost`, `HeavyAttackStaminaCost`, `BlockStaminaCost`, `ToolStaminaCost` / คอมเมนต์หัวคลาส: อาวุธไม่ใช้ Stamina, Skill ใช้ Mana, เครื่องมือใช้ Stamina

- [ ] **Step 1:** แก้สองไฟล์ (ไม่เปลี่ยนตรรกะการกดปุ่ม)
- [ ] **Step 2:** บอกรายชื่อไฟล์ที่แก้ 3 ไฟล์ → ผู้ใช้ reload ใน Visual Studio แล้วกลับ Unity รอคอมไพล์
  Expected: Console ไม่มี error สีแดง

### Task 3 (ผู้ใช้): แก้ค่าใน Inspector รอบ 1

> ทำตอน**ไม่ได้กด Play** (ค่าที่แก้ระหว่าง Play จะหายตอนหยุด)

- [ ] **Step 1:** หน้าต่าง Hierarchy (ปกติอยู่ซ้าย) → คลิกวัตถุ `Player` → ดูหน้าต่าง Inspector (ปกติอยู่ขวา)
- [ ] **Step 2:** คอมโพเนนต์ **Player Stats**:

  | ช่อง | ค่าเดิม | ค่าใหม่ |
  |---|---|---|
  | Base Max Stamina | 100 | 250 |
  | Base Max Mana | 50 | 200 |
  | Stamina Regen Per Second (หัวข้อ Stamina Regen) | 10 | 0 |

  (Base Max Health คงไว้ 100 / Stamina Regen Delay ไม่ต้องแก้ / ข้อความแก้ในขั้น 2B)
- [ ] **Step 3:** คอมโพเนนต์ **Player Controller** หัวข้อ Run: `Run Stamina Cost` 1 → **0** (`Run Stamina Interval` 0.05 ไม่ต้องแก้)
- [ ] **Step 4:** คอมโพเนนต์ **Player Action Controller**:

  | ช่อง | ค่าเดิม | ค่าใหม่ |
  |---|---|---|
  | Attack Stamina Cost | 5 | 0 |
  | Heavy Attack Stamina Cost | 15 | 0 |
  | Block Stamina Cost | 3 | 0 |
  | Tool Stamina Cost | 4 | 2 |

  (Skill Mana Cost คงไว้ 20)
- [ ] **Step 5:** กด Ctrl+S เซฟฉาก

### ผู้ใช้ทดสอบขั้น 2A

ก่อนเริ่ม: กด Play (โหลดเซฟเดิมได้ ไม่ต้องลบเซฟ)

- [ ] **ทดสอบ 1 — ค่าที่ตั้ง:** ระหว่าง Play คลิก `Player` ใน Hierarchy → คลิกขวาที่แถบหัวของคอมโพเนนต์ **Player Stats** → `Debug: Print Stamina Setup` → ดูหน้าต่าง Console
  Expected: Max 100 / 250 / 200, regen 0, วิ่ง 0, อาวุธ 0 / 0 / 0, เครื่องมือ 2 / ไม่มีบรรทัดเตือนสีเหลืองเรื่องค่า (บรรทัดเตือนเรื่องไม่มี Exhaustion Collapse ยังไม่ขึ้นในขั้นนี้)
- [ ] **ทดสอบ 2 — หลอดบนจอ:** หลอด Stamina แสดง `250/250` และ Mana `200/200` ตัวเลขอยู่ในกรอบ
- [ ] **ทดสอบ 3 — ไม่ฟื้นเอง:** คลิกขวาหัว Player Stats → `Debug: Spend 30 Stamina` → `220/250` → ยืนเฉย 10 วินาที แล้วเดินไปมาอีก 10 วินาที
  Expected: ยังเป็น `220/250` (เดิมเต็มภายในประมาณ 5 วินาที)
- [ ] **ทดสอบ 4 — กินแล้วฟื้น:** ลากของกินได้ (จานอาหารหรือผลไม้) ลงช่อง Hotbar → เลือกช่องนั้น → คลิกขวากิน
  Expected: แจ้งเตือน "Ate ... +.. ST" หลอด Stamina เพิ่มตามตัวเลข Stamina ในกล่องตอนวางเมาส์บนของชิ้นนั้น (ไม่เกิน 250)
- [ ] **ทดสอบ 5 — วิ่งฟรี:** กด Shift เปิดโหมดวิ่ง วิ่งรอบแผนที่ 20 วินาที
  Expected: Stamina ไม่ลด / ไม่ถูกบังคับกลับเป็นเดิน
- [ ] **ทดสอบ 6 — อาวุธฟรี:** ที่คอมโพเนนต์ **Hotbar** (บน Player) ช่อง `Debug Item Id` กรอก `testsword` → คลิกขวาหัว Hotbar → `Debug: Give Item By Id` → ลากดาบลง Hotbar เลือกช่องนั้น → คลิกซ้าย 10 ครั้ง / คลิกขวา 5 ครั้ง / ค้างปุ่ม F แล้วปล่อย 3 ครั้ง
  Expected: Stamina ไม่ลด / Console มี `PlayerAction: Attack with ...`, `Heavy attack with ...`, `Block started ...` ครบ / ไม่มีข้อความเหนื่อย
- [ ] **ทดสอบ 7 — เครื่องมือใช้ 2:** ทำแบบทดสอบ 6 ด้วย `testhoe` → คลิกซ้ายใช้จอบ 3 ครั้ง
  Expected: `250` → `248` → `246` → `244` / Console มี `Used tool TestHoe (no effect yet)`
- [ ] **ทดสอบ 8 — นอนแล้วเต็ม:** ไปนอน → หน้าสรุปวัน → วันใหม่
  Expected: 100/100, 250/250, 200/200 / FEVER คงค่าเดิม
- [ ] **ทดสอบ 9 — โหลดเซฟ:** หยุด Play แล้วกด Play ใหม่
  Expected: หลอดเต็ม 250/250 และ 200/200 / Console ไม่มี error

> ขั้นนี้ยังเป็นแบบเดิม: Stamina ไม่พอใช้จอบ = ขึ้นข้อความเหนื่อย ใช้ไม่ได้ (เปลี่ยนในขั้น 2B)

---

## ขั้น 2B — สลบเพราะ Stamina ติดลบ (Task 4–7) → ผู้ใช้ทดสอบ

### Task 4: PlayerStats (ส่วนที่ 2) — ติดลบแล้วแจ้ง

**Files:** Modify `Assets/Scripts/Player/PlayerStats.cs`

**Interfaces:**
- Produces:
  - `TrySpend(StatType.Stamina, amount)`: **ไม่ปฏิเสธอีกแล้ว** คืน true เสมอ (amount > 0) / หักแล้ว:
    - ผล = 0 → เตือน `tooTiredMessage` ครั้งเดียว (ธง `warnedExhausted` ล้างเมื่อ Stamina > 0 อีกครั้ง)
    - ผล < 0 → ตั้ง Stamina = 0 แล้วยิง `public event Action OnStaminaOverdrawn` (ไม่มีคนฟัง = `Debug.LogWarning` "no Exhaustion Collapse" + ไม่ค้าง)
  - ค่าตั้งต้น `tooTiredMessage = "You're exhausted... one more push and you'll collapse."`
  - `public void RestoreStaminaPercent(float percent)` ตั้ง Stamina = ปัดลง(เพดานรวม × percent) (ใช้ตอนตื่น)
  - Mana ยังทำงานแบบเดิม (ไม่พอ = ปฏิเสธ + เตือน)
  - `Debug: Spend 30 Stamina` เดิมผ่าน `TrySpend` → ใช้ทดสอบการสลบได้ด้วย

- [ ] **Step 1:** แก้ `TrySpend` เฉพาะกรณี Stamina + เพิ่ม event / เมธอด / ธงเตือน
- [ ] **Step 2:** `PlayerController.UpdateRunStamina` เดิมเรียก `SetRunMode(false)` เมื่อ TrySpend คืน false → ไม่เกิดอีกแล้ว (คืน true เสมอ) ไม่ต้องแก้ แต่เพิ่มคอมเมนต์

### Task 5: ScreenFader (ใหม่)

**Files:** Create `Assets/Scripts/UI/ScreenFader.cs`

**Interfaces:**
- Produces:
  - `public class ScreenFader : MonoBehaviour` / `public static ScreenFader Instance` (ไม่มีในฉาก = สร้าง GameObject `ScreenFader` เองตอนเรียกครั้งแรก + `DontDestroyOnLoad` ไม่ต้อง เพราะมีฉากเดียว)
  - สร้าง Canvas ลูกเอง (Screen Space Overlay, sortingOrder 1000) + Image สีดำเต็มจอ + CanvasGroup (alpha 0, ไม่บังเมาส์ตอนใส)
  - `Coroutine FadeOut(float seconds)` / `Coroutine FadeIn(float seconds)` / `void SetBlack(bool black)` (ทันที) / `bool IsBlack`
  - ใช้ `Time.unscaledDeltaTime` (ไม่ขึ้นกับการเร่งเวลา)

- [ ] **Step 1:** เขียนไฟล์ใหม่ (ไม่แก้ Canvas เดิม ไม่ต้องรัน Build ใดๆ)

### Task 6: ExhaustionCollapse (ใหม่)

**Files:** Create `Assets/Scripts/Player/ExhaustionCollapse.cs`

**Interfaces:**
- Consumes: `PlayerStats.OnStaminaOverdrawn` / `RestoreStaminaPercent`, `PlayerController.SetCanMove`, `GameClock.Instance` (`Pause`, `Resume`, `IsPaused`, `TotalMinutes`, `AdvanceTo`, `IsWaitingForDayEnd`), `ScreenFader`, `NotificationUI.Post`
- Produces:
  - `public class ExhaustionCollapse : MonoBehaviour` (`[RequireComponent(typeof(PlayerStats))]`)
  - `public static bool IsCollapsed` → ให้ `PlayerActionController` ไม่รับปุ่ม และ `InventoryUI` ไม่เปิด (แก้ 2 จุดนี้ด้วย: เพิ่มเงื่อนไข 1 บรรทัดต่อไฟล์)
  - Inspector:
    - `[Header("Alone")]` `aloneStaminaPercent = 0.10`, `aloneHoursPassed = 2`
    - `[Header("Fade")]` `fadeOutSeconds = 1`, `holdBlackSeconds = 1`, `fadeInSeconds = 1`
    - `[Header("Look")]` `tiltPlayerWhileCollapsed = true`
    - `[Header("Messages")]` `aloneWakeMessageFormat = "You collapsed from exhaustion. {0} hours have passed."`
    - `[Header("Rescued by NPC (Phase 3, not used yet)")]` `rescuedStaminaPercent = 0.30`, `rescuedHoursPassed = 4`, `rescuedNextMorningAfterHour = 18` (เก็บค่าไว้ ยังไม่มีผล)
  - ลำดับ (coroutine): ตั้ง IsCollapsed → ห้ามเดิน → จำสถานะนาฬิกาแล้ว Pause → หมุนตัว 90° → FadeOut → ค้างมืด → `AdvanceTo(TotalMinutes + ชั่วโมง × 60)` → ถ้า `IsWaitingForDayEnd` (ถึงตี 3) = `SetBlack(false)` คืนท่า ปลดล็อก จบ (ให้ DayEndManager ทำต่อ) / ไม่งั้น `RestoreStaminaPercent` → หมุนกลับ → คืนสถานะนาฬิกา → FadeIn → ข้อความตื่น → ปลด IsCollapsed + ให้เดิน
  - จุดต่อเฟส 3: `protected virtual string FindRescuer()` คืน null ตอนนี้ (null = สลบคนเดียว) + คอมเมนต์บอกกฎ NPC ทั้งหมด (คลินิก / ไม่ประสงค์ออกนาม vs มีชื่อ / 30% 4 ชั่วโมง / หลัง 18:00 = เช้าวันถัดไปที่คลินิก)
  - `[ContextMenu("Debug: Collapse Now")]`

- [ ] **Step 1:** เขียนไฟล์ใหม่
- [ ] **Step 2:** แก้ `PlayerActionController.cs` (ไม่รับปุ่มเมื่อ `ExhaustionCollapse.IsCollapsed`) และ `UI/InventoryUI.cs` (ไม่เปิดกระเป๋าเมื่อ IsCollapsed)
- [ ] **Step 3:** บอกรายชื่อไฟล์ที่แก้ทั้งขั้น: `Player/PlayerStats.cs`, `PlayerController.cs` (คอมเมนต์), `Player/PlayerActionController.cs`, `UI/InventoryUI.cs`, ใหม่ `UI/ScreenFader.cs`, ใหม่ `Player/ExhaustionCollapse.cs` → ผู้ใช้ reload แล้วรอคอมไพล์
  Expected: Console ไม่มี error สีแดง

### Task 7 (ผู้ใช้): Inspector รอบ 2

> ทำตอนไม่ได้กด Play

- [ ] **Step 1:** คลิก `Player` ใน Hierarchy → ปุ่ม **Add Component** ล่างสุดของ Inspector → พิมพ์ `Exhaustion Collapse` → คลิกเพื่อเพิ่ม (ค่าในช่องใช้ค่าตั้งต้นได้เลย)
- [ ] **Step 2:** คอมโพเนนต์ **Player Stats** หัวข้อ Messages ช่อง `Too Tired Message` แก้เป็น `You're exhausted... one more push and you'll collapse.`
- [ ] **Step 3:** Ctrl+S เซฟฉาก

### ผู้ใช้ทดสอบขั้น 2B

ก่อนเริ่ม: กด Play / ถือจอบ (`testhoe`) ไว้ในช่อง Hotbar ที่เลือก (ทำแบบทดสอบ 6 ของขั้น 2A)

- [ ] **ทดสอบ 1 — ตั้งค่า:** `Debug: Print Stamina Setup` Expected: ไม่มีบรรทัดเตือนสีเหลือง (แปลว่าเจอ Exhaustion Collapse แล้ว)
- [ ] **ทดสอบ 2 — ถึง 0 ยังทำได้:** คลิกขวาหัว Player Stats → `Debug: Set Stamina To 4` → ใช้จอบ 2 ครั้ง
  Expected: `4` → `2` → `0` และขึ้นข้อความ `You're exhausted... one more push and you'll collapse.` **ครั้งเดียว** / ยังเดิน วิ่ง ตีดาบได้ ไม่สลบ
- [ ] **ทดสอบ 3 — ติดลบแล้วสลบ:** ดูนาฬิกามุมจอ จดเวลาไว้ (เช่น 10:20) → ใช้จอบอีก 1 ครั้ง (Stamina 0 → -2)
  Expected: ตัวผู้เล่นเอียงลง → จอค่อยๆ มืดประมาณ 1 วินาที → มืดค้างประมาณ 1 วินาที → ค่อยๆ สว่าง ผู้เล่นตั้งตรง อยู่ที่จุดเดิม / นาฬิกา = เวลาที่จดไว้ + 2 ชั่วโมง (12:20) / Stamina `25/250` / Health Mana FEVER เท่าเดิม / ข้อความ `You collapsed from exhaustion. 2 hours have passed.` / ของในกระเป๋าครบ
- [ ] **ทดสอบ 4 — ระหว่างจอมืดทำอะไรไม่ได้:** ทำทดสอบ 3 ซ้ำ (`Debug: Set Stamina To 0` แล้วใช้จอบ) ระหว่างจอมืดกด WASD, คลิกซ้ายรัวๆ, กดปุ่มเปิดกระเป๋า
  Expected: ไม่เดิน ไม่ใช้จอบ ไม่เปิดกระเป๋า / สลบแค่ครั้งเดียว (Console มีข้อความเริ่มสลบบรรทัดเดียว) / นาฬิกาไม่เดินระหว่างจอมืด (เดินต่อหลังสว่าง)
- [ ] **ทดสอบ 5 — สลบข้าม 17:00:** กด F7 ค้างเร่งเวลาไปประมาณ 16:00 → `Debug: Set Stamina To 0` → ใช้จอบ
  Expected: ตื่นมาประมาณ 18:00 ช่วงเวลาเป็นเย็น / เปิดร้านได้ตามปกติ / Console ไม่มี error
- [ ] **ทดสอบ 6 — สลบข้ามตี 3:** เร่งเวลาไปประมาณ 02:00 (ไม่ไปนอน) → `Debug: Set Stamina To 0` → ใช้จอบ
  Expected: จอมืด แล้วเข้าหน้าสรุปวันแบบสลบตอนดึกตามปกติ (จอดำไม่ทับหน้าสรุปวัน) → วันใหม่ ทุกค่าเต็ม เดินได้ / ได้จดหมายสลบตอนเช้าเหมือนเดิม
- [ ] **ทดสอบ 7 — วิ่งและดาบที่ 0:** `Debug: Set Stamina To 0` → วิ่ง ตีดาบ ป้องกัน
  Expected: ไม่สลบ ไม่มีข้อความ (เพราะไม่ใช้ Stamina)
- [ ] **ทดสอบ 8 — ปุ่ม Debug:** คลิกขวาหัว **Exhaustion Collapse** → `Debug: Collapse Now`
  Expected: ลำดับเหมือนทดสอบ 3
- [ ] **ทดสอบ 9 — นอนแล้วโหลดเซฟ:** หลังสลบหนึ่งครั้ง ไปนอน → วันใหม่เต็ม 250 → หยุด Play แล้ว Play ใหม่ → เต็ม ไม่มี error

---

## ขั้น 2C — ปิดงาน (Task 8)

### Task 8: อัปเดตเอกสาร

**Files:** Modify `Docs/HANDOFF.md` (หัวข้อ 6 การตัดสินใจ Stamina + กฎสลบ, 7 สคริปต์ใหม่ 2 ไฟล์, 9 Roadmap, 10 ขั้นถัดไป), `Docs/remaining-work.md` (ติ๊ก Stamina + เพิ่มงานเฟส 3 "NPC พาไปส่งคลินิกตอนสลบเพราะ Stamina" + "คลินิก"), `Docs/recipes-v2-code-design.md` หัวข้อ 5, `Docs/recipes-v2-design.md` หัวข้อ Stamina, แผนนี้ (สถานะ)

- [ ] **Step 1:** อัปเดตเอกสาร + บอกรายชื่อไฟล์ที่แก้ทั้งหมด → ถัดไปเขียนแผนงาน 3 (Fine-dining Mastery)

---

## Self-review (Claude)
- ข้อกำหนดหัวข้อ 5: regen = 0 คงช่อง → T1 · เพดาน 100/250/200 → T1, T3 · วิ่งไม่หัก → T2, T3 · อาวุธไม่หัก → T2, T3 · ฟื้นจากกินและนอน → มีอยู่แล้ว (ทดสอบ 2A ข้อ 4, 8) · ค่าเครื่องมือ → T2 (2 ต่อครั้ง)
- คำตอบผู้ใช้ 29 พ.ย.: 0 ยังทำได้ → T4 · ติดลบ = สลบ จอมืด ตื่น 10% 2 ชั่วโมง → T4–T6 · ต่างจากสลบตอนดึก → แยกคลาส ไม่ใช้ OnPassedOut / ไม่ส่งจดหมาย ไม่เซฟ · NPC + คลินิก + 30% 4 ชั่วโมง + หลัง 18:00 = เฟส 3 → ค่าใน Inspector + จุดต่อ + เอกสาร (T6, T8)
- ไม่แตะเซฟ, เครื่องมือ Build UI, ข้อมูลชีต
- ขนาดงาน: 2A ครึ่งวัน / 2B 1 วัน / ผู้ใช้ทดสอบประมาณ 15 นาทีต่อขั้น
