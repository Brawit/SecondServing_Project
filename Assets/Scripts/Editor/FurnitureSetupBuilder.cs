using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

// [เฟอร์นิเจอร์ F1] แปลงของในร้าน/ห้องนอนให้เป็นเฟอร์นิเจอร์ที่ผู้เล่นเก็บ ย้าย หมุนได้
// เมนู: Tools > Second Serving > Setup Furniture
// - ต้องกด Move Restaurant Into World มาก่อน (มี Interior_Decor) / กดได้ครั้งเดียว (มี FurnitureManager แล้ว = ไม่ทำอะไร)
// - สร้างไฟล์ข้อมูลเฟอร์นิเจอร์ใน Assets/Items/Furniture (มีไฟล์แล้ว = ใช้ของเดิม ไม่ทับค่าที่ผู้ใช้แก้)
// - ของตกแต่งใต้ Interior_Decor (ยกเว้นของติดผนัง: หน้าต่าง รูป ชั้นวาง โคม ประตู) + เตา เคาน์เตอร์เปิดร้าน โต๊ะคอม เตียง โต๊ะลูกค้า 2 ตัว
//   ได้คอมโพเนนต์ PlacedFurniture แล้วจัดให้ตรงช่อง (บางชิ้นขยับไม่เกินครึ่งช่อง)
// - ภาพเตียงย้ายไปเป็นลูกของ Bed / จุดตื่น (BedWakePoint) ย้ายตามเตียง
// - สร้าง prefab ของตกแต่งใน Assets/Prefabs/Furniture (ไว้สร้างชิ้นใหม่ในอนาคต) + FurnitureManager + FurnitureController บน Player
// - อัปเดต ItemDatabase ให้รู้จักเฟอร์นิเจอร์ (ใช้ในเซฟ)
// - Ctrl+Z ย้อนการแก้ในฉากได้ (ไฟล์ข้อมูล/prefab ที่สร้างใหม่ไม่ถูกลบ) / ไม่บันทึกฉากให้เอง
public static class FurnitureSetupBuilder
{
    private const string MenuPath = "Tools/Second Serving/Setup Furniture";
    private const string DialogTitle = "Setup Furniture";
    private const string UndoName = "Setup Furniture";
    private const string DataFolder = "Assets/Items/Furniture";
    private const string PrefabFolder = "Assets/Prefabs/Furniture";
    private const string TileFolder = "Assets/Tiles/World";
    private const string DecorRootName = "Interior_Decor";
    private const string ItemDatabasePath = "Assets/ItemDatabase.asset";

    // ของติดผนัง: อยู่กับที่ (ชื่อภาพ)
    private static readonly string[] WallSprites =
    {
        "Int_WallShelf", "Int_Lantern", "Int_Window", "Int_WindowBlue", "Int_PaintingSea", "Int_PaintingHill", "Int_DoorSouth", "Int_DoorSide",
    };

    // ชนิดเฟอร์นิเจอร์: ชื่อไฟล์, รหัส, ชื่อในเกม, ภาพ [ปกติ, หมุน], ขนาด, กันทาง, หมุนได้, หน้าที่, จุดหมุนกลาง, คำอธิบาย, คำเตือนตอนเก็บ
    private class Def
    {
        public string asset;
        public string id;
        public string title;
        public string sprite;
        public string rotatedSprite;
        public Vector2Int size;
        public bool solid = true;
        public FurnitureRole role = FurnitureRole.Decor;
        public string description;
        public string warning = "";
        public bool Rotatable => !string.IsNullOrEmpty(rotatedSprite);
        public bool Center => role != FurnitureRole.Decor;
    }

