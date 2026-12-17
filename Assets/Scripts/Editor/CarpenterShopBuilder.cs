using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// [โต๊ะหรู L3 14 ธ.ค.] ร้านขายโต๊ะของช่าง (เคาน์เตอร์ขายของข้างเคาน์เตอร์จ้างงานของช่าง ผู้ใช้เลือก)
// เมนู: Tools > Second Serving > Setup Carpenter Shop
// - สร้าง Assets/Shops/Carpenter.asset (มีแล้ว = ใช้ของเดิม ไม่ทับราคา/รายการที่ผู้ใช้แก้)
//   ขาย: Dining Table Set 3,000 (ตั้งแต่ต้น) / Fine Wood Table 15,000 (ร้าน Lv 2) / Linen Table 45,000 (Lv 3) / Golden Table 120,000 (Lv 4)
//   เปิด 09:00–16:00 เหมือนช่าง / ไม่รับซื้อของ (ขายคืนใช้กล่องขายตอนกลางคืน)
// - วางเคาน์เตอร์ CarpenterCounter (prefab ShopKeeperCounter เดิม) ทางขวาของ BuilderCounter (ฝั่งตรงข้ามของประตูบ้านช่าง) ลากย้ายเองได้
//   มีเคาน์เตอร์ที่ใช้ร้านนี้ในฉากแล้ว = ไม่วางซ้ำ
// - ต้องกด Create Luxury Tables ก่อน (ใช้ไฟล์โต๊ะหรู 3 ตัว)
// - Ctrl+Z ย้อนการวางเคาน์เตอร์ได้ / ไม่บันทึกฉากให้เอง (กด Ctrl+S เอง)
public static class CarpenterShopBuilder
{
    private const string MenuPath = "Tools/Second Serving/Setup Carpenter Shop";
    private const string DialogTitle = "Setup Carpenter Shop";
    private const string CatalogPath = "Assets/Shops/Carpenter.asset";
    private const string CounterPrefabPath = "Assets/Prefabs/ShopKeeperCounter.prefab";
    private const string FurnitureFolder = "Assets/Items/Furniture";
    private const string CounterName = "CarpenterCounter";

    // ระยะจากเคาน์เตอร์ช่าง (บ้านช่างกว้าง 7 ช่อง ประตูกลาง / ช่างอยู่ซ้ายของประตู 2.2 ช่อง → ร้านอยู่ขวา 2.2 ช่อง)
    private static readonly Vector3 OffsetFromBuilder = new Vector3(4.4f, 0f, 0f);

    private struct Def
    {
        public string asset;
        public int price;
        public int shopLevel;
    }

    private static readonly Def[] Defs =
    {
        new Def { asset = "DiningTable", price = 3000, shopLevel = 0 },
        new Def { asset = "FineWoodTable", price = 15000, shopLevel = 2 },
        new Def { asset = "LinenTable", price = 45000, shopLevel = 3 },
        new Def { asset = "GoldenTable", price = 120000, shopLevel = 4 },
    };

    [MenuItem(MenuPath)]
    private static void Run()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog(DialogTitle, "Stop Play mode first.", "OK");
            return;
        }

        // ต้องมีโต๊ะครบทุกตัวก่อน
        List<string> missing = new List<string>();
        foreach (Def def in Defs)
        {
            if (AssetDatabase.LoadAssetAtPath<FurnitureData>($"{FurnitureFolder}/{def.asset}.asset") == null)
            {
                missing.Add(def.asset);
            }
        }
        if (missing.Count > 0)
        {
            EditorUtility.DisplayDialog(DialogTitle, $"Missing furniture: {string.Join(", ", missing)}.\nRun Create Luxury Tables first.", "OK");
            return;
        }

        ShopKeeperCounter counterPrefab = AssetDatabase.LoadAssetAtPath<ShopKeeperCounter>(CounterPrefabPath);
        if (counterPrefab == null)
        {
            EditorUtility.DisplayDialog(DialogTitle, $"Can't find {CounterPrefabPath}. Run Build Shops first.", "OK");
            return;
        }

        if (!EditorUtility.DisplayDialog(DialogTitle,
                "Create the Carpenter shop (tables) and place its counter next to the builder?\n\n" +
                "Existing catalog / counter are kept. Save the scene (Ctrl+S) afterwards.", "Create", "Cancel"))
        {
            return;
        }

        List<string> report = new List<string>();
        ShopCatalog catalog = EnsureCatalog(report);
        PlaceCounter(counterPrefab, catalog, report);

        string summary = string.Join("\n", report);
        Debug.Log($"CarpenterShopBuilder:\n{summary}");
        EditorUtility.DisplayDialog(DialogTitle, summary, "OK");
    }

    // ไฟล์รายการร้าน (มีแล้ว = ไม่แตะ)
    private static ShopCatalog EnsureCatalog(List<string> report)
    {
        ShopCatalog catalog = AssetDatabase.LoadAssetAtPath<ShopCatalog>(CatalogPath);
        if (catalog != null)
        {
            report.Add($"{CatalogPath} already exists (kept as is).");
            return catalog;
        }

        catalog = ScriptableObject.CreateInstance<ShopCatalog>();
        catalog.shopName = "Carpenter";
        catalog.openHour = 9;
        catalog.closeHour = 16;
        catalog.buysFromPlayer = false;
        catalog.entries = new List<ShopEntry>();

        foreach (Def def in Defs)
        {
            FurnitureData data = AssetDatabase.LoadAssetAtPath<FurnitureData>($"{FurnitureFolder}/{def.asset}.asset");
            catalog.entries.Add(new ShopEntry
            {
                kind = ShopEntryKind.Item,
                item = data,
                priceOverride = def.price,
                requiredShopLevel = def.shopLevel
            });
        }

        AssetDatabase.CreateAsset(catalog, CatalogPath);
        AssetDatabase.SaveAssets();
        report.Add($"Created {CatalogPath} ({catalog.entries.Count} tables, open 09:00–16:00).");
        return catalog;
    }

    // วางเคาน์เตอร์ข้างช่าง (มีเคาน์เตอร์ที่ใช้ร้านนี้แล้ว = ไม่วางซ้ำ)
    private static void PlaceCounter(ShopKeeperCounter prefab, ShopCatalog catalog, List<string> report)
    {
        foreach (ShopKeeperCounter c in Object.FindObjectsByType<ShopKeeperCounter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (c.Catalog == catalog)
            {
                report.Add($"Counter '{c.name}' already uses this shop (kept).");
                return;
            }
        }

        BuilderCounter builder = Object.FindFirstObjectByType<BuilderCounter>(FindObjectsInactive.Include);
        if (builder == null)
        {
            report.Add("BuilderCounter not found: the carpenter counter was placed at (0, 0). Move it yourself.");
        }

        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject);
        Undo.RegisterCreatedObjectUndo(go, "Place Carpenter Counter");
        go.name = CounterName;
        go.transform.position = builder != null ? builder.transform.position + OffsetFromBuilder : Vector3.zero;

        SerializedObject so = new SerializedObject(go.GetComponent<ShopKeeperCounter>());
        so.FindProperty("catalog").objectReferenceValue = catalog;
        so.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(go.scene);
        report.Add($"Placed '{CounterName}' at {go.transform.position} (right of the builder). Move it if it overlaps something, then press Ctrl+S.");
    }
}
