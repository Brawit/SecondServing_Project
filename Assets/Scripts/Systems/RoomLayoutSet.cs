using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// [แผนขยายร้าน E1 20 ธ.ค.] ผังห้อง 1 เลเวล: กรอบช่อง + tile ทั้ง 3 ชั้น (พื้น / ชั้นรายละเอียด / ผนัง) ของกรอบนั้น
// - เก็บสภาพ "ทั้งกรอบ" ของเลเวลนั้น (ไม่ใช่แค่ส่วนที่เพิ่ม) จึงสลับไปเลเวลไหนก็ได้ทั้งขึ้นและลง (ใช้กับเมนู Debug ลดเลเวลได้)
// - ช่องว่าง (null) = ไม่มี tile
[Serializable]
public class RoomLayout
{
    [Tooltip("กรอบช่องที่ผังนี้ทับ (มุมซ้ายล่าง + ขนาด)")]
    public BoundsInt bounds;

    [Tooltip("tile พื้น (Ground) เรียงแถวล่างขึ้นบน ซ้ายไปขวา")]
    public TileBase[] ground = new TileBase[0];

    [Tooltip("tile ชั้นรายละเอียด (World_Detail) เช่น ความมืดนอกห้อง")]
    public TileBase[] detail = new TileBase[0];

    [Tooltip("tile ผนัง (Obstables)")]
    public TileBase[] solid = new TileBase[0];

    public bool IsValid
    {
        get
        {
            int count = bounds.size.x * bounds.size.y;
            return count > 0 && ground != null && detail != null && solid != null &&
                   ground.Length == count && detail.Length == count && solid.Length == count;
        }
    }
}

// [แผนขยายร้าน E1 20 ธ.ค.] ผังห้องร้านทุกเลเวล + ห้องนอนทุกขั้น (สร้างโดย Tools > Second Serving > Setup Shop Expansion
// จาก Assets/Scripts/Editor/WorldMap/World_InteriorLevels.json) ShopExpansion ใช้ทาห้องตอนเล่น
// - ร้าน: index 0 = เลเวล 1 (16 x 11) / 1 = เลเวล 2 (19 x 12) / 2 = เลเวล 3 (22 x 13) / 3 = เลเวล 4 (25 x 14)
// - ห้องนอน: index 0 = ขั้น 1 (9 x 8) / 1 = ขั้น 2 (12 x 9) / 2 = ขั้น 3 (15 x 10)
[CreateAssetMenu(fileName = "ShopExpansionLayouts", menuName = "Cozy/Room Layout Set")]
public class RoomLayoutSet : ScriptableObject
{
    [Tooltip("ผังห้องร้าน index 0 = เลเวล 1")]
    public List<RoomLayout> shopLevels = new List<RoomLayout>();

    [Tooltip("ผังห้องนอน index 0 = ขั้น 1")]
    public List<RoomLayout> bedroomLevels = new List<RoomLayout>();

    public RoomLayout GetShop(int level)
    {
        int index = level - 1;
        return index >= 0 && index < shopLevels.Count ? shopLevels[index] : null;
    }

    public RoomLayout GetBedroom(int level)
    {
        int index = level - 1;
        return index >= 0 && index < bedroomLevels.Count ? bedroomLevels[index] : null;
    }
}
