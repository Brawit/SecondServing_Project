using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

// [แผนขยายร้าน E1–E6 20 ธ.ค. / แก้งาน 2+3 20 ธ.ค. ค่ำ] เตรียมทุกอย่างของการขยายร้านและห้องนอน
// - [งาน 2+3] ผนังสูง 3 ช่องทุกห้อง + รูปทรงร้านใหม่ (Lv2 22x12 / Lv3 หน้าโค้ง / Lv4 แปดเหลี่ยม 26x22) อยู่ใน World_InteriorLevels.json
//   กดแล้วทาผังเลเวล 1 (ร้าน + ห้องนอน) ลงฉากด้วย ให้ Scene view เห็นผนัง 3 ช่องตรงกับตอนเล่น (Ctrl+Z ย้อนได้)
//   คิดค่าเลื่อนของติดผนังรายชิ้นทุกเลเวล + ตั้งประตูหน้าในร้านให้เลื่อนตามเลเวล + ตั้งปีกบ้านด้านนอกเป็น 0 (บ้านนอกไม่ขยายแล้ว)
// เมนู: Tools > Second Serving > Setup Shop Expansion
// - ผังห้อง: อ่าน Assets/Scripts/Editor/WorldMap/World_InteriorLevels.json (ร้าน 4 เลเวล + ห้องนอน 3 ขั้น ตัวอักษรเดียวกับ World_Interior.json)
//   → Assets/Construction/ShopExpansionLayouts.asset (สร้างใหม่ทับทุกครั้ง: เป็นข้อมูลที่ได้จาก JSON ล้วน)
// - งานช่างห้องนอน: Assets/Construction/house_upgrade_2 (25,000 / 1 วัน) และ house_upgrade_3 (80,000 / 2 วัน) มีแล้ว = ไม่ทับ
//   + ใส่ในรายการ Projects ของ ConstructionManager ถ้ายังไม่มี
// - เตียงคู่: ภาพ Assets/Sprites/Interior/Int_BedDouble.png → ข้อมูล Assets/Items/Furniture/DoubleBed.asset + prefab Assets/Prefabs/DoubleBed.prefab
//   (มีแล้ว = ไม่ทับ) + อัปเดต ItemDatabase (ใช้ในเซฟ)
// - ภาพปีกใหม่ด้านนอก: Assets/Sprites/World/Building_RestaurantWing_L2/L3/L4.png (ภาพชั่วคราว)
// - ฉาก: วัตถุ ShopExpansion (คอมโพเนนต์ ShopExpansion) + ลูก Building_RestaurantWing ใต้ Area_Land / มีแล้ว = ผูกค่าใหม่ทั้งหมด
//   ตำแหน่งเดิม (เลเวล 1) อ่านจากฉากตอนกด → ต้องกดตอนฉากยังเป็นห้องเลเวล 1 (ฉากปกติเป็นเลเวล 1 เสมอ เพราะการขยายเกิดตอนเล่นเท่านั้น)
// - ไม่ทา tile ในฉาก (ทาตอนเล่นตามเลเวล) / Ctrl+Z ย้อนส่วนฉากได้ (ไฟล์ที่สร้างไม่ถูกลบ) / ไม่บันทึกฉากให้เอง
public static class ShopExpansionBuilder
{
    private const string MenuPath = "Tools/Second Serving/Setup Shop Expansion";
    private const string DialogTitle = "Setup Shop Expansion";
    private const string UndoName = "Setup Shop Expansion";

    private const string LevelsJson = "World_InteriorLevels";
    private const string ConstructionFolder = "Assets/Construction";
    private const string LayoutsPath = ConstructionFolder + "/ShopExpansionLayouts.asset";
    private const string FurnitureFolder = "Assets/Items/Furniture";
    private const string BedDataPath = FurnitureFolder + "/Bed.asset";
    private const string DoubleBedDataPath = FurnitureFolder + "/DoubleBed.asset";
    private const string DoubleBedPrefabPath = "Assets/Prefabs/DoubleBed.prefab";
    private const string ItemDatabasePath = "Assets/ItemDatabase.asset";

