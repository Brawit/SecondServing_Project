using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

// [V2 หมู่บ้าน รุ่น 2] วางรายละเอียดหมู่บ้าน Lanternrest ขนาด 65 x 50 ช่อง (x 118–182, y -3–46) ตามที่ผู้ใช้ขอขยาย 10 ธ.ค.
// เมนู: Tools > Second Serving > Build Village Blockout
// - พื้น ถนน ลาน สะพาน แปลงผัก = tile บน Ground (เดินได้) / น้ำ พุ่มไม้ กอไผ่ = tile บน Obstables (เดินไม่ได้)
// - อาคาร 11 หลัง + ของตกแต่ง = วัตถุแยกชิ้นใต้ Village_Blockout ชิ้นละ 1 ภาพ (คลิกแล้วลากย้ายได้ทั้งหลัง)
// - ภาพอยู่ใน Assets/Sprites/Village (16 พิกเซลต่อช่อง) เปิดใน Aseprite แล้วบันทึกทับไฟล์เดิม = เปลี่ยนในเกมทันที
// - กดได้ครั้งเดียว: มีรุ่น 2 แล้ว หรือมี tile อื่นในกรอบ = ไม่ทำอะไร / เจอรุ่น 1 (60 x 45) = เอาออกแล้ววางรุ่น 2 แทน
// - ปรับ CameraBounds_Village ให้เท่าขนาดใหม่ และเลื่อนแถบทดสอบ V1 ไปที่ขอบเหนือใหม่ (ถ้ายังมีอยู่)
// - ไม่แตะ tile นอกกรอบ ไม่ย้ายเคาน์เตอร์ (V4) ไม่วางแถบวาร์ปจริง (V3) ไม่บันทึกฉากให้เอง
// - tile สีอยู่ใน Assets/Tiles/Blockout (มีไฟล์อยู่แล้ว = ใช้ของเดิม ไม่ทับรูปที่ผู้ใช้เปลี่ยนไว้)
// - Ctrl+Z ย้อนการวางในฉากได้ทั้งหมด (ไฟล์ tile ที่สร้างใหม่ไม่ถูกลบ)
public static class VillageBlockoutBuilder
{
    private const string MenuPath = "Tools/Second Serving/Build Village Blockout";
    private const string DialogTitle = "Village Blockout";
    private const string UndoName = "Build Village Blockout";
    private const string RootName = "Village_Blockout";
    private const string GroundName = "Ground";
    private const string ObstaclesName = "Obstables"; // ชื่อในฉากสะกดแบบนี้
    private const string TileFolderParent = "Assets/Tiles";
    private const string TileFolderName = "Blockout";
    private const string TileFolder = TileFolderParent + "/" + TileFolderName;
    private const string TileSpritePath = "Assets/Tiles/Square_Placeholder.png";
    private const string ArtFolder = "Assets/Sprites/Village";
    private const int PixelsPerUnit = 16;
    private const string CameraBoundsName = "CameraBounds_Village";
    private const string TestWarpName = "EdgeWarp_TestB";
    private const string TestArriveName = "Test_VillageArrive";

    // มุมซ้ายล่างของหมู่บ้านในฉาก + ขนาด (ครอบพื้นที่ Village เดิม 120, 0 ขนาด 60 x 45 ทั้งหมด)
    private const int OriginX = 118;
    private const int OriginY = -3;
    private const int Width = 65;
    private const int Height = 50;

    // กรอบของรุ่น 1 (ใช้ตอนแทนที่)
    private static readonly RectInt OldVillage = new RectInt(120, 0, 60, 45);

    // ลำดับการวาด (Ground -10, Obstables -5, ผู้เล่น 0)
    private const int BodyOrder = -4;
    private const int LabelOrder = -3;

    private static readonly Color DarkLabelColor = new Color(0.22f, 0.14f, 0.08f);
    private static readonly Color LightLabelColor = new Color(1f, 0.96f, 0.86f);

    // ของ 1 ชิ้น: รหัส, ชื่อไฟล์ภาพ, ป้าย (ว่าง = ไม่มีป้าย), ช่องซ้ายล่าง (นับจากมุมหมู่บ้าน), ขนาดช่องที่กันทางเดิน, ความสูงป้ายจากขอบล่าง
    private class Item
    {
        public readonly string id;
        public readonly string art;
        public readonly string label;
        public readonly RectInt rect;
        public readonly float labelY;

