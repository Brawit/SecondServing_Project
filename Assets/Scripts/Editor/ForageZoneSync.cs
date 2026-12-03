using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// [v2 งาน 4] เมนู: Tools > Second Serving > Update Forage Zones (v2)
// ใส่ของป่า v2 เข้าโซนเดิมในป่าทดลอง กดซ้ำได้ (ผลเท่าเดิม):
// - สร้าง prefab ของป่าที่ยังไม่มี (ใช้ ForestAreaBuilder.EnsurePrefabs ตัวเดียวกัน prefab ที่มีแล้ว = kept)
// - แต่ละโซน: เพิ่มของที่ยังไม่มีในรายการ (หาตามรหัสไอเทมของ prefab ไม่ใช่ชื่อไฟล์) / ลบของที่เลิกใช้ (seasonal_fruit) และแถวที่ prefab หาย
// - ไม่แตะ: น้ำหนักของแถวเดิม จำนวนงอก ขนาดโซน ตำแหน่ง และไม่ทาสีแผนที่ (ต่างจาก Build Forest Test Area)
// - Ctrl+Z ย้อนได้ / ต้องกด Ctrl+S เซฟฉากเอง
// โซนที่หาไม่เจอ = เตือน ไม่สร้างใหม่
// + เมนู Tools > Second Serving > Organize Forage Prefabs By Type: ย้าย prefab ของป่าเข้าโฟลเดอร์ย่อย Wild / FruitTree / Crop / Animal
//   ตามประเภทไอเทม (ย้ายผ่าน Unity = ของในฉากที่ผูกไว้ไม่หลุด) กดซ้ำได้
public static class ForageZoneSync
{
    private struct ZoneAdd
    {
        public string zoneName;
        public string[] itemIds;
        public float[] weights;
    }

    // ของที่ใส่เพิ่มต่อโซน (Claude จัด ผู้ใช้แก้น้ำหนักใน Inspector ได้ภายหลัง)
    private static readonly ZoneAdd[] Adds =
    {
        new ZoneAdd
        {
            zoneName = "Zone_Field",
            itemIds = new[] { "holy_basil", "lemongrass", "morning_glory" },
            weights = new[] { 1f, 1f, 1f }
        },
        new ZoneAdd
        {
            zoneName = "Zone_Orchard",
            itemIds = new[] { "pomelo", "berry", "mulberry" },
            weights = new[] { 1f, 1f, 1f }
        },
        new ZoneAdd
        {
            zoneName = "Zone_MushroomForest",
            itemIds = new[] { "shiitake", "bamboo_shoot", "fiddlehead", "taro", "chestnut", "ginger", "pandan" },
            weights = new[] { 0.5f, 1f, 1f, 1f, 0.5f, 1f, 1f }
        },
    };

    // ของที่เลิกใช้ (ลบออกจากทุกโซน)
    private static readonly HashSet<string> RemovedItemIds = new HashSet<string> { "seasonal_fruit" };

