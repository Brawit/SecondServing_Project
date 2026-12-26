using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

// [26 ธ.ค. ผู้ใช้] ย้ายบ้านลงทิศใต้ของที่ดิน (กดครั้งเดียว)
// เมนู: Tools > Second Serving > Move Home South
// - ทาที่ดินใหม่จาก WorldMap/World_HomeLandSouth.json: พื้นดินทั้งที่ หญ้าเฉพาะรอบบ้าน บ่อขนาดกลาง ไม่มีน้ำตก ทาง 1 ช่องไปกล่องขายของ
// - ย้ายบ้าน ประตู จุดโผล่ ถังไม้ ตู้จดหมาย ป้ายเมนู ลงใต้ 11 ช่องพร้อมกัน / กล่องขายของเป็นภาพใหม่ 2 x 2 ช่อง ทางขวาของบ้าน
// - ต้นไม้ หิน หญ้ารก ไม่วางในฉากแล้ว LandManager สุ่มให้ตอนเริ่มเกม (จำนวนอยู่ที่ LandManager > New Game Counts)
// - เปิดถนนซ้ายขวาของที่ดินและหมู่บ้าน (ป่าลึกและทางเลียบหาดยังปิด)
// - เซฟเดิมเปิดได้: ที่ดินถูกสุ่มใหม่ครั้งเดียว ของอย่างอื่นอยู่ครบ / Ctrl+Z ย้อนได้ / ไม่บันทึกฉากให้เอง
public static class HomeSouthBuilder
{
    private const string MenuPath = "Tools/Second Serving/Move Home South";
    private const string DialogTitle = "Move Home South";
    private const string UndoName = "Move Home South";
    private const string MapJson = "World_HomeLandSouth";
    private const string ClearableFolder = "Assets/Items/Clearables";
    private const string BinSprite = "Prop_ShippingBin";
    private const int LayoutVersion = 2;

    // บ้านเดิม → ใหม่
    private const float MoveY = -11f;
    private static readonly Rect OldHome = new Rect(140f, 72f, 20f, 18f);
    private static readonly string[] HomeObjects =
    {
        "Building_Restaurant_1", "Building_RestaurantAnnex", "Prop_Barrel_1",
        "DoorFrontOutside", "DoorBackOutside", "OutsideFront", "OutsideBack", "Mailbox", "PopularBoard",
    };

    private static readonly Vector2 BoxPosition = new Vector2(162f, 64.5f);
    private static readonly string[] OpenWarps = { "Warp_Land_West", "Warp_Land_East", "Warp_Village_West", "Warp_Village_East" };

    private static readonly RectInt HouseArea = new RectInt(144, 64, 15, 12);
    private static readonly RectInt[] KeepClear =
    {
        new RectInt(148, 55, 4, 6),   // ปากทางใต้
        new RectInt(149, 59, 14, 3),  // ข้างทางเดิน
        new RectInt(160, 60, 5, 7),   // รอบกล่องขายของ
        new RectInt(148, 61, 4, 4),   // หน้าประตูร้าน
        new RectInt(110, 70, 7, 4),   // ปากทางซ้าย
        new RectInt(183, 70, 7, 4),   // ปากทางขวา
    };

    // จำนวนของตอนเริ่มเกมใหม่ (ประมาณ 30% ของพื้นที่ว่าง)
    private static readonly (string id, int count)[] Counts =
    {
        ("tree_oak", 105), ("tree_maple", 60), ("boulder", 40), ("log", 26), ("stump", 30),
        ("sapling", 35), ("rock", 230), ("twigs", 220), ("tangleweed", 340),
    };

