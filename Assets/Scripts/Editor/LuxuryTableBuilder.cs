using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// [โต๊ะหรู L2 14 ธ.ค.] สร้างไฟล์ข้อมูลโต๊ะหรู 3 ระดับ (คัดลอกจากโต๊ะลูกค้าเดิม DiningTable)
// เมนู: Tools > Second Serving > Create Luxury Tables
// - ระดับ 1 Fine Wood Table +5% / ระดับ 2 Linen Table +10% / ระดับ 3 Golden Table +15% (ทั้งราคาจานและชื่อเสียง เฉพาะลูกค้าที่นั่งโต๊ะนั้น)
// - ภาพใช้ภาพโต๊ะเดิม ย้อมสีต่างกัน (ภาพชั่วคราว ผู้ใช้วาดใหม่ใน Aseprite ได้) / ไอคอนในกระเป๋ายังเป็นภาพโต๊ะเดิม
// - ราคาขายคืน (กล่องขายตอนกลางคืน) = ครึ่งราคาซื้อ (ผู้ใช้ตกลง 14 ธ.ค.) ราคาซื้อตั้งในร้านของช่าง (งาน L3)
// - โต๊ะธรรมดา (DiningTable): ใส่ต้นแบบ prefab ให้ถ้ายังว่าง (ไว้สร้างโต๊ะตัวใหม่ที่ซื้อมา) + ราคาขายคืน 1,500 ถ้ายังเป็น 0
// - กดซ้ำได้: ไฟล์ที่มีอยู่แล้ว = ไม่ทับ (คงค่าที่ผู้ใช้แก้) / อัปเดต ItemDatabase ให้รู้จักโต๊ะใหม่ (ใช้ในเซฟ)
// - ไม่แก้ฉาก
public static class LuxuryTableBuilder
{
    private const string MenuPath = "Tools/Second Serving/Create Luxury Tables";
    private const string DialogTitle = "Create Luxury Tables";
    private const string DataFolder = "Assets/Items/Furniture";
    private const string SourcePath = "Assets/Items/Furniture/DiningTable.asset";
    private const string TablePrefabPath = "Assets/Prefabs/Table_2Seats.prefab";
    private const string ItemDatabasePath = "Assets/ItemDatabase.asset";

    // ราคาขายคืนของโต๊ะธรรมดา (ครึ่งราคาซื้อ 3,000)
    private const int NormalTableSellPrice = 1500;

    private struct Def
    {
        public string asset;
        public string id;
        public string title;
        public string description;
        public int bonusPercent;
        public int sellPrice;
        public Color tint;
    }

    private static readonly Def[] Defs =
    {
        new Def
        {
            asset = "FineWoodTable", id = "furn_table_fine_wood", title = "Fine Wood Table",
            description = "Polished hardwood that smells faintly of honey. Guests seated here pay 5% more and spread 5% more good word.",
            bonusPercent = 5, sellPrice = 7500, tint = new Color(0.78f, 0.55f, 0.36f, 1f)
        },
        new Def
        {
            asset = "LinenTable", id = "furn_table_linen", title = "Linen Table",
            description = "Crisp linen, a tiny vase, and very serious napkins. Guests seated here pay 10% more and spread 10% more good word.",
            bonusPercent = 10, sellPrice = 22500, tint = new Color(1f, 0.62f, 0.62f, 1f)
        },
        new Def
        {
            asset = "GoldenTable", id = "furn_table_golden", title = "Golden Table",
            description = "Gilded edges and chair cushions you could nap on. Guests seated here pay 15% more and spread 15% more good word.",
            bonusPercent = 15, sellPrice = 60000, tint = new Color(1f, 0.85f, 0.3f, 1f)
        },
    };

    [MenuItem(MenuPath)]
    private static void Run()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog(DialogTitle, "Stop Play mode first.", "OK");
            return;
        }

        FurnitureData source = AssetDatabase.LoadAssetAtPath<FurnitureData>(SourcePath);
        if (source == null)
        {
            EditorUtility.DisplayDialog(DialogTitle, $"Can't find {SourcePath}. Run Setup Furniture first.", "OK");
            return;
        }

        GameObject tablePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TablePrefabPath);
        if (tablePrefab == null)
        {
            EditorUtility.DisplayDialog(DialogTitle, $"Can't find {TablePrefabPath}.", "OK");
            return;
        }

        if (!EditorUtility.DisplayDialog(DialogTitle,
                "Create Fine Wood / Linen / Golden tables in Assets/Items/Furniture?\n\n" +
                "Existing files are kept. The scene is not changed.", "Create", "Cancel"))
        {
            return;
        }

        List<string> report = new List<string>();

        // โต๊ะธรรมดา: ใส่ prefab + ราคาขายคืน (เฉพาะช่องที่ยังว่าง)
        bool sourceChanged = false;
        if (source.prefab == null)
        {
            source.prefab = tablePrefab;
            sourceChanged = true;
            report.Add("Dining Table Set: prefab set.");
        }
        if (source.sellPrice <= 0)
        {
            source.sellPrice = NormalTableSellPrice;
            sourceChanged = true;
            report.Add($"Dining Table Set: sell price set to {NormalTableSellPrice}.");
        }
        if (sourceChanged)
        {
            EditorUtility.SetDirty(source);
        }

        // โต๊ะหรู 3 ระดับ
        foreach (Def def in Defs)
        {
            string path = $"{DataFolder}/{def.asset}.asset";
            if (AssetDatabase.LoadAssetAtPath<FurnitureData>(path) != null)
            {
                report.Add($"{def.title}: already exists, kept.");
                continue;
            }

            // คัดลอกทุกช่องจากโต๊ะเดิม (ขนาด ภาพ ชิ้นส่วน หมุนได้ ฯลฯ) แล้วเปลี่ยนเฉพาะที่ต่าง
            FurnitureData data = Object.Instantiate(source);
            data.name = def.asset;
            data.itemId = def.id;
            data.itemName = def.title;
            data.nameTh = "";
            data.description = def.description;
            data.sellPrice = def.sellPrice;
            data.priceBonusPercent = def.bonusPercent;
            data.reputationBonusPercent = def.bonusPercent;
            data.artTint = def.tint;
            data.prefab = tablePrefab;

            AssetDatabase.CreateAsset(data, path);
            report.Add($"{def.title}: created (+{def.bonusPercent}%, sell {def.sellPrice}).");
        }

        AssetDatabase.SaveAssets();

        // ItemDatabase ต้องรู้จักโต๊ะใหม่ ไม่งั้นโหลดเซฟกลับไม่ได้
        ItemDatabase database = AssetDatabase.LoadAssetAtPath<ItemDatabase>(ItemDatabasePath);
        if (database != null)
        {
            int count = database.RefreshFromProject();
            AssetDatabase.SaveAssets();
            report.Add($"ItemDatabase: {count} items.");
        }
        else
        {
            report.Add($"ItemDatabase not found at {ItemDatabasePath}. Press Find All Items on it yourself.");
        }

        string summary = string.Join("\n", report);
        Debug.Log($"LuxuryTableBuilder:\n{summary}");
        EditorUtility.DisplayDialog(DialogTitle, summary, "OK");
    }
}
