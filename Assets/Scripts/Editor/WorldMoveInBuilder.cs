using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

// [V3 + V4] ย้ายของจริงจากลานเดิมเข้าโลกใหม่ + ตกแต่งภายในร้านและห้องนอน (ผู้ใช้ขอทำทีเดียว 10 ธ.ค.)
// เมนู: Tools > Second Serving > Move Restaurant Into World
// - ต้องมี World_Blockout ในฉากก่อน / กดได้ครั้งเดียว (มี Interior_Decor แล้ว = ไม่ทำอะไร)
// - หาวัตถุที่ปิดไว้ด้วย (ย้ายแล้วยังปิดเหมือนเดิม เช่น Zone_CornForest)
// - ย้าย: ประตูหน้า/หลังร้าน จุดโผล่ ตู้จดหมาย กระดานเมนู กล่องขาย เคาน์เตอร์ 4 ร้าน จุดตื่นหลังสลบ โซนของป่า 5 โซน
// - ภายใน (11 ธ.ค. ผู้ใช้ขอห้องเล็กลง): ร้าน 16 x 11 ช่อง + ห้องนอน 9 x 8 ช่องติดกัน / tile = พื้นกับผนังเท่านั้น
//   พรมและเฟอร์นิเจอร์ทุกชิ้นเป็นวัตถุแยกใต้ Interior_Decor (เตรียมไว้ให้ระบบผู้เล่นย้ายเฟอร์นิเจอร์ใน Task ถัดไป)
//   โต๊ะลูกค้า 2 ตัวแรกย้ายเข้าห้อง / Table_2Seats (2), (3) ปิดไว้ (เปิดตอนขยายร้านตามเลเวล)
// - prefab ที่เพิ่มภาพ (ลูกชื่อ Art) และปิดสี่เหลี่ยมเดิม: Table_2Seats, Stove, MailDesk — ส่วนนี้ Ctrl+Z ไม่ย้อน
// - ลานเดิมยังอยู่ในฉาก แต่ไม่มีทางเดินไปแล้ว / ไม่บันทึกฉากให้เอง
public static class WorldMoveInBuilder
{
    private const string MenuPath = "Tools/Second Serving/Move Restaurant Into World";
    private const string DialogTitle = "Move Into World";
    private const string UndoName = "Move Restaurant Into World";
    private const string DecorRootName = "Interior_Decor";
    private const string ArtName = "Art";
    private const int BuildingPropOrderOffset = 6; // ของที่วางชิดอาคารต้องวาดทับอาคาร (อาคาร = 5)

    private static readonly Dictionary<char, string> GroundSymbols = new Dictionary<char, string>
    {
        { 's', "IntShopFloor" },
        { 'r', "IntRoomFloor" },
        { 'k', "IntKitchenFloor" },
    };

    private static readonly Dictionary<char, string> DetailSymbols = new Dictionary<char, string>
    {
        { 'v', "IntVoid" },
    };

    private static readonly Dictionary<char, string> SolidSymbols = new Dictionary<char, string>
    {
        { 't', "IntWallTop" },
        { 's', "IntWallShop" },
        { 'r', "IntWallRoom" },
    };

    // tile ที่ของป่าห้ามงอกทับ
    private static readonly string[] NoSpawnTileNames = { "Road", "Plaza", "Bridge", "Stairs", "SteppingStones", "Shadow" };

    [Serializable]
    private class InteriorData : WorldBlockoutBuilder.AreaData
    {
        public FurnitureData[] furniture;
    }

    [Serializable]
    private class FurnitureData
    {
        public string name;
        public string sprite;
        public float x;
        public float y;
        public float w;
        public float h;
    }

    // ของในฉากที่ต้องย้าย: ชื่อ, ตำแหน่งใหม่, วางชิดอาคารไหม
    private class Move
    {
        public readonly string name;
        public readonly Vector2 position;
        public readonly bool againstBuilding;

        public Move(string name, float x, float y, bool againstBuilding = false)
        {
            this.name = name;
            position = new Vector2(x, y);
            this.againstBuilding = againstBuilding;
        }
    }

