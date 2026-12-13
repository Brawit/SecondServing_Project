using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

// [9 ธ.ค. ผังแผนที่] ทาสีพื้นที่ทุกแห่งตามขนาดช่องใน Docs/map-layout.md ไว้ดูสเกล ปรับแต่ง และวางจุดวาร์ป
// เมนู: Tools > Second Serving > Build Area Blockout (Map Scale)
// - กดได้ครั้งเดียว: ถ้ามี Blockout_AreaTiles หรือ Blockout_Areas ในฉากแล้ว = ไม่ทำอะไร
// - วางในที่ว่างทางขวาของแผนที่เดิม (x 60–220) ตรวจก่อนว่าทุก Tilemap ใต้ Grid ไม่มี tile ในกรอบนี้ ไม่งั้นยกเลิกทั้งหมด
// - Tilemap ใหม่ชื่อ Blockout_AreaTiles (ไม่มี Collider เดินทะลุได้) + ป้ายชื่อ + ขอบกล้องต่อพื้นที่ (CameraBounds_<ชื่อ>) ใต้ Blockout_Areas
// - tile สีอยู่ใน Assets/Tiles/Blockout (มีอยู่แล้ว = ใช้ของเดิม ไม่ทับรูปที่ผู้ใช้เปลี่ยนไว้)
// - ช่องสีเหลือง = ปากทาง (ที่ควรวาง EdgeWarp) ตามตารางจุดเชื่อมใน map-layout
// - Ctrl+Z ย้อนการสร้างในฉากได้ทั้งหมด (ไฟล์ tile ที่สร้างใหม่ไม่ถูกลบ)
public static class AreaBlockoutBuilder
{
    private const string TileFolderParent = "Assets/Tiles";
    private const string TileFolderName = "Blockout";
    private const string TileFolder = TileFolderParent + "/" + TileFolderName;
    private const string SpritePath = "Assets/Tiles/Square_Placeholder.png";
    private const string RootName = "Blockout_Areas";
    private const string TilemapName = "Blockout_AreaTiles";
    private const int CheckMargin = 5;
    private const int SortingOrder = -12;

    // พื้นที่: รหัส, ชื่อในเกม, กรอบช่อง (มุมซ้ายล่าง x, y, กว้าง, สูง), สี, เฟส
    private class Area
    {
        public string id;
        public string title;
        public RectInt rect;
        public Color color;
        public string phase;

        public Area(string id, string title, int x, int y, int w, int h, Color color, string phase)
        {
            this.id = id;
            this.title = title;
            rect = new RectInt(x, y, w, h);
            this.color = color;
            this.phase = phase;
        }
    }

    // ทิศเหนืออยู่บน (y มาก) / เว้นระยะห่างระหว่างพื้นที่ 10 ช่อง
    private static readonly Area[] Areas =
    {
        new Area("Land",       "Your land",            130,  55, 40, 30, new Color(0.86f, 0.77f, 0.56f), "Phase 2"),
        new Area("Village",    "Lanternrest",          120,   0, 60, 45, new Color(0.93f, 0.85f, 0.68f), "Phase 2"),
        new Area("Meadow",     "Sunpatch Meadow",      130, -30, 40, 20, new Color(0.78f, 0.89f, 0.63f), "Phase 2"),
        new Area("Forest",     "Amberleaf Wood",       125, -75, 50, 35, new Color(0.42f, 0.65f, 0.36f), "Phase 2"),
        new Area("Mountains",  "Ember Peaks",           60,   2, 50, 40, new Color(0.72f, 0.63f, 0.50f), "Phase 3"),
        new Area("Cave",       "Glutton's Hollow (1F)", 71,  52, 28, 16, new Color(0.45f, 0.42f, 0.40f), "Phase 3"),
        new Area("Beach",      "Saltspray Shore",      190,  -5, 30, 50, new Color(0.95f, 0.87f, 0.67f), "Phase 3"),
        new Area("DeepForest", "Elderroot Grove",       70, -80, 45, 40, new Color(0.24f, 0.48f, 0.26f), "Phase 3"),
    };