    [MenuItem(MenuPath)]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog(DialogTitle, "Stop Play mode first. Nothing was changed.", "OK");
            return;
        }

        const string question = "This repaints your land and moves the house, doors, mailbox, board and shipping box to the south.\n\n" +
            "Trees and stones are placed at random when you press Play. Old saves still work, but their land is shuffled once.\n\nContinue?";
        if (!EditorUtility.DisplayDialog(DialogTitle, question, "Continue", "Cancel")) return;

        string message;
        try
        {
            message = Build();
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            message = $"Stopped by an error: {exception.Message}\nPress Ctrl+Z to undo the scene changes.";
        }
        Debug.Log($"HomeSouthBuilder:\n{message}");
        EditorUtility.DisplayDialog(DialogTitle, message, "OK");
    }

    private static string Build()
    {
        // ---------- ตรวจให้ครบก่อนแตะอะไร ----------
        LandManager manager = Object.FindFirstObjectByType<LandManager>(FindObjectsInactive.Include);
        if (manager == null) return "LandManager was not found. Run Finish Phase 2 Setup first. Nothing was changed.";
        if (manager.LayoutVersion >= LayoutVersion) return "The home is already in the south. Nothing was changed.";

        Grid grid = Object.FindFirstObjectByType<Grid>();
        Tilemap ground = WorldBlockoutBuilder.FindTilemap(grid, WorldBlockoutBuilder.GroundName);
        Tilemap obstacles = WorldBlockoutBuilder.FindTilemap(grid, WorldBlockoutBuilder.ObstaclesName);
        Tilemap detail = WorldBlockoutBuilder.FindTilemap(grid, WorldBlockoutBuilder.DetailName);
        if (ground == null || obstacles == null || detail == null) return "Ground, Obstables or World_Detail tilemap was not found. Nothing was changed.";

        GameObject world = GameObject.Find(WorldBlockoutBuilder.RootName);
        Transform land = world != null ? world.transform.Find("Area_Land") : null;
        Transform warps = world != null ? world.transform.Find("Warps") : null;
        Transform decorRoot = land != null ? land.Find("Land_Decor") : null;
        Transform clearableRoot = land != null ? land.Find("Land_Clearables") : null;
        if (warps == null || decorRoot == null || clearableRoot == null) return "Area_Land, Land_Decor, Land_Clearables or Warps was not found. Nothing was changed.";

        List<Transform> homeObjects = new List<Transform>();
        Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (string objectName in HomeObjects)
        {
            Transform found = all.FirstOrDefault(t => t.name == objectName && OldHome.Contains((Vector2)t.position));
            if (found == null) return $"'{objectName}' was not found near the old house. Nothing was changed.";
            homeObjects.Add(found);
        }

        ShippingBox box = Object.FindFirstObjectByType<ShippingBox>(FindObjectsInactive.Include);
        BoxCollider2D boxCollider = box != null ? box.GetComponent<BoxCollider2D>() : null;
        if (boxCollider == null) return "ShippingBox (with a Box Collider 2D) was not found. Nothing was changed.";

        List<EdgeWarp> openWarps = new List<EdgeWarp>();
        foreach (string warpName in OpenWarps)
        {
            Transform warp = warps.Find(warpName);
            EdgeWarp edge = warp != null ? warp.GetComponent<EdgeWarp>() : null;
            if (edge == null) return $"'{warpName}' was not found. Nothing was changed.";
            openWarps.Add(edge);
        }

        List<ClearableData> kinds = new List<ClearableData>();
        foreach ((string id, int _) in Counts)
        {
            ClearableData data = AssetDatabase.LoadAssetAtPath<ClearableData>($"{ClearableFolder}/{id}.asset");
            if (data == null) return $"{ClearableFolder}/{id}.asset was not found. Nothing was changed.";
            kinds.Add(data);
        }

        WorldBlockoutBuilder.AreaData map = WorldBlockoutBuilder.LoadJson<WorldBlockoutBuilder.AreaData>(MapJson);
        if (map == null) return $"{MapJson}.json was not found. Nothing was changed.";
        string mapError = WorldBlockoutBuilder.ValidateRows(map, "ground", map.ground, WorldBlockoutBuilder.GroundSymbols, false)
            ?? WorldBlockoutBuilder.ValidateRows(map, "detail", map.detail, WorldBlockoutBuilder.DetailSymbols, true)
            ?? WorldBlockoutBuilder.ValidateRows(map, "solid", map.solid, WorldBlockoutBuilder.SolidSymbols, true);
        if (mapError != null) return $"{mapError}. Nothing was changed.";

        Sprite bin = WorldBlockoutBuilder.LoadObjectSprite(BinSprite);
        if (bin == null) return $"Sprite '{BinSprite}' was not found. Nothing was changed.";
        Dictionary<string, Sprite> decorSprites = new Dictionary<string, Sprite>();
        foreach (string spriteName in map.objects.Select(o => o.sprite).Distinct())
        {
            Sprite sprite = WorldBlockoutBuilder.LoadObjectSprite(spriteName);
            if (sprite == null) return $"Sprite '{spriteName}' was not found. Nothing was changed.";
            decorSprites[spriteName] = sprite;
        }

        Dictionary<char, TileBase> groundTiles = WorldBlockoutBuilder.PrepareTiles(WorldBlockoutBuilder.GroundSymbols, Tile.ColliderType.None, true);
        Dictionary<char, TileBase> detailTiles = WorldBlockoutBuilder.PrepareTiles(WorldBlockoutBuilder.DetailSymbols, Tile.ColliderType.None, false);
        Dictionary<char, TileBase> solidTiles = WorldBlockoutBuilder.PrepareTiles(WorldBlockoutBuilder.SolidSymbols, Tile.ColliderType.Grid, false);
        AssetDatabase.SaveAssets();

        // ---------- ฉาก ----------
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(UndoName);
        int undoGroup = Undo.GetCurrentGroup();

        Undo.RegisterCompleteObjectUndo(ground, UndoName);
        Undo.RegisterCompleteObjectUndo(obstacles, UndoName);
        Undo.RegisterCompleteObjectUndo(detail, UndoName);
        ground.SetTilesBlock(map.Bounds, WorldBlockoutBuilder.ToBlock(map, map.ground, groundTiles));
        detail.SetTilesBlock(map.Bounds, WorldBlockoutBuilder.ToBlock(map, map.detail, detailTiles));
        obstacles.SetTilesBlock(map.Bounds, WorldBlockoutBuilder.ToBlock(map, map.solid, solidTiles));

        int removed = clearableRoot.childCount;
        RemoveChildren(clearableRoot);
        RemoveChildren(decorRoot);
        foreach (WorldBlockoutBuilder.ObjectData decor in map.objects)
        {
            WorldBlockoutBuilder.CreateObject(decorRoot, decor, decorSprites[decor.sprite]);
            Undo.RegisterCreatedObjectUndo(decorRoot.GetChild(decorRoot.childCount - 1).gameObject, UndoName);
        }

        foreach (Transform home in homeObjects)
        {
            Undo.RecordObject(home, UndoName);
            home.position += new Vector3(0f, MoveY, 0f);
        }
        SetupBox(box, boxCollider, bin, homeObjects[0].GetComponent<SpriteRenderer>());

        foreach (EdgeWarp edge in openWarps)
        {
            SerializedObject warp = new SerializedObject(edge);
            warp.FindProperty("isLocked").boolValue = false;
            warp.ApplyModifiedProperties();
        }

        BindManager(manager, groundTiles['n'], detailTiles['l'], kinds);

        EditorUtility.SetDirty(ground);
        EditorUtility.SetDirty(obstacles);
        EditorUtility.SetDirty(detail);
        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
        Selection.activeGameObject = manager.gameObject;

        return $"New land painted: {map.objects.Length} flowers and pebbles, {removed} old objects removed.\n" +
            $"Moved south: {homeObjects.Count} home objects and the shipping box.\n" +
            $"Random objects on a new game: {Counts.Sum(c => c.count)}.\n" +
            $"Open roads: {openWarps.Count}/{OpenWarps.Length}.\n" +
            "The land looks empty until you press Play.\nSave the scene (Ctrl+S) to keep it.";
    }

    private static void RemoveChildren(Transform root)
    {
        for (int i = root.childCount - 1; i >= 0; i--) Undo.DestroyObjectImmediate(root.GetChild(i).gameObject);
    }

    // กล่องขายของ 2 x 2: ซ่อนสี่เหลี่ยมเดิม ใส่ภาพใหม่ ขยายตัวกันทาง และยกป้ายขึ้นพ้นฝา
    private static void SetupBox(ShippingBox box, BoxCollider2D boxCollider, Sprite sprite, SpriteRenderer look)
    {
        Transform root = box.transform;
        Undo.RecordObject(root, UndoName);
        root.position = new Vector3(BoxPosition.x, BoxPosition.y, root.position.z);

        Undo.RecordObject(boxCollider, UndoName);
        boxCollider.size = new Vector2(1.9f, 1.3f);
        boxCollider.offset = new Vector2(0f, 0.15f); // ขอบล่าง = ฐานกล่อง

        foreach (Transform child in root)
        {
            if (child.GetComponent<SpriteRenderer>() != null)
            {
                Undo.RecordObject(child.gameObject, UndoName);
                child.gameObject.SetActive(false);
            }
            else if (child is RectTransform label)
            {
                Undo.RecordObject(label, UndoName);
                label.anchoredPosition = new Vector2(label.anchoredPosition.x, 1.85f);
            }
        }

        GameObject art = new GameObject("Bin");
        Undo.RegisterCreatedObjectUndo(art, UndoName);
        art.transform.SetParent(root, false);
        art.transform.localPosition = new Vector3(0f, -0.5f, 0f);
        SpriteRenderer spriteRenderer = art.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = sprite;
        spriteRenderer.sortingOrder = WorldBlockoutBuilder.ObjectOrder;
        if (look != null)
        {
            spriteRenderer.sharedMaterial = look.sharedMaterial;
            spriteRenderer.sortingLayerID = look.sortingLayerID;
        }
    }

    private static void BindManager(LandManager manager, TileBase dirt, TileBase lawn, List<ClearableData> kinds)
    {
        SerializedObject so = new SerializedObject(manager);
        so.FindProperty("layoutVersion").intValue = LayoutVersion;
        SerializedProperty tillable = so.FindProperty("tillableGround");
        tillable.arraySize = 1;
        tillable.GetArrayElementAtIndex(0).objectReferenceValue = dirt;
        so.FindProperty("lawnTile").objectReferenceValue = lawn;
        so.FindProperty("houseArea").rectIntValue = HouseArea;

        SerializedProperty clear = so.FindProperty("keepClear");
        clear.arraySize = KeepClear.Length;
        for (int i = 0; i < KeepClear.Length; i++) clear.GetArrayElementAtIndex(i).rectIntValue = KeepClear[i];

        SerializedProperty counts = so.FindProperty("newGameCounts");
        counts.arraySize = Counts.Length;
        for (int i = 0; i < Counts.Length; i++)
        {
            SerializedProperty entry = counts.GetArrayElementAtIndex(i);
            entry.FindPropertyRelative("data").objectReferenceValue = kinds[i];
            entry.FindPropertyRelative("count").intValue = Counts[i].count;
        }

        so.FindProperty("maxLandObjects").intValue = 1200;
        so.FindProperty("cannotTillMessage").stringValue = "You can only dig the bare ground on your land.";
        so.ApplyModifiedProperties();
    }
}