    [MenuItem("Tools/Second Serving/Update Forage Zones (v2)")]
    public static void Run()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Update Forage Zones (v2): Stop Play mode first.");
            return;
        }

        List<string> report = new List<string>();
        Undo.SetCurrentGroupName("Update Forage Zones (v2)");
        int undoGroup = Undo.GetCurrentGroup();

        Dictionary<string, ForageItem> prefabs = ForestAreaBuilder.EnsurePrefabs(report);

        Dictionary<string, ForageSpawnZone> zones = new Dictionary<string, ForageSpawnZone>();
        foreach (ForageSpawnZone zone in Object.FindObjectsByType<ForageSpawnZone>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (zone != null && !zones.ContainsKey(zone.gameObject.name)) zones.Add(zone.gameObject.name, zone);
        }

        bool changedAny = false;
        foreach (ZoneAdd add in Adds)
        {
            if (!zones.TryGetValue(add.zoneName, out ForageSpawnZone zone))
            {
                report.Add($"WARNING: Zone '{add.zoneName}' not found in the scene. Skipped (not created).");
                continue;
            }
            changedAny |= UpdateZone(zone, add, prefabs, report);
        }

        // โซนอื่น (เช่น Zone_EggNest): ลบเฉพาะของที่เลิกใช้ ถ้ามี
        foreach (KeyValuePair<string, ForageSpawnZone> pair in zones)
        {
            bool listed = false;
            foreach (ZoneAdd add in Adds) if (add.zoneName == pair.Key) listed = true;
            if (listed) continue;
            changedAny |= UpdateZone(pair.Value, new ZoneAdd { zoneName = pair.Key, itemIds = new string[0], weights = new float[0] }, prefabs, report, quietIfUnchanged: true);
        }

        Undo.CollapseUndoOperations(undoGroup);
        if (changedAny) EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        report.Add(changedAny ? "Scene changed. Press Ctrl+S to save." : "Nothing to change (zones already up to date).");
        Debug.Log("Update Forage Zones (v2):\n- " + string.Join("\n- ", report));
    }

    [MenuItem("Tools/Second Serving/Organize Forage Prefabs By Type")]
    public static void Organize()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Organize Forage Prefabs By Type: Stop Play mode first.");
            return;
        }

        List<string> report = new List<string>();
        ForestAreaBuilder.OrganizeByType(report);
        AssetDatabase.SaveAssets();
        Debug.Log("Organize Forage Prefabs By Type:\n- " + string.Join("\n- ", report));
    }

    // คืน true ถ้าแก้โซนนี้
    private static bool UpdateZone(ForageSpawnZone zone, ZoneAdd add, Dictionary<string, ForageItem> prefabs, List<string> report, bool quietIfUnchanged = false)
    {
        SerializedObject so = new SerializedObject(zone);
        SerializedProperty entries = so.FindProperty("entries");
        if (entries == null)
        {
            report.Add($"WARNING: {zone.name} has no 'entries' list. Skipped.");
            return false;
        }

        List<string> removed = new List<string>();
        HashSet<string> present = new HashSet<string>();

        // 1) ลบแถวที่ prefab หาย / ของเลิกใช้ (ไล่จากท้าย)
        for (int i = entries.arraySize - 1; i >= 0; i--)
        {
            SerializedProperty prefabProp = entries.GetArrayElementAtIndex(i).FindPropertyRelative("prefab");
            ForageItem prefab = prefabProp != null ? prefabProp.objectReferenceValue as ForageItem : null;
            string id = prefab != null && prefab.ItemData != null ? prefab.ItemData.itemId : null;
            if (string.IsNullOrEmpty(id) || RemovedItemIds.Contains(id))
            {
                removed.Add(string.IsNullOrEmpty(id) ? "(missing prefab)" : id);
                entries.DeleteArrayElementAtIndex(i);
                continue;
            }
            present.Add(id);
        }

        // 2) เพิ่มของที่ยังไม่มี (ต่อท้าย ไม่แตะแถวเดิม)
        List<string> added = new List<string>();
        for (int i = 0; i < add.itemIds.Length; i++)
        {
            string id = add.itemIds[i];
            if (present.Contains(id)) continue;
            if (!prefabs.TryGetValue(id, out ForageItem prefab) || prefab == null)
            {
                report.Add($"WARNING: No prefab for '{id}'. Not added to {zone.name}.");
                continue;
            }
            int index = entries.arraySize;
            entries.InsertArrayElementAtIndex(index);
            SerializedProperty row = entries.GetArrayElementAtIndex(index);
            row.FindPropertyRelative("prefab").objectReferenceValue = prefab;
            row.FindPropertyRelative("weight").floatValue = i < add.weights.Length ? add.weights[i] : 1f;
            added.Add(id);
            present.Add(id);
        }

        bool changed = added.Count > 0 || removed.Count > 0;
        if (changed)
        {
            so.ApplyModifiedProperties(); // บันทึกลง Undo
        }

        if (changed || !quietIfUnchanged)
        {
            string counts = $"max {GetInt(so, "maxItems")}, initial {GetInt(so, "initialItems")}, new/day {GetInt(so, "maxNewPerDay")}, grow {GetFloat(so, "growChance"):0.##}";
            report.Add($"{zone.name}: added {added.Count}{(added.Count > 0 ? " (" + string.Join(", ", added) + ")" : "")}, " +
                       $"removed {removed.Count}{(removed.Count > 0 ? " (" + string.Join(", ", removed) + ")" : "")}, " +
                       $"{entries.arraySize} item type(s) now. Spawn: {counts}.");
        }
        return changed;
    }

    private static int GetInt(SerializedObject so, string name)
    {
        SerializedProperty p = so.FindProperty(name);
        return p != null ? p.intValue : 0;
    }

    private static float GetFloat(SerializedObject so, string name)
    {
        SerializedProperty p = so.FindProperty(name);
        return p != null ? p.floatValue : 0f;
    }
}