    // ปากทาง (ช่องสีเหลือง): มุมซ้ายล่าง x, y, กว้าง, สูง (อยู่บนแถว/คอลัมน์ขอบในพื้นที่)
    private static readonly RectInt[] Exits =
    {
        new RectInt(148,  55, 4, 1), new RectInt(148,  44, 4, 1), // ที่ดินตัวเอง ใต้ ↔ หมู่บ้าน เหนือ
        new RectInt(148,   0, 4, 1), new RectInt(148, -11, 4, 1), // หมู่บ้าน ใต้ (สะพาน) ↔ ทุ่ง เหนือ
        new RectInt(148, -30, 4, 1), new RectInt(148, -41, 4, 1), // ทุ่ง ใต้ ↔ ป่า เหนือ
        new RectInt(120,  21, 1, 4), new RectInt(109,  21, 1, 4), // หมู่บ้าน ตะวันตก ↔ ภูเขา ตะวันออก (สะพานตะวันตก)
        new RectInt(179,  21, 1, 4), new RectInt(190,  21, 1, 4), // หมู่บ้าน ตะวันออก ↔ ชายหาด ตะวันตก
        new RectInt(130,  70, 1, 4), new RectInt(109,  36, 1, 4), // ทางลัดตะวันตก: ที่ดินตัวเอง ↔ ภูเขา ตะวันออกเฉียงเหนือ
        new RectInt(169,  70, 1, 4), new RectInt(203,  44, 4, 1), // ทางลัดตะวันออก: ที่ดินตัวเอง ↔ ชายหาด เหนือ
        new RectInt(203,  -5, 4, 1), new RectInt(174, -60, 1, 4), // ทางเลียบหาด: ชายหาด ใต้ ↔ ป่า ตะวันออก
        new RectInt(125, -60, 1, 4), new RectInt(114, -60, 1, 4), // สะพานพัง: ป่า ตะวันตก ↔ ป่าลึก ตะวันออก
        new RectInt( 83,  30, 4, 1), new RectInt( 83,  52, 4, 1), // ปากถ้ำ (ในภูเขา) ↔ ถ้ำชั้น 1
    };

    private static readonly Color EdgeColor = new Color(0.25f, 0.25f, 0.25f);
    private static readonly Color ExitColor = new Color(1f, 0.85f, 0.2f);
    private static readonly Color LabelColor = new Color(0.12f, 0.12f, 0.12f);

