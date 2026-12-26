using System;
using System.Collections.Generic;
using UnityEngine;

// [เฟส 2 ข้อ 6] ของที่ได้ตอนเคลียร์สิ่งกีดขวาง
[Serializable]
public class ClearableDrop
{
    public ItemData item;
    [Min(0)] public int min = 1;
    [Min(0)] public int max = 1;
}

// [เฟส 2 ข้อ 6] ข้อมูลสิ่งกีดขวาง 1 ชนิด: ต้นไม้ หิน ตอไม้ ท่อนไม้ กิ่งไม้พายุ หญ้ารก ต้นอ่อน
// ใช้ได้ทั้งในที่ดินตัวเองและในป่า/ทุ่ง (คอมโพเนนต์ Clearable อ้างไฟล์นี้)
// สร้างให้จากเมนู Tools > Second Serving > Finish Phase 2 Setup (มีไฟล์แล้ว = ไม่ทับค่าที่ปรับไว้)
[CreateAssetMenu(fileName = "NewClearable", menuName = "Cozy/Clearable Data")]
public class ClearableData : ScriptableObject
{
    [Header("Save")]
    [Tooltip("รหัส ใช้ในไฟล์เซฟ ห้ามซ้ำและไม่ควรเปลี่ยน")]
    public string clearableId;

    [Header("Look")]
    [Tooltip("ภาพ (มีหลายภาพ = สุ่มแบบ)")]
    public Sprite[] sprites = new Sprite[0];

    [Header("Clearing")]
    [Tooltip("เครื่องมือที่ใช้เคลียร์")]
    public ToolKind tool = ToolKind.Axe;

    [Tooltip("ต้องตีกี่ครั้ง")]
    [Min(1)] public int hits = 1;

    public List<ClearableDrop> drops = new List<ClearableDrop>();

    [Header("Stump")]
    [Tooltip("โค่นแล้วเหลือตอ (ต้องฟันตอต่อถึงจะหมด)")]
    public bool leavesStump = false;
    public Sprite stumpSprite;
    [Min(1)] public int stumpHits = 3;
    public List<ClearableDrop> stumpDrops = new List<ClearableDrop>();

    [Header("Blocking")]
    [Tooltip("ขนาดตัวกันทางเดินที่โคน (ช่อง)")]
    public Vector2 blockerSize = new Vector2(0.6f, 0.5f);

    [Header("Growing")]
    [Tooltip("โตเป็นอะไร (ต้นอ่อน → ต้นไม้) มีหลายชนิด = สุ่ม / ว่าง = ไม่โต")]
    public ClearableData[] growsInto = new ClearableData[0];

    [Tooltip("ใช้กี่วันถึงโต")]
    [Min(1)] public int growDays = 10;

    [Header("Storm")]
    [Tooltip("คืนพายุ 1 ครั้งพัดมาตกในที่ดินกี่ชิ้น (0 = ไม่มากับพายุ)")]
    [Min(0)] public int stormAmount = 0;

    public Sprite GetSprite(int variant)
    {
        return sprites != null && sprites.Length > 0 ? sprites[Mathf.Abs(variant) % sprites.Length] : null;
    }
}