        public Item(string id, string art, string label, int x, int y, int w, int h, float labelY)
        {
            this.id = id;
            this.art = art;
            this.label = label;
            rect = new RectInt(x, y, w, h);
            this.labelY = labelY;
        }
    }

    // ชนิด tile: ตัวอักษรในผัง, ชื่อไฟล์, สี, กันทางเดินไหม
    private class TileKind
    {
        public readonly char symbol;
        public readonly string fileName;
        public readonly Color color;
        public readonly bool solid;

        public TileKind(char symbol, string fileName, Color color, bool solid)
        {
            this.symbol = symbol;
            this.fileName = fileName;
            this.color = color;
            this.solid = solid;
        }
    }

    private static readonly TileKind[] TileKinds =
    {
        new TileKind('.', "Blockout_Grass",      new Color(0.59f, 0.77f, 0.43f), false),
        new TileKind('r', "Blockout_Road",       new Color(0.84f, 0.73f, 0.53f), false),
        new TileKind('p', "Blockout_Plaza",      new Color(0.89f, 0.84f, 0.73f), false),
        new TileKind('b', "Blockout_Bridge",     new Color(0.59f, 0.41f, 0.24f), false),
        new TileKind('f', "Blockout_RiceField",  new Color(0.77f, 0.81f, 0.38f), false),
        new TileKind('h', "Blockout_HerbGarden", new Color(0.47f, 0.67f, 0.35f), false),
        new TileKind('v', "Blockout_FlowerBed",  new Color(0.89f, 0.59f, 0.67f), false),
        new TileKind('~', "Blockout_Water",      new Color(0.36f, 0.62f, 0.83f), true),
        new TileKind('#', "Blockout_Hedge",      new Color(0.20f, 0.38f, 0.22f), true),
        new TileKind('B', "Blockout_Bamboo",     new Color(0.36f, 0.59f, 0.27f), true),
    };

    // ผังหมู่บ้าน 65 x 50 ช่อง (แถวบนสุด = ทิศเหนือ)
    private static readonly string[] Map =
    {
        "##############################rrrr###############################",
        "###########...############...#rrrr############...############..##",
        "#####..........##########.....rrrr.#####...#......##########...##",
        "####..................#.......rrrr..###.................###....##",
        "###..........................rrrrr.............................##",
        "##...........................rrrrr.............................##",
        "#..................BBBB.....rrrrrr.............................##",
        "#..................BBBBBB..rrrrrrr..............................#",
        "##.................BBBBBB..rrrrrr...............................#",
        "##.................BBBB....rrrrr................................#",
        "##.........................rrrrr................................#",
        "##.....................rrrrrrrrr...............................##",
        "##......vv.rrrrrrrrrrrrrrrrrrrrr..............rrrrrrrr........###",
        "###........rrrrrrrrrrrrr...rrrrrr.............rrrrrrrr........###",
        "####........................rrrrrrrrrrrrrrrrrrrr..............###",
        "####.ffffffffff.............rrrrrrrrrrrrrrrrrrrr...............##",
        "###..ffffffffff..fffffff....rrrrr....hhhhhh....................##",
        "###..ffffffffff..fffffff.....rrrrr...hhhhhh...................###",
        "###..ffffffffff..fffffff....pppppppp.hhhhhh...................###",
        "###..ffffffffff..fffffff.pppppppppppppp.......................###",
        "#####...................pppppppppppppppp....................#####",
        "#####..................pppppppppppppppppp............vv.rrvv#####",
        "rrrrrrrrrrrrrr....rrrrpppppppppppppppppppprrrr...rrrrrrrrrrrrrrrr",
        "rrrrrrrrrrrrrrrrrrrrrrpppppppppppppppppppprrrrrrrrrrrrrrrrrrrrrrr",
        "rrrrrrrrrrrrrrrrrrrrrrpppppppppppppppppppprrrrrrrrrrrrrrrrrrrrrrr",
        "rrrrrrrrrrrrrrrrrrrrrrpppppppppppppppppppprrrrrrrrrrrrrrrrrrrrrrr",
        "#####......rrrrrrrrrr..pppppppppppppppppp..rrrrrrrrrr.......#####",
        "#####.........rr........pppppppppppppppp....................#####",
        "###...........rr.........pppppppppppppp........................##",
        "###...........rr............pppppppp...........................##",
        "####..........rr..............rrrrrr...........................##",
        "####..........rr..............rrrrrr...........................##",
        "####..........rr...............rrrrrr.........................###",
        "###...vv.rrrrrrr...............rrrrrr........................####",
        "##.......rrrrrrr................rrrrrrrrrrrrrrrrrrrrrrrr......###",
        "##..................vv.rrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrr......###",
        "##.....................rrrrrrrrrrrrrr..........................##",
        "##..........................rrrrrrrr...........................##",
        "##......................rrrrrrrrrrr............................##",
        "#.....................rrrrrrr.rrrrr............................##",
        "#....................rrrr.....rrrrrrrr.........................##",
        "##..................rrrr......rrrrrrrrrrr......................##",
        "###.......vv.rrrrrrrrrr.......rrrr..rrrrrrrrrrrrrrvv............#",
        "####.........rrrrrrrr.........rrrr.....rrrrrrrrrrr..............#",
        "####...........~~~~~~~~~~~~~~~bbbb~~................~~~~~~~~~~~~~",
        "~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~bbbb~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~",
        "~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~bbbb~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~",
        "~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~bbbb~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~",
        "~~~~~~~~~~~~~~~###############rrrr##~~~~~~~~~~~~~~~~#############",
        "##############################rrrr###############################",
    };