    [MenuItem("Tools/Second Serving/Build Area Blockout (Map Scale)")]
    public static void Build()
    {
        Grid grid = Object.FindFirstObjectByType<Grid>();
        if (grid == null)
        {
            EditorUtility.DisplayDialog("Area Blockout", "No Grid found in the open scene.", "OK");
            return;
        }

        // กดได้ครั้งเดียว
        if (grid.transform.Find(TilemapName) != null || GameObject.Find(RootName) != null)
        {
            EditorUtility.DisplayDialog("Area Blockout",
                $"'{TilemapName}' or '{RootName}' already exists. Nothing was changed.\n(Delete both first if you really want to build again.)", "OK");
            return;
        }

        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
        if (sprite == null)
        {
            EditorUtility.DisplayDialog("Area Blockout", $"Sprite not found:\n{SpritePath}", "OK");
            return;
        }

        // ตรวจว่ากรอบที่จะวางว่างจริงในทุก Tilemap
        RectInt region = GetRegion();
        if (!IsRegionEmpty(grid, region, out string blocker))
        {
            EditorUtility.DisplayDialog("Area Blockout",
                $"The target area is not empty ({blocker}).\nRegion x {region.xMin}..{region.xMax - 1}, y {region.yMin}..{region.yMax - 1}.\nNothing was changed.", "OK");
            return;
        }

        Undo.SetCurrentGroupName("Build Area Blockout");
        int undoGroup = Undo.GetCurrentGroup();

        // tile สี
        EnsureFolder();
        Dictionary<string, Tile> tiles = new Dictionary<string, Tile>();
        foreach (Area area in Areas)
        {
            tiles[area.id] = GetOrCreateTile("Blockout_" + area.id, sprite, area.color);
        }
        Tile edgeTile = GetOrCreateTile("Blockout_Edge", sprite, EdgeColor);
        Tile exitTile = GetOrCreateTile("Blockout_Exit", sprite, ExitColor);
        AssetDatabase.SaveAssets();

        // Tilemap ใหม่ใต้ Grid (ชั้นเดียวกับ Ground)
        GameObject tilemapGo = new GameObject(TilemapName, typeof(Tilemap), typeof(TilemapRenderer));
        Undo.RegisterCreatedObjectUndo(tilemapGo, "Build Area Blockout");
        tilemapGo.transform.SetParent(grid.transform, false);
        tilemapGo.layer = grid.gameObject.layer;
        Tilemap tilemap = tilemapGo.GetComponent<Tilemap>();
        TilemapRenderer tilemapRenderer = tilemapGo.GetComponent<TilemapRenderer>();
        int sortingLayerId = FindGroundSortingLayer(grid);
        tilemapRenderer.sortingLayerID = sortingLayerId;
        tilemapRenderer.sortingOrder = SortingOrder;

        // ทาพื้นที่ + ขอบเข้ม 1 ช่อง
        foreach (Area area in Areas)
        {
            Fill(tilemap, area.rect, tiles[area.id]);
            DrawOutline(tilemap, area.rect, edgeTile);
        }

        // ปากทาง
        foreach (RectInt exit in Exits)
        {
            Fill(tilemap, exit, exitTile);
        }

        // ป้ายชื่อ + ขอบกล้อง
        GameObject root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Build Area Blockout");
        foreach (Area area in Areas)
        {
            CreateLabel(root.transform, area, sortingLayerId);
            CreateCameraBounds(root.transform, area);
        }

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(grid.gameObject.scene);
        Selection.activeGameObject = root;

        Debug.Log($"AreaBlockoutBuilder: Built {Areas.Length} areas and {Exits.Length} exit marks in x {region.xMin}..{region.xMax - 1}, y {region.yMin}..{region.yMax - 1}.");
        EditorUtility.DisplayDialog("Area Blockout",
            $"Built {Areas.Length} areas (Tilemap '{TilemapName}', labels and camera bounds under '{RootName}').\nYellow tiles = exits for EdgeWarp.\nCtrl+Z undoes it.", "OK");
    }

    // กรอบรวมของทุกพื้นที่ + ขอบเผื่อ
    private static RectInt GetRegion()
    {
        int xMin = int.MaxValue, yMin = int.MaxValue, xMax = int.MinValue, yMax = int.MinValue;
        foreach (Area area in Areas)
        {
            xMin = Mathf.Min(xMin, area.rect.xMin);
            yMin = Mathf.Min(yMin, area.rect.yMin);
            xMax = Mathf.Max(xMax, area.rect.xMax);
            yMax = Mathf.Max(yMax, area.rect.yMax);
        }
        return new RectInt(xMin - CheckMargin, yMin - CheckMargin, xMax - xMin + CheckMargin * 2, yMax - yMin + CheckMargin * 2);
    }

    // ทุก Tilemap ใต้ Grid ต้องไม่มี tile ในกรอบ (เช็กกรอบที่ใช้งานก่อน จะได้ไม่ต้องไล่ทุกช่อง)
    private static bool IsRegionEmpty(Grid grid, RectInt region, out string blocker)
    {
        blocker = null;
        foreach (Tilemap map in grid.GetComponentsInChildren<Tilemap>(true))
        {
            map.CompressBounds();
            BoundsInt used = map.cellBounds;
            int xMin = Mathf.Max(used.xMin, region.xMin);
            int xMax = Mathf.Min(used.xMax, region.xMax);
            int yMin = Mathf.Max(used.yMin, region.yMin);
            int yMax = Mathf.Min(used.yMax, region.yMax);
            if (xMin >= xMax || yMin >= yMax)
            {
                continue;
            }

            for (int x = xMin; x < xMax; x++)
            {
                for (int y = yMin; y < yMax; y++)
                {
                    if (map.HasTile(new Vector3Int(x, y, 0)))
                    {
                        blocker = $"Tilemap '{map.name}' has a tile at ({x}, {y})";
                        return false;
                    }
                }
            }
        }
        return true;
    }