    private const string ExpansionObjectName = "ShopExpansion";
    private const string WingName = "Building_RestaurantWing";
    private const string BuildingName = "Building_Restaurant_1";
    private const string AnnexName = "Building_RestaurantAnnex";
    private const string DecorRootName = "Interior_Decor";

    // ความกว้างตัวกันทางของตัวร้านเดิม (ช่อง) = ขอบขวาของร้านอยู่ที่ x + ครึ่งหนึ่ง
    private const float BuildingColliderWidth = 9f;

    // ของติดผนังบนของร้าน (เลื่อนขึ้นตามผนัง)
    private static readonly string[] ShopWallDecorNames = { "WallShelf_1", "WallShelf_2", "Lantern_1", "Window_1", "PaintingSea_1" };

    // ประตูหลังในห้องนอน (เลื่อนตามผนังซ้าย)
    private static readonly string[] BedroomDoorNames = { "DoorBackInside", "ShopEntryBack", "DoorSide_1" };

    // ของทางขวาของร้านด้านนอก (เลื่อนตามปีกใหม่)
    private static readonly string[] OutsideRightNames = { AnnexName, "DoorBackOutside", "OutsideBack" };

    // [งาน 2+3] ประตูหน้าในร้าน (เลื่อนไปกลางผนังล่างของห้องใหม่)
    private static readonly string[] FrontDoorNames = { "DoorFrontInside", "ShopEntryFront", "DoorSouth_1" };

    private static readonly string[] WingSpriteNames = { "", "Building_RestaurantWing_L2", "Building_RestaurantWing_L3", "Building_RestaurantWing_L4" };

    // ตัวอักษรในผัง (ตรงกับ WorldMoveInBuilder)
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

    [Serializable]
    private class LevelsData
    {
        public WorldBlockoutBuilder.AreaData[] shopLevels;
        public WorldBlockoutBuilder.AreaData[] bedroomLevels;
        public DoorOffset[] frontDoorOffsets;
    }

    // [งาน 2+3] ประตูหน้าเลื่อนกี่ช่องในแต่ละเลเวล
    [Serializable]
    private class DoorOffset
    {
        public int x;
        public int y;
    }

    private struct HouseDef
    {
        public string id;
        public string title;
        public string description;
        public int money;
        public int days;
        public int requiredHouseLevel;
    }

    // ผู้ใช้ตกลง 20 ธ.ค.: 25,000 / 1 วัน และ 80,000 / 2 วัน ใช้เงินอย่างเดียว (ช่องวัสดุว่างไว้ เฟส 3 ใส่ไม้/หิน)
    private static readonly HouseDef[] HouseDefs =
    {
        new HouseDef { id = "house_upgrade_2", title = "Bedroom Expansion (Level 2)", description = "A little more space to stretch out and decorate.", money = 25000, days = 1, requiredHouseLevel = 1 },
        new HouseDef { id = "house_upgrade_3", title = "Bedroom Expansion (Level 3)", description = "A big, comfy bedroom with plenty of space for your things. Comes with a double bed!", money = 80000, days = 2, requiredHouseLevel = 2 },
    };