    // อาคาร 11 หลัง (ร้านค้า 4 + บ้าน 7) ประตูอยู่กลางด้านล่าง
    private static readonly Item[] Buildings =
    {
        new Item("GeneralStore", "Building_GeneralStore", "General Store", 37, 36, 9, 7, 3.55f),
        new Item("Bookstore", "Building_Bookstore", "Bookstore", 48, 38, 9, 7, 3.55f),
        new Item("BagShop", "Building_BagShop", "Bag Shop", 40, 16, 9, 7, 3.55f),
        new Item("Clinic", "Building_Clinic", "Clinic", 50, 16, 9, 7, 3.55f),
        new Item("House1", "Building_House1", "House 1", 8, 38, 7, 6, 5.3f),
        new Item("House2", "Building_House2", "House 2", 53, 29, 7, 6, 5.3f),
        new Item("House3", "Building_House3", "House 3", 44, 28, 7, 6, 5.3f),
        new Item("House4", "Building_House4", "House 4", 6, 17, 7, 6, 5.3f),
        new Item("House5", "Building_House5", "House 5", 20, 15, 7, 6, 5.3f),
        new Item("House6", "Building_House6", "House 6", 10, 8, 7, 6, 5.3f),
        new Item("House7", "Building_House7", "House 7", 45, 8, 7, 6, 5.3f),
    };

