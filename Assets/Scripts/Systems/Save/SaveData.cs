using System;
using System.Collections.Generic;

// โครงข้อมูลที่เขียนลงไฟล์ save.json (ใช้กับ JsonUtility จึงต้องเป็น field แบบ public และติด [Serializable])
[Serializable]
public class SaveData
{
    // เวอร์ชันของรูปแบบไฟล์เซฟ เพิ่มเลขเมื่อเปลี่ยนโครงสร้าง จะได้แปลงเซฟเก่าได้
    // 1 = วัน กระเป๋า ของบนพื้น
    // 2 = เพิ่มไอเทมที่เคยเจอ สูตรที่รู้ และระดับกระเป๋า
    // 3 = เพิ่มช่อง Hotbar, FEVER และค่าสูงสุดที่เพิ่มถาวร
    // 4 = เพิ่มของที่สวมอยู่ (8 ช่อง)
    // 5 = เพิ่มเมนูประจำวันล่าสุด (ใช้เป็นค่าเริ่มต้นของวันถัดไป)
    // 6 = จานอาหารในกระเป๋าแยกจำนวนตามคุณภาพ (qualityOk / qualityGood / qualityPerfect ใน InventoryEntrySave)
    // 7 = เลเวลร้าน + ชื่อเสียง และจดหมาย (ได้แล้ว / วันที่ได้ / อ่านแล้ว / ของแนบที่รับแล้ว / รอส่ง)
    // 8 = เงิน, ชื่อเสียงรวมตลอดเกม, หลอดที่จ่ายไปอัปเกรดแล้ว, งานก่อสร้างที่ค้างอยู่
    // 9 = [Recipes v2] วัตถุดิบที่เลือกล่าสุดของสูตรที่มีช่องหมวด (จานแบบในกระเป๋าใช้รหัส <recipeId>__<itemId> ในรายการ inventory เดิม)
    //     + คุณภาพของช่อง Hotbar (hotbarQualities)
    //     + [v2 งาน 3] จำนวนจานที่ลูกค้าในร้านได้ต่อสูตร (servedCountRecipeIds / servedCounts) + คิว Fine-dining (pendingMasteryUnlocks)
    //       เพิ่มต่อท้ายใน v9 ไม่เพิ่มเลขเวอร์ชัน: เซฟที่ไม่มีรายการนี้ = ว่าง = นับ 0
    public const int CurrentVersion = 9;

    public int version = CurrentVersion;

    // วันที่จะเริ่มเล่นเมื่อโหลด (เซฟตอนจบวัน จึงเก็บเป็น "วันถัดไป")
    public int day = 1;

    // ของในกระเป๋าผู้เล่น
    public List<InventoryEntrySave> inventory = new List<InventoryEntrySave>();

    // ของป่าที่วางอยู่บนพื้นในแต่ละโซน
    public List<GroundItemSave> groundItems = new List<GroundItemSave>();

    // [v2] รหัสไอเทมที่เคยเจอแล้ว (ใช้แสดงแบบ Collectibles)
    public List<string> discoveredItems = new List<string>();

    // [v2] รหัสสูตรที่รู้แล้ว
    public List<string> knownRecipes = new List<string>();

    // [v2] ระดับกระเป๋า (1 = ระดับแรก)
    public int bagLevel = 1;

    // [v3] รหัสไอเทมใน Hotbar ทีละช่อง (10 ช่อง, ช่องว่าง = "")
    public List<string> hotbarItems = new List<string>();

    // [v3] FEVER เก็บข้ามวันได้ (ค่าปัจจุบันของ Health/Stamina/Mana ไม่ต้องเซฟ เพราะโหลด = เริ่มวันใหม่ เต็มเสมอ)
    public float fever = 0f;

    // [v3] ค่าสูงสุดที่เพิ่มถาวร เช่น จากอาหารบอส
    public int bonusMaxHealth = 0;
    public int bonusMaxStamina = 0;
    public int bonusMaxMana = 0;

    // [v4] รหัสไอเทมที่สวมอยู่ เรียงตาม EquipSlot: Shoes, Ring1, Ring2, Necklace, Head, Top, Bottom, Back (ช่องว่าง = "")
    // ของที่สวมอยู่ไม่อยู่ใน inventory (สวม = ย้ายออกจากกระเป๋า)
    public List<string> equippedItems = new List<string>();

