using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// [บ้านเริ่มต้น W2 22 ธ.ค.] ของตกแต่งเริ่มเกมในห้องนอน: เตาผิง โต๊ะเล็ก เก้าอี้ 2 ตัว ชั้นวาง + จัดห้องใหม่ตามภาพที่ผู้ใช้เลือก (3 ก.)
// เมนู: Tools > Second Serving > Setup Starter Home
// - ต้องกด Setup Wall Furniture มาก่อน (ใช้ข้อมูลชั้นวางแขวนผนัง)
// - สร้างไฟล์ข้อมูล 3 ชนิดใน Assets/Items/Furniture + prefab ใน Assets/Prefabs/Furniture (มีแล้ว = ใช้ของเดิม ไม่ทับ)
// - ย้ายเตียง โคมข้างเตียง โต๊ะคอม ตู้เสื้อผ้า โคมแขวน ภาพเนินเขา ในฉาก (มีผลกับเกมใหม่ / เซฟเก่าใช้ตำแหน่งที่ผู้เล่นจัดไว้)
// - ของชุดใหม่ติ๊ก Bag In Old Saves = โหลดเซฟเก่าแล้วเข้ากระเป๋า
// - กดได้ครั้งเดียว (มี Fireplace_1 แล้ว = ไม่ทำอะไร) / Ctrl+Z ย้อนการแก้ในฉากได้ / ไม่บันทึกฉากให้เอง
public static class StarterHomeSetup
{
    private const string MenuPath = "Tools/Second Serving/Setup Starter Home";
    private const string DialogTitle = "Setup Starter Home";
    private const string UndoName = "Setup Starter Home";
    private const string DataFolder = "Assets/Items/Furniture";
    private const string PrefabFolder = "Assets/Prefabs/Furniture";
    private const string DecorRootName = "Interior_Decor";
    private const string FirstNewObject = "Fireplace_1";
    private const string StyleSourceId = "decor_PrepTable_1";     // ต้นแบบวัสดุและลำดับการวาดของของบนพื้น
    private const string WallStyleSourceId = "decor_WallShelf_2"; // ต้นแบบของแขวนผนัง
    private const string WallShelfPath = DataFolder + "/WallShelf.asset";
    private const string ItemDatabasePath = "Assets/ItemDatabase.asset";

    private class Def
    {
        public string asset;
        public string id;
        public string title;
        public string sprite;
        public string rotatedSprite;
        public Vector2Int size;
        public string description;
    }

    private static readonly Def[] Defs =
    {
        new Def { asset = "Fireplace", id = "furn_fireplace", title = "Fireplace", sprite = "Int_Fireplace", size = new Vector2Int(3, 1),
            description = "Crackles politely all evening. Marshmallows not included, sadly." },
        new Def { asset = "SmallTable", id = "furn_small_table", title = "Small Home Table", sprite = "Int_Table", rotatedSprite = "Int_TableV", size = new Vector2Int(2, 1),
            description = "Just for you. No customers, no orders, no rush." },
        new Def { asset = "WoodenChair", id = "furn_wooden_chair", title = "Wooden Chair", sprite = "Int_Chair", rotatedSprite = "Int_ChairBack", size = new Vector2Int(1, 1),
            description = "Four legs, one job, zero complaints." },
    };

    // ของใหม่ในฉาก: ชื่อวัตถุ, ไฟล์ชนิด, ช่องมุมซ้ายล่าง
    private static readonly (string objectName, string asset, Vector2Int cell)[] NewPieces =
    {
        (FirstNewObject, "Fireplace", new Vector2Int(-87, -51)),
        ("HomeTable_1", "SmallTable", new Vector2Int(-87, -56)),
        ("HomeChair_1", "WoodenChair", new Vector2Int(-88, -56)),
        ("HomeChair_2", "WoodenChair", new Vector2Int(-85, -56)),
        ("WallShelf_3", "WallShelf", new Vector2Int(-84, -48)),
    };