    // ของตกแต่ง + ที่กั้นถนนไปพื้นที่เฟส 3
    private static readonly Item[] Props =
    {
        new Item("Fountain", "Prop_Fountain", "", 30, 24, 4, 4, 0f),
        new Item("NoticeBoard", "Prop_NoticeBoard", "Notice Board", 25, 28, 2, 1, 1.95f),
        new Item("MarketStall1", "Prop_MarketStall1", "Market", 24, 22, 2, 1, 2.45f),
        new Item("MarketStall2", "Prop_MarketStall2", "", 27, 20, 2, 1, 0f),
        new Item("MarketStall3", "Prop_MarketStall3", "", 37, 21, 2, 1, 0f),
        new Item("Bench1", "Prop_Bench", "", 27, 30, 2, 1, 0f),
        new Item("Bench2", "Prop_Bench", "", 35, 30, 2, 1, 0f),
        new Item("Well", "Prop_Well", "Well", 56, 10, 2, 2, 2.95f),
        new Item("ChickenCoop", "Prop_ChickenCoop", "Chicken Coop", 5, 11, 3, 2, 3.2f),
        new Item("Scarecrow", "Prop_Scarecrow", "", 16, 33, 1, 1, 0f),
        new Item("Shrine", "Prop_Shrine", "Shrine", 26, 44, 2, 2, 2.95f),
        new Item("Signpost", "Prop_Signpost", "Lanternrest", 35, 45, 1, 1, 1.95f),
        new Item("RoadBlock_West", "Prop_RoadBlock", "Closed", 3, 24, 1, 4, 4.45f),
        new Item("RoadBlock_East", "Prop_RoadBlock", "Closed", 61, 24, 1, 4, 4.45f),
        new Item("Woodpile1", "Prop_Woodpile", "", 6, 39, 2, 1, 0f),
        new Item("Woodpile2", "Prop_Woodpile", "", 17, 10, 2, 1, 0f),
        new Item("Laundry1", "Prop_Laundry", "", 17, 18, 2, 1, 0f),
        new Item("Laundry2", "Prop_Laundry", "", 53, 11, 2, 1, 0f),
        new Item("Barrel1", "Prop_Barrel", "", 46, 38, 1, 1, 0f),
        new Item("Crate1", "Prop_Crate", "", 36, 37, 1, 1, 0f),
        new Item("Barrel2", "Prop_Barrel", "", 19, 16, 1, 1, 0f),
        new Item("Lamp1", "Prop_Lamp", "", 26, 41, 1, 1, 0f),
        new Item("Lamp2", "Prop_Lamp", "", 35, 38, 1, 1, 0f),
        new Item("Lamp3", "Prop_Lamp", "", 22, 29, 1, 1, 0f),
        new Item("Lamp4", "Prop_Lamp", "", 40, 30, 1, 1, 0f),
        new Item("Lamp5", "Prop_Lamp", "", 22, 21, 1, 1, 0f),
        new Item("Lamp6", "Prop_Lamp", "", 13, 28, 1, 1, 0f),
        new Item("Lamp7", "Prop_Lamp", "", 51, 28, 1, 1, 0f),
        new Item("Lamp8", "Prop_Lamp", "", 29, 17, 1, 1, 0f),
        new Item("Lamp9", "Prop_Lamp", "", 38, 13, 1, 1, 0f),
        new Item("Lamp10", "Prop_Lamp", "", 28, 9, 1, 1, 0f),
        new Item("Lamp11", "Prop_Lamp", "", 35, 7, 1, 1, 0f),
        new Item("Lamp12", "Prop_Lamp", "", 35, 42, 1, 1, 0f),
    };

