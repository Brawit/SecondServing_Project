using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// ใส่ภาพไอคอนให้ไอเทมทุกชิ้นจากชื่อไฟล์
// เมนู: Tools > Second Serving > Assign Item Icons
// - ภาพอยู่ใน Assets/Sprites/Items/<โฟลเดอร์ย่อย>/<itemId>.png ขนาด 32 x 32 (ชื่อไฟล์ = รหัสไอเทม)
// - วาดทับไฟล์เดิมด้วย Aseprite (ชื่อเดิม) = ไอคอนในเกมเปลี่ยนเอง ไม่ต้องกดเมนูนี้ซ้ำ
// - ไอเทมที่ผู้ใช้ใส่ภาพของตัวเองจากโฟลเดอร์อื่น (เช่น เฟอร์นิเจอร์) = ไม่ทับ
// - ของป่าที่วางบนพื้น (prefab ที่มี ForageItem) ที่ยังเป็นภาพชั่วคราวสีเดียว = ใช้ภาพเดียวกับไอคอน
// - กดซ้ำได้ / แก้ไฟล์ไอเทมกับ prefab เท่านั้น ไม่แตะฉาก
public static class ItemIconBuilder
{
    private const string MenuPath = "Tools/Second Serving/Assign Item Icons";
    private const string DialogTitle = "Assign Item Icons";
    private const string IconFolder = "Assets/Sprites/Items";
    internal const string ToolIconFolder = IconFolder + "/Tools";
    internal const int IconPixelsPerUnit = 32;

    // ขนาดของป่าบนพื้น (1 = เต็มช่อง)
    private const float GroundScale = 0.85f;

    [MenuItem(MenuPath)]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog(DialogTitle, "Stop Play mode first. Nothing was changed.", "OK");
            return;
        }

        string message;
        try
        {
            message = Build();
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            message = $"Stopped by an error: {exception.Message}";
        }
        Debug.Log($"ItemIconBuilder:\n{message}");
        EditorUtility.DisplayDialog(DialogTitle, message, "OK");
    }

    private static string Build()
    {
        if (!AssetDatabase.IsValidFolder(IconFolder)) return $"{IconFolder} was not found. Nothing was changed.";

        string[] paths = AssetDatabase.FindAssets("t:Texture2D", new[] { IconFolder }).Select(AssetDatabase.GUIDToAssetPath).Distinct().ToArray();
        ImportIcons(paths);

        Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();
        foreach (string path in paths)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null) icons[Path.GetFileNameWithoutExtension(path)] = sprite;
        }

        int assigned = 0, same = 0, own = 0;
        List<string> missing = new List<string>();
        foreach (string guid in AssetDatabase.FindAssets("t:ItemData"))
        {
            ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(AssetDatabase.GUIDToAssetPath(guid));
            if (item == null) continue;

            if (string.IsNullOrEmpty(item.itemId) || !icons.TryGetValue(item.itemId, out Sprite icon))
            {
                if (item.icon == null) missing.Add(item.itemName);
                continue;
            }
            if (item.icon == icon)
            {
                same++;
                continue;
            }
            if (item.icon != null && !AssetDatabase.GetAssetPath(item.icon).StartsWith(IconFolder + "/"))
            {
                own++;
                continue;
            }

            item.icon = icon;
            EditorUtility.SetDirty(item);
            assigned++;
        }

        int ground = UpdateForagePrefabs();
        AssetDatabase.SaveAssets();

        string message = $"Icons found: {icons.Count}\nItems updated: {assigned}\nAlready set: {same}\nKept your own picture: {own}\nPickups on the ground updated: {ground}";
        if (missing.Count > 0) message += $"\nNo picture yet ({missing.Count}): {string.Join(", ", missing)}";
        return message;
    }

    // ตั้งค่านำเข้าแบบพิกเซลอาร์ต (เฉพาะไฟล์ที่ยังไม่ได้ตั้ง)
    private static void ImportIcons(string[] paths)
    {
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (string path in paths)
            {
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                if (importer.spriteImportMode == SpriteImportMode.Single && importer.filterMode == FilterMode.Point
                    && Mathf.Approximately(importer.spritePixelsPerUnit, IconPixelsPerUnit)) continue;

                WorldBlockoutBuilder.ApplyPixelSettings(importer, SpriteImportMode.Single, SpriteAlignment.Center, IconPixelsPerUnit);
                importer.SaveAndReimport();
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }
    }

    // ---------- ของป่าบนพื้น ----------

    private static int UpdateForagePrefabs()
    {
        int updated = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            ForageItem forage = asset != null ? asset.GetComponent<ForageItem>() : null;
            SpriteRenderer look = asset != null ? asset.GetComponent<SpriteRenderer>() : null;
            if (forage == null || look == null || forage.ItemData == null) continue;

            Sprite icon = forage.ItemData.icon;
            if (icon == null || look.sprite == icon) continue;

            // ภาพของผู้ใช้เอง (ไฟล์ภาพใน Sprites ที่ไม่ใช่ไอคอนชุดนี้) = ไม่ทับ
            string current = AssetDatabase.GetAssetPath(look.sprite);
            if (current.StartsWith("Assets/Sprites/") && !current.StartsWith(IconFolder + "/")) continue;

            GameObject prefab = PrefabUtility.LoadPrefabContents(path);
            try
            {
                SpriteRenderer sprite = prefab.GetComponent<SpriteRenderer>();
                sprite.sprite = icon;
                sprite.color = Color.white;
                sprite.drawMode = SpriteDrawMode.Simple;

                // ขยายภาพ แต่คงขนาดพื้นที่กด E เท่าเดิมในโลก
                float oldScale = Mathf.Abs(prefab.transform.localScale.x);
                if (oldScale > 0.0001f && !Mathf.Approximately(oldScale, GroundScale))
                {
                    float ratio = oldScale / GroundScale;
                    foreach (CircleCollider2D circle in prefab.GetComponents<CircleCollider2D>())
                    {
                        circle.radius *= ratio;
                        circle.offset *= ratio;
                    }
                    prefab.transform.localScale = new Vector3(GroundScale, GroundScale, 1f);
                }
                PrefabUtility.SaveAsPrefabAsset(prefab, path);
                updated++;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefab);
            }
        }
        return updated;
    }
}