    [MenuItem(MenuPath)]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            ShowMessage("Stop Play mode first. Nothing was changed.");
            return;
        }

        if (!EditorUtility.DisplayDialog(DialogTitle,
                "Set up the shop and bedroom expansion?\n\n" +
                "- Room layouts for shop level 1–4 and bedroom level 1–3 (walls 3 tiles tall)\n" +
                "- Repaints the level 1 shop and bedroom in the scene with the taller walls\n" +
                "- Bedroom upgrade jobs for the builder (25,000 / 80,000)\n" +
                "- Double Bed furniture + prefab\n" +
                "- ShopExpansion object and the new wing next to the restaurant\n\n" +
                "Existing jobs, Double Bed files and sprites are kept. The scene is not saved for you.", "Set Up", "Cancel"))
        {
            return;
        }

        string result;
        try
        {
            result = TryRun();
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            result = $"Stopped by an error: {exception.Message}\nPress Ctrl+Z to undo the scene changes.";
        }

        Debug.Log($"ShopExpansionBuilder:\n{result}");
        ShowMessage(result);
    }

    private static void ShowMessage(string message)
    {
        EditorUtility.DisplayDialog(DialogTitle, message, "OK");
    }

    // คืนข้อความสรุป (ผิดพลาดก่อนแตะอะไร = ข้อความบอกว่าไม่ได้เปลี่ยน)
    private static string TryRun()
    {
        // ---------- ตรวจให้ครบก่อนแตะอะไร ----------
        LevelsData levels = WorldBlockoutBuilder.LoadJson<LevelsData>(LevelsJson);
        if (levels == null || levels.shopLevels == null || levels.bedroomLevels == null || levels.shopLevels.Length == 0 || levels.bedroomLevels.Length == 0)
        {
            return $"{LevelsJson}.json was not found or is empty. Nothing was changed.";
        }

        foreach (WorldBlockoutBuilder.AreaData area in levels.shopLevels.Concat(levels.bedroomLevels))
        {
            string rowError = WorldBlockoutBuilder.ValidateRows(area, "ground", area.ground, GroundSymbols, true)
                ?? WorldBlockoutBuilder.ValidateRows(area, "detail", area.detail, DetailSymbols, true)
                ?? WorldBlockoutBuilder.ValidateRows(area, "solid", area.solid, SolidSymbols, true);
            if (rowError != null)
            {
                return $"{rowError} ({area.id}). Nothing was changed.";
            }
        }

        Grid grid = Object.FindFirstObjectByType<Grid>();
        Tilemap ground = WorldBlockoutBuilder.FindTilemap(grid, WorldBlockoutBuilder.GroundName);
        Tilemap obstacles = WorldBlockoutBuilder.FindTilemap(grid, WorldBlockoutBuilder.ObstaclesName);
        Tilemap detail = WorldBlockoutBuilder.FindTilemap(grid, WorldBlockoutBuilder.DetailName);
        if (ground == null || obstacles == null || detail == null)
        {
            return "Ground, Obstables or World_Detail was not found. Nothing was changed.";
        }

        GameObject world = GameObject.Find(WorldBlockoutBuilder.RootName);
        Transform land = world != null ? world.transform.Find("Area_Land") : null;
        Transform building = land != null ? land.Find(BuildingName) : null;
        if (building == null)
        {
            return $"'{WorldBlockoutBuilder.RootName}/Area_Land/{BuildingName}' was not found. Nothing was changed.";
        }

        FurnitureData bedData = AssetDatabase.LoadAssetAtPath<FurnitureData>(BedDataPath);
        if (bedData == null)
        {
            return $"{BedDataPath} was not found. Run Setup Furniture first. Nothing was changed.";
        }

        ConstructionManager constructionManager = Object.FindFirstObjectByType<ConstructionManager>(FindObjectsInactive.Include);
        if (constructionManager == null)
        {
            return "ConstructionManager was not found in the scene. Run Build Economy first. Nothing was changed.";
        }

        Sprite[] wingSprites = new Sprite[WingSpriteNames.Length];
        for (int i = 1; i < WingSpriteNames.Length; i++)
        {
            wingSprites[i] = WorldBlockoutBuilder.LoadObjectSprite(WingSpriteNames[i]);
            if (wingSprites[i] == null)
            {
                return $"Sprite '{WingSpriteNames[i]}' was not found in Assets/Sprites/World. Nothing was changed.";
            }
        }

        Sprite doubleBedSprite = WorldBlockoutBuilder.LoadObjectSprite("Int_BedDouble");
        if (doubleBedSprite == null)
        {
            return "Sprite 'Int_BedDouble' was not found in Assets/Sprites/Interior. Nothing was changed.";
        }

        List<string> report = new List<string>();
        List<string> missing = new List<string>();

        // ---------- ไฟล์ ----------
        RoomLayoutSet layouts = CreateLayouts(levels, report);
        CreateHouseUpgrades(constructionManager, report);
        CreateDoubleBed(bedData, doubleBedSprite, report);

        ItemDatabase database = AssetDatabase.LoadAssetAtPath<ItemDatabase>(ItemDatabasePath);
        if (database != null)
        {
            int count = database.RefreshFromProject();
            EditorUtility.SetDirty(database);
            report.Add($"ItemDatabase: {count} items.");
        }
        else
        {
            report.Add($"ItemDatabase not found at {ItemDatabasePath}. Press Find All Items on it yourself.");
        }
        AssetDatabase.SaveAssets();

        // ---------- ฉาก ----------
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(UndoName);
        int undoGroup = Undo.GetCurrentGroup();

        GameObject expansionObject = GameObject.Find(ExpansionObjectName);
        if (expansionObject == null)
        {
            expansionObject = new GameObject(ExpansionObjectName);
            Undo.RegisterCreatedObjectUndo(expansionObject, UndoName);
            report.Add("Created the ShopExpansion object.");
        }
        else
        {
            report.Add("ShopExpansion object already exists: references updated.");
        }

        ShopExpansion expansion = expansionObject.GetComponent<ShopExpansion>();
        if (expansion == null)
        {
            expansion = Undo.AddComponent<ShopExpansion>(expansionObject);
        }

        // ปีกใหม่ข้างร้าน (ลูกของ Area_Land ระดับเดียวกับตัวร้าน)
        float wingLeftX = building.position.x + BuildingColliderWidth * 0.5f;
        Transform wing = land.Find(WingName);
        if (wing == null)
        {
            GameObject wingObject = new GameObject(WingName);
            Undo.RegisterCreatedObjectUndo(wingObject, UndoName);
            wingObject.transform.SetParent(land, false);
            wing = wingObject.transform;
            report.Add("Created the new wing next to the restaurant (hidden at shop level 1).");
        }
        Undo.RecordObject(wing, UndoName);
        wing.position = new Vector3(wingLeftX, building.position.y, building.position.z);

        SpriteRenderer wingRenderer = wing.GetComponent<SpriteRenderer>();
        if (wingRenderer == null) wingRenderer = Undo.AddComponent<SpriteRenderer>(wing.gameObject);
        Undo.RecordObject(wingRenderer, UndoName);
        SpriteRenderer buildingRenderer = building.GetComponent<SpriteRenderer>();
        wingRenderer.sortingLayerID = buildingRenderer != null ? buildingRenderer.sortingLayerID : 0;
        wingRenderer.sortingOrder = WorldBlockoutBuilder.ObjectOrder;
        wingRenderer.sprite = null;
        wingRenderer.enabled = false;

        BoxCollider2D wingCollider = wing.GetComponent<BoxCollider2D>();
        if (wingCollider == null) wingCollider = Undo.AddComponent<BoxCollider2D>(wing.gameObject);
        Undo.RecordObject(wingCollider, UndoName);
        wingCollider.isTrigger = false;
        wingCollider.enabled = false;

        // ของในฉากที่เลื่อนตามเลเวล
        // [แขวนผนัง 22 ธ.ค.] ของที่แปลงเป็นเฟอร์นิเจอร์แล้ว = FurnitureManager เลื่อนให้ ไม่ผูกกลับเข้าระบบเลื่อนเก่า
        Transform[] wallDecor = FindAll(ShopWallDecorNames, missing)
            .Where(t => t != null && t.GetComponent<PlacedFurniture>() == null).ToArray();
        Transform[] doorParts = FindAll(BedroomDoorNames, missing);
        Transform[] rightParts = FindAll(OutsideRightNames, missing);
        Transform[] doorParts2 = FindAll(FrontDoorNames, missing);

        SerializedObject so = new SerializedObject(expansion);
        so.FindProperty("layouts").objectReferenceValue = layouts;
        so.FindProperty("groundTilemap").objectReferenceValue = ground;
        so.FindProperty("obstaclesTilemap").objectReferenceValue = obstacles;
        so.FindProperty("detailTilemap").objectReferenceValue = detail;
        SetTransforms(so, "shopWallDecor", "shopWallDecorBase", wallDecor);
        SetTransforms(so, "bedroomDoorParts", "bedroomDoorBase", doorParts);
        SetTransforms(so, "outsideRightParts", "outsideRightBase", rightParts);
        SetTransforms(so, "frontDoorParts", "frontDoorBase", doorParts2);

        // [งาน 2+3] ค่าเลื่อนประตูหน้าแต่ละเลเวล
        SerializedProperty doorOffsets = so.FindProperty("frontDoorOffsets");
        DoorOffset[] offsets = levels.frontDoorOffsets ?? new DoorOffset[0];
        doorOffsets.arraySize = offsets.Length;
        for (int i = 0; i < offsets.Length; i++)
        {
            doorOffsets.GetArrayElementAtIndex(i).vector2Value = new Vector2(offsets[i].x, offsets[i].y);
        }

        // [งาน 2+3] ค่าเลื่อนของติดผนังรายชิ้น = ช่องพื้นบนสุดของคอลัมน์นั้นในเลเวลนี้ − ในเลเวล 1
        List<Transform> decorFound = wallDecor.Where(t => t != null).ToList();
        SerializedProperty decorOffsets = so.FindProperty("shopWallDecorOffsets");
        decorOffsets.arraySize = decorFound.Count * levels.shopLevels.Length;
        for (int level = 0; level < levels.shopLevels.Length; level++)
        {
            for (int i = 0; i < decorFound.Count; i++)
            {
                float x = decorFound[i].position.x;
                int? baseTop = TopFloorY(levels.shopLevels[0], x);
                int? top = TopFloorY(levels.shopLevels[level], x);
                float offset = baseTop.HasValue && top.HasValue ? top.Value - baseTop.Value : 0f;
                decorOffsets.GetArrayElementAtIndex(level * decorFound.Count + i).floatValue = offset;
            }
        }

        // [งาน 2+3] บ้านด้านนอกไม่ขยายแล้ว = ปีกใหม่กว้าง 0 ทุกเลเวล
        SerializedProperty widths = so.FindProperty("wingWidths");
        for (int i = 0; i < widths.arraySize; i++)
        {
            widths.GetArrayElementAtIndex(i).intValue = 0;
        }
        so.FindProperty("wingRenderer").objectReferenceValue = wingRenderer;
        so.FindProperty("wingCollider").objectReferenceValue = wingCollider;
        so.FindProperty("wingLeftX").floatValue = wingLeftX;
        SerializedProperty spriteList = so.FindProperty("wingSprites");
        spriteList.arraySize = wingSprites.Length;
        for (int i = 0; i < wingSprites.Length; i++)
        {
            spriteList.GetArrayElementAtIndex(i).objectReferenceValue = wingSprites[i];
        }
        so.ApplyModifiedProperties();

        // [งาน 2+3] ทาผังเลเวล 1 (ผนัง 3 ช่อง) ลงฉาก ให้ Scene view ตรงกับตอนเล่น
        Undo.RegisterCompleteObjectUndo(ground, UndoName);
        Undo.RegisterCompleteObjectUndo(obstacles, UndoName);
        Undo.RegisterCompleteObjectUndo(detail, UndoName);
        foreach (RoomLayout layout in new[] { layouts.GetShop(1), layouts.GetBedroom(1) })
        {
            if (layout == null || !layout.IsValid) continue;
            ground.SetTilesBlock(layout.bounds, layout.ground);
            detail.SetTilesBlock(layout.bounds, layout.detail);
            obstacles.SetTilesBlock(layout.bounds, layout.solid);
            // [20 ธ.ค. ค่ำ] ล้างสีย้อมรายช่องที่ติดมาจากฉากเดิม (ผนังล่างแถวหน้าเคยย้อมน้ำตาลเข้ม)
            ShopExpansion.ClearTint(ground, layout.bounds);
            ShopExpansion.ClearTint(obstacles, layout.bounds);
            ShopExpansion.ClearTint(detail, layout.bounds);
        }

        // [20 ธ.ค. ค่ำ] ขยายกรอบกล้องในบ้านลงด้านล่าง: ร้านเลเวล 3–4 ผนังล่างอยู่ที่ขอบกรอบพอดี เลยโดน Hotbar บัง
        report.Add(ExtendInteriorCameraBounds(detail));
        EditorUtility.SetDirty(ground);
        EditorUtility.SetDirty(obstacles);
        EditorUtility.SetDirty(detail);
        report.Add("Repainted the level 1 shop and bedroom in the scene (walls 3 tiles tall).");

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(expansionObject.scene);
        Selection.activeGameObject = expansionObject;

        if (missing.Count > 0)
        {
            report.Add($"Not found (will not move with the room): {string.Join(", ", missing)}.");
        }
        report.Add("Save the scene (Ctrl+S) to keep it.");
        return string.Join("\n", report);
    }

    // ---------- ผังห้อง ----------

    private static RoomLayoutSet CreateLayouts(LevelsData levels, List<string> report)
    {
        Dictionary<char, TileBase> groundTiles = WorldBlockoutBuilder.PrepareTiles(GroundSymbols, Tile.ColliderType.None, true);
        Dictionary<char, TileBase> detailTiles = WorldBlockoutBuilder.PrepareTiles(DetailSymbols, Tile.ColliderType.None, false);
        Dictionary<char, TileBase> solidTiles = WorldBlockoutBuilder.PrepareTiles(SolidSymbols, Tile.ColliderType.Grid, false);

        RoomLayoutSet layouts = AssetDatabase.LoadAssetAtPath<RoomLayoutSet>(LayoutsPath);
        if (layouts == null)
        {
            layouts = ScriptableObject.CreateInstance<RoomLayoutSet>();
            AssetDatabase.CreateAsset(layouts, LayoutsPath);
        }

        layouts.shopLevels = levels.shopLevels.Select(a => ToLayout(a, groundTiles, detailTiles, solidTiles)).ToList();
        layouts.bedroomLevels = levels.bedroomLevels.Select(a => ToLayout(a, groundTiles, detailTiles, solidTiles)).ToList();
        EditorUtility.SetDirty(layouts);

        report.Add($"Room layouts: {layouts.shopLevels.Count} shop level(s), {layouts.bedroomLevels.Count} bedroom level(s) → {LayoutsPath}.");
        return layouts;
    }

    private static RoomLayout ToLayout(WorldBlockoutBuilder.AreaData area, Dictionary<char, TileBase> groundTiles,
        Dictionary<char, TileBase> detailTiles, Dictionary<char, TileBase> solidTiles)
    {
        return new RoomLayout
        {
            bounds = area.Bounds,
            ground = WorldBlockoutBuilder.ToBlock(area, area.ground, groundTiles),
            detail = WorldBlockoutBuilder.ToBlock(area, area.detail, detailTiles),
            solid = WorldBlockoutBuilder.ToBlock(area, area.solid, solidTiles),
        };
    }

    // ---------- งานช่างห้องนอน ----------

    private static void CreateHouseUpgrades(ConstructionManager manager, List<string> report)
    {
        List<ConstructionProject> created = new List<ConstructionProject>();
        foreach (HouseDef def in HouseDefs)
        {
            string path = $"{ConstructionFolder}/{def.id}.asset";
            ConstructionProject project = AssetDatabase.LoadAssetAtPath<ConstructionProject>(path);
            if (project != null)
            {
                report.Add($"{def.title}: already exists, kept.");
            }
            else
            {
                project = ScriptableObject.CreateInstance<ConstructionProject>();
                project.projectId = def.id;
                project.displayName = def.title;
                project.description = def.description;
                project.money = def.money;
                project.days = def.days;
                project.requiredShopLevel = 0;
                project.requiredHouseLevel = def.requiredHouseLevel;
                project.requiresFullReputation = false;
                project.effect = ConstructionEffect.HouseUpgrade;
                AssetDatabase.CreateAsset(project, path);
                report.Add($"{def.title}: created ({def.money:N0}, {def.days} day(s)).");
            }
            created.Add(project);
        }

        SerializedObject so = new SerializedObject(manager);
        SerializedProperty list = so.FindProperty("projects");
        int added = 0;
        foreach (ConstructionProject project in created)
        {
            bool found = false;
            for (int i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == project) { found = true; break; }
            }
            if (found) continue;

            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = project;
            added++;
        }
        if (added > 0)
        {
            so.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
            report.Add($"ConstructionManager: added {added} bedroom job(s).");
        }
        else
        {
            report.Add("ConstructionManager: bedroom jobs already in the list.");
        }
    }

    // ---------- เตียงคู่ ----------

    private static void CreateDoubleBed(FurnitureData bedData, Sprite sprite, List<string> report)
    {
        FurnitureData data = AssetDatabase.LoadAssetAtPath<FurnitureData>(DoubleBedDataPath);
        if (data == null)
        {
            // คัดลอกทุกช่องจากเตียงเดิม (หน้าที่ = เตียง, จุดหมุนกลาง ฯลฯ) แล้วเปลี่ยนเฉพาะที่ต่าง
            data = Object.Instantiate(bedData);
            data.name = "DoubleBed";
            data.itemId = "furn_double_bed";
            data.itemName = "Double Bed";
            data.nameTh = "";
            data.description = "Room to stretch out, roll over, and still keep the blanket. Sleep is serious business.";
            data.icon = sprite;
            data.size = new Vector2Int(3, 2);
            data.rotatable = false;
            data.rotationSprites = new[] { sprite };
            data.storedWarning = "";
            data.sellPrice = 0;
            data.prefab = null;
            AssetDatabase.CreateAsset(data, DoubleBedDataPath);
            report.Add("Double Bed: furniture data created (3 x 2).");
        }
        else
        {
            report.Add("Double Bed: furniture data already exists, kept.");
        }

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DoubleBedPrefabPath);
        if (prefab == null)
        {
            prefab = CreateDoubleBedPrefab(data, sprite);
            report.Add("Double Bed: prefab created.");
        }
        else
        {
            report.Add("Double Bed: prefab already exists, kept.");
        }

        if (data.prefab == null)
        {
            data.prefab = prefab;
            EditorUtility.SetDirty(data);
        }
    }

    // ตัวเตียง (จุดหมุนกลางพื้นที่ 3 x 2) + ตัวกด E นอน + ตัวกันทาง + ภาพ (ขอบล่างภาพ = ขอบล่างเตียง) + จุดตื่น (ย้ายตามเตียง)
    private static GameObject CreateDoubleBedPrefab(FurnitureData data, Sprite sprite)
    {
        GameObject root = new GameObject("DoubleBed");
        try
        {
            Vector2Int size = data.size;

            BoxCollider2D trigger = root.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(size.x, size.y);

            BoxCollider2D solid = root.AddComponent<BoxCollider2D>();
            solid.isTrigger = false;
            solid.size = new Vector2(size.x - 0.2f, size.y - 0.2f);

            root.AddComponent<Bed>();

            GameObject art = new GameObject("Art");
            art.transform.SetParent(root.transform, false);
            art.transform.localPosition = new Vector3(0f, -size.y * 0.5f, 0f);
            SpriteRenderer spriteRenderer = art.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = sprite;
            spriteRenderer.sortingOrder = WorldBlockoutBuilder.ObjectOrder;

            GameObject wakePoint = new GameObject("WakePoint");
            wakePoint.transform.SetParent(root.transform, false);
            wakePoint.transform.localPosition = new Vector3(size.x * 0.5f + 0.5f, -size.y * 0.5f + 0.5f, 0f);

            PlacedFurniture piece = root.AddComponent<PlacedFurniture>();
            piece.Initialize(data, "");
            piece.SetFollowers(new[] { wakePoint.transform });

            return PrefabUtility.SaveAsPrefabAsset(root, DoubleBedPrefabPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // ---------- [20 ธ.ค. ค่ำ] กรอบกล้องในบ้าน ----------

    private const string InteriorBoundsName = "CameraBounds_Shop";
    private const int BoundsExtraRows = 4;

    // ต่อกรอบกล้อง (Tilemap ของ CameraBounds_Shop) ลงไปอีก BoundsExtraRows แถว ใต้แถวล่างสุดเดิม + ทาความมืด (IntVoid) ตรงนั้น
    // กดซ้ำได้: ต่อจากแถวล่างสุดเดิมของตอนกดครั้งแรกเท่านั้น (จำจากแถวที่มี tile ล่างสุดตอนนี้ ถ้าต่อแล้วจะไม่ต่อเพิ่ม)
    private static string ExtendInteriorCameraBounds(Tilemap detail)
    {
        GameObject boundsObject = GameObject.Find(InteriorBoundsName);
        Tilemap bounds = boundsObject != null ? boundsObject.GetComponent<Tilemap>() : null;
        if (bounds == null)
        {
            return $"'{InteriorBoundsName}' (Tilemap) was not found. Camera bounds were not extended.";
        }

        bounds.CompressBounds();
        BoundsInt area = bounds.cellBounds;
        const int OriginalBottom = -65; // ขอบล่างเดิมของพื้นที่ภายในบ้าน (World_Interior.json)
        int targetBottom = OriginalBottom - BoundsExtraRows;
        if (area.yMin <= targetBottom)
        {
            return "Interior camera bounds already extended (kept).";
        }

        TileBase voidTile = AssetDatabase.LoadAssetAtPath<TileBase>($"{WorldBlockoutBuilder.TileFolder}/World_IntVoid.asset");
        Undo.RegisterCompleteObjectUndo(bounds, UndoName);
        int added = 0;
        for (int x = area.xMin; x < area.xMax; x++)
        {
            TileBase tile = bounds.GetTile(new Vector3Int(x, area.yMin, 0));
            if (tile == null) continue;
            for (int y = targetBottom; y < area.yMin; y++)
            {
                Vector3Int cell = new Vector3Int(x, y, 0);
                bounds.SetTile(cell, tile);
                if (detail != null && voidTile != null) detail.SetTile(cell, voidTile);
                added++;
            }
        }
        EditorUtility.SetDirty(bounds);
        return $"Interior camera bounds extended down by {area.yMin - targetBottom} row(s) ({added} cells).";
    }

    // ---------- ช่วย ----------

    // [งาน 2+3] ตำแหน่ง y (โลก) ของช่องพื้นบนสุดในคอลัมน์ที่ x นี้อยู่ ของผังนี้ ไม่มีพื้นในคอลัมน์นั้น = null
    // ช่องพื้น = ชั้นผนังว่าง ('.') และมี tile พื้น / แถวแรกในไฟล์ = แถวบนสุด
    private static int? TopFloorY(WorldBlockoutBuilder.AreaData area, float worldX)
    {
        int column = Mathf.FloorToInt(worldX) - area.x;
        if (column < 0 || column >= area.width) return null;
        for (int row = 0; row < area.height; row++)
        {
            if (area.solid[row][column] == '.' && area.ground[row][column] != '.')
            {
                return area.y + area.height - 1 - row;
            }
        }
        return null;
    }

    // หาวัตถุตามชื่อในฉาก (รวมที่ปิดอยู่) ไม่เจอ = null + ใส่ชื่อในรายการ missing
    private static Transform[] FindAll(string[] names, List<string> missing)
    {
        Transform[] result = new Transform[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            result[i] = FindInScene(names[i]);
            if (result[i] == null) missing.Add(names[i]);
        }
        return result;
    }

    private static void SetTransforms(SerializedObject so, string listName, string baseName, Transform[] targets)
    {
        List<Transform> found = targets.Where(t => t != null).ToList();
        SerializedProperty list = so.FindProperty(listName);
        SerializedProperty bases = so.FindProperty(baseName);
        list.arraySize = found.Count;
        bases.arraySize = found.Count;
        for (int i = 0; i < found.Count; i++)
        {
            list.GetArrayElementAtIndex(i).objectReferenceValue = found[i];
            bases.GetArrayElementAtIndex(i).vector2Value = found[i].position;
        }
    }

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