    private static readonly Move[] Moves =
    {
        // ที่ดินตัวเอง
        new Move("DoorFrontOutside", 149.5f, 78.5f),
        new Move("OutsideFront", 149.5f, 76.7f),
        new Move("DoorBackOutside", 155.5f, 78.5f),
        new Move("OutsideBack", 155.5f, 76.7f),
        new Move("Mailbox", 144.4f, 77.5f, true),
        new Move("PopularBoard", 146.3f, 77.6f, true),
        new Move("ShippingBox", 153.6f, 73.5f),
        // หมู่บ้าน
        new Move("GeneralStoreCounter", 156.65f, 32.85f, true),
        new Move("BookstoreCounter", 167.65f, 34.85f, true),
        new Move("BagShopCounter", 159.65f, 12.85f, true),
        new Move("HospitalWakePoint", 172.5f, 11.6f),
        // ทุ่งหญ้า
        new Move("BuilderCounter", 157.3f, -26.15f, true),
        // โซนของป่า
        new Move("Zone_Field", 165f, -67f),
        new Move("Zone_Orchard", 165f, -47f),
        new Move("Zone_MushroomForest", 143f, -50.5f),
        new Move("Zone_EggNest", 142f, -65.5f),
        new Move("Zone_CornForest", 139f, 57.9f),
        // ภายในร้าน
        new Move("DoorFrontInside", -72f, -59.6f),
        new Move("ShopEntryFront", -72f, -58.8f),
        new Move("ShopCounter", -75.5f, -50.5f),
        new Move("Stove", -74f, -50.47f),
        new Move("Table_2Seats", -76f, -55f),
        new Move("Table_2Seats (1)", -68f, -55f),
        // ห้องนอน
        new Move("MailDesk", -86.5f, -50.4f),
        new Move("Bed", -89.5f, -52f),
        new Move("BedWakePoint", -88.3f, -53.5f),
        new Move("DoorBackInside", -89.5f, -56.5f),
        new Move("ShopEntryBack", -88.5f, -56.5f),
    };

    // ของอื่นที่ต้องมีในฉากแต่ไม่ย้าย
    private static readonly string[] AlsoRequired =
    {
        "Table_2Seats (2)", "Table_2Seats (3)", "DayEndManager", "ForageSpawner", "CameraBounds_Land", "CameraBounds_Village",
    };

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
        catch (Exception exception)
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