    // ของเดิมที่ย้าย: รหัสเฟอร์นิเจอร์, ช่องมุมซ้ายล่างใหม่
    private static readonly (string id, Vector2Int cell)[] Moves =
    {
        ("fixed_Bed", new Vector2Int(-90, -52)),
        ("decor_Wardrobe_1", new Vector2Int(-84, -51)),
        ("decor_SideTable_1", new Vector2Int(-82, -51)),
        ("fixed_MailDesk", new Vector2Int(-83, -54)),
        ("decor_Lantern_2", new Vector2Int(-88, -49)),
        ("decor_PaintingHill_1", new Vector2Int(-86, -48)),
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
        // ---------- ตรวจให้ครบก่อนแตะฉาก ----------
        FurnitureManager manager = Object.FindFirstObjectByType<FurnitureManager>(FindObjectsInactive.Include);
        GameObject decorRoot = GameObject.Find(DecorRootName);
        if (manager == null || decorRoot == null)
        {
            return $"FurnitureManager or '{DecorRootName}' was not found. Open SampleScene first. Nothing was changed.";
        }
        if (decorRoot.transform.Find(FirstNewObject) != null)
        {
            return $"'{FirstNewObject}' already exists. Nothing was changed.";
        }

        FurnitureData shelfData = AssetDatabase.LoadAssetAtPath<FurnitureData>(WallShelfPath);
        if (shelfData == null)
        {
            return $"'{WallShelfPath}' was not found. Run Setup Wall Furniture first. Nothing was changed.";
        }

        PlacedFurniture[] all = Object.FindObjectsByType<PlacedFurniture>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Dictionary<string, PlacedFurniture> byId = new Dictionary<string, PlacedFurniture>();
        foreach (PlacedFurniture piece in all)
        {
            if (piece.Data != null && !string.IsNullOrEmpty(piece.FurnitureId))
            {
                byId[piece.FurnitureId] = piece;
            }
        }

        List<string> missing = Moves.Select(m => m.id).Concat(new[] { StyleSourceId, WallStyleSourceId }).Where(id => !byId.ContainsKey(id)).ToList();
        if (missing.Count > 0)
        {
            return $"Furniture not found in the scene: {string.Join(", ", missing)}. Nothing was changed.";
        }

        Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        foreach (string spriteName in Defs.Select(d => d.sprite).Concat(Defs.Where(d => d.rotatedSprite != null).Select(d => d.rotatedSprite)))
        {
            Sprite sprite = WorldBlockoutBuilder.LoadObjectSprite(spriteName); // ภาพที่ยังตั้งค่าไม่ถูก (เช่น เตาผิง) จะถูกตั้งเป็น 16 PPU ให้
            if (sprite == null)
            {
                return $"Sprite '{spriteName}' was not found. Nothing was changed.";
            }
            sprites[spriteName] = sprite;
        }

        Dictionary<string, Def> defs = Defs.ToDictionary(d => d.asset);
        string layoutProblem = CheckLayout(manager, byId, defs, shelfData);
        if (layoutProblem != null)
        {
            return $"{layoutProblem}\nNothing in the scene was changed.";
        }

        // ---------- ไฟล์ข้อมูล (ไม่อยู่ใน Undo) ----------
        Dictionary<string, FurnitureData> dataByAsset = Defs.ToDictionary(d => d.asset, d => GetOrCreateData(d, sprites));
        dataByAsset["WallShelf"] = shelfData;

        // ---------- ฉาก ----------
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(UndoName);
        int undoGroup = Undo.GetCurrentGroup();

        foreach ((string id, Vector2Int cell) in Moves)
        {
            MovePiece(byId[id], cell);
        }

        foreach ((string objectName, string asset, Vector2Int cell) in NewPieces)
        {
            FurnitureData data = dataByAsset[asset];
            PlacedFurniture style = byId[data.hangsOnWall ? WallStyleSourceId : StyleSourceId];
            GameObject go = CreatePiece(objectName, data, style, decorRoot.transform);
            SetUpPiece(go, data, $"decor_{objectName}", cell);
            if (data.prefab == null)
            {
                CreatePrefab(go, data);
            }
        }

        ItemDatabase database = AssetDatabase.LoadAssetAtPath<ItemDatabase>(ItemDatabasePath);
        int itemCount = database != null ? database.RefreshFromProject() : 0;
        AssetDatabase.SaveAssets();

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(decorRoot.scene);
        Selection.activeGameObject = decorRoot;

        string report = $"Starter home: {NewPieces.Length} new pieces, {Moves.Length} pieces moved.\n" +
                        $"Item Database: {(database != null ? itemCount + " items" : "NOT FOUND - new furniture won't be saved")}.";
        Debug.Log($"StarterHomeSetup: {report.Replace('\n', ' ')}");
        return report + "\nSave the scene (Ctrl+S) to keep it.";
    }

    // ทุกชิ้นที่ย้ายและเพิ่มต้องอยู่บนพื้น/ผนัง และไม่ทับชิ้นอื่น (null = ผ่าน)
    private static string CheckLayout(FurnitureManager manager, Dictionary<string, PlacedFurniture> byId, Dictionary<string, Def> defs, FurnitureData shelfData)
    {
        // ชั้น: 0 = ของกันทาง, 1 = ของแบน, 2 = ของแขวนผนัง
        List<(string name, int layer, RectInt rect, bool changed)> pieces = new List<(string, int, RectInt, bool)>();
        Dictionary<string, Vector2Int> moves = Moves.ToDictionary(m => m.id, m => m.cell);
        foreach (KeyValuePair<string, PlacedFurniture> pair in byId)
        {
            PlacedFurniture piece = pair.Value;
            bool moved = moves.TryGetValue(pair.Key, out Vector2Int cell);
            int layer = piece.Data.hangsOnWall ? 2 : piece.Data.blocksMovement ? 0 : 1;
            pieces.Add((piece.name, layer, moved ? new RectInt(cell, piece.Data.size) : piece.Footprint, moved));
        }
        foreach ((string objectName, string asset, Vector2Int cell) in NewPieces)
        {
            bool isShelf = asset == "WallShelf";
            pieces.Add((objectName, isShelf ? 2 : 0, new RectInt(cell, isShelf ? shelfData.size : defs[asset].size), true));
        }

        for (int i = 0; i < pieces.Count; i++)
        {
            if (!pieces[i].changed)
            {
                continue;
            }

            foreach (Vector2Int c in pieces[i].rect.allPositionsWithin)
            {
                bool ok = pieces[i].layer == 2 ? manager.IsWall(c) : manager.IsFloor(c);
                if (!ok)
                {
                    return $"{pieces[i].name} has no {(pieces[i].layer == 2 ? "wall" : "floor")} at {c}.";
                }
            }

            for (int j = 0; j < pieces.Count; j++)
            {
                if (i != j && pieces[i].layer == pieces[j].layer && pieces[i].rect.Overlaps(pieces[j].rect))
                {
                    return $"{pieces[i].name} would overlap {pieces[j].name}.";
                }
            }
        }
        return null;
    }

