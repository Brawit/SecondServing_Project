using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

// [เฟส 2 ข้อ 4, 5, 6, 9] ตั้งค่าส่วนที่เหลือของเฟส 2 ในครั้งเดียว
// เมนู: Tools > Second Serving > Finish Phase 2 Setup
// 1. ไฟล์: เครื่องมือ 4 ชิ้น วัสดุ 3 ชนิด สิ่งกีดขวาง 10 ชนิด จดหมายแนบเครื่องมือ (มีไฟล์แล้ว = ไม่ทับค่าที่ปรับไว้) + อัปเดต ItemDatabase
// 2. บ้านด้านนอก: ผูกภาพ 4 เลเวลกับ ShopExpansion
// 3. ที่ดินใหม่ 80 x 65: ทาพื้น หน้าผา น้ำตก ลำธาร บ่อ สะพาน ทางเดิน จาก WorldMap/World_HomeLand.json
//    ลบต้นไม้ พุ่มไม้ ดอกไม้เดิมของที่ดิน (บ้าน ตู้จดหมาย กระดาน กล่องขาย อยู่ที่เดิม) + เลื่อนวาร์ปซ้ายขวา + ขยายกรอบกล้อง
// 4. ต้นไม้ ท่อนไม้ ตอไม้ในทุ่งและป่า = ตัดได้ (ไม่รวมต้นผลไม้ และต้นไม้ในหมู่บ้าน)
// 5. ปิดทางไปพื้นที่เฟส 3 (ภูเขา ชายหาด ป่าลึก) ด้วย Is Locked
// กดซ้ำได้: มี LandManager แล้ว = ไม่ทาที่ดินซ้ำ (ไม่ทับที่ผู้ใช้ทาเอง) ทำแค่ข้อ 1, 2, 4, 5 และผูกช่องใหม่
// Ctrl+Z ย้อนส่วนในฉากได้ (ไฟล์ที่สร้างไม่ถูกลบ) / ไม่บันทึกฉากให้เอง
public static class Phase2SetupBuilder
{
    private const string MenuPath = "Tools/Second Serving/Finish Phase 2 Setup";
    private const string DialogTitle = "Finish Phase 2 Setup";
    private const string UndoName = "Finish Phase 2 Setup";

    private const string MapJson = "World_HomeLand";
    private const string ToolFolder = "Assets/Items/Tools";
    private const string MaterialFolder = "Assets/Items/Materials";
    private const string ClearableFolder = "Assets/Items/Clearables";
    private const string LetterPath = "Assets/Letters/welcome_tools.asset";
    private const string ItemDatabasePath = "Assets/ItemDatabase.asset";

    private const string LandObjectName = "LandManager";
    private const string ClearableRootName = "Land_Clearables";
    private const string DecorRootName = "Land_Decor";

    // กรอบที่ดินเดิม (ล้างก่อนทาใหม่)
    private static readonly BoundsInt OldLand = new BoundsInt(130, 55, 0, 40, 30, 1);

    // ของเดิมในที่ดินที่ลบ (ขึ้นต้นด้วยคำเหล่านี้)
    private static readonly string[] OldLandPrefixes = { "Tree_", "Bush_", "Decor_", "Prop_Crate_" };

    // วาร์ปที่ต้องเลื่อนไปขอบใหม่ (ขึ้นต้นด้วยชื่อ → ตำแหน่งใหม่)
    private static readonly (string prefix, Vector2 position)[] MovedWarps =
    {
        ("Warp_Land_West", new Vector2(110.5f, 72f)),
        ("Arrive_Land_West", new Vector2(113.5f, 72f)),
        ("Warp_Land_East", new Vector2(189.5f, 72f)),
        ("Arrive_Land_East", new Vector2(186.5f, 72f)),
    };

    // ทางไปพื้นที่เฟส 3
    private static readonly string[] LockedWarps =
    {
        // [26 ธ.ค. ผู้ใช้] ภูเขาและชายหาดเปิดแล้ว (Move Home South)
        "Warp_Forest_West",                      // ป่าลึก
        "Warp_Forest_East",                      // ทางเลียบหาด
    };