    // คืนค่าข้อความผิดพลาด (null = สำเร็จ)
    private static string TryRun()
    {
        if (GameObject.Find(DecorRootName) != null)
        {
            return $"'{DecorRootName}' already exists. Nothing was changed.";
        }

        GameObject world = GameObject.Find(WorldBlockoutBuilder.RootName);
        Transform land = world != null ? world.transform.Find("Area_Land") : null;
        if (land == null)
        {
            return $"'{WorldBlockoutBuilder.RootName}/Area_Land' was not found. Run Build World Blockout first.";
        }

        // ---------- ตรวจให้ครบก่อนแตะฉาก ----------
        Dictionary<string, GameObject> found = new Dictionary<string, GameObject>();
        List<string> missing = new List<string>();
        foreach (string objectName in Moves.Select(m => m.name).Concat(AlsoRequired))
        {
            GameObject go = FindInScene(objectName);
            if (go == null)
            {
                missing.Add(objectName);
            }
            else
            {
                found[objectName] = go;
            }
        }
        if (missing.Count > 0)
        {
            return $"Not found in the scene: {string.Join(", ", missing)}.\nNothing was changed.";
        }

        Grid grid = UnityEngine.Object.FindFirstObjectByType<Grid>();
        Tilemap ground = WorldBlockoutBuilder.FindTilemap(grid, WorldBlockoutBuilder.GroundName);
        Tilemap obstacles = WorldBlockoutBuilder.FindTilemap(grid, WorldBlockoutBuilder.ObstaclesName);
        Tilemap detail = WorldBlockoutBuilder.FindTilemap(grid, WorldBlockoutBuilder.DetailName);
        if (ground == null || obstacles == null || detail == null)
        {
            return "Ground, Obstables or World_Detail was not found. Nothing was changed.";
        }

        InteriorData interior = WorldBlockoutBuilder.LoadJson<InteriorData>("World_Interior");
        if (interior == null || interior.furniture == null)
        {
            return "World_Interior.json was not found. Nothing was changed.";
        }
        string rowError = WorldBlockoutBuilder.ValidateRows(interior, "ground", interior.ground, GroundSymbols, true)
            ?? WorldBlockoutBuilder.ValidateRows(interior, "detail", interior.detail, DetailSymbols, true)
            ?? WorldBlockoutBuilder.ValidateRows(interior, "solid", interior.solid, SolidSymbols, true);
        if (rowError != null)
        {
            return $"{rowError}. Nothing was changed.";
        }

        Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        string[] extraSprites = { "Building_RestaurantAnnex", "Int_Table", "Int_Chair", "Int_Stove", "Int_CashDesk", "Int_Desk" };
        foreach (string spriteName in interior.furniture.Select(f => f.sprite).Concat(extraSprites).Distinct())
        {
            Sprite sprite = WorldBlockoutBuilder.LoadObjectSprite(spriteName);
            if (sprite == null)
            {
                return $"Sprite '{spriteName}' was not found. Nothing was changed.";
            }
            sprites[spriteName] = sprite;
        }

        TileBase[] noSpawnTiles = NoSpawnTileNames
            .Select(n => AssetDatabase.LoadAssetAtPath<TileBase>($"{WorldBlockoutBuilder.TileFolder}/World_{n}.asset"))
            .ToArray();
        if (noSpawnTiles.Any(t => t == null))
        {
            return "Some World tiles (Road, Stairs, ...) were not found. Nothing was changed.";
        }

        Dictionary<char, TileBase> groundTiles = WorldBlockoutBuilder.PrepareTiles(GroundSymbols, Tile.ColliderType.None, true);
        Dictionary<char, TileBase> detailTiles = WorldBlockoutBuilder.PrepareTiles(DetailSymbols, Tile.ColliderType.None, false);
        Dictionary<char, TileBase> solidTiles = WorldBlockoutBuilder.PrepareTiles(SolidSymbols, Tile.ColliderType.Grid, false);
        AssetDatabase.SaveAssets();

        // ---------- prefab (ไม่อยู่ใน Undo) ----------
        StyleTablePrefab(sprites["Int_Table"], sprites["Int_Chair"]);
        StylePrefab("Assets/Prefabs/Stove.prefab", sprites["Int_Stove"], -0.45f);
        StylePrefab("Assets/Prefabs/MailDesk.prefab", sprites["Int_Desk"], -0.5f);

        // ---------- ฉาก ----------
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(UndoName);
        int undoGroup = Undo.GetCurrentGroup();

        foreach (Move move in Moves)
        {
            MoveObject(found[move.name], move);
        }

        Collider2D landBounds = found["CameraBounds_Land"].GetComponent<Collider2D>();
        Collider2D villageBounds = found["CameraBounds_Village"].GetComponent<Collider2D>();
        SetReference(found["DoorFrontInside"].GetComponent<Door>(), "destinationCameraBounds", landBounds);
        SetReference(found["DoorBackInside"].GetComponent<Door>(), "destinationCameraBounds", landBounds);
        SetReference(found["DayEndManager"].GetComponent<DayEndManager>(), "hospitalCameraBounds", villageBounds);

        // ประตูใช้ภาพบนอาคาร / ในห้องแทนสี่เหลี่ยมขาวเดิม
        StyleDoor(found["DoorFrontOutside"], new Vector2(1.8f, 1f));
        StyleDoor(found["DoorBackOutside"], Vector2.one);
        StyleDoor(found["DoorFrontInside"], new Vector2(2f, 1f));
        StyleDoor(found["DoorBackInside"], Vector2.one);
        HideRenderer(found["Bed"]);

        // ห้องเลเวล 1 วางโต๊ะได้ 2 ตัว ตัวที่เหลือปิดไว้ (CustomerManager ไม่นับที่นั่งของวัตถุที่ปิดอยู่)
        foreach (string tableName in new[] { "Table_2Seats (2)", "Table_2Seats (3)" })
        {
            Undo.RecordObject(found[tableName], UndoName);
            found[tableName].SetActive(false);
        }

        ConnectForageSpawner(found["ForageSpawner"].GetComponent<ForageSpawner>(), detail, noSpawnTiles);
        AddAnnex(land, sprites["Building_RestaurantAnnex"]);
        StyleShopCounter(found["ShopCounter"], sprites["Int_CashDesk"]);

        // ทางเชื่อมชั่วคราวกับลานเดิม เลิกใช้
        DestroyIfFound("EdgeWarp_TestA");
        DestroyIfFound("Warp_Land_RestaurantDoor");
        DestroyIfFound("Arrive_Land_From_OldYard");

        // ทาภายใน
        Undo.RegisterCompleteObjectUndo(ground, UndoName);
        Undo.RegisterCompleteObjectUndo(obstacles, UndoName);
        Undo.RegisterCompleteObjectUndo(detail, UndoName);
        ground.SetTilesBlock(interior.Bounds, WorldBlockoutBuilder.ToBlock(interior, interior.ground, groundTiles));
        detail.SetTilesBlock(interior.Bounds, WorldBlockoutBuilder.ToBlock(interior, interior.detail, detailTiles));
        obstacles.SetTilesBlock(interior.Bounds, WorldBlockoutBuilder.ToBlock(interior, interior.solid, solidTiles));
        EditorUtility.SetDirty(ground);
        EditorUtility.SetDirty(obstacles);
        EditorUtility.SetDirty(detail);

        GameObject decorRoot = new GameObject(DecorRootName);
        Undo.RegisterCreatedObjectUndo(decorRoot, UndoName);
        foreach (FurnitureData data in interior.furniture)
        {
            CreateFurniture(decorRoot.transform, data, sprites[data.sprite]);
        }

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(grid.gameObject.scene);
        Selection.activeGameObject = decorRoot;

        Debug.Log($"WorldMoveInBuilder: Moved {Moves.Length} objects and placed {interior.furniture.Length} pieces of furniture.");
        ShowMessage($"Moved {Moves.Length} objects and placed {interior.furniture.Length} pieces of furniture.\nSave the scene (Ctrl+S) to keep it.");
        return null;
    }