    private static void EnsureFolder()
    {
        if (!AssetDatabase.IsValidFolder(TileFolder))
        {
            AssetDatabase.CreateFolder(TileFolderParent, TileFolderName);
        }
    }

    // มีไฟล์อยู่แล้ว = ใช้ของเดิม (ผู้ใช้อาจเปลี่ยนรูปเป็นภาพ Aseprite แล้ว)
    private static Tile GetOrCreateTile(string fileName, Sprite sprite, Color color)
    {
        string path = $"{TileFolder}/{fileName}.asset";
        Tile existing = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (existing != null)
        {
            return existing;
        }

        Tile tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = sprite;
        tile.color = color;
        tile.colliderType = Tile.ColliderType.None;
        AssetDatabase.CreateAsset(tile, path);
        return tile;
    }

    // หา sorting layer ของ Ground (ไม่เจอ = Default)
    private static int FindGroundSortingLayer(Grid grid)
    {
        Transform ground = grid.transform.Find("Ground");
        if (ground != null)
        {
            TilemapRenderer renderer = ground.GetComponent<TilemapRenderer>();
            if (renderer != null)
            {
                return renderer.sortingLayerID;
            }
        }
        return 0;
    }

    private static void Fill(Tilemap map, RectInt rect, TileBase tile)
    {
        TileBase[] block = new TileBase[rect.width * rect.height];
        for (int i = 0; i < block.Length; i++)
        {
            block[i] = tile;
        }
        map.SetTilesBlock(new BoundsInt(rect.x, rect.y, 0, rect.width, rect.height, 1), block);
    }

    private static void DrawOutline(Tilemap map, RectInt rect, TileBase tile)
    {
        for (int x = rect.xMin; x < rect.xMax; x++)
        {
            map.SetTile(new Vector3Int(x, rect.yMin, 0), tile);
            map.SetTile(new Vector3Int(x, rect.yMax - 1, 0), tile);
        }
        for (int y = rect.yMin; y < rect.yMax; y++)
        {
            map.SetTile(new Vector3Int(rect.xMin, y, 0), tile);
            map.SetTile(new Vector3Int(rect.xMax - 1, y, 0), tile);
        }
    }

    // ป้ายกลางพื้นที่: ชื่อ / ขนาดช่อง / เฟส
    private static void CreateLabel(Transform parent, Area area, int sortingLayerId)
    {
        GameObject go = new GameObject($"Label_{area.id}");
        Undo.RegisterCreatedObjectUndo(go, "Build Area Blockout");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(area.rect.center.x, area.rect.center.y, 0f);

        TextMeshPro text = go.AddComponent<TextMeshPro>();
        text.text = $"{area.title}\n<size=70%>{area.rect.width} x {area.rect.height} tiles · {area.phase}</size>";
        text.fontSize = 24f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = LabelColor;
        text.rectTransform.sizeDelta = new Vector2(area.rect.width, area.rect.height);

        MeshRenderer renderer = go.GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            renderer.sortingLayerID = sortingLayerId;
            renderer.sortingOrder = SortingOrder + 1;
        }
    }

    // ขอบกล้องของพื้นที่ (PolygonCollider2D แบบ Trigger ไม่กันทางเดิน) ใช้ใส่ช่อง Destination Camera Bounds ของ EdgeWarp
    private static void CreateCameraBounds(Transform parent, Area area)
    {
        GameObject go = new GameObject($"CameraBounds_{area.id}");
        Undo.RegisterCreatedObjectUndo(go, "Build Area Blockout");
        go.transform.SetParent(parent, false);
        go.transform.position = Vector3.zero;

        PolygonCollider2D poly = go.AddComponent<PolygonCollider2D>();
        poly.isTrigger = true;
        RectInt r = area.rect;
        poly.SetPath(0, new[]
        {
            new Vector2(r.xMin, r.yMin),
            new Vector2(r.xMax, r.yMin),
            new Vector2(r.xMax, r.yMax),
            new Vector2(r.xMin, r.yMax),
        });
    }
}
