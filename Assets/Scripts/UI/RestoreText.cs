using System.Text;
using UnityEngine;

// [v2] ตัวช่วยสร้างบรรทัด "ค่าที่ได้เมื่อกิน" ให้ทุกกล่อง/แผงรายละเอียดใช้แบบเดียวกัน
// ตัวเลขมาจาก DishPricing.EatValues = ตัวเลขเดียวกับตอนกินจริง
public static class RestoreText
{
    // [16 ธ.ค.] สีเข้ม อ่านบนพื้นกระดาษครีม (ธีม cozy) ได้
    public const string HealthColor = "#B8452F";
    public const string StaminaColor = "#5F8A2F";
    public const string ManaColor = "#386699";
    public const string FeverColor = "#B5532A";
    public const string DimColor = "#8A6A50";

    // ต่อบรรทัดค่าที่ได้ (แต่ละบรรทัดขึ้นต้นด้วย \n) คืน true ถ้ามีอย่างน้อย 1 บรรทัด
    public static bool AppendLines(StringBuilder sb, ItemData item, DishQuality? quality)
    {
        if (sb == null || item == null)
        {
            return false;
        }

        DishPricing.EatValues(item, quality, out int health, out int stamina, out int mana, out int fever);
        int before = sb.Length;
        if (health > 0) sb.Append($"\n<color={HealthColor}>Health +{health}</color>");
        if (stamina > 0) sb.Append($"\n<color={StaminaColor}>Stamina +{stamina}</color>");
        if (mana > 0) sb.Append($"\n<color={ManaColor}>Mana +{mana}</color>");
        if (fever > 0) sb.Append($"\n<color={FeverColor}>FEVER +{fever}</color>");
        return sb.Length > before;
    }

    // ต่อบรรทัดข้อความจาง (ขึ้นต้นด้วย \n)
    public static void AppendDim(StringBuilder sb, string text)
    {
        if (sb != null && !string.IsNullOrEmpty(text))
        {
            sb.Append($"\n<color={DimColor}>{text}</color>");
        }
    }

    // คุณภาพที่จะถูกกินจริง: ระบุมา = ใช้ตามนั้น / ไม่ระบุ = ต่ำสุดที่มีในกระเป๋า (เหมือน PlayerStats.TryEat)
    // ไม่ใช่จาน หรือไม่มีเลย = null (ค่าพื้นฐาน)
    public static DishQuality? QualityToEat(ItemData item, Inventory inventory, DishQuality? chosen)
    {
        if (item == null || !Inventory.TracksQuality(item))
        {
            return null;
        }

        if (chosen.HasValue)
        {
            return chosen;
        }

        if (inventory == null)
        {
            return null;
        }

        for (int q = 0; q < DishQualityUtil.Count; q++)
        {
            if (inventory.GetCount(item, (DishQuality)q) > 0)
            {
                return (DishQuality)q;
            }
        }

        return null;
    }
}