    // [v5] เมนูที่ตั้งไว้ล่าสุด ทีละช่อง: รหัสสูตร (ช่องว่าง = "") และจำนวนจานที่ตั้งไว้
    public List<string> menuRecipes = new List<string>();
    public List<int> menuServings = new List<int>();

    // [v7] เลเวลร้านและชื่อเสียง (ShopProgress)
    public int shopLevel = 1;
    public int reputation = 0;

    // [v7] จดหมายที่ได้แล้ว ตามลำดับที่ได้ (ทุกรายการลำดับเดียวกัน)
    // รหัส: "chef:<recipeId>" = จดหมายสูตรจากเชฟ / "letter:<letterId>" = จดหมายทั่วไป (LetterData)
    // mailClaimed = บิตของแนบที่รับแล้ว (บิตที่ i = ชิ้นที่ i)
    public List<string> mailIds = new List<string>();
    public List<int> mailDays = new List<int>();
    public List<bool> mailRead = new List<bool>();
    public List<int> mailClaimed = new List<int>();

    // [v7] จดหมายทั่วไปที่รอส่งเช้าถัดไป (เช่น จดหมายตอนสลบ) / จดหมายเชฟที่ยังไม่มาไม่ต้องเซฟ (คำนวณใหม่ทุกเช้า)
    public List<string> mailPendingIds = new List<string>();

    // [v8] เงินในกระเป๋า (ก่อน v8 = เงินเริ่มต้นของ PlayerWallet)
    public int money = 500;

    // [v8] ชื่อเสียงรวมตลอดเกม / จ่ายหลอดของเลเวลนี้ไปอัปเกรดแล้ว (รอช่างสร้างเสร็จ)
    public int lifetimeReputation = 0;
    public bool reputationBarSpent = false;

    // [v8] งานก่อสร้างที่กำลังทำ ("" = ไม่มี) + วันที่เหลือ
    public string constructionId = "";
    public int constructionDaysLeft = 0;

    // [v8] จ้างแล้วแต่ช่างยังไม่เริ่ม (เริ่มเช้าถัดไป)
    public bool constructionStartsTomorrow = false;

    // [v9] วัตถุดิบที่เลือกล่าสุดของสูตรที่มีช่องหมวด: รหัสสูตร กับรหัสวัตถุดิบ ลำดับเดียวกัน (เซฟเก่า = ไม่มี)
    public List<string> lastChoiceRecipeIds = new List<string>();
    public List<string> lastChoiceItemIds = new List<string>();

    // [v9] คุณภาพของช่อง Hotbar ทีละช่อง ลำดับเดียวกับ hotbarItems (-1 = ไม่ระบุ / ไม่ใช่จาน) เซฟเก่า = ไม่มี → ไม่ระบุทุกช่อง
    public List<int> hotbarQualities = new List<int>();

    // [v9 งาน 3] จำนวนจานที่ลูกค้าในร้านได้ ต่อสูตร: รหัสสูตร กับจำนวน ลำดับเดียวกัน (เก็บเฉพาะที่ > 0)
    public List<string> servedCountRecipeIds = new List<string>();
    public List<int> servedCounts = new List<int>();

    // [v9 งาน 3] รหัสสูตร Fine-dining ที่ครบเกณฑ์แล้ว รอปลดคืนที่นอน ตามลำดับที่ครบ
    public List<string> pendingMasteryUnlocks = new List<string>();

    // [v9 งาน 4] จำนวนจานที่นับสำหรับ Fine-dining (นับเฉพาะตอนร้าน ≥ Lv เริ่มนับ) รหัสสูตรกับจำนวน ลำดับเดียวกัน (เก็บเฉพาะ > 0)
    // เซฟเก่าที่ไม่มีรายการ = นับ 0 (servedCounts ด้านบนยังเป็นจำนวนจานที่เสิร์ฟทั้งหมด)
    public List<string> masteryCountRecipeIds = new List<string>();
    public List<int> masteryCounts = new List<int>();

