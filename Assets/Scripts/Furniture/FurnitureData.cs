using UnityEngine;

// [เฟอร์นิเจอร์ F1] หน้าที่พิเศษของเฟอร์นิเจอร์ (ของตกแต่ง = ไม่มีหน้าที่)
// หมายเหตุ: เพิ่มค่าใหม่ต่อท้ายเท่านั้น ห้ามสลับลำดับ
public enum FurnitureRole
{
    Decor,        // ของตกแต่ง
    DiningTable,  // โต๊ะลูกค้า (มีที่นั่ง 2 ที่ที่ปลายทั้งสองข้าง)
    Stove,        // เตา (ทำอาหาร)
    ShopCounter,  // เคาน์เตอร์เปิดร้าน
    Bed,          // เตียง (นอน)
    MailDesk      // โต๊ะคอม (อ่านจดหมายเก่า)
}

// [เฟอร์นิเจอร์ F1] ข้อมูลเฟอร์นิเจอร์ 1 ชนิด = ไอเทมในกระเป๋า (แท็บ Furniture) + ขนาดบนพื้น + ภาพ
// สร้างโดยเมนู Tools > Second Serving > Setup Furniture (หรือ Assets > Create > Cozy > Furniture Data)
// ขนาดนับเป็นช่อง: กว้าง x ลึก (ลึก = จำนวนแถวบนพื้นที่วางทับ ไม่ใช่ความสูงของภาพ)
[CreateAssetMenu(fileName = "NewFurniture", menuName = "Cozy/Furniture Data")]
public class FurnitureData : ItemData
{
    [Header("Furniture")]
    [Tooltip("หน้าที่ของเฟอร์นิเจอร์ (Decor = ตกแต่งอย่างเดียว)")]
    public FurnitureRole role = FurnitureRole.Decor;

    [Tooltip("ขนาดบนพื้นเป็นช่อง (กว้าง x ลึก) ตอนยังไม่หมุน")]
    public Vector2Int size = Vector2Int.one;

    [Tooltip("กันทางเดิน (ไม่ติ๊ก = ของแบนบนพื้น เช่น พรม เดินทับได้ และวางของอื่นทับได้)")]
    public bool blocksMovement = true;

    [Tooltip("[แขวนผนัง 22 ธ.ค.] ของแขวนผนัง (หน้าต่าง ภาพ ชั้นวาง โคม) แขวนได้เฉพาะช่องหน้าผนัง ไม่กันทาง / ขนาด = กว้าง x สูงบนผนัง / ต้องไม่ติ๊ก Blocks Movement")]
    public bool hangsOnWall;

    [Tooltip("หมุนได้ (กด R ตอนถือ) ต้องมีภาพช่อง 1 ใน Rotation Sprites")]
    public bool rotatable;

    [Tooltip("ภาพตามทิศ [0] = ปกติ, [1] = หมุน 90 องศา (ใช้เป็นภาพตัวอย่างตอนวาง และภาพบนพื้นของของตกแต่ง) จุดหมุนกลางขอบล่าง")]
    public Sprite[] rotationSprites = new Sprite[1];

    [Tooltip("ภาพชิ้นส่วนของโต๊ะลูกค้า: [0] โต๊ะแนวนอน, [1] โต๊ะแนวตั้ง, [2] เก้าอี้หันหน้า, [3] เก้าอี้หันหลัง")]
    public Sprite[] partSprites = new Sprite[0];

    [Tooltip("จุดหมุนของวัตถุอยู่กลางพื้นที่ (ของที่ใช้งานได้ เช่น เตา โต๊ะ) / ไม่ติ๊ก = กลางขอบล่าง (ของตกแต่ง)")]
    public bool pivotAtCenter;

    [Tooltip("ต้นแบบสำหรับสร้างชิ้นใหม่ (เช่น ซื้อเพิ่มในอนาคต) เว้นว่าง = ใช้ได้เฉพาะชิ้นที่มีในฉาก")]
    public GameObject prefab;

    [Tooltip("ข้อความตอนเก็บของจำเป็นเข้ากระเป๋า (เว้นว่าง = ไม่แจ้ง)")]
    public string storedWarning = "";

    [Header("Dining Table Bonus")]
    [Tooltip("[โต๊ะหรู 14 ธ.ค.] ลูกค้าที่นั่งโต๊ะนี้จ่ายราคาจานเพิ่มกี่ % (0 = โต๊ะธรรมดา) / ทิปคิดจากราคาที่เพิ่มแล้ว / ใช้กับโต๊ะลูกค้าเท่านั้น")]
    [Range(0, 100)] public int priceBonusPercent;

    [Tooltip("[โต๊ะหรู 14 ธ.ค.] ลูกค้าที่นั่งโต๊ะนี้ให้ชื่อเสียงเพิ่มกี่ % (เศษสะสมไว้ ครบ 1 ค่อยเข้าหลอด)")]
    [Range(0, 100)] public int reputationBonusPercent;

    [Tooltip("[โต๊ะหรู 14 ธ.ค.] สีย้อมภาพตัวโต๊ะ (ภาพชั่วคราว ขาว = สีเดิม)")]
    public Color artTint = Color.white;

    // ของจำเป็น: เก็บได้ แต่ระบบนั้นใช้ไม่ได้จนกว่าจะวางคืน
    public bool IsEssential =>
        role == FurnitureRole.Stove || role == FurnitureRole.ShopCounter ||
        role == FurnitureRole.Bed || role == FurnitureRole.MailDesk;

    // [แขวนผนัง] อยู่ชั้นเดียวกันไหม (ชั้นเดียวกัน = วางทับกันไม่ได้): ของกันทาง / ของแบนบนพื้น / ของแขวนผนัง
    public bool SharesLayerWith(FurnitureData other)
    {
        return other != null && hangsOnWall == other.hangsOnWall && (hangsOnWall || blocksMovement == other.blocksMovement);
    }

    // ขนาดตามทิศ (หมุน = สลับกว้างกับลึก)
    public Vector2Int GetSize(int rotation)
    {
        return rotation % 2 == 1 ? new Vector2Int(size.y, size.x) : size;
    }

    // ภาพตามทิศ (ไม่มีภาพทิศนั้น = ใช้ภาพปกติ)
    public Sprite GetSprite(int rotation)
    {
        if (rotationSprites == null || rotationSprites.Length == 0)
        {
            return icon;
        }

        int index = Mathf.Clamp(rotation % 2, 0, rotationSprites.Length - 1);
        return rotationSprites[index] != null ? rotationSprites[index] : rotationSprites[0];
    }

    public Sprite GetPart(int index)
    {
        return partSprites != null && index >= 0 && index < partSprites.Length ? partSprites[index] : null;
    }

    // ช่องที่ต้องว่างและเดินถึงได้ (ที่นั่งของโต๊ะลูกค้า = ปลายทั้งสองข้าง) ตำแหน่งนับจากมุมซ้ายล่าง
    public void GetSeatCells(int rotation, System.Collections.Generic.List<Vector2Int> result)
    {
        result.Clear();
        if (role != FurnitureRole.DiningTable)
        {
            return;
        }

        Vector2Int s = GetSize(rotation);
        if (rotation % 2 == 0)
        {
            result.Add(new Vector2Int(0, 0));
            result.Add(new Vector2Int(s.x - 1, 0));
        }
        else
        {
            result.Add(new Vector2Int(0, 0));
            result.Add(new Vector2Int(0, s.y - 1));
        }
    }
}