    [MenuItem(MenuPath)]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            ShowMessage("Stop Play mode first. Nothing was changed.");
            return;
        }

        if (!IsMapValid(out string mapError))
        {
            ShowMessage($"The village map data is invalid ({mapError}). Nothing was changed.");
            return;
        }

        Grid grid = Object.FindFirstObjectByType<Grid>();
        if (grid == null)
        {
            ShowMessage("No Grid found in the open scene. Nothing was changed.");
            return;
        }

        // กดได้ครั้งเดียว (รุ่น 1 = แทนที่ได้)
        GameObject oldRoot = GameObject.Find(RootName);
        if (oldRoot != null && !IsFirstVersion(oldRoot))
        {
            ShowMessage($"'{RootName}' already exists. Nothing was changed.");
            return;
        }
        bool replacing = oldRoot != null;

        Tilemap ground = FindTilemap(grid, GroundName);
        Tilemap obstacles = FindTilemap(grid, ObstaclesName);
        if (ground == null || obstacles == null)
        {
            ShowMessage($"Tilemap '{GroundName}' or '{ObstaclesName}' was not found under the Grid. Nothing was changed.");
            return;
        }

        // กรอบหมู่บ้านต้องว่างทั้ง 2 Tilemap (ตอนแทนที่รุ่น 1 ยกเว้นช่องของรุ่น 1)
        if (!IsVillageEmpty(ground, replacing, out Vector3Int usedCell))
        {
            ShowMessage($"Tilemap '{ground.name}' already has a tile at ({usedCell.x}, {usedCell.y}). Nothing was changed.");
            return;
        }
        if (!IsVillageEmpty(obstacles, replacing, out usedCell))
        {
            ShowMessage($"Tilemap '{obstacles.name}' already has a tile at ({usedCell.x}, {usedCell.y}). Nothing was changed.");
            return;
        }

        Sprite tileSprite = AssetDatabase.LoadAssetAtPath<Sprite>(TileSpritePath);
        if (tileSprite == null)
        {
            ShowMessage($"Sprite not found:\n{TileSpritePath}\nNothing was changed.");
            return;
        }

        // ภาพอาคารและของตกแต่งต้องครบก่อนเริ่มวาง
        Dictionary<string, Sprite> art = new Dictionary<string, Sprite>();
        if (!LoadArt(Buildings, art, out string missingPath) || !LoadArt(Props, art, out missingPath))
        {
            ShowMessage($"Sprite not found:\n{missingPath}\nNothing was changed.");
            return;
        }

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(UndoName);
        int undoGroup = Undo.GetCurrentGroup();

        if (replacing)
        {
            Undo.DestroyObjectImmediate(oldRoot);
        }

        Dictionary<char, TileBase> tiles = PrepareTiles(tileSprite);
        PaintMap(ground, obstacles, tiles);

        GameObject root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, UndoName);
        root.transform.position = new Vector3(OriginX, OriginY, 0f);

        Transform buildingsRoot = CreateGroup(root.transform, "Buildings");
        foreach (Item building in Buildings)
        {
            CreateItem(buildingsRoot, "Building", building, art[building.art]);
        }

        Transform propsRoot = CreateGroup(root.transform, "Props");
        foreach (Item prop in Props)
        {
            CreateItem(propsRoot, "Prop", prop, art[prop.art]);
        }

        ResizeCameraBounds();
        MoveTestObject(TestWarpName, new Vector3(150f, OriginY + Height - 0.5f, 0f));
        MoveTestObject(TestArriveName, new Vector3(150f, OriginY + Height - 5f, 0f));

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(grid.gameObject.scene);
        Selection.activeGameObject = root;

        Debug.Log($"VillageBlockoutBuilder: {(replacing ? "Replaced the first version. " : "")}Built {Buildings.Length} buildings and {Props.Length} props at x {OriginX}..{OriginX + Width - 1}, y {OriginY}..{OriginY + Height - 1}.");
        ShowMessage($"Built {Buildings.Length} buildings and {Props.Length} props under '{RootName}'.\nCtrl+Z undoes it. Save the scene (Ctrl+S) to keep it.");
    }

    private static void ShowMessage(string message)
    {
        EditorUtility.DisplayDialog(DialogTitle, message, "OK");
    }

    // ---------- ตรวจก่อนวาง ----------

    // ผังต้องครบ 50 แถว แถวละ 65 ตัวอักษร และใช้เฉพาะตัวอักษรที่รู้จัก
    private static bool IsMapValid(out string error)
    {
        error = null;
        if (Map.Length != Height)
        {
            error = $"{Map.Length} rows, expected {Height}";
            return false;
        }

        HashSet<char> known = new HashSet<char>();
        foreach (TileKind kind in TileKinds)
        {
            known.Add(kind.symbol);
        }

        for (int row = 0; row < Map.Length; row++)
        {
            if (Map[row].Length != Width)
            {
                error = $"row {row} has {Map[row].Length} cells, expected {Width}";
                return false;
            }

            foreach (char symbol in Map[row])
            {
                if (!known.Contains(symbol))
                {
                    error = $"unknown symbol '{symbol}' in row {row}";
                    return false;
                }
            }
        }
        return true;
    }

    private static Tilemap FindTilemap(Grid grid, string tilemapName)
    {
        Transform child = grid.transform.Find(tilemapName);
        return child != null ? child.GetComponent<Tilemap>() : null;
    }

    // รุ่น 1 ประกอบอาคารจากสี่เหลี่ยม มีลูกชื่อ Body (รุ่น 2 ใช้ภาพเดียว ไม่มี Body)
    private static bool IsFirstVersion(GameObject root)
    {
        return root.transform.Find("Buildings/Building_House1/Body") != null;
    }

    private static bool IsVillageEmpty(Tilemap map, bool ignoreOldVillage, out Vector3Int usedCell)
    {
        for (int x = OriginX; x < OriginX + Width; x++)
        {
            for (int y = OriginY; y < OriginY + Height; y++)
            {
                usedCell = new Vector3Int(x, y, 0);
                if (ignoreOldVillage && OldVillage.Contains(new Vector2Int(x, y)))
                {
                    continue;
                }
                if (map.HasTile(usedCell))
                {
                    return false;
                }
            }
        }

        usedCell = Vector3Int.zero;
        return true;
    }

    // ---------- tile ----------

    private static Dictionary<char, TileBase> PrepareTiles(Sprite sprite)
    {
        if (!AssetDatabase.IsValidFolder(TileFolder))
        {
            AssetDatabase.CreateFolder(TileFolderParent, TileFolderName);
        }

        Dictionary<char, TileBase> tiles = new Dictionary<char, TileBase>();
        foreach (TileKind kind in TileKinds)
        {
            tiles[kind.symbol] = GetOrCreateTile(kind, sprite);
        }
        AssetDatabase.SaveAssets();
        return tiles;
    }

    // มีไฟล์อยู่แล้ว = ใช้ของเดิม (ผู้ใช้อาจเปลี่ยนรูปเป็นภาพ Aseprite หรือ Rule Tile แล้ว)
    private static TileBase GetOrCreateTile(TileKind kind, Sprite sprite)
    {
        string path = $"{TileFolder}/{kind.fileName}.asset";
        TileBase existing = AssetDatabase.LoadAssetAtPath<TileBase>(path);
        if (existing != null)
        {
            return existing;
        }

        Tile tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = sprite;
        tile.color = kind.color;
        // Grid = กันเต็มช่องเสมอ ไม่ขึ้นกับรูปร่างของภาพที่จะเปลี่ยนทีหลัง
        tile.colliderType = kind.solid ? Tile.ColliderType.Grid : Tile.ColliderType.None;
        AssetDatabase.CreateAsset(tile, path);
        return tile;
    }

    // ช่องเดินได้ลง Ground / ช่องทึบลง Obstables (ใต้ช่องทึบรองด้วยหญ้า เผื่อผู้ใช้ลบพุ่มไม้แล้วไม่เป็นรู)
    private static void PaintMap(Tilemap ground, Tilemap obstacles, Dictionary<char, TileBase> tiles)
    {
        Undo.RegisterCompleteObjectUndo(ground, UndoName);
        Undo.RegisterCompleteObjectUndo(obstacles, UndoName);

        HashSet<char> solidSymbols = new HashSet<char>();
        foreach (TileKind kind in TileKinds)
        {
            if (kind.solid)
            {
                solidSymbols.Add(kind.symbol);
            }
        }

        TileBase[] groundBlock = new TileBase[Width * Height];
        TileBase[] obstacleBlock = new TileBase[Width * Height];

        for (int y = 0; y < Height; y++)
        {
            string row = Map[Height - 1 - y];
            for (int x = 0; x < Width; x++)
            {
                char symbol = row[x];
                bool solid = solidSymbols.Contains(symbol);
                int index = y * Width + x;
                groundBlock[index] = solid ? tiles['.'] : tiles[symbol];
                obstacleBlock[index] = solid ? tiles[symbol] : null; // null = ล้างช่องทึบของรุ่น 1
            }
        }

        BoundsInt area = new BoundsInt(OriginX, OriginY, 0, Width, Height, 1);
        ground.SetTilesBlock(area, groundBlock);
        obstacles.SetTilesBlock(area, obstacleBlock);

        EditorUtility.SetDirty(ground);
        EditorUtility.SetDirty(obstacles);
    }

    // ---------- ภาพ ----------

    private static bool LoadArt(Item[] items, Dictionary<string, Sprite> art, out string missingPath)
    {
        missingPath = null;
        foreach (Item item in items)
        {
            if (art.ContainsKey(item.art))
            {
                continue;
            }

            string path = $"{ArtFolder}/{item.art}.png";
            PrepareImport(path);
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                missingPath = path;
                return false;
            }
            art[item.art] = sprite;
        }
        return true;
    }

    // ตั้งค่า pixel art: 16 พิกเซลต่อช่อง ไม่เบลอ ไม่บีบอัด จุดหมุนกลางขอบล่าง (ตั้งไว้แล้ว = ไม่แตะ)
    private static void PrepareImport(string path)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            return;
        }

        TextureImporterSettings settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        bool ready = importer.textureType == TextureImporterType.Sprite
            && importer.spriteImportMode == SpriteImportMode.Single
            && Mathf.Approximately(settings.spritePixelsPerUnit, PixelsPerUnit)
            && settings.spriteAlignment == (int)SpriteAlignment.BottomCenter;
        if (ready)
        {
            return;
        }

        settings.textureType = TextureImporterType.Sprite;
        settings.spriteMode = (int)SpriteImportMode.Single;
        settings.spritePixelsPerUnit = PixelsPerUnit;
        settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.filterMode = FilterMode.Point;
        settings.mipmapEnabled = false;
        settings.alphaIsTransparency = true;
        importer.SetTextureSettings(settings);
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }

    // ---------- วัตถุ ----------

    private static Transform CreateGroup(Transform parent, string groupName)
    {
        GameObject go = new GameObject(groupName);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    // จุดหมุนอยู่กลางขอบล่าง (อาคาร = ตรงหน้าประตู) เปลี่ยนภาพเป็นขนาดอื่นแล้วตำแหน่งไม่เลื่อน
    private static void CreateItem(Transform parent, string prefix, Item item, Sprite sprite)
    {
        int width = item.rect.width;
        int height = item.rect.height;

        GameObject go = new GameObject($"{prefix}_{item.id}");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(item.rect.x + width * 0.5f, item.rect.y, 0f);

        SpriteRenderer spriteRenderer = go.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = sprite;
        spriteRenderer.sortingOrder = BodyOrder;

        // ของขนาด 1 ช่อง (เสาไฟ ป้าย ถัง) กันทางแค่ครึ่งช่อง จะได้เดินเฉียดได้ง่าย
        bool small = width == 1 && height == 1;
        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.size = small ? new Vector2(0.5f, 0.5f) : new Vector2(width, height);
        box.offset = small ? new Vector2(0f, 0.25f) : new Vector2(0f, height * 0.5f);

        if (!string.IsNullOrEmpty(item.label))
        {
            // บ้าน = ตัวอักษรสีอ่อนบนหลังคา / ร้านค้าและของตกแต่ง = สีเข้ม
            bool onRoof = item.id.StartsWith("House");
            AddLabel(go.transform, item.label, item.labelY, onRoof ? LightLabelColor : DarkLabelColor);
        }
    }

    private static void AddLabel(Transform parent, string message, float y, Color color)
    {
        GameObject go = new GameObject("Label");
        go.transform.SetParent(parent, false);

        TextMeshPro text = go.AddComponent<TextMeshPro>();
        text.text = message;
        text.fontSize = 5f;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.color = color;
        text.rectTransform.sizeDelta = new Vector2(6f, 1f);
        text.rectTransform.localPosition = new Vector3(0f, y, 0f);
        text.sortingOrder = LabelOrder;
    }

    // ---------- ของเดิมที่ต้องปรับตามขนาดใหม่ ----------

    private static void ResizeCameraBounds()
    {
        GameObject go = GameObject.Find(CameraBoundsName);
        PolygonCollider2D poly = go != null ? go.GetComponent<PolygonCollider2D>() : null;
        if (poly == null)
        {
            Debug.LogWarning($"VillageBlockoutBuilder: '{CameraBoundsName}' with a PolygonCollider2D was not found. Camera bounds were not resized.");
            return;
        }

        Undo.RecordObject(poly, UndoName);
        Vector2 offset = (Vector2)go.transform.position + poly.offset;
        poly.pathCount = 1;
        poly.SetPath(0, new[]
        {
            new Vector2(OriginX, OriginY) - offset,
            new Vector2(OriginX + Width, OriginY) - offset,
            new Vector2(OriginX + Width, OriginY + Height) - offset,
            new Vector2(OriginX, OriginY + Height) - offset,
        });
        EditorUtility.SetDirty(poly);
    }

    private static void MoveTestObject(string objectName, Vector3 position)
    {
        GameObject go = GameObject.Find(objectName);
        if (go == null)
        {
            return;
        }

        Undo.RecordObject(go.transform, UndoName);
        go.transform.position = position;
    }
}