    private static readonly Def[] Defs =
    {
        new Def { asset = "RugRed", id = "furn_rug_red", title = "Red Dining Rug", sprite = "Int_RugRed", rotatedSprite = "Int_RugRed_V", size = new Vector2Int(6, 3), solid = false,
            description = "Hides crumbs and old soup stains. A restaurant's best friend." },
        new Def { asset = "RugGreen", id = "furn_rug_green", title = "Green Runner Rug", sprite = "Int_RugGreen", rotatedSprite = "Int_RugGreen_V", size = new Vector2Int(2, 3), solid = false,
            description = "Says \"welcome\" without saying a word. Very polite rug." },
        new Def { asset = "RugBlue", id = "furn_rug_blue", title = "Blue Cozy Rug", sprite = "Int_RugBlue", rotatedSprite = "Int_RugBlue_V", size = new Vector2Int(4, 3), solid = false,
            description = "Soft enough for a nap. Not that anyone naps on rugs. Often." },
        new Def { asset = "Fridge", id = "furn_fridge", title = "Fridge", sprite = "Int_Fridge", size = new Vector2Int(1, 1),
            description = "Hums quietly all night. Probably humming a recipe." },
        new Def { asset = "Sink", id = "furn_sink", title = "Kitchen Sink", sprite = "Int_Sink", size = new Vector2Int(2, 1),
            description = "Where dishes go to become clean again. Eventually." },
        new Def { asset = "PrepTable", id = "furn_prep_table", title = "Prep Counter", sprite = "Int_PrepTable", size = new Vector2Int(2, 1),
            description = "Chop, slice, and pretend you're on a cooking show." },
        new Def { asset = "PottedPlant", id = "furn_potted_plant", title = "Potted Plant", sprite = "Int_Plant", size = new Vector2Int(1, 1),
            description = "A leafy roommate that never complains about the rent." },
        new Def { asset = "CoatRack", id = "furn_coat_rack", title = "Coat Rack", sprite = "Int_CoatRack", size = new Vector2Int(1, 1),
            description = "Holds coats, scarves, and the occasional forgotten umbrella." },
        new Def { asset = "WoodenBench", id = "furn_wooden_bench", title = "Wooden Bench", sprite = "Int_WaitBench", rotatedSprite = "Int_WaitBenchSide", size = new Vector2Int(2, 1),
            description = "For hungry guests waiting their turn. Patience not included." },
        new Def { asset = "BedsideTable", id = "furn_bedside_table", title = "Bedside Lamp Table", sprite = "Int_SideTable", size = new Vector2Int(1, 1),
            description = "Keeps a warm little light on for midnight snacks." },
        new Def { asset = "Wardrobe", id = "furn_wardrobe", title = "Wardrobe", sprite = "Int_Wardrobe", size = new Vector2Int(2, 1),
            description = "Full of aprons. And more aprons. One shirt, maybe." },
        new Def { asset = "DiningTable", id = "furn_dining_table", title = "Dining Table Set", sprite = "Int_TableSet", rotatedSprite = "Int_TableSetV", size = new Vector2Int(4, 1),
            role = FurnitureRole.DiningTable, description = "A table for two. Guests sit on either end and wait for something delicious." },
        new Def { asset = "Stove", id = "furn_stove", title = "Stove", sprite = "Int_Stove", size = new Vector2Int(1, 1),
            role = FurnitureRole.Stove, description = "The heart of the kitchen. Gets a little dramatic with the flames.",
            warning = "Place the Stove again to cook." },
        new Def { asset = "ShopCounter", id = "furn_shop_counter", title = "Shop Counter", sprite = "Int_CashDesk", size = new Vector2Int(1, 1),
            role = FurnitureRole.ShopCounter, description = "Where the day's menu is set and the shop opens for business.",
            warning = "Place the Shop Counter again to open the shop." },
        new Def { asset = "ComputerDesk", id = "furn_computer_desk", title = "Computer Desk", sprite = "Int_Desk", size = new Vector2Int(2, 1),
            role = FurnitureRole.MailDesk, description = "Old letters live here. So does a very old computer.",
            warning = "Place the Computer Desk again to read old letters." },
        new Def { asset = "Bed", id = "furn_bed", title = "Bed", sprite = "Int_Bed", size = new Vector2Int(2, 2),
            role = FurnitureRole.Bed, description = "The best part of any day. Well, second best, after dinner.",
            warning = "Place the Bed again to sleep." },
    };