    // ---------- ย้าย ----------

    private static void MoveObject(GameObject go, Move move)
    {
        Undo.RecordObject(go.transform, UndoName);
        go.transform.position = new Vector3(move.position.x, move.position.y, go.transform.position.z);
        PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);

        if (!move.againstBuilding)
        {
            return;
        }

        foreach (SpriteRenderer spriteRenderer in go.GetComponentsInChildren<SpriteRenderer>(true))
        {
            Undo.RecordObject(spriteRenderer, UndoName);
            spriteRenderer.sortingOrder += BuildingPropOrderOffset;
            PrefabUtility.RecordPrefabInstancePropertyModifications(spriteRenderer);
        }
    }

    private static void SetReference(Component component, string propertyName, UnityEngine.Object value)
    {
        SerializedObject serialized = new SerializedObject(component);
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null)
        {
            throw new InvalidOperationException($"{component.GetType().Name} has no field '{propertyName}'.");
        }
        property.objectReferenceValue = value;
        serialized.ApplyModifiedProperties();
    }

    private static void ConnectForageSpawner(ForageSpawner spawner, Tilemap detail, TileBase[] noSpawnTiles)
    {
        SetReference(spawner, "detailTilemap", detail);

        SerializedObject serialized = new SerializedObject(spawner);
        SerializedProperty list = serialized.FindProperty("noSpawnTiles");
        list.arraySize = noSpawnTiles.Length;
        for (int i = 0; i < noSpawnTiles.Length; i++)
        {
            list.GetArrayElementAtIndex(i).objectReferenceValue = noSpawnTiles[i];
        }
        serialized.ApplyModifiedProperties();
    }

    // ---------- หน้าตาของเดิม ----------

    private static void StyleDoor(GameObject door, Vector2 colliderSize)
    {
        HideRenderer(door);
        BoxCollider2D box = door.GetComponent<BoxCollider2D>();
        if (box != null)
        {
            Undo.RecordObject(box, UndoName);
            box.size = colliderSize;
        }
    }

    private static void HideRenderer(GameObject go)
    {
        SpriteRenderer spriteRenderer = go.GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            Undo.RecordObject(spriteRenderer, UndoName);
            spriteRenderer.enabled = false;
        }
    }

    // เคาน์เตอร์เปิดร้านเดิมเป็น Trigger เดินทะลุได้ → เพิ่มตัวกันทาง (Trigger เดิมยังใช้กด E)
    private static void StyleShopCounter(GameObject counter, Sprite sprite)
    {
        HideRenderer(counter);

        GameObject art = new GameObject(ArtName);
        Undo.RegisterCreatedObjectUndo(art, UndoName);
        art.transform.SetParent(counter.transform, false);
        art.transform.localPosition = new Vector3(0f, -0.5f, 0f);
        SpriteRenderer spriteRenderer = art.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = sprite;
        spriteRenderer.sortingOrder = 2;

        BoxCollider2D blocker = art.AddComponent<BoxCollider2D>();
        blocker.size = new Vector2(1f, 1f);
        blocker.offset = new Vector2(0f, 0.5f);
    }

    // ปีกข้างร้าน = ทางเข้าห้องนอน (ประตูหลังเดิม) / เอาลังไม้ตรงนั้นออก
    private static void AddAnnex(Transform land, Sprite sprite)
    {
        Transform crate = land.Find("Prop_Crate_1");
        if (crate != null)
        {
            Undo.DestroyObjectImmediate(crate.gameObject);
        }

        GameObject annex = new GameObject("Building_RestaurantAnnex");
        Undo.RegisterCreatedObjectUndo(annex, UndoName);
        annex.transform.SetParent(land, false);
        annex.transform.localPosition = new Vector3(25.5f, 23f, 23f * WorldBlockoutBuilder.DepthPerCell);

        SpriteRenderer spriteRenderer = annex.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = sprite;
        spriteRenderer.sortingOrder = WorldBlockoutBuilder.ObjectOrder;

        BoxCollider2D box = annex.AddComponent<BoxCollider2D>();
        box.size = new Vector2(3f, 3f);
        box.offset = new Vector2(0f, 1.5f);
    }

    private static void CreateFurniture(Transform parent, FurnitureData data, Sprite sprite)
    {
        GameObject go = new GameObject(data.name);
        go.transform.SetParent(parent, false);
        bool solid = data.w > 0f && data.h > 0f;
        go.transform.localPosition = new Vector3(data.x, data.y, solid ? data.y * WorldBlockoutBuilder.DepthPerCell : 0f);

        SpriteRenderer spriteRenderer = go.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = sprite;
        spriteRenderer.sortingOrder = solid ? WorldBlockoutBuilder.ObjectOrder : WorldBlockoutBuilder.FlatOrder;

        if (solid)
        {
            BoxCollider2D box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(data.w, data.h);
            box.offset = new Vector2(0f, data.h * 0.5f);
        }
    }

    // ---------- prefab ----------

    private static void StylePrefab(string path, Sprite sprite, float artY)
    {
        EditPrefab(path, root =>
        {
            DisableRenderers(root);
            AddArt(root, sprite, artY, 2, false);
        });
    }

    private static void StyleTablePrefab(Sprite table, Sprite chair)
    {
        EditPrefab("Assets/Prefabs/Table_2Seats.prefab", root =>
        {
            DisableRenderers(root);
            AddArt(root, table, -0.5f, 2, false);
            AddArt(root.Find("Seat_Left"), chair, -0.5f, 1, false);
            AddArt(root.Find("Seat_Right"), chair, -0.5f, 1, true);
        });
    }

    // มีลูกชื่อ Art แล้ว = ทำไปแล้ว ไม่แตะ
    private static void EditPrefab(string path, Action<Transform> edit)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            if (root.transform.Find(ArtName) == null)
            {
                edit(root.transform);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void DisableRenderers(Transform root)
    {
        foreach (SpriteRenderer spriteRenderer in root.GetComponentsInChildren<SpriteRenderer>(true))
        {
            spriteRenderer.enabled = false;
        }
    }

    private static void AddArt(Transform parent, Sprite sprite, float y, int order, bool flipX)
    {
        GameObject art = new GameObject(ArtName);
        art.transform.SetParent(parent, false);
        art.transform.localPosition = new Vector3(0f, y, 0f);
        SpriteRenderer spriteRenderer = art.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = sprite;
        spriteRenderer.sortingOrder = order;
        spriteRenderer.flipX = flipX;
    }

    // หาวัตถุตามชื่อในฉากที่เปิดอยู่ รวมวัตถุที่ปิดไว้ (GameObject.Find หาไม่เจอ เช่น Zone_CornForest ที่ผู้ใช้ปิดไว้)
    // ไม่แตะสถานะเปิด/ปิดของวัตถุ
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

    private static void DestroyIfFound(string objectName)
    {
        GameObject go = GameObject.Find(objectName);
        if (go != null)
        {
            Undo.DestroyObjectImmediate(go);
        }
    }
}
