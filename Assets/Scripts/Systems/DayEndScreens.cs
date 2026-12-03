using System;
using System.Collections.Generic;
using UnityEngine;

// [v2 งาน 3] หน้าจอที่ขึ้นหลังเข้านอน ก่อนหน้าสรุปวัน แบบ Stardew (ทั้งนอนและสลบตอนตี 3)
// ระบบอื่นลงทะเบียนตัวเองที่นี่ DayEndManager จะเล่นทีละอันตามลำดับ (Order น้อยขึ้นก่อน) แล้วค่อยเปิดหน้าสรุปวัน
// - OrderProficiency (เฟส 3) = หน้าเลือกสกิลความชำนาญ ขึ้นก่อน (ผู้ใช้)
// - OrderFineDining = หน้าค้นพบจาน Fine-dining (MasteryTracker)
public interface IDayEndScreen
{
    // ลำดับ (น้อย = ขึ้นก่อน)
    int Order { get; }

    // เตรียมของคืนนี้ คืน false = คืนนี้ไม่มีอะไรแสดง
    bool PrepareTonight(DayEndReason reason);

    // แสดงหน้าจอ แล้วเรียก done เมื่อผู้เล่นปิด (ต้องเรียกเสมอ)
    void Show(Action done);
}

public static class DayEndScreens
{
    public const int OrderProficiency = 100;   // เฟส 3 ยังไม่มี
    public const int OrderShopUpgrade = 150;   // [v2 งาน 4] ร้านขึ้นเลเวล (ConstructionManager) ก่อน Fine-dining → คืนที่ถึง Lv 4 ปลดสูตรแรกได้เลย
    public const int OrderFineDining = 200;

    private static readonly List<IDayEndScreen> screens = new List<IDayEndScreen>();

    public static void Register(IDayEndScreen screen)
    {
        if (screen != null && !screens.Contains(screen)) screens.Add(screen);
    }

    public static void Unregister(IDayEndScreen screen)
    {
        screens.Remove(screen);
    }

    // หน้าจอที่มีของจะแสดงคืนนี้ เรียงตามลำดับ (ลำดับเท่ากัน = ตามลำดับที่ลงทะเบียน)
    public static List<IDayEndScreen> CollectTonight(DayEndReason reason)
    {
        List<IDayEndScreen> sorted = new List<IDayEndScreen>();
        foreach (IDayEndScreen screen in screens)
        {
            if (screen != null && !(screen is UnityEngine.Object obj && obj == null)) sorted.Add(screen);
        }
        // เรียงแบบคงลำดับเดิมเมื่อ Order เท่ากัน
        List<KeyValuePair<int, IDayEndScreen>> indexed = new List<KeyValuePair<int, IDayEndScreen>>();
        for (int i = 0; i < sorted.Count; i++) indexed.Add(new KeyValuePair<int, IDayEndScreen>(i, sorted[i]));
        indexed.Sort((a, b) =>
        {
            int c = a.Value.Order.CompareTo(b.Value.Order);
            return c != 0 ? c : a.Key.CompareTo(b.Key);
        });

        List<IDayEndScreen> result = new List<IDayEndScreen>();
        foreach (KeyValuePair<int, IDayEndScreen> pair in indexed)
        {
            try
            {
                if (pair.Value.PrepareTonight(reason)) result.Add(pair.Value);
            }
            catch (Exception e)
            {
                Debug.LogError($"DayEndScreens: {pair.Value.GetType().Name}.PrepareTonight failed. Skipped. {e}");
            }
        }
        return result;
    }
}
