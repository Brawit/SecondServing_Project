using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

// [แขวนผนัง W1 22 ธ.ค.] แปลงของติดผนังเดิม 8 ชิ้น (หน้าต่าง 2 ภาพ 2 ชั้นวาง 2 โคม 2) ให้เป็นเฟอร์นิเจอร์แขวนผนังที่ผู้เล่นย้ายได้
// เมนู: Tools > Second Serving > Setup Wall Furniture
// - ต้องมี FurnitureManager (Setup Furniture) และผนัง 3 ช่องของเลเวล 1 ในฉาก (Setup Shop Expansion) มาก่อน
// - สร้างไฟล์ข้อมูล 6 ชนิดใน Assets/Items/Furniture + prefab ใน Assets/Prefabs/Furniture (มีแล้ว = ใช้ของเดิม ไม่ทับ)
// - ตั้ง Wall Tiles ให้ FurnitureManager / ล้างรายการของติดผนังแบบเก่าใน ShopExpansion / อัปเดต ItemDatabase
// - จัดของที่อยู่ต่ำเกินไปขึ้นไปบนผนังให้ตรงช่อง
// - กดซ้ำได้: ชิ้นที่แปลงแล้วไม่ถูกย้าย / Ctrl+Z ย้อนการแก้ในฉากได้ / ไม่บันทึกฉากให้เอง
public static class WallFurnitureSetup
{
    private const string MenuPath = "Tools/Second Serving/Setup Wall Furniture";
    private const string DialogTitle = "Setup Wall Furniture";
    private const string UndoName = "Setup Wall Furniture";
    private const string DataFolder = "Assets/Items/Furniture";
    private const string PrefabFolder = "Assets/Prefabs/Furniture";
    private const string DecorRootName = "Interior_Decor";
    private const string ItemDatabasePath = "Assets/ItemDatabase.asset";

    private static readonly string[] WallTileNames = { "World_IntWallShop", "World_IntWallRoom" };

    // ชนิดของแขวน: ชื่อไฟล์, รหัส, ชื่อในเกม, ภาพ, ขนาดบนผนัง (กว้าง x สูง), คำอธิบาย
    private class Def
    {
        public string asset;
        public string id;
        public string title;
        public string sprite;
        public Vector2Int size;
        public string description;
    }

    private static readonly Def[] Defs =
    {
        new Def { asset = "WindowRed", id = "furn_window_red", title = "Red Curtain Window", sprite = "Int_Window", size = new Vector2Int(2, 2),
            description = "Lets the sunshine in and the soup smell out. Fair trade." },
        new Def { asset = "WindowBlue", id = "furn_window_blue", title = "Blue Curtain Window", sprite = "Int_WindowBlue", size = new Vector2Int(2, 2),
            description = "A fine view of tomorrow's weather. Mostly clouds shaped like bread." },
        new Def { asset = "PaintingSea", id = "furn_painting_sea", title = "Sea Painting", sprite = "Int_PaintingSea", size = new Vector2Int(2, 1),
            description = "A tiny boat on a calm sea. It has never once arrived anywhere." },
        new Def { asset = "PaintingHill", id = "furn_painting_hill", title = "Hill Painting", sprite = "Int_PaintingHill", size = new Vector2Int(1, 1),
            description = "A green hill at sunset. Smells faintly of paint and picnics." },
        new Def { asset = "WallShelf", id = "furn_wall_shelf", title = "Wall Shelf", sprite = "Int_WallShelf", size = new Vector2Int(2, 1),
            description = "Holds jars, books, and one jar nobody dares to open." },
        new Def { asset = "WallLantern", id = "furn_wall_lantern", title = "Wall Lantern", sprite = "Int_Lantern", size = new Vector2Int(1, 1),
            description = "A warm little glow for late dinners and later dishes." },
    };

    // ของในฉาก: ชื่อวัตถุ → ชนิด + ช่องมุมซ้ายล่างบนผนัง (ผนังเลเวล 1: ร้านแถว -49..-47 / ห้องนอนแถว -50..-48)
    private static readonly (string objectName, string asset, Vector2Int cell)[] SceneObjects =
    {
        ("WallShelf_1", "WallShelf", new Vector2Int(-79, -48)),
        ("Lantern_1", "WallLantern", new Vector2Int(-76, -48)),
        ("WallShelf_2", "WallShelf", new Vector2Int(-73, -48)),
        ("Window_1", "WindowRed", new Vector2Int(-69, -48)),
        ("PaintingSea_1", "PaintingSea", new Vector2Int(-67, -48)),
        ("WindowBlue_1", "WindowBlue", new Vector2Int(-90, -49)),
        ("Lantern_2", "WallLantern", new Vector2Int(-86, -48)),
        ("PaintingHill_1", "PaintingHill", new Vector2Int(-83, -49)),
    };