    // ของที่ใช้งานได้ในฉาก: ชื่อวัตถุ → ชื่อไฟล์ชนิด
    private static readonly (string objectName, string asset)[] FunctionalObjects =
    {
        ("Stove", "Stove"), ("ShopCounter", "ShopCounter"), ("MailDesk", "ComputerDesk"), ("Bed", "Bed"),
        ("Table_2Seats", "DiningTable"), ("Table_2Seats (1)", "DiningTable"),
    };

    private static readonly string[] TableParts = { "Int_Table", "Int_TableV", "Int_Chair", "Int_ChairBack" };
    private static readonly string[] FloorTileNames = { "IntShopFloor", "IntRoomFloor", "IntKitchenFloor" };

    [MenuItem(MenuPath)]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            ShowMessage("Stop Play mode first. Nothing was changed.");
            return;
        }

        string error;
        try
        {
            error = TryRun();
        }
        catch (System.Exception exception)
        {
            Debug.LogException(exception);
            error = $"Stopped by an error: {exception.Message}\nPress Ctrl+Z to undo the scene changes.";
        }

        if (error != null)
        {
            ShowMessage(error);
        }
    }

    private static void ShowMessage(string message)
    {
        EditorUtility.DisplayDialog(DialogTitle, message, "OK");
    }

    private static string TryRun()
    {
        if (Object.FindFirstObjectByType<FurnitureManager>(FindObjectsInactive.Include) != null)
        {
            return "FurnitureManager already exists. Nothing was changed.";
        }

        // ---------- ตรวจให้ครบก่อนแตะอะไร ----------
        GameObject decorRoot = FindInScene(DecorRootName);
        if (decorRoot == null)
        {
            return $"'{DecorRootName}' was not found. Run 'Move Restaurant Into World' first. Nothing was changed.";
        }

        string[] required = { "ShopEntryFront", "ShopEntryBack", "DoorFrontInside", "DoorBackInside", "BedWakePoint" };
        Dictionary<string, GameObject> found = new Dictionary<string, GameObject>();
        List<string> missing = new List<string>();
        foreach (string objectName in required.Concat(FunctionalObjects.Select(f => f.objectName)))
        {
            GameObject go = FindInScene(objectName);
            if (go == null) missing.Add(objectName);
            else found[objectName] = go;
        }
        if (missing.Count > 0)
        {
            return $"Not found in the scene: {string.Join(", ", missing)}.\nNothing was changed.";
        }

        Hotbar player = Object.FindFirstObjectByType<Hotbar>(FindObjectsInactive.Include);
        Grid grid = Object.FindFirstObjectByType<Grid>();
        Tilemap ground = WorldBlockoutBuilder.FindTilemap(grid, WorldBlockoutBuilder.GroundName);
        Tilemap obstacles = WorldBlockoutBuilder.FindTilemap(grid, WorldBlockoutBuilder.ObstaclesName);
        if (player == null || ground == null || obstacles == null)
        {
            return "Player (Hotbar), Ground or Obstables was not found. Nothing was changed.";
        }

        List<TileBase> floorTiles = new List<TileBase>();
        foreach (string tileName in FloorTileNames)
        {
            TileBase tile = AssetDatabase.LoadAssetAtPath<TileBase>($"{TileFolder}/World_{tileName}.asset");
            if (tile == null)
            {
                return $"Floor tile '{TileFolder}/World_{tileName}.asset' was not found. Nothing was changed.";
            }
            floorTiles.Add(tile);
        }

        Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        IEnumerable<string> spriteNames = Defs.Select(d => d.sprite).Concat(Defs.Where(d => d.Rotatable).Select(d => d.rotatedSprite)).Concat(TableParts);
        foreach (string spriteName in spriteNames.Distinct())
        {
            Sprite sprite = WorldBlockoutBuilder.LoadObjectSprite(spriteName);
            if (sprite == null)
            {
                return $"Sprite '{spriteName}' was not found. Nothing was changed.";
            }
            sprites[spriteName] = sprite;
        }

        // ของตกแต่งใน Interior_Decor ที่จะแปลง (ชื่อภาพ → ชนิด)
        Dictionary<string, Def> bySprite = Defs.Where(d => d.role == FurnitureRole.Decor || d.role == FurnitureRole.Bed).ToDictionary(d => d.sprite);
        List<(GameObject go, Def def)> decorPieces = new List<(GameObject, Def)>();
        GameObject bedArt = null;
        foreach (Transform child in decorRoot.transform)
        {
            SpriteRenderer spriteRenderer = child.GetComponent<SpriteRenderer>();
            string spriteName = spriteRenderer != null && spriteRenderer.sprite != null ? spriteRenderer.sprite.name : "";
            if (WallSprites.Contains(spriteName))
            {
                continue;
            }
            if (spriteName == "Int_Bed")
            {
                bedArt = child.gameObject;
                continue;
            }
            if (bySprite.TryGetValue(spriteName, out Def def))
            {
                decorPieces.Add((child.gameObject, def));
            }
            else
            {
                Debug.LogWarning($"FurnitureSetupBuilder: '{child.name}' ({spriteName}) is not a known furniture type. Left as it is.", child);
            }
        }

        // ---------- ไฟล์ข้อมูล (ไม่อยู่ใน Undo) ----------
        EnsureFolder("Assets/Items", "Furniture");
        EnsureFolder("Assets/Prefabs", "Furniture");
        Dictionary<string, FurnitureData> dataByAsset = new Dictionary<string, FurnitureData>();
        foreach (Def def in Defs)
        {
            dataByAsset[def.asset] = GetOrCreateData(def, sprites);
        }
        AssetDatabase.SaveAssets();

        // ---------- ฉาก ----------
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(UndoName);
        int undoGroup = Undo.GetCurrentGroup();

        List<PlacedFurniture> placed = new List<PlacedFurniture>();
        Dictionary<string, GameObject> firstDecorOfType = new Dictionary<string, GameObject>();

        foreach ((GameObject go, Def def) in decorPieces)
        {
            placed.Add(Convert(go, dataByAsset[def.asset], $"decor_{go.name}", null));
            if (!firstDecorOfType.ContainsKey(def.asset))
            {
                firstDecorOfType[def.asset] = go;
            }
        }

        // เตียง: ภาพเป็นลูกของ Bed + ตัวกันทาง + จุดตื่นย้ายตาม
        GameObject bed = found["Bed"];
        PrepareBed(bed, bedArt);

        foreach ((string objectName, string asset) in FunctionalObjects)
        {
            GameObject go = found[objectName];
            Transform[] followers = objectName == "Bed" ? new[] { found["BedWakePoint"].transform } : null;
            placed.Add(Convert(go, dataByAsset[asset], $"fixed_{objectName.Replace(" ", "").Replace("(", "_").Replace(")", "")}", followers));
        }

        // ภาพทุกชิ้นเรียงลำดับการวาดจากจุดหมุน (ใช้กับการเรียงตามแกน Y ของ PlayerDepth)
        foreach (PlacedFurniture piece in placed)
        {
            foreach (SpriteRenderer spriteRenderer in piece.GetComponentsInChildren<SpriteRenderer>(true))
            {
                Undo.RecordObject(spriteRenderer, UndoName);
                spriteRenderer.spriteSortPoint = SpriteSortPoint.Pivot;
                PrefabUtility.RecordPrefabInstancePropertyModifications(spriteRenderer);
            }
        }

        // prefab ของตกแต่ง (ไม่อยู่ใน Undo)
        foreach (KeyValuePair<string, GameObject> pair in firstDecorOfType)
        {
            CreateDecorPrefab(pair.Value, dataByAsset[pair.Key]);
        }

        CreateManager(ground, obstacles, floorTiles, found, decorRoot.transform);

        if (player.GetComponent<FurnitureController>() == null)
        {
            Undo.AddComponent<FurnitureController>(player.gameObject);
        }

        ItemDatabase database = AssetDatabase.LoadAssetAtPath<ItemDatabase>(ItemDatabasePath);
        int itemCount = database != null ? database.RefreshFromProject() : 0;
        AssetDatabase.SaveAssets();

        List<string> overlaps = FindOverlaps(placed);

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(decorRoot.scene);
        Selection.activeGameObject = decorRoot;

        string report = $"Made {placed.Count} pieces of furniture ({Defs.Length} types).\nItem Database: {(database != null ? itemCount + " items" : "NOT FOUND - furniture won't be saved")}.";
        if (overlaps.Count > 0)
        {
            report += $"\nOverlapping (move one by hand): {string.Join(", ", overlaps)}";
        }
        Debug.Log($"FurnitureSetupBuilder: {report.Replace('\n', ' ')}");
        ShowMessage(report + "\nSave the scene (Ctrl+S) to keep it.");
        return null;
    }

    // ---------- แปลง ----------

    private static PlacedFurniture Convert(GameObject go, FurnitureData data, string id, Transform[] followers)
    {
        Undo.RegisterFullObjectHierarchyUndo(go, UndoName);
        if (followers != null)
        {
            foreach (Transform follower in followers)
            {
                Undo.RecordObject(follower, UndoName);
            }
        }

        PlacedFurniture piece = go.GetComponent<PlacedFurniture>();
        if (piece == null)
        {
            piece = Undo.AddComponent<PlacedFurniture>(go);
        }
        else
        {
            Undo.RecordObject(piece, UndoName);
        }

        piece.Initialize(data, id);
        if (followers != null)
        {
            piece.SetFollowers(followers);
        }
        piece.ApplyPlacement(piece.GuessAnchor(), 0);

        EditorUtility.SetDirty(piece);
        PrefabUtility.RecordPrefabInstancePropertyModifications(piece);
        PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
        return piece;
    }

    private static void PrepareBed(GameObject bed, GameObject bedArt)
    {
        Vector3 scale = bed.transform.lossyScale;

        if (bedArt != null)
        {
            BoxCollider2D artBox = bedArt.GetComponent<BoxCollider2D>();
            if (artBox != null)
            {
                Undo.DestroyObjectImmediate(artBox);
            }

            Undo.SetTransformParent(bedArt.transform, bed.transform, UndoName);
            Undo.RecordObject(bedArt.transform, UndoName);
            bedArt.name = "Art";
            // เตียงเดิม Scale (1, 2) → ภาพลูกหดกลับให้ขนาดจริง / ขอบล่างภาพ = ขอบล่างเตียง
            bedArt.transform.localScale = new Vector3(1f / Mathf.Max(0.01f, scale.x), 1f / Mathf.Max(0.01f, scale.y), 1f);
            bedArt.transform.localPosition = new Vector3(0f, -0.5f, 0f);
        }

        // ตัวกันทาง (Trigger เดิมยังใช้กด E นอน)
        bool hasSolid = bed.GetComponents<BoxCollider2D>().Any(b => !b.isTrigger);
        if (!hasSolid)
        {
            BoxCollider2D solid = Undo.AddComponent<BoxCollider2D>(bed);
            solid.isTrigger = false;
            solid.size = Vector2.one;
        }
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

        FurnitureData data = ScriptableObject.CreateInstance<FurnitureData>();
        data.itemId = def.id;
        data.itemName = def.title;
        data.description = def.description;
        data.itemType = ItemType.Furniture;
        data.category = ItemCategory.Other;
        data.source = ItemSource.Market;
        data.sellPrice = 0;
        data.icon = sprites[def.sprite];
        data.role = def.role;
        data.size = def.size;
        data.blocksMovement = def.solid;
        data.rotatable = def.Rotatable;
        data.pivotAtCenter = def.Center;
        data.storedWarning = def.warning;
        data.rotationSprites = def.Rotatable
            ? new[] { sprites[def.sprite], sprites[def.rotatedSprite] }
            : new[] { sprites[def.sprite] };
        data.partSprites = def.role == FurnitureRole.DiningTable
            ? TableParts.Select(p => sprites[p]).ToArray()
            : new Sprite[0];

        AssetDatabase.CreateAsset(data, path);
        return data;
    }

    private static void CreateDecorPrefab(GameObject source, FurnitureData data)
    {
        if (data.prefab != null)
        {
            return;
        }

        string path = $"{PrefabFolder}/{data.name}.prefab";
        GameObject copy = Object.Instantiate(source);
        try
        {
            copy.name = data.name;
            copy.SetActive(true);
            copy.transform.position = Vector3.zero;
            PlacedFurniture piece = copy.GetComponent<PlacedFurniture>();
            if (piece != null)
            {
                piece.Initialize(data, "");
            }
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(copy, path);
            data.prefab = prefab;
            EditorUtility.SetDirty(data);
        }
        finally
        {
            Object.DestroyImmediate(copy);
        }
    }

    private static void CreateManager(Tilemap ground, Tilemap obstacles, List<TileBase> floorTiles, Dictionary<string, GameObject> found, Transform decorRoot)
    {
        GameObject go = new GameObject("FurnitureManager");
        Undo.RegisterCreatedObjectUndo(go, UndoName);
        FurnitureManager manager = go.AddComponent<FurnitureManager>();

        SerializedObject serialized = new SerializedObject(manager);
        serialized.FindProperty("groundTilemap").objectReferenceValue = ground;
        serialized.FindProperty("obstaclesTilemap").objectReferenceValue = obstacles;
        SetArray(serialized.FindProperty("floorTiles"), floorTiles.Cast<Object>().ToArray());
        SetArray(serialized.FindProperty("entryPoints"), new Object[] { found["ShopEntryFront"].transform, found["ShopEntryBack"].transform });
        SetArray(serialized.FindProperty("reservedPoints"), new Object[] { found["DoorFrontInside"].transform, found["DoorBackInside"].transform });
        serialized.FindProperty("newPieceParent").objectReferenceValue = decorRoot;
        serialized.ApplyModifiedProperties();
    }

    private static void SetArray(SerializedProperty property, Object[] values)
    {
        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
        {
            property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }

    // ของกันทางที่ทับกันหลังจัดตรงช่อง (ให้ผู้ใช้ย้ายเอง)
    private static List<string> FindOverlaps(List<PlacedFurniture> pieces)
    {
        List<string> result = new List<string>();
        for (int i = 0; i < pieces.Count; i++)
        {
            for (int j = i + 1; j < pieces.Count; j++)
            {
                PlacedFurniture a = pieces[i];
                PlacedFurniture b = pieces[j];
                if (a.Data.blocksMovement == b.Data.blocksMovement && a.Footprint.Overlaps(b.Footprint))
                {
                    result.Add($"{a.name} + {b.name}");
                }
            }
        }
        return result;
    }

    private static void EnsureFolder(string parent, string folder)
    {
        if (!AssetDatabase.IsValidFolder($"{parent}/{folder}"))
        {
            AssetDatabase.CreateFolder(parent, folder);
        }
    }

    // หาวัตถุตามชื่อ รวมที่ปิดอยู่
    private static GameObject FindInScene(string objectName)
    {
        foreach (GameObject root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == objectName)
                {
                    return child.gameObject;
                }
            }
        }
        return null;
    }
}
