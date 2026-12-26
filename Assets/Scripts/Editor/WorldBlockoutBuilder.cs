using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

// [V2.5 ทั้งโลก] เติมพื้นผิว ระดับความสูง ต้นไม้ และแถบวาร์ป ให้พื้นที่ทั้ง 8 แห่ง (ผู้ใช้ขอเดินดูทีเดียว 10 ธ.ค.)
// เมนู: Tools > Second Serving > Build World Blockout
// - ผังอยู่ใน Assets/Scripts/Editor/WorldMap/World_<พื้นที่>.json (ตัวอักษร 1 ตัว = 1 ช่อง) ทางเชื่อมอยู่ใน World_Warps.json
// - Ground = พื้น (ยิ่งสูงสียิ่งสว่าง) / World_Detail (Tilemap ใหม่) = ถนน บันได สะพาน เงาใต้หน้าผา / Obstables = น้ำ หน้าผา ขอบผา แนวต้นไม้
// - tile เป็น Rule Tile (ต่อขอบเอง) ใน Assets/Tiles/World ใช้ทาต่อด้วย Tile Palette ได้ / ภาพอยู่ใน Assets/Sprites/Terrain
// - ความสูงเป็นภาพ + สิ่งกีดขวาง: ขึ้นลงได้เฉพาะบันได ไม่มีระบบความสูงในโค้ดเกม
// - ต้นไม้และอาคารวาดทับผู้เล่น + กันทางแค่ส่วนล่าง = เดินอ้อมไปข้างหลังได้
// - กดได้ครั้งเดียว: มี World_Blockout แล้ว หรือพื้นที่อื่นนอกหมู่บ้านไม่ว่าง = ไม่ทำอะไร / หมู่บ้านทาพื้นใหม่ แต่อาคารเดิมอยู่ที่เดิม
// - ไม่แตะลาน ทุ่ง ป่าเดิม (ของป่า เคาน์เตอร์ ตู้จดหมาย) ไม่บันทึกฉากให้เอง / Ctrl+Z ย้อนได้ (ไฟล์ tile ไม่ถูกลบ)
public static class WorldBlockoutBuilder
{
    private const string MenuPath = "Tools/Second Serving/Build World Blockout";
    private const string DialogTitle = "World Blockout";
    private const string UndoName = "Build World Blockout";
    internal const string RootName = "World_Blockout";
    private const string VillageRootName = "Village_Blockout";
    private const string VillageId = "Village";
    internal const string GroundName = "Ground";
    internal const string ObstaclesName = "Obstables"; // ชื่อในฉากสะกดแบบนี้
    internal const string DetailName = "World_Detail";
    private const string MapFolder = "Assets/Scripts/Editor/WorldMap";
    private const string TerrainFolder = "Assets/Sprites/Terrain";
    private const string TileFolderParent = "Assets/Tiles";
    private const string TileFolderName = "World";
    internal const string TileFolder = TileFolderParent + "/" + TileFolderName;
    private static readonly string[] ObjectFolders = { "Assets/Sprites/World", "Assets/Sprites/Village", "Assets/Sprites/Interior", ItemIconBuilder.ToolIconFolder };
    private static readonly string[] AreaIds = { "Land", "Village", "Meadow", "Forest", "Mountains", "Cave", "Beach", "DeepForest" };

    private const int PixelsPerUnit = 16;
    private const int CellSize = 18; // ช่องละ 16 พิกเซล + ขอบซ้ำ 1 พิกเซลรอบด้าน (กันเส้นแทรกระหว่าง tile)

    // ลำดับการวาด (Ground -10, Obstables -5, ผู้เล่น 0)
    private const int DetailOrder = -9;
    internal const int FlatOrder = -4;   // ของแบนบนพื้น / ปากถ้ำ / เรือ = อยู่ใต้ผู้เล่น
    internal const int ObjectOrder = 5;  // ต้นไม้ อาคาร = ทับผู้เล่นตอนเดินอยู่ข้างหลัง
    private const int LabelOrder = 6;
    internal const float DepthPerCell = 0.001f; // ของที่อยู่ล่างกว่าอยู่ใกล้กล้องกว่า = วาดทับของข้างหลัง