    // [v9 ผู้ใช้ 30 พ.ย.] เมนูนิยมของวันที่โหลด (สุ่มล่วงหน้าตอนเซฟคืนที่นอน) เซฟเก่า = 0 / ว่าง → สุ่มใหม่ตามเดิม
    public int popularDay;
    public List<string> popularRecipeIds = new List<string>();
    // เมนูนิยมของเมื่อวาน (ไว้กันซ้ำตอนสุ่มวันถัดไป)
    public List<string> popularYesterdayIds = new List<string>();

    // [v9 เฟอร์นิเจอร์ 11 ธ.ค.] เฟอร์นิเจอร์ทุกชิ้น ลำดับเดียวกันทุกรายการ (เพิ่มต่อท้ายใน v9: เซฟเก่าไม่มี = ใช้ตำแหน่งในฉาก)
    // รหัสชิ้น / รหัสไอเทม / ช่องมุมซ้ายล่าง / ทิศ (0, 1) / วางอยู่ (false = อยู่ในกระเป๋า)
    public List<string> furnitureIds = new List<string>();
    public List<string> furnitureItemIds = new List<string>();
    public List<int> furnitureX = new List<int>();
    public List<int> furnitureY = new List<int>();
    public List<int> furnitureRotations = new List<int>();
    public List<bool> furniturePlaced = new List<bool>();

    // [15 ธ.ค. ต่อท้าย v9] เสิร์ฟจานแทนแล้วลูกค้า Loved กี่ครั้ง (Achievement "ตามใจเจ้าของร้าน") เซฟเก่าไม่มี = 0
    public int chefsWhimLoved = 0;

    // [20 ธ.ค. ต่อท้าย v9 แผนขยายร้าน E6] ขั้นห้องนอน 1–3 (งานช่างขยายห้องนอน) เซฟเก่าไม่มี = 1
    public int bedroomLevel = 1;

    // [23 ธ.ค. ต่อท้าย v9 เฟส 2 ข้อ 5+6] ที่ดินใหม่: เซฟเก่าไม่มี (landSaved = false) = สุ่มผังใหม่
    public bool landSaved = false;
    // [26 ธ.ค. ต่อท้าย v9] ผังที่ดินรุ่นไหน (ไม่ตรงกับในฉาก = สุ่มของในที่ดินใหม่ ไม่ใช้ตำแหน่งเก่า) เซฟเก่าไม่มี = 0
    public int landLayoutVersion = 0;
    // สิ่งกีดขวางที่เหลือในที่ดิน ลำดับเดียวกันทุกรายการ: ชนิด / ช่อง / แบบภาพ / วันที่วาง / เหลือแต่ตอ
    public List<string> landObjectIds = new List<string>();
    public List<int> landObjectX = new List<int>();
    public List<int> landObjectY = new List<int>();
    public List<int> landObjectVariants = new List<int>();
    public List<int> landObjectDays = new List<int>();
    public List<bool> landObjectStumps = new List<bool>();
    // ช่องดินที่ขุดแล้ว
    public List<int> soilX = new List<int>();
    public List<int> soilY = new List<int>();
    // [26 ธ.ค. ต่อท้าย v9] วันที่ขุด (ดินว่างนานกลับเป็นหญ้า) เซฟเก่าไม่มี = นับจากวันที่โหลด
    public List<int> soilDays = new List<int>();
    // ต้นไม้ในป่า/ทุ่งที่ถูกตัด: รหัส / วันที่ตัด / เหลือแต่ตอ
    public List<string> wildClearedIds = new List<string>();
    public List<int> wildClearedDays = new List<int>();
    public List<bool> wildClearedStumps = new List<bool>();
}

// ของหนึ่งชนิดในกระเป๋า
[Serializable]
public class InventoryEntrySave
{
    public string itemId;
    public int amount;

    // [v6] จำนวนแยกตามคุณภาพ (เฉพาะจานอาหาร ผลรวม = amount) เซฟเก่าไม่มี = 0 ทั้งหมด → นับเป็น Good
    public int qualityOk;
    public int qualityGood;
    public int qualityPerfect;
}

// ของหนึ่งชิ้นบนพื้น: อยู่โซนไหน เป็นอะไร อยู่ช่อง Tile ไหน
[Serializable]
public class GroundItemSave
{
    public string zoneId;
    public string itemId;
    public int cellX;
    public int cellY;
}