    [MenuItem(MenuPath)]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            ShowMessage("Stop Play mode first. Nothing was changed.");
            return;
        }

        string message;
        try
        {
            message = TryRun();
        }
        catch (System.Exception exception)
        {
            Debug.LogException(exception);
            message = $"Stopped by an error: {exception.Message}\nPress Ctrl+Z to undo the scene changes.";
        }
        ShowMessage(message);
    }

    private static void ShowMessage(string message)
    {
        EditorUtility.DisplayDialog(DialogTitle, message, "OK");
    }

    private static string TryRun()
    {
        // ---------- ตรวจให้ครบก่อนแตะอะไร ----------
        FurnitureManager manager = Object.FindFirstObjectByType<FurnitureManager>(FindObjectsInactive.Include);
        if (manager == null)
        {
            return "FurnitureManager was not found. Open SampleScene (and run Setup Furniture first). Nothing was changed.";
        }

        Transform decorRoot = FindInScene(DecorRootName);
        Tilemap obstacles = WorldBlockoutBuilder.FindTilemap(Object.FindFirstObjectByType<Grid>(), WorldBlockoutBuilder.ObstaclesName);
        if (decorRoot == null || obstacles == null)
        {
            return $"'{DecorRootName}' or '{WorldBlockoutBuilder.ObstaclesName}' was not found. Nothing was changed.";
        }

        List<TileBase> wallTiles = new List<TileBase>();
        foreach (string tileName in WallTileNames)
        {
            TileBase tile = AssetDatabase.LoadAssetAtPath<TileBase>($"{WorldBlockoutBuilder.TileFolder}/{tileName}.asset");
            if (tile == null)
            {
                return $"Wall tile '{WorldBlockoutBuilder.TileFolder}/{tileName}.asset' was not found. Nothing was changed.";
            }
            wallTiles.Add(tile);
        }

        Dictionary<string, Def> defs = Defs.ToDictionary(d => d.asset);
        Dictionary<string, Transform> found = new Dictionary<string, Transform>();
        List<string> problems = new List<string>();
        foreach ((string objectName, string asset, Vector2Int cell) in SceneObjects)
        {
            Transform target = decorRoot.Find(objectName);
            if (target == null)
            {
                problems.Add($"{objectName} (not found)");
                continue;
            }
            found[objectName] = target;

            foreach (Vector2Int c in new RectInt(cell, defs[asset].size).allPositionsWithin)
            {
                if (!wallTiles.Contains(obstacles.GetTile(new Vector3Int(c.x, c.y, 0))))
                {
                    problems.Add($"{objectName} (no wall at {c})");
                    break;
                }
            }
        }
        if (problems.Count > 0)
        {
            return $"Problems: {string.Join(", ", problems)}.\nThe scene must show the level 1 rooms with 3-tile walls. Nothing was changed.";
        }

        Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        foreach (Def def in Defs)
        {
            Sprite sprite = WorldBlockoutBuilder.LoadObjectSprite(def.sprite);
            if (sprite == null)
            {
                return $"Sprite '{def.sprite}' was not found. Nothing was changed.";
            }
            sprites[def.asset] = sprite;
        }

        // ---------- ไฟล์ข้อมูล (ไม่อยู่ใน Undo) ----------
        EnsureFolder("Assets/Items", "Furniture");
        EnsureFolder("Assets/Prefabs", "Furniture");
        Dictionary<string, FurnitureData> dataByAsset = Defs.ToDictionary(d => d.asset, d => GetOrCreateData(d, sprites[d.asset]));

        // ---------- ฉาก ----------
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(UndoName);
        int undoGroup = Undo.GetCurrentGroup();

        int converted = 0;
        int kept = 0;
        foreach ((string objectName, string asset, Vector2Int cell) in SceneObjects)
        {
            GameObject go = found[objectName].gameObject;
            FurnitureData data = dataByAsset[asset];
            if (go.GetComponent<PlacedFurniture>() != null)
            {
                kept++;
            }
            else
            {
                Undo.RegisterFullObjectHierarchyUndo(go, UndoName);
                PlacedFurniture piece = Undo.AddComponent<PlacedFurniture>(go);
                piece.Initialize(data, $"decor_{objectName}");
                piece.ApplyPlacement(cell, 0);
                EditorUtility.SetDirty(piece);
                converted++;
            }

            if (data.prefab == null)
            {
                CreatePrefab(go, data);
            }
        }

        SerializedObject serializedManager = new SerializedObject(manager);
        SetArray(serializedManager.FindProperty("wallTiles"), wallTiles);
        serializedManager.ApplyModifiedProperties();

        // ระบบเลื่อนแบบเก่า: ล้างรายการ (FurnitureManager เลื่อนของแขวนตามผนังแทน)
        ShopExpansion expansion = Object.FindFirstObjectByType<ShopExpansion>(FindObjectsInactive.Include);
        if (expansion != null)
        {
            SerializedObject serializedExpansion = new SerializedObject(expansion);
            serializedExpansion.FindProperty("shopWallDecor").arraySize = 0;
            serializedExpansion.FindProperty("shopWallDecorBase").arraySize = 0;
            serializedExpansion.FindProperty("shopWallDecorOffsets").arraySize = 0;
            serializedExpansion.ApplyModifiedProperties();
        }

        ItemDatabase database = AssetDatabase.LoadAssetAtPath<ItemDatabase>(ItemDatabasePath);
        int itemCount = database != null ? database.RefreshFromProject() : 0;
        AssetDatabase.SaveAssets();

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(decorRoot.gameObject.scene);
        Selection.activeGameObject = manager.gameObject;

        string report = $"Wall furniture: {converted} converted, {kept} already done ({Defs.Length} types).\n" +
                        $"Item Database: {(database != null ? itemCount + " items" : "NOT FOUND - wall furniture won't be saved")}.\n" +
                        $"Shop Expansion: {(expansion != null ? "old wall list cleared" : "not found")}.";
        Debug.Log($"WallFurnitureSetup: {report.Replace('\n', ' ')}");
        return report + "\nSave the scene (Ctrl+S) to keep it.";
    }

    // ---------- ไฟล์ ----------

    private static FurnitureData GetOrCreateData(Def def, Sprite sprite)
    {
        string path = $"{DataFolder}/{def.asset}.asset";
        FurnitureData existing = AssetDatabase.LoadAssetAtPath<FurnitureData>(path);
        if (existing != null)
        {
            return existing;
        }

        FurnitureData data = ScriptableObject.CreateInstance<FurnitureData>();
        data.itemId = def.id;
        data.itemName = def.title;
        data.description = def.description;
        data.itemType = ItemType.Furniture;
        data.category = ItemCategory.Other;
        data.source = ItemSource.Market;
        data.sellPrice = 0;
        data.icon = sprite;
        data.role = FurnitureRole.Decor;
        data.size = def.size;
        data.blocksMovement = false;
        data.hangsOnWall = true;
        data.rotatable = false;
        data.pivotAtCenter = false;
        data.rotationSprites = new[] { sprite };
        data.partSprites = new Sprite[0];
        AssetDatabase.CreateAsset(data, path);
        return data;
    }

    // ต้นแบบไว้สร้างชิ้นใหม่ในอนาคต (ซื้อ / คราฟต์)
    private static void CreatePrefab(GameObject source, FurnitureData data)
    {
        GameObject copy = Object.Instantiate(source);
        try
        {
            copy.name = data.name;
            copy.SetActive(true);
            copy.transform.position = Vector3.zero;
            copy.GetComponent<PlacedFurniture>().Initialize(data, "");
            data.prefab = PrefabUtility.SaveAsPrefabAsset(copy, $"{PrefabFolder}/{data.name}.prefab");
            EditorUtility.SetDirty(data);
        }
        finally
        {
            Object.DestroyImmediate(copy);
        }
    }

    // ---------- ช่วย ----------

    private static void SetArray(SerializedProperty property, List<TileBase> values)
    {
        property.arraySize = values.Count;
        for (int i = 0; i < values.Count; i++)
        {
            property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }

    private static void EnsureFolder(string parent, string folder)
    {
        if (!AssetDatabase.IsValidFolder($"{parent}/{folder}"))
        {
            AssetDatabase.CreateFolder(parent, folder);
        }
    }

    // หาวัตถุตามชื่อ รวมที่ปิดอยู่
    private static Transform FindInScene(string objectName)
    {
        foreach (GameObject root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == objectName)
                {
                    return child;
                }
            }
        }
        return null;
    }
}