    private static readonly Color DarkLabelColor = new Color(0.22f, 0.14f, 0.08f);
    private static readonly Color LightLabelColor = new Color(1f, 0.96f, 0.86f);

    // ตัวอักษรในผัง → ชื่อ tile
    internal static readonly Dictionary<char, string> GroundSymbols = new Dictionary<char, string>
    {
        { 'a', "GrassL0" },
        { 'b', "GrassL1" },
        { 'c', "GrassL2" },
        { 'd', "ForestL0" },
        { 'e', "ForestL1" },
        { 'f', "ForestL2" },
        { 'g', "Sand" },
        { 'h', "MountainL0" },
        { 'i', "MountainL1" },
        { 'j', "MountainL2" },
        { 'k', "MountainL3" },
        { 'l', "CaveL0" },
        { 'm', "CaveL1" },
        { 'n', "DirtL0" },
    };

    internal static readonly Dictionary<char, string> DetailSymbols = new Dictionary<char, string>
    {
        { 'r', "Road" },
        { 'p', "Plaza" },
        { 'f', "Field" },
        { 'y', "RiceField" },
        { 'v', "FlowerBed" },
        { 'b', "Bridge" },
        { 's', "Stairs" },
        { 'q', "SteppingStones" },
        { 'x', "Shadow" },
        { 'l', "Lawn" },
    };

    internal static readonly Dictionary<char, string> SolidSymbols = new Dictionary<char, string>
    {
        { 'w', "Water" },
        { 'h', "HotSpring" },
        { 'f', "Waterfall" },
        { 'g', "CliffGrass" },
        { 'o', "CliffForest" },
        { 'r', "CliffRock" },
        { 'u', "CliffCave" },
        { 'G', "RimGrass" },
        { 'R', "RimRock" },
        { 'U', "RimCave" },
        { 't', "TreeWall" },
        { 'd', "DeepTreeWall" },
        { 'B', "Bamboo" },
        { 'c', "CaveWall" },
    };

    // ---------- ข้อมูลใน JSON ----------

    [Serializable]
    internal class AreaData
    {
        public string id;
        public int x;
        public int y;
        public int width;
        public int height;
        public string[] ground;
        public string[] detail;
        public string[] solid;
        public ObjectData[] objects;

        public BoundsInt Bounds => new BoundsInt(x, y, 0, width, height, 1);
    }

    [Serializable]
    internal class ObjectData
    {
        public string name;
        public string sprite;
        public float x;
        public float y;
        public int w;
        public int h;
        public string label;
        public float labelY;
    }

    [Serializable]
    private class WarpList
    {
        public WarpData[] warps;
    }

    [Serializable]
    private class WarpData
    {
        public string name;
        public string arriveName;
        public float x;
        public float y;
        public float w;
        public float h;
        public float toX;
        public float toY;
        public string toArea;
    }

    // ---------- เมนู ----------