    // พื้นที่ที่ต้นไม้ตัดได้ + ชื่อวัตถุ → ชนิด (เรียงชื่อยาวก่อน)
    private static readonly string[] WildAreas = { "Area_Meadow", "Area_Forest" };
    private static readonly (string prefix, string id)[] WildKinds =
    {
        ("Tree_OakAmber_", "tree_amber"), ("Tree_Oak_", "tree_oak"), ("Tree_Maple_", "tree_maple"), ("Log_", "log"), ("Stump_", "stump"),
    };

    [Serializable]
    private class HomeLandData : WorldBlockoutBuilder.AreaData
    {
        public ClearableSpot[] clearables;
    }

    [Serializable]
    private class ClearableSpot
    {
        public string kind;
        public int x;
        public int y;
        public int variant;
    }

    private class Assets
    {
        public readonly Dictionary<string, ItemData> items = new Dictionary<string, ItemData>();
        public readonly Dictionary<string, ClearableData> clearables = new Dictionary<string, ClearableData>();
        public LetterData letter;
    }

    [MenuItem(MenuPath)]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog(DialogTitle, "Stop Play mode first. Nothing was changed.", "OK");
            return;
        }

        bool landDone = Object.FindFirstObjectByType<LandManager>(FindObjectsInactive.Include) != null;
        string question = landDone
            ? "The new land is already here, so it will not be painted again.\nItems, house pictures, wild trees and locked roads will be checked and linked."
            : "This replaces your land with the new 80 x 65 map. Old trees and flowers on the land are removed. The house, mailbox, board and shipping box stay where they are.\n\nCommit first. Continue?";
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
        Debug.Log($"Phase2SetupBuilder:\n{message}");
        EditorUtility.DisplayDialog(DialogTitle, message, "OK");
    }

    private static string Build()
    {
        // ---------- ตรวจให้ครบก่อนแตะอะไร ----------
        Grid grid = Object.FindFirstObjectByType<Grid>();
        Tilemap ground = WorldBlockoutBuilder.FindTilemap(grid, WorldBlockoutBuilder.GroundName);
        Tilemap obstacles = WorldBlockoutBuilder.FindTilemap(grid, WorldBlockoutBuilder.ObstaclesName);
        Tilemap detail = WorldBlockoutBuilder.FindTilemap(grid, WorldBlockoutBuilder.DetailName);
        if (ground == null || obstacles == null || detail == null) return "Ground, Obstables or World_Detail tilemap was not found. Nothing was changed.";

        GameObject world = GameObject.Find(WorldBlockoutBuilder.RootName);
        Transform land = world != null ? world.transform.Find("Area_Land") : null;
        Transform warps = world != null ? world.transform.Find("Warps") : null;
        if (land == null || warps == null) return "World_Blockout/Area_Land or World_Blockout/Warps was not found. Nothing was changed.";

        ShopExpansion expansion = Object.FindFirstObjectByType<ShopExpansion>(FindObjectsInactive.Include);
        MailSystem mail = Object.FindFirstObjectByType<MailSystem>(FindObjectsInactive.Include);
        if (expansion == null || mail == null) return "ShopExpansion or MailSystem was not found in the scene. Nothing was changed.";

        GameObject boundsObject = GameObject.Find("CameraBounds_Land");
        PolygonCollider2D cameraBounds = boundsObject != null ? boundsObject.GetComponent<PolygonCollider2D>() : null;
        if (cameraBounds == null) return "CameraBounds_Land (Polygon Collider 2D) was not found. Nothing was changed.";

        LandManager manager = Object.FindFirstObjectByType<LandManager>(FindObjectsInactive.Include);
        HomeLandData map = null;
        Dictionary<string, Sprite> decorSprites = new Dictionary<string, Sprite>();
        if (manager == null)
        {
            map = WorldBlockoutBuilder.LoadJson<HomeLandData>(MapJson);
            if (map == null || map.clearables == null) return $"{MapJson}.json was not found. Nothing was changed.";
            string mapError = WorldBlockoutBuilder.ValidateRows(map, "ground", map.ground, WorldBlockoutBuilder.GroundSymbols, false)
                ?? WorldBlockoutBuilder.ValidateRows(map, "detail", map.detail, WorldBlockoutBuilder.DetailSymbols, true)
                ?? WorldBlockoutBuilder.ValidateRows(map, "solid", map.solid, WorldBlockoutBuilder.SolidSymbols, true);
            if (mapError != null) return $"{mapError}. Nothing was changed.";

            int taken = CountTilesOutside(ground, map.Bounds, OldLand) + CountTilesOutside(obstacles, map.Bounds, OldLand);
            if (taken > 0) return $"{taken} tile(s) are already painted where the land grows (outside the old land). Nothing was changed.";

            foreach (string spriteName in map.objects.Select(o => o.sprite).Distinct())
            {
                Sprite sprite = WorldBlockoutBuilder.LoadObjectSprite(spriteName);
                if (sprite == null) return $"Sprite '{spriteName}' was not found. Nothing was changed.";
                decorSprites[spriteName] = sprite;
            }
        }

        // ---------- ไฟล์ ----------
        List<string> report = new List<string>();
        Assets assets = CreateAssets(report);
        if (map != null)
        {
            string unknown = map.clearables.Select(c => c.kind).FirstOrDefault(kind => !assets.clearables.ContainsKey(kind));
            if (unknown != null) return $"{MapJson}.json uses an unknown object '{unknown}'. The scene was not changed.";
        }

        Dictionary<char, TileBase> groundTiles = WorldBlockoutBuilder.PrepareTiles(WorldBlockoutBuilder.GroundSymbols, Tile.ColliderType.None, true);
        Dictionary<char, TileBase> detailTiles = WorldBlockoutBuilder.PrepareTiles(WorldBlockoutBuilder.DetailSymbols, Tile.ColliderType.None, false);
        Dictionary<char, TileBase> solidTiles = WorldBlockoutBuilder.PrepareTiles(WorldBlockoutBuilder.SolidSymbols, Tile.ColliderType.Grid, false);
        AssetDatabase.SaveAssets();

        // ---------- ฉาก ----------
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(UndoName);
        int undoGroup = Undo.GetCurrentGroup();

        report.Add(ShopExpansionBuilder.BindExterior(expansion, land));
        report.Add(AddLetter(mail, assets.letter));

        SpriteRenderer building = land.GetComponentsInChildren<SpriteRenderer>(true).FirstOrDefault(r => r.name.StartsWith("Building_Restaurant"));
        Material material = building != null ? building.sharedMaterial : null;

        if (map != null)
        {
            Undo.RegisterCompleteObjectUndo(ground, UndoName);
            Undo.RegisterCompleteObjectUndo(obstacles, UndoName);
            Undo.RegisterCompleteObjectUndo(detail, UndoName);
            PaintLand(map, ground, detail, obstacles, groundTiles, detailTiles, solidTiles);

            int removed = RemoveOldObjects(land);
            Transform decorRoot = CreateRoot(land, DecorRootName, new Vector3(map.x, map.y, 0f));
            foreach (WorldBlockoutBuilder.ObjectData decor in map.objects)
            {
                WorldBlockoutBuilder.CreateObject(decorRoot, decor, decorSprites[decor.sprite]);
            }

            Transform clearableRoot = CreateRoot(land, ClearableRootName, Vector3.zero);
            foreach (ClearableSpot spot in map.clearables)
            {
                Clearable.Create(assets.clearables[spot.kind], spot.variant, new Vector2Int(map.x + spot.x, map.y + spot.y), clearableRoot, material, WorldBlockoutBuilder.ObjectOrder);
            }

            MoveWarps(warps, report);
            Undo.RecordObject(cameraBounds, UndoName);
            Vector2[] corners = { new Vector2(map.x, map.y), new Vector2(map.x + map.width, map.y), new Vector2(map.x + map.width, map.y + map.height), new Vector2(map.x, map.y + map.height) };
            cameraBounds.pathCount = 1;
            cameraBounds.SetPath(0, corners.Select(c => (Vector2)cameraBounds.transform.InverseTransformPoint(c) - cameraBounds.offset).ToArray());

            GameObject managerObject = new GameObject(LandObjectName);
            Undo.RegisterCreatedObjectUndo(managerObject, UndoName);
            manager = managerObject.AddComponent<LandManager>();
            SerializedObject created = new SerializedObject(manager);
            created.FindProperty("landArea").rectIntValue = new RectInt(map.x, map.y, map.width, map.height);
            created.ApplyModifiedPropertiesWithoutUndo();

            report.Add($"New land {map.width} x {map.height}: {map.clearables.Length} objects to clear, {map.objects.Length} flowers and grass ({removed} old objects removed).");
        }
        else
        {
            report.Add("New land: already there, not painted again.");
        }

        BindManager(manager, land, ground, obstacles, detail, groundTiles['a'], detailTiles['f'], assets, material);
        report.Add(SetupWildTrees(world.transform, assets));
        report.Add(LockRoads(warps));

        EditorUtility.SetDirty(ground);
        EditorUtility.SetDirty(obstacles);
        EditorUtility.SetDirty(detail);
        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
        Selection.activeGameObject = manager.gameObject;
        report.Add("Save the scene (Ctrl+S) to keep it.");
        return string.Join("\n", report);
    }

    // ---------- ไฟล์ข้อมูล ----------

    private static Assets CreateAssets(List<string> report)
    {
        Assets assets = new Assets();
        int created = 0;
        foreach (string folder in new[] { ToolFolder, MaterialFolder, ClearableFolder, "Assets/Letters" }) EnsureFolder(folder);

        // เครื่องมือ: Stamina ต่อครั้ง (เคียวไม่ใช้)
        AddItem(assets, ref created, "tool_axe", "Axe", ItemType.Tool, ToolKind.Axe, 2f, 0, "tool_axe", "Trees, logs, stumps and fallen branches. Hold the left mouse button to keep swinging.");
        AddItem(assets, ref created, "tool_hammer", "Hammer", ItemType.Tool, ToolKind.Hammer, 2f, 0, "tool_hammer", "Breaks stones. It also pats dug soil flat again, so mind your aim.");
        AddItem(assets, ref created, "tool_scythe", "Scythe", ItemType.Tool, ToolKind.Scythe, 0f, 0, "tool_scythe", "Sweeps three tiles of weeds at once. So light it costs no stamina.");
        AddItem(assets, ref created, "tool_hoe", "Hoe", ItemType.Tool, ToolKind.Hoe, 2f, 0, "tool_hoe", "Digs soil on your own land. The vegetables come later.");
        AddItem(assets, ref created, "mat_wood", "Wood", ItemType.Material, ToolKind.None, 0f, 2, "mat_wood", "Good, honest wood. Builders love it. So do splinters.");
        AddItem(assets, ref created, "mat_stone", "Stone", ItemType.Material, ToolKind.None, 0f, 2, "mat_stone", "Heavy, quiet and very dependable.");
        AddItem(assets, ref created, "mat_fiber", "Plant Fiber", ItemType.Material, ToolKind.None, 0f, 1, "mat_fiber", "Yesterday's weeds, today's string.");

        ItemData wood = assets.items["mat_wood"], stone = assets.items["mat_stone"], fiber = assets.items["mat_fiber"];
        Vector2 trunk = new Vector2(0.6f, 0.5f), low = new Vector2(0.6f, 0.4f);
        AddTree(assets, ref created, "tree_oak", "Tree_Oak", wood);
        AddTree(assets, ref created, "tree_maple", "Tree_Maple", wood);
        AddTree(assets, ref created, "tree_amber", "Tree_OakAmber", wood);
        AddClearable(assets, ref created, "stump", new[] { "Stump" }, ToolKind.Axe, 3, trunk, 0, Drop(wood, 2, 3));
        AddClearable(assets, ref created, "log", new[] { "Log" }, ToolKind.Axe, 3, new Vector2(0.9f, 0.5f), 0, Drop(wood, 3, 4));
        AddClearable(assets, ref created, "boulder", new[] { "Rock_Large" }, ToolKind.Hammer, 6, new Vector2(0.9f, 0.6f), 0, Drop(stone, 8, 12));
        AddClearable(assets, ref created, "rock", new[] { "Rock_Small" }, ToolKind.Hammer, 2, low, 12, Drop(stone, 1, 2));
        AddClearable(assets, ref created, "twigs", new[] { "Debris_Twigs_1", "Debris_Twigs_2" }, ToolKind.Axe, 1, low, 16, Drop(wood, 1, 1));
        AddClearable(assets, ref created, "tangleweed", new[] { "Debris_Tangleweed_1", "Debris_Tangleweed_2" }, ToolKind.Scythe, 1, low, 14, Drop(fiber, 1, 1));
        AddClearable(assets, ref created, "sapling", new[] { "Tree_Sapling" }, ToolKind.Axe, 1, new Vector2(0.4f, 0.4f), 4, Drop(wood, 1, 1), data =>
        {
            data.growsInto = new[] { assets.clearables["tree_oak"], assets.clearables["tree_maple"] };
            data.growDays = 10;
        });

        assets.letter = AssetDatabase.LoadAssetAtPath<LetterData>(LetterPath);
        if (assets.letter == null)
        {
            LetterData letter = ScriptableObject.CreateInstance<LetterData>();
            letter.letterId = "welcome_tools";
            letter.senderName = "The Builder";
            letter.senderSubtitle = "House by the woods";
            letter.subject = "For your land";
            letter.body = "Hello, neighbor!\n\n" +
                "So you're the one with the new restaurant. Your land has been asleep for years, and the last few storms left it in quite a state.\n\n" +
                "These are my old tools. They're yours now. The axe is for wood, the hammer is for stone, the scythe is for anything that grows faster than you'd like, and the hoe is for the day you want your own vegetables.\n\n" +
                "Fair warning: every now and then a big storm blows through and drops more branches in your yard. Don't take it personally. It does that to everyone.";
            letter.signOff = "Swing away,\nThe Builder";
            letter.trigger = LetterTrigger.FirstMorning;
            foreach (string id in new[] { "tool_axe", "tool_hammer", "tool_scythe", "tool_hoe" })
            {
                letter.attachments.Add(new LetterAttachment { kind = LetterAttachmentKind.Item, item = assets.items[id], amount = 1 });
            }
            AssetDatabase.CreateAsset(letter, LetterPath);
            assets.letter = letter;
            created++;
        }

        ItemDatabase database = AssetDatabase.LoadAssetAtPath<ItemDatabase>(ItemDatabasePath);
        if (database != null)
        {
            report.Add($"Files: {created} created, the rest kept. ItemDatabase has {database.RefreshFromProject()} items.");
            EditorUtility.SetDirty(database);
        }
        else
        {
            report.Add($"Files: {created} created. ItemDatabase was not found at {ItemDatabasePath}: press Find All Items on it yourself.");
        }
        return assets;
    }

    private static void AddItem(Assets assets, ref int created, string id, string itemName, ItemType type, ToolKind tool, float stamina, int price, string sprite, string description)
    {
        string path = $"{(type == ItemType.Tool ? ToolFolder : MaterialFolder)}/{id}.asset";
        ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
        if (item == null)
        {
            item = ScriptableObject.CreateInstance<ItemData>();
            item.itemId = id;
            item.itemName = itemName;
            item.itemType = type;
            item.toolKind = tool;
            item.toolStamina = stamina;
            item.sellPrice = price;
            item.icon = NeedSprite(sprite);
            item.description = description;
            AssetDatabase.CreateAsset(item, path);
            created++;
        }
        assets.items[id] = item;
    }

    private static void AddTree(Assets assets, ref int created, string id, string sprite, ItemData wood)
    {
        AddClearable(assets, ref created, id, new[] { sprite }, ToolKind.Axe, 6, new Vector2(0.6f, 0.5f), 0, Drop(wood, 4, 6), data =>
        {
            data.leavesStump = true;
            data.stumpSprite = NeedSprite("Stump");
            data.stumpHits = 3;
            data.stumpDrops = new List<ClearableDrop> { Drop(wood, 1, 2) };
        });
    }

    private static void AddClearable(Assets assets, ref int created, string id, string[] sprites, ToolKind tool, int hits, Vector2 blocker, int stormAmount, ClearableDrop drop, Action<ClearableData> more = null)
    {
        string path = $"{ClearableFolder}/{id}.asset";
        ClearableData data = AssetDatabase.LoadAssetAtPath<ClearableData>(path);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<ClearableData>();
            data.clearableId = id;
            data.sprites = sprites.Select(NeedSprite).ToArray();
            data.tool = tool;
            data.hits = hits;
            data.blockerSize = blocker;
            data.stormAmount = stormAmount;
            data.drops.Add(drop);
            more?.Invoke(data);
            AssetDatabase.CreateAsset(data, path);
            created++;
        }
        assets.clearables[id] = data;
    }

    private static ClearableDrop Drop(ItemData item, int min, int max)
    {
        return new ClearableDrop { item = item, min = min, max = max };
    }

    private static Sprite NeedSprite(string spriteName)
    {
        Sprite sprite = WorldBlockoutBuilder.LoadObjectSprite(spriteName);
        if (sprite == null) throw new InvalidOperationException($"Sprite '{spriteName}' was not found in Assets/Sprites.");
        return sprite;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int slash = path.LastIndexOf('/');
        AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
    }

    private static string AddLetter(MailSystem mail, LetterData letter)
    {
        SerializedObject so = new SerializedObject(mail);
        SerializedProperty list = so.FindProperty("letterLibrary");
        for (int i = 0; i < list.arraySize; i++)
        {
            if (list.GetArrayElementAtIndex(i).objectReferenceValue == letter) return "Tool letter: already in the mail system.";
        }
        list.arraySize++;
        list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = letter;
        so.ApplyModifiedProperties();
        return "Tool letter: arrives on the first morning you play.";
    }

    // ---------- ที่ดิน ----------

    private static void PaintLand(HomeLandData map, Tilemap ground, Tilemap detail, Tilemap obstacles,
        Dictionary<char, TileBase> groundTiles, Dictionary<char, TileBase> detailTiles, Dictionary<char, TileBase> solidTiles)
    {
        TileBase[] empty = new TileBase[OldLand.size.x * OldLand.size.y];
        foreach (Tilemap map2d in new[] { ground, detail, obstacles })
        {
            ShopExpansion.ClearTint(map2d, OldLand); // สีย้อมรายช่องเดิม (ถ้ามี) ไม่ให้ติดมากับพื้นใหม่
            map2d.SetTilesBlock(OldLand, empty);
        }

        ground.SetTilesBlock(map.Bounds, WorldBlockoutBuilder.ToBlock(map, map.ground, groundTiles));
        detail.SetTilesBlock(map.Bounds, WorldBlockoutBuilder.ToBlock(map, map.detail, detailTiles));
        obstacles.SetTilesBlock(map.Bounds, WorldBlockoutBuilder.ToBlock(map, map.solid, solidTiles));
    }

    private static int CountTilesOutside(Tilemap tilemap, BoundsInt area, BoundsInt except)
    {
        int count = 0;
        foreach (Vector3Int cell in area.allPositionsWithin)
        {
            if (!except.Contains(cell) && tilemap.HasTile(cell)) count++;
        }
        return count;
    }

    private static int RemoveOldObjects(Transform land)
    {
        List<GameObject> old = new List<GameObject>();
        foreach (Transform child in land)
        {
            if (OldLandPrefixes.Any(prefix => child.name.StartsWith(prefix))) old.Add(child.gameObject);
        }
        foreach (GameObject go in old) Undo.DestroyObjectImmediate(go);
        return old.Count;
    }

    private static Transform CreateRoot(Transform land, string rootName, Vector3 worldPosition)
    {
        GameObject root = new GameObject(rootName);
        Undo.RegisterCreatedObjectUndo(root, UndoName);
        root.transform.SetParent(land, false);
        root.transform.position = worldPosition;
        return root.transform;
    }

    private static void MoveWarps(Transform warps, List<string> report)
    {
        foreach ((string prefix, Vector2 position) in MovedWarps)
        {
            bool found = false;
            foreach (Transform warp in warps)
            {
                if (!warp.name.StartsWith(prefix)) continue;
                Undo.RecordObject(warp, UndoName);
                warp.position = new Vector3(position.x, position.y, warp.position.z);
                found = true;
            }
            if (!found) report.Add($"Not found: {prefix}. Move it to ({position.x}, {position.y}) yourself.");
        }
    }

    private static void BindManager(LandManager manager, Transform land, Tilemap ground, Tilemap obstacles, Tilemap detail,
        TileBase grass, TileBase soil, Assets assets, Material material)
    {
        SerializedObject so = new SerializedObject(manager);
        so.FindProperty("groundTilemap").objectReferenceValue = ground;
        so.FindProperty("obstaclesTilemap").objectReferenceValue = obstacles;
        so.FindProperty("detailTilemap").objectReferenceValue = detail;
        so.FindProperty("soilTile").objectReferenceValue = soil;
        so.FindProperty("clearableRoot").objectReferenceValue = land.Find(ClearableRootName);
        so.FindProperty("decorRoot").objectReferenceValue = land.Find(DecorRootName);
        so.FindProperty("spriteMaterial").objectReferenceValue = material;
        if (manager.LayoutVersion == 0) SetList(so.FindProperty("tillableGround"), new Object[] { grass }); // ย้ายบ้านแล้วขุดได้เฉพาะพื้นดิน
        SetList(so.FindProperty("catalog"), assets.clearables.Values.Cast<Object>().ToArray());
        so.ApplyModifiedProperties();
    }

    private static void SetList(SerializedProperty list, Object[] values)
    {
        list.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    // ---------- ต้นไม้ในป่า ----------

    private static string SetupWildTrees(Transform world, Assets assets)
    {
        int added = 0, kept = 0;
        foreach (string areaName in WildAreas)
        {
            Transform area = world.Find(areaName);
            if (area == null) continue;

            foreach (Transform child in area)
            {
                string id = WildKinds.FirstOrDefault(kind => child.name.StartsWith(kind.prefix)).id;
                if (id == null || child.GetComponent<SpriteRenderer>() == null) continue;
                if (child.GetComponent<Clearable>() != null)
                {
                    kept++;
                    continue;
                }
                Clearable clearable = Undo.AddComponent<Clearable>(child.gameObject);
                clearable.SetupWorld(assets.clearables[id], $"{areaName}/{child.name}");
                EditorUtility.SetDirty(clearable);
                added++;
            }
        }
        return $"Meadow and forest: {added} trees and logs can be cut now ({kept} already set).";
    }

    // ---------- ทางเฟส 3 ----------

    private static string LockRoads(Transform warps)
    {
        int locked = 0;
        foreach (string warpName in LockedWarps)
        {
            Transform warp = warps.Find(warpName);
            EdgeWarp edge = warp != null ? warp.GetComponent<EdgeWarp>() : null;
            if (edge == null) continue;
            SerializedObject so = new SerializedObject(edge);
            so.FindProperty("isLocked").boolValue = true;
            so.ApplyModifiedProperties();
            locked++;
        }
        return $"Roads to phase 3 areas: {locked}/{LockedWarps.Length} locked (untick Is Locked on the warp to walk there).";
    }
}
