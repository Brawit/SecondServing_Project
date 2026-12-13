using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

// [2.7] ทางที่ขายของได้
public enum SaleChannel
{
    Restaurant, // ลูกค้าในร้านอาหาร (ได้เงินไปแล้วตอนลูกค้าจ่าย)
    Store,      // ขายให้ร้านของชำ (ได้เงินไปแล้วตอนขาย)
    Box         // กล่องขายข้ามคืน (ได้เงินตอนสรุปวัน)
}

// [2.7] หัวข้อรายได้บนหน้าสรุปวัน แบบ Stardew (ลำดับใน enum = ลำดับที่แสดง / เพิ่มหัวข้อใหม่ให้ใส่ก่อน Other)
public enum SaleCategory
{
    Dishes,    // จานอาหาร
    Forage,    // ของป่า
    Garden,    // ปลูกในสวน / ต้นผลไม้
    Sea,       // ทะเล / ตกปลา
    Ranch,     // เลี้ยงสัตว์
    Hunt,      // ล่า / มอนสเตอร์
    Processed, // แปรรูป
    Import,    // ของนำเข้า
    Other      // อย่างอื่น (แหล่งเก่า Market / Artisan / Pantry และของที่ไม่ใช่วัตถุดิบ)
}

// [2.7] ของหนึ่งรายการที่ขายไปในวันนี้ (ของ + คุณภาพ + ราคา + ที่ขาย เดียวกัน = รวมเป็นรายการเดียว)
public struct SaleRecord
{
    public ItemData Item;
    public DishQuality Quality;   // ของที่ไม่ใช่จาน = Good เสมอ
    public int UnitPrice;         // ราคาต่อชิ้น (ร้านอาหาร = ราคาจาน ไม่รวมทิป)
    public int Amount;
    public SaleChannel Channel;

    public int Total => UnitPrice * Amount;

    // ได้เงินไปแล้วระหว่างวัน (ร้านอาหาร / ร้านของชำ) หรือได้ตอนสรุปวัน (กล่องขาย)
    public bool IsAlreadyReceived => Channel != SaleChannel.Box;
}

// [2.7] ตัวช่วยของรายการขายรายวัน (ใช้ร่วมกัน CustomerManager / SalesLedger / DayEndManager / DaySummaryUI)
public static class DaySales
{
    // หัวข้อทั้งหมดตามลำดับที่แสดง
    public static readonly SaleCategory[] OrderedCategories = (SaleCategory[])Enum.GetValues(typeof(SaleCategory));

    // เพิ่มรายการ (ซ้ำกับรายการเดิม = รวมจำนวน)
    public static void Add(List<SaleRecord> list, ItemData item, DishQuality quality, int unitPrice, int amount, SaleChannel channel)
    {
        if (list == null || item == null || amount <= 0)
        {
            return;
        }

        unitPrice = Mathf.Max(0, unitPrice);
        if (!Inventory.TracksQuality(item))
        {
            quality = DishQuality.Good;
        }

        for (int i = 0; i < list.Count; i++)
        {
            SaleRecord record = list[i];
            if (record.Item == item && record.Quality == quality && record.UnitPrice == unitPrice && record.Channel == channel)
            {
                record.Amount += amount;
                list[i] = record;
                return;
            }
        }

        list.Add(new SaleRecord
        {
            Item = item,
            Quality = quality,
            UnitPrice = unitPrice,
            Amount = amount,
            Channel = channel
        });
    }

    // ของชิ้นนี้อยู่หัวข้อไหน (จาน = Dishes / วัตถุดิบ = ตาม Source / อย่างอื่น = Other)
    public static SaleCategory CategoryOf(ItemData item)
    {
        if (item == null)
        {
            return SaleCategory.Other;
        }

        if (item.itemType == ItemType.Dish)
        {
            return SaleCategory.Dishes;
        }

        if (item.itemType != ItemType.Ingredient)
        {
            return SaleCategory.Other;
        }

        switch (item.source)
        {
            case ItemSource.Forage: return SaleCategory.Forage;
            case ItemSource.Garden: return SaleCategory.Garden;
            case ItemSource.Sea: return SaleCategory.Sea;
            case ItemSource.Ranch: return SaleCategory.Ranch;
            case ItemSource.Hunt: return SaleCategory.Hunt;
            case ItemSource.Processed: return SaleCategory.Processed;
            case ItemSource.Import: return SaleCategory.Import;
            default: return SaleCategory.Other;
        }
    }