    [MenuItem(MenuPath)]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            ShowMessage("Stop Play mode first. Nothing was changed.");
            return;
        }

        if (GameObject.Find(RootName) != null)
        {
            ShowMessage($"'{RootName}' already exists. Nothing was changed.");
            return;
        }

        string error = null;
        try
        {
            error = TryBuild();
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            error = $"Build stopped by an error: {exception.Message}\nPress Ctrl+Z to undo what was placed.";
        }

        if (error != null)
        {
            ShowMessage(error);
        }
    }

    // คืนค่าข้อความผิดพลาด (null = สำเร็จ)
    private static string TryBuild()
    {
        Grid grid = Object.FindFirstObjectByType<Grid>();
        Tilemap ground = FindTilemap(grid, GroundName);
        Tilemap obstacles = FindTilemap(grid, ObstaclesName);
        if (ground == null || obstacles == null)
        {
            return $"Grid, '{GroundName}' or '{ObstaclesName}' was not found. Nothing was changed.";
        }
        if (grid.transform.Find(DetailName) != null)
        {
            return $"'{DetailName}' already exists. Nothing was changed.";
        }

        // อ่านและตรวจข้อมูลให้ครบก่อนแตะฉาก
        List<AreaData> areas = new List<AreaData>();
        foreach (string id in AreaIds)
        {
            AreaData area = LoadJson<AreaData>($"World_{id}");
            string areaError = area == null ? $"World_{id}.json was not found" : ValidateArea(area);
            if (areaError != null)
            {
                return $"{areaError}. Nothing was changed.";
            }
            if (id != VillageId && (HasTiles(ground, area.Bounds) || HasTiles(obstacles, area.Bounds)))
            {
                return $"Area '{id}' already has tiles on '{GroundName}' or '{ObstaclesName}'. Nothing was changed.";
            }
            areas.Add(area);
        }

        WarpList warpList = LoadJson<WarpList>("World_Warps");
        if (warpList == null || warpList.warps == null)
        {
            return "World_Warps.json was not found. Nothing was changed.";
        }

        Dictionary<string, Collider2D> cameraBounds = new Dictionary<string, Collider2D>();
        foreach (string id in AreaIds)
        {
            GameObject go = GameObject.Find($"CameraBounds_{id}");
            Collider2D bounds = go != null ? go.GetComponent<Collider2D>() : null;
            if (bounds == null)
            {
                return $"CameraBounds_{id} was not found. Nothing was changed.";
            }
            cameraBounds[id] = bounds;
        }

        Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        foreach (string spriteName in areas.SelectMany(a => a.objects).Select(o => o.sprite).Distinct())
        {
            Sprite sprite = LoadObjectSprite(spriteName);
            if (sprite == null)
            {
                return $"Sprite '{spriteName}' was not found. Nothing was changed.";
            }
            sprites[spriteName] = sprite;
        }

        Dictionary<char, TileBase> groundTiles = PrepareTiles(GroundSymbols, Tile.ColliderType.None, true);
        Dictionary<char, TileBase> detailTiles = PrepareTiles(DetailSymbols, Tile.ColliderType.None, false);
        Dictionary<char, TileBase> solidTiles = PrepareTiles(SolidSymbols, Tile.ColliderType.Grid, false);
        AssetDatabase.SaveAssets();

        // เริ่มแก้ฉาก
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(UndoName);
        int undoGroup = Undo.GetCurrentGroup();

        Undo.RegisterCompleteObjectUndo(ground, UndoName);
        Undo.RegisterCompleteObjectUndo(obstacles, UndoName);
        Tilemap detail = CreateDetailTilemap(grid, ground);

        GameObject root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, UndoName);

        int objectCount = 0;
        foreach (AreaData area in areas)
        {
            ground.SetTilesBlock(area.Bounds, ToBlock(area, area.ground, groundTiles));
            detail.SetTilesBlock(area.Bounds, ToBlock(area, area.detail, detailTiles));
            obstacles.SetTilesBlock(area.Bounds, ToBlock(area, area.solid, solidTiles));

            Transform areaRoot = CreateGroup(root.transform, $"Area_{area.id}", new Vector3(area.x, area.y, 0f));
            foreach (ObjectData data in area.objects)
            {
                CreateObject(areaRoot, data, sprites[data.sprite]);
                objectCount++;
            }
        }

        Transform warpRoot = CreateGroup(root.transform, "Warps", Vector3.zero);
        foreach (WarpData warp in warpList.warps)
        {
            Transform arrive = CreateGroup(warpRoot, $"{warp.arriveName}_From_{warp.name.Substring("Warp_".Length)}", new Vector3(warp.toX, warp.toY, 0f));
            CreateWarp(warpRoot, warp.name, new Vector2(warp.x, warp.y), new Vector2(warp.w, warp.h), arrive, cameraBounds[warp.toArea]);
        }

        ConnectRestaurant(warpRoot, areas.First(a => a.id == "Land"), cameraBounds["Land"]);
        UpdateVillageObjects();

        EditorUtility.SetDirty(ground);
        EditorUtility.SetDirty(obstacles);
        EditorUtility.SetDirty(detail);
        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(grid.gameObject.scene);
        Selection.activeGameObject = root;

        Debug.Log($"WorldBlockoutBuilder: Built {areas.Count} areas, {objectCount} objects and {warpList.warps.Length} warps.");
        ShowMessage($"Built {areas.Count} areas, {objectCount} objects and {warpList.warps.Length} warps under '{RootName}'.\nCtrl+Z undoes it. Save the scene (Ctrl+S) to keep it.");
        return null;
    }

    private static void ShowMessage(string message)
    {
        EditorUtility.DisplayDialog(DialogTitle, message, "OK");
    }

    // ---------- อ่าน / ตรวจ ----------

    internal static T LoadJson<T>(string fileName) where T : class
    {
        TextAsset asset = AssetDatabase.LoadAssetAtPath<TextAsset>($"{MapFolder}/{fileName}.json");
        return asset != null ? JsonUtility.FromJson<T>(asset.text) : null;
    }

    private static string ValidateArea(AreaData area)
    {
        return ValidateRows(area, "ground", area.ground, GroundSymbols, false)
            ?? ValidateRows(area, "detail", area.detail, DetailSymbols, true)
            ?? ValidateRows(area, "solid", area.solid, SolidSymbols, true);
    }

    internal static string ValidateRows(AreaData area, string layer, string[] rows, Dictionary<char, string> symbols, bool allowEmpty)
    {
        if (rows == null || rows.Length != area.height)
        {
            return $"World_{area.id}.json '{layer}' must have {area.height} rows";
        }

        for (int i = 0; i < rows.Length; i++)
        {
            if (rows[i].Length != area.width)
            {
                return $"World_{area.id}.json '{layer}' row {i} must have {area.width} cells";
            }
            foreach (char symbol in rows[i])
            {
                if (!symbols.ContainsKey(symbol) && !(allowEmpty && symbol == '.'))
                {
                    return $"World_{area.id}.json '{layer}' row {i} has an unknown symbol '{symbol}'";
                }
            }
        }
        return null;
    }

    internal static Tilemap FindTilemap(Grid grid, string tilemapName)
    {
        Transform child = grid != null ? grid.transform.Find(tilemapName) : null;
        return child != null ? child.GetComponent<Tilemap>() : null;
    }

    private static bool HasTiles(Tilemap map, BoundsInt area)
    {
        return map.GetTilesBlock(area).Any(tile => tile != null);
    }

    // แถวแรกในไฟล์ = ทิศเหนือ / '.' = ว่าง
    internal static TileBase[] ToBlock(AreaData area, string[] rows, Dictionary<char, TileBase> tiles)
    {
        TileBase[] block = new TileBase[area.width * area.height];
        for (int y = 0; y < area.height; y++)
        {
            string row = rows[area.height - 1 - y];
            for (int x = 0; x < area.width; x++)
            {
                block[y * area.width + x] = tiles.TryGetValue(row[x], out TileBase tile) ? tile : null;
            }
        }
        return block;
    }

    // ---------- tile ----------

    internal static Dictionary<char, TileBase> PrepareTiles(Dictionary<char, string> symbols, Tile.ColliderType colliderType, bool random)
    {
        if (!AssetDatabase.IsValidFolder(TileFolder))
        {
            AssetDatabase.CreateFolder(TileFolderParent, TileFolderName);
        }

        Dictionary<char, TileBase> tiles = new Dictionary<char, TileBase>();
        foreach (KeyValuePair<char, string> pair in symbols)
        {
            tiles[pair.Key] = GetOrCreateTile(pair.Value, colliderType, random);
        }
        return tiles;
    }

    // มีไฟล์อยู่แล้ว = ใช้ของเดิม (ผู้ใช้อาจปรับแล้ว)
    private static TileBase GetOrCreateTile(string tileName, Tile.ColliderType colliderType, bool random)
    {
        string path = $"{TileFolder}/World_{tileName}.asset";
        TileBase existing = AssetDatabase.LoadAssetAtPath<TileBase>(path);
        if (existing != null)
        {
            return existing;
        }

        Sprite[] sprites = LoadSheet(tileName);
        RuleTile tile = ScriptableObject.CreateInstance<RuleTile>();
        tile.m_DefaultSprite = sprites[sprites.Length - 1];
        tile.m_DefaultColliderType = colliderType;

        if (random)
        {
            // พื้น: สุ่มจากภาพ 4 แบบ ไม่ให้ดูซ้ำ
            RuleTile.TilingRule rule = CreateRule(colliderType, sprites);
            rule.m_Output = RuleTile.TilingRuleOutput.OutputSprite.Random;
            rule.m_PerlinScale = 0.9f;
            tile.m_TilingRules.Add(rule);
        }
        else if (sprites.Length == 16)
        {
            // ต่อขอบเอง: ลำดับภาพ = เหนือ 1 + ตะวันออก 2 + ใต้ 4 + ตะวันตก 8 (บวกเมื่อช่องนั้นเป็น tile เดียวกัน)
            Vector3Int[] directions = { Vector3Int.up, Vector3Int.right, Vector3Int.down, Vector3Int.left };
            for (int mask = 0; mask < 16; mask++)
            {
                RuleTile.TilingRule rule = CreateRule(colliderType, sprites[mask]);
                for (int i = 0; i < directions.Length; i++)
                {
                    bool same = (mask & (1 << i)) != 0;
                    rule.m_NeighborPositions.Add(directions[i]);
                    rule.m_Neighbors.Add(same ? RuleTile.TilingRuleOutput.Neighbor.This : RuleTile.TilingRuleOutput.Neighbor.NotThis);
                }
                tile.m_TilingRules.Add(rule);
            }
        }

        tile.UpdateNeighborPositions();
        AssetDatabase.CreateAsset(tile, path);
        return tile;
    }

    private static RuleTile.TilingRule CreateRule(Tile.ColliderType colliderType, params Sprite[] sprites)
    {
        return new RuleTile.TilingRule
        {
            m_Sprites = sprites,
            m_ColliderType = colliderType,
            m_Output = RuleTile.TilingRuleOutput.OutputSprite.Single,
            m_Neighbors = new List<int>(),
            m_NeighborPositions = new List<Vector3Int>(),
        };
    }

    // ---------- ภาพ ----------

    // แผ่นภาพพื้นผิว: ตัดช่องละ 18 พิกเซล ใช้ตรงกลาง 16 เรียงซ้ายไปขวา บนลงล่าง
    private static Sprite[] LoadSheet(string sheetName)
    {
        string path = $"{TerrainFolder}/{sheetName}.png";
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            throw new InvalidOperationException($"Terrain sheet not found: {path}");
        }

        Sprite[] sprites = LoadSlices(path, sheetName);
        if (importer.spriteImportMode != SpriteImportMode.Multiple || sprites.Length == 0)
        {
            ApplyPixelSettings(importer, SpriteImportMode.Multiple, SpriteAlignment.Center);
            importer.SaveAndReimport();
            SliceSheet(importer, path, sheetName);
            sprites = LoadSlices(path, sheetName);
        }

        if (sprites.Length == 0)
        {
            throw new InvalidOperationException($"Terrain sheet could not be sliced: {path}");
        }
        return sprites;
    }

    private static Sprite[] LoadSlices(string path, string sheetName)
    {
        int prefixLength = sheetName.Length + 1;
        return AssetDatabase.LoadAllAssetsAtPath(path)
            .OfType<Sprite>()
            .Where(s => s.name.StartsWith(sheetName + "_") && int.TryParse(s.name.Substring(prefixLength), out _))
            .OrderBy(s => int.Parse(s.name.Substring(prefixLength)))
            .ToArray();
    }

    private static void SliceSheet(TextureImporter importer, string path, string sheetName)
    {
        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        int columns = texture.width / CellSize;
        int rows = texture.height / CellSize;

        SpriteDataProviderFactories factories = new SpriteDataProviderFactories();
        factories.Init();
        ISpriteEditorDataProvider provider = factories.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();

        List<SpriteRect> rects = new List<SpriteRect>();
        for (int i = 0; i < columns * rows; i++)
        {
            int column = i % columns;
            int row = i / columns;
            rects.Add(new SpriteRect
            {
                name = $"{sheetName}_{i}",
                spriteID = GUID.Generate(),
                rect = new Rect(column * CellSize + 1, texture.height - (row + 1) * CellSize + 1, PixelsPerUnit, PixelsPerUnit),
                alignment = SpriteAlignment.Center,
                pivot = new Vector2(0.5f, 0.5f),
            });
        }
        provider.SetSpriteRects(rects.ToArray());

        ISpriteNameFileIdDataProvider names = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        if (names != null)
        {
            names.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)).ToList());
        }

        provider.Apply();
        importer.SaveAndReimport();
    }

    internal static Sprite LoadObjectSprite(string spriteName)
    {
        foreach (string folder in ObjectFolders)
        {
            string path = $"{folder}/{spriteName}.png";
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                continue;
            }

            // ไอคอนไอเทมละเอียดกว่าภาพในโลก (32 พิกเซล = 1 ช่อง)
            bool isIcon = folder == ItemIconBuilder.ToolIconFolder;
            int pixelsPerUnit = isIcon ? ItemIconBuilder.IconPixelsPerUnit : PixelsPerUnit;
            if (importer.spriteImportMode != SpriteImportMode.Single || !Mathf.Approximately(importer.spritePixelsPerUnit, pixelsPerUnit))
            {
                ApplyPixelSettings(importer, SpriteImportMode.Single, isIcon ? SpriteAlignment.Center : SpriteAlignment.BottomCenter, pixelsPerUnit);
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        return null;
    }

    internal static void ApplyPixelSettings(TextureImporter importer, SpriteImportMode mode, SpriteAlignment alignment, int pixelsPerUnit = PixelsPerUnit)
    {
        importer.textureType = TextureImporterType.Sprite;
        TextureImporterSettings settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.npotScale = TextureImporterNPOTScale.None;
        settings.spriteMode = (int)mode;
        settings.spritePixelsPerUnit = pixelsPerUnit;
        settings.spriteAlignment = (int)alignment;
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.filterMode = FilterMode.Point;
        settings.mipmapEnabled = false;
        settings.alphaIsTransparency = true;
        importer.SetTextureSettings(settings);
        importer.textureCompression = TextureImporterCompression.Uncompressed;
    }

    // ---------- วัตถุในฉาก ----------

    private static Tilemap CreateDetailTilemap(Grid grid, Tilemap ground)
    {
        GameObject go = new GameObject(DetailName, typeof(Tilemap), typeof(TilemapRenderer));
        Undo.RegisterCreatedObjectUndo(go, UndoName);
        go.transform.SetParent(grid.transform, false);
        go.layer = ground.gameObject.layer;

        TilemapRenderer source = ground.GetComponent<TilemapRenderer>();
        TilemapRenderer tilemapRenderer = go.GetComponent<TilemapRenderer>();
        tilemapRenderer.sortingLayerID = source != null ? source.sortingLayerID : 0;
        tilemapRenderer.sortingOrder = DetailOrder;
        return go.GetComponent<Tilemap>();
    }

    internal static Transform CreateGroup(Transform parent, string groupName, Vector3 localPosition)
    {
        GameObject go = new GameObject(groupName);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        return go.transform;
    }

    internal static void CreateObject(Transform parent, ObjectData data, Sprite sprite)
    {
        GameObject go = new GameObject(data.name);
        go.transform.SetParent(parent, false);
        bool solid = data.w > 0 && data.h > 0;
        go.transform.localPosition = new Vector3(data.x, data.y, solid ? data.y * DepthPerCell : 0f);

        SpriteRenderer spriteRenderer = go.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = sprite;
        spriteRenderer.sortingOrder = solid ? ObjectOrder : FlatOrder;

        if (solid)
        {
            // ของ 1 ช่อง (ต้นไม้ หิน) กันทางแค่โคน จะได้เดินเฉียดและเดินใต้พุ่มใบได้
            bool small = data.w == 1 && data.h == 1;
            BoxCollider2D box = go.AddComponent<BoxCollider2D>();
            box.size = small ? new Vector2(0.6f, 0.5f) : new Vector2(data.w, data.h);
            box.offset = new Vector2(0f, box.size.y * 0.5f);
        }

        if (!string.IsNullOrEmpty(data.label))
        {
            bool onRoof = data.sprite.StartsWith("Building_") && data.sprite != "Building_Restaurant";
            AddLabel(go.transform, data.label, data.labelY, onRoof ? LightLabelColor : DarkLabelColor);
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

    // ---------- วาร์ป ----------

    private static void CreateWarp(Transform parent, string warpName, Vector2 position, Vector2 size, Transform destination, Collider2D bounds)
    {
        GameObject go = new GameObject(warpName);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;

        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = size;

        SetWarpTarget(go.AddComponent<EdgeWarp>(), destination, bounds);
    }

    private static void SetWarpTarget(EdgeWarp warp, Transform destination, Collider2D bounds)
    {
        SerializedObject serialized = new SerializedObject(warp);
        serialized.FindProperty("destination").objectReferenceValue = destination;
        serialized.FindProperty("destinationCameraBounds").objectReferenceValue = bounds;
        serialized.ApplyModifiedProperties();
    }

    // ชั่วคราวจนกว่าจะย้ายร้านจริง: แถบทดสอบหน้าร้านเดิม → ที่ดินใหม่ / ประตูร้านบนที่ดินใหม่ → ในร้าน
    private static void ConnectRestaurant(Transform warpRoot, AreaData land, Collider2D landBounds)
    {
        ObjectData restaurant = land.objects.First(o => o.sprite == "Building_Restaurant");
        Vector2 door = new Vector2(land.x + restaurant.x, land.y + restaurant.y);

        Transform arrive = CreateGroup(warpRoot, "Arrive_Land_From_OldYard", new Vector3(door.x, door.y - 1.5f, 0f));
        GameObject oldYardWarp = GameObject.Find("EdgeWarp_TestA");
        if (oldYardWarp != null && oldYardWarp.TryGetComponent(out EdgeWarp warp))
        {
            SetWarpTarget(warp, arrive, landBounds);
        }
        else
        {
            Debug.LogWarning("WorldBlockoutBuilder: 'EdgeWarp_TestA' was not found. The old yard is not connected to the new land.");
        }

        GameObject shopEntry = GameObject.Find("ShopEntryFront");
        GameObject shopBounds = GameObject.Find("CameraBounds_Shop");
        Collider2D shopCollider = shopBounds != null ? shopBounds.GetComponent<CompositeCollider2D>() : null;
        if (shopEntry != null && shopCollider != null)
        {
            CreateWarp(warpRoot, "Warp_Land_RestaurantDoor", door + new Vector2(0f, -0.15f), new Vector2(1.4f, 0.3f), shopEntry.transform, shopCollider);
        }
        else
        {
            Debug.LogWarning("WorldBlockoutBuilder: 'ShopEntryFront' or 'CameraBounds_Shop' was not found. The restaurant door has no warp.");
        }

        // แถบทดสอบขากลับของ V1 ใช้แถบจริงแทนแล้ว
        DestroyIfFound("EdgeWarp_TestB");
        DestroyIfFound("Test_VillageArrive");
    }

    // ---------- หมู่บ้านเดิม ----------

    // อาคารและของตกแต่งเดิม: วาดทับผู้เล่น + อาคารกันทางน้อยลง 1 แถว (เดินหลังบ้านได้) + เอาที่กั้นถนนออกให้เดินดูได้
    private static void UpdateVillageObjects()
    {
        GameObject village = GameObject.Find(VillageRootName);
        if (village == null)
        {
            Debug.LogWarning($"WorldBlockoutBuilder: '{VillageRootName}' was not found. Village buildings were not updated.");
            return;
        }

        DestroyIfFound("Prop_RoadBlock_West");
        DestroyIfFound("Prop_RoadBlock_East");

        foreach (SpriteRenderer spriteRenderer in village.GetComponentsInChildren<SpriteRenderer>(true))
        {
            Transform item = spriteRenderer.transform;
            Undo.RecordObject(spriteRenderer, UndoName);
            Undo.RecordObject(item, UndoName);
            spriteRenderer.sortingOrder = ObjectOrder;
            Vector3 position = item.localPosition;
            item.localPosition = new Vector3(position.x, position.y, position.y * DepthPerCell);

            if (item.name.StartsWith("Building_") && item.TryGetComponent(out BoxCollider2D box))
            {
                Undo.RecordObject(box, UndoName);
                box.size = new Vector2(box.size.x, box.size.y - 1f);
                box.offset = new Vector2(box.offset.x, box.size.y * 0.5f);
            }
        }

        foreach (TextMeshPro label in village.GetComponentsInChildren<TextMeshPro>(true))
        {
            Undo.RecordObject(label, UndoName);
            label.sortingOrder = LabelOrder;
            EditorUtility.SetDirty(label);
        }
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