    // ---------- ฉาก ----------

    private static void MovePiece(PlacedFurniture piece, Vector2Int cell)
    {
        Undo.RegisterFullObjectHierarchyUndo(piece.gameObject, UndoName);
        for (int i = 0; i < piece.FollowerCount; i++)
        {
            if (piece.GetFollower(i) != null)
            {
                Undo.RecordObject(piece.GetFollower(i), UndoName);
            }
        }

        piece.ApplyPlacement(cell, 0);

        EditorUtility.SetDirty(piece);
        PrefabUtility.RecordPrefabInstancePropertyModifications(piece);
        PrefabUtility.RecordPrefabInstancePropertyModifications(piece.transform);
        for (int i = 0; i < piece.FollowerCount; i++)
        {
            if (piece.GetFollower(i) != null)
            {
                PrefabUtility.RecordPrefabInstancePropertyModifications(piece.GetFollower(i));
            }
        }
    }

    private static GameObject CreatePiece(string objectName, FurnitureData data, PlacedFurniture style, Transform parent)
    {
        GameObject go = new GameObject(objectName);
        Undo.RegisterCreatedObjectUndo(go, UndoName);
        go.transform.SetParent(parent, false);
        go.layer = style.gameObject.layer;

        SpriteRenderer source = style.GetComponent<SpriteRenderer>();
        SpriteRenderer spriteRenderer = go.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = data.GetSprite(0);
        spriteRenderer.sharedMaterial = source.sharedMaterial;
        spriteRenderer.sortingLayerID = source.sortingLayerID;
        spriteRenderer.sortingOrder = source.sortingOrder;
        spriteRenderer.spriteSortPoint = SpriteSortPoint.Pivot;

        // ตัวกันทางเท่าพื้นที่บนพื้น ขอบล่าง = จุดหมุน (ชิ้นที่หมุนได้ ApplyPlacement ปรับขนาดให้เอง)
        if (data.blocksMovement)
        {
            BoxCollider2D box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(data.size.x, data.size.y);
            box.offset = new Vector2(0f, data.size.y * 0.5f);
        }
        return go;
    }

    private static void SetUpPiece(GameObject go, FurnitureData data, string id, Vector2Int cell)
    {
        PlacedFurniture piece = go.AddComponent<PlacedFurniture>();
        piece.Initialize(data, id);
        piece.ApplyPlacement(cell, 0);

        SerializedObject serialized = new SerializedObject(piece);
        serialized.FindProperty("bagInOldSaves").boolValue = true;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(piece);
    }

    // ---------- ไฟล์ ----------

    private static FurnitureData GetOrCreateData(Def def, Dictionary<string, Sprite> sprites)
    {
        string path = $"{DataFolder}/{def.asset}.asset";
        FurnitureData existing = AssetDatabase.LoadAssetAtPath<FurnitureData>(path);
        if (existing != null)
        {
            return existing;
        }

        bool rotatable = def.rotatedSprite != null;
        FurnitureData data = ScriptableObject.CreateInstance<FurnitureData>();
        data.itemId = def.id;
        data.itemName = def.title;
        data.description = def.description;
        data.itemType = ItemType.Furniture;
        data.category = ItemCategory.Other;
        data.source = ItemSource.Market;
        data.sellPrice = 0;
        data.icon = sprites[def.sprite];
        data.role = FurnitureRole.Decor;
        data.size = def.size;
        data.blocksMovement = true;
        data.hangsOnWall = false;
        data.rotatable = rotatable;
        data.pivotAtCenter = false;
        data.rotationSprites = rotatable
            ? new[] { sprites[def.sprite], sprites[def.rotatedSprite] }
            : new[] { sprites[def.sprite] };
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
            copy.transform.position = Vector3.zero;
            PlacedFurniture piece = copy.GetComponent<PlacedFurniture>();
            piece.Initialize(data, "");
            SerializedObject serialized = new SerializedObject(piece);
            serialized.FindProperty("bagInOldSaves").boolValue = false;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            data.prefab = PrefabUtility.SaveAsPrefabAsset(copy, $"{PrefabFolder}/{data.name}.prefab");
            EditorUtility.SetDirty(data);
        }
        finally
        {
            Object.DestroyImmediate(copy);
        }
    }
}