    // ชื่อหัวข้อที่แสดงในเกม
    public static string CategoryLabel(SaleCategory category)
    {
        return category.ToString();
    }

    // ชื่อที่ขาย
    public static string ChannelLabel(SaleChannel channel)
    {
        return channel.ToString();
    }

    // ยอดรวมของหัวข้อนี้
    public static int TotalOf(IReadOnlyList<SaleRecord> list, SaleCategory category)
    {
        int total = 0;
        if (list == null) return total;

        foreach (SaleRecord record in list)
        {
            if (CategoryOf(record.Item) == category) total += record.Total;
        }
        return total;
    }

    // ยอดรวมที่ได้ไปแล้ว (alreadyReceived = true) หรือได้ตอนสรุป (false)
    public static int TotalReceived(IReadOnlyList<SaleRecord> list, bool alreadyReceived)
    {
        int total = 0;
        if (list == null) return total;

        foreach (SaleRecord record in list)
        {
            if (record.IsAlreadyReceived == alreadyReceived) total += record.Total;
        }
        return total;
    }

    // ยอดรวมของทางขายนี้
    public static int TotalOf(IReadOnlyList<SaleRecord> list, SaleChannel channel)
    {
        int total = 0;
        if (list == null) return total;

        foreach (SaleRecord record in list)
        {
            if (record.Channel == channel) total += record.Total;
        }
        return total;
    }

    // ชื่อในรายการ: จาน = ชื่อ (คุณภาพ) / อย่างอื่น = ชื่อเฉยๆ
    public static string DisplayName(SaleRecord record, bool coloredQuality)
    {
        string itemName = record.Item != null ? record.Item.itemName : "???";
        if (record.Item != null && Inventory.TracksQuality(record.Item))
        {
            string quality = coloredQuality ? DishQualityUtil.ColoredLabel(record.Quality) : DishQualityUtil.Label(record.Quality);
            return $"{itemName} ({quality})";
        }

        return itemName;
    }

    // ข้อความสรุปสำหรับ Console (แยกหัวข้อ + ทุกรายการ + ยอดตามทางขาย)
    public static string Describe(IReadOnlyList<SaleRecord> list, int tips)
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("DaySales: Sales today by category");

        int count = list != null ? list.Count : 0;
        foreach (SaleCategory category in OrderedCategories)
        {
            int categoryTotal = TotalOf(list, category);
            if (categoryTotal <= 0) continue;

            sb.AppendLine($"  {CategoryLabel(category)}: {categoryTotal:N0}");
            for (int i = 0; i < count; i++)
            {
                SaleRecord record = list[i];
                if (CategoryOf(record.Item) != category) continue;
                sb.AppendLine($"    - {DisplayName(record, false)} [{ChannelLabel(record.Channel)}] {record.UnitPrice:N0} x{record.Amount} = {record.Total:N0}");
            }
        }

        if (tips > 0)
        {
            sb.AppendLine($"  Tips: {tips:N0}");
        }

        int already = TotalReceived(list, true) + Mathf.Max(0, tips);
        int now = TotalReceived(list, false);
        sb.AppendLine($"  Restaurant {TotalOf(list, SaleChannel.Restaurant):N0} (+ tips {tips:N0}) / Store {TotalOf(list, SaleChannel.Store):N0} / Box {TotalOf(list, SaleChannel.Box):N0}");
        sb.Append($"  Total {already + now:N0} (already received {already:N0} / received now {now:N0})");
        return sb.ToString();
    }
}
