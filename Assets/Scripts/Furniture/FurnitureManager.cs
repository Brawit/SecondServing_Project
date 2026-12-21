using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// [เฟอร์นิเจอร์ F1–F4] ดูแลเฟอร์นิเจอร์ทุกชิ้น: ทะเบียน กฎการวาง เก็บ/วาง และเซฟ
// - เก็บ = ปิดวัตถุ + เพิ่มเข้ากระเป๋า 1 ชิ้น / วาง = เปิดชิ้นที่เก็บไว้ (หรือสร้างจาก prefab) + เอาออกจากกระเป๋า 1 ชิ้น
// - วางได้เฉพาะช่องที่มีพื้นในบ้าน (Floor Tiles) ไม่มีผนัง ไม่ทับของอื่น ไม่ทับช่องประตู ไม่ทับตัวผู้เล่น
// - ของกันทางวางทับกันไม่ได้ / ของแบน (พรม) วางทับกันไม่ได้ / ของกันทางวางบนพรมได้
// - วางแล้วต้องไม่ทำให้ทางเดินจากประตูไปของจำเป็น ที่นั่งลูกค้า และประตูอีกบานถูกปิด (ที่เดินถึงได้อยู่แล้วต้องยังถึงได้)
// - ห้ามเก็บ/วางระหว่างเปิดร้าน
// - [แก้ 12 ธ.ค. รอบ 4] เตียง: จุดตื่น (Follower) อยู่ขวาของเตียงก่อน → ซ้าย / ซ้ายและขวาไม่ว่าง = วางไม่ได้
// ควรมีตัวเดียวในฉาก (สร้างโดย Tools > Second Serving > Setup Furniture)
public class FurnitureManager : MonoBehaviour
{
    public static FurnitureManager Instance { get; private set; }

    [Header("Tilemaps")]
    [Tooltip("Tilemap พื้น (Ground)")]
    [SerializeField] private Tilemap groundTilemap;

    [Tooltip("Tilemap สิ่งกีดขวาง (Obstables) ช่องที่มี tile = ผนัง วางไม่ได้")]
    [SerializeField] private Tilemap obstaclesTilemap;

    [Tooltip("tile พื้นที่วางเฟอร์นิเจอร์ได้ (พื้นในร้านและห้องนอน)")]
    [SerializeField] private TileBase[] floorTiles = new TileBase[0];

    [Header("Doors")]
    [Tooltip("จุดในห้องที่ผู้เล่นเดินเข้ามา (เช่น ShopEntryFront, ShopEntryBack) = จุดเริ่มเช็กทางเดิน และห้ามวางของกันทางทับ")]
    [SerializeField] private Transform[] entryPoints = new Transform[0];

    [Tooltip("ช่องอื่นที่ห้ามวางของกันทางทับ (เช่น ประตู DoorFrontInside, DoorBackInside)")]
    [SerializeField] private Transform[] reservedPoints = new Transform[0];

    [Header("New Pieces")]
    [Tooltip("วัตถุแม่ของเฟอร์นิเจอร์ที่สร้างใหม่จาก prefab (เช่น Interior_Decor)")]
    [SerializeField] private Transform newPieceParent;

    [Header("Path Check")]
    [Tooltip("จำนวนช่องสูงสุดที่ไล่ตอนเช็กทางเดิน")]
    [Min(100)] [SerializeField] private int maxSearchCells = 4000;

    [Header("Messages")]
    [SerializeField] private string servingMessage = "You can't move furniture while the shop is open.";
    [SerializeField] private string notFloorMessage = "You can only place furniture on the floor inside.";
    [SerializeField] private string occupiedMessage = "Something is already there.";
    [SerializeField] private string doorwayMessage = "Keep the doorway clear.";
    [SerializeField] private string playerMessage = "You're standing there.";
    [SerializeField] private string pathMessage = "That would block the way.";
    [Tooltip("[12 ธ.ค. รอบ 4] ข้อความตอนเตียงไม่มีที่ว่างด้านซ้ายหรือขวา (ไว้ให้ลุกจากเตียง)")]
    [SerializeField] private string bedSideMessage = "The bed needs a free space on its left or right side.";
    [SerializeField] private string bagFullMessage = "Your bag can't hold another {0}.";
    [SerializeField] private string noPieceMessage = "No {0} left to place.";

    [Header("Bed Wake Point")]
    [Tooltip("[13 ธ.ค. รอบ 5 ผู้ใช้] จุดตื่นข้างเตียงขยับขึ้นจากกลางช่องล่างสุดกี่ช่อง (ห่างปลายเตียงมากขึ้น)\n" +
             "0 = กลางช่องล่างสุดแบบเดิม / 0.5 = ครึ่งช่อง (เตียง 2 ช่อง = กลางความยาวเตียง) / ไม่เกินกลางช่องบนสุดของด้านนั้น")]
    [Min(0f)] [SerializeField] private float wakePointRaise = 0.5f;

    [Header("Depth")]
    [Tooltip("[13 ธ.ค.] ให้ภาพเฟอร์นิเจอร์ที่กันทาง (ยกเว้นโต๊ะลูกค้า) เรียงหน้า/หลังกับผู้เล่นตามแกน Y")]
    [SerializeField] private bool sortWithPlayer = true;

    [Tooltip("ลำดับการวาดของวัตถุในโลก (ต้องเท่ากับ World Object Order ของ PlayerDepth)")]
    [SerializeField] private int worldObjectOrder = 5;

    [Header("Debug")]
    [SerializeField] private bool verboseLog = true;

    // ทุกชิ้นที่รู้จัก (รวมที่เก็บอยู่)
    private readonly List<PlacedFurniture> pieces = new List<PlacedFurniture>();
    private readonly Dictionary<string, PlacedFurniture> piecesById = new Dictionary<string, PlacedFurniture>();

    // ใช้ซ้ำตอนเช็ก
    private readonly HashSet<Vector2Int> blockedCells = new HashSet<Vector2Int>();
    private readonly HashSet<Vector2Int> reachable = new HashSet<Vector2Int>();
    private readonly Queue<Vector2Int> queue = new Queue<Vector2Int>();
    private readonly List<Vector2Int> seatBuffer = new List<Vector2Int>();
    private readonly List<Target> targetsBefore = new List<Target>();
    private readonly List<Target> targetsAfter = new List<Target>();

    // เป้าหมายที่ต้องเดินถึง (ช่องใดช่องหนึ่งในรายการ)
    private class Target
    {
        public string key;
        // [12 ธ.ค. รอบ 4] เป้าหมายนี้คือด้านซ้าย/ขวาของเตียง (ใช้เลือกข้อความเตือน)
        public bool bedSide;
        // [12 ธ.ค. รอบ 4] > 0 = cells แบ่งเป็นกลุ่มละ groupSize ช่องติดกัน ต้องเดินถึง "ครบทุกช่อง" ของกลุ่มใดกลุ่มหนึ่ง
        public int groupSize;
        public readonly List<Vector2Int> cells = new List<Vector2Int>();
    }

    private static readonly Vector2Int[] Dirs4 = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

    // แจ้งเมื่อเก็บหรือวาง (ให้ UI / ระบบอื่นอัปเดต)
    public event Action OnChanged;

    public IReadOnlyList<PlacedFurniture> Pieces => pieces;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("FurnitureManager: Duplicate instance found, destroying this one.");
            Destroy(this);
            return;
        }
        Instance = this;

        if (groundTilemap == null) Debug.LogWarning("FurnitureManager: Ground Tilemap is not assigned.", this);
        if (floorTiles == null || floorTiles.Length == 0) Debug.LogWarning("FurnitureManager: No Floor Tiles assigned. Nothing can be placed.", this);

        RegisterSceneFurniture();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    // หาเฟอร์นิเจอร์ทุกชิ้นในฉาก (รวมที่ปิดอยู่ = เก็บอยู่ในกระเป๋า) แล้วจัดตำแหน่งให้ตรงช่อง
    private void RegisterSceneFurniture()
    {
        pieces.Clear();
        piecesById.Clear();

        foreach (PlacedFurniture piece in FindObjectsByType<PlacedFurniture>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Register(piece);
            if (piece.Data != null)
            {
                piece.ApplyPlacement(piece.Anchor, piece.Rotation);
            }
        }
        FixAllFollowers();

        if (verboseLog)
        {
            Debug.Log($"FurnitureManager: Registered {pieces.Count} pieces of furniture.");
        }
    }

    private void Register(PlacedFurniture piece)
    {
        if (piece == null || pieces.Contains(piece))
        {
            return;
        }

        if (piece.Data == null)
        {
            Debug.LogWarning($"FurnitureManager: '{piece.name}' has no Furniture Data. Skipped.", piece);
            return;
        }

        if (string.IsNullOrWhiteSpace(piece.FurnitureId) || piecesById.ContainsKey(piece.FurnitureId))
        {
            Debug.LogWarning($"FurnitureManager: '{piece.name}' has an empty or duplicate id '{piece.FurnitureId}'. It will not be saved correctly.", piece);
        }
        else
        {
            piecesById.Add(piece.FurnitureId, piece);
        }

        pieces.Add(piece);
        ApplyDepthSorting(piece);
    }

    // [13 ธ.ค. รอบ 4] ภาพของชิ้นที่กันทาง (เตา เคาน์เตอร์ โต๊ะคอม ของตกแต่ง) เรียงหน้า/หลังกับผู้เล่นตามแกน Y เหมือนต้นไม้และบ้าน
    // - ปรับเฉพาะ SpriteRenderer ชื่อ "Art" ที่ลำดับการวาด 1–4 → ลำดับเดียวกับผู้เล่น (World Object Order) + เรียงที่จุดหมุน (ขอบล่าง)
    // - [13 ธ.ค. ผู้ใช้เลือกทาง ข.] โต๊ะลูกค้า: ภาพโต๊ะ (Art ของตัวโต๊ะ) เรียงตาม Y / ภาพเก้าอี้ (Seat_Left/Seat_Right > Art) คงลำดับเดิม = อยู่ใต้ลูกค้าที่นั่งเสมอ
    // - พรม (ไม่กันทาง) ไม่ปรับ
    // - [13 ธ.ค. รอบ 5] ภาพตัวโต๊ะลูกค้าเรียงที่ "กลางภาพ" แทนขอบล่าง: ขอบล่างของภาพโต๊ะต่ำกว่าตัวกันทาง
    //   ผู้เล่นยืนชิดด้านหน้าโต๊ะ (กลางตัวอยู่ที่ขอบตัวกันทาง) เลยถูกนับว่าอยู่หลังโต๊ะ = โต๊ะจาง + ทับผู้เล่น
    //   กลางภาพโต๊ะอยู่ระหว่าง "ยืนชิดด้านหน้า" กับ "ยืนชิดด้านหลัง" ทั้งแนวนอนและแนวตั้ง
    private void ApplyDepthSorting(PlacedFurniture piece)
    {
        if (!sortWithPlayer || piece == null || piece.Data == null || !piece.Data.blocksMovement)
        {
            return;
        }

        foreach (SpriteRenderer spriteRenderer in piece.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (spriteRenderer.name != "Art" || spriteRenderer.sortingOrder < 1 || spriteRenderer.sortingOrder > worldObjectOrder)
            {
                continue;
            }

            // โต๊ะ: เอาเฉพาะภาพตัวโต๊ะที่เป็นลูกตรงของโต๊ะ (ไม่เอาเก้าอี้)
            bool tableTop = IsTableTopArt(spriteRenderer);
            if (piece.Data.role == FurnitureRole.DiningTable && !tableTop)
            {
                continue;
            }

            spriteRenderer.sortingOrder = worldObjectOrder;
            spriteRenderer.spriteSortPoint = tableTop ? SpriteSortPoint.Center : SpriteSortPoint.Pivot;
        }
    }

    // [13 ธ.ค. รอบ 5] ภาพตัวโต๊ะลูกค้า (Art ลูกตรงของโต๊ะ) = เรียงที่กลางภาพ (PlayerDepth ใช้เช็กด้วย ไม่ตั้งทับเป็นขอบล่าง)
    public static bool IsTableTopArt(SpriteRenderer spriteRenderer)
    {
        if (spriteRenderer == null || spriteRenderer.name != "Art" || spriteRenderer.transform.parent == null)
        {
            return false;
        }

        PlacedFurniture piece = spriteRenderer.transform.parent.GetComponent<PlacedFurniture>();
        return piece != null && piece.Data != null && piece.Data.role == FurnitureRole.DiningTable;
    }

    // ---------- หาเฟอร์นิเจอร์ ----------

    // เฟอร์นิเจอร์ที่วางอยู่ทับช่องนี้ (ของกันทางก่อน แล้วค่อยพรม) null = ไม่มี
    public PlacedFurniture FindAt(Vector2Int cell)
    {
        PlacedFurniture flat = null;
        foreach (PlacedFurniture piece in pieces)
        {
            if (piece == null || !piece.IsPlaced || !piece.Footprint.Contains(cell))
            {
                continue;
            }

            if (piece.Data.blocksMovement)
            {
                return piece;
            }
            flat = piece;
        }
        return flat;
    }

    // ---------- เก็บ ----------

    public bool CanEdit(out string reason)
    {
        reason = null;
        if (ShopManager.Instance != null && ShopManager.Instance.IsServing)
        {
            reason = servingMessage;
            return false;
        }
        return true;
    }

    // เก็บชิ้นนี้เข้ากระเป๋า คืนค่า false พร้อมเหตุผลถ้าเก็บไม่ได้
    public bool TryPickUp(PlacedFurniture piece, Inventory inventory, out string reason)
    {
        reason = null;
        if (piece == null || !piece.IsPlaced || inventory == null)
        {
            return false;
        }

        if (!CanEdit(out reason))
        {
            return false;
        }

        FurnitureData data = piece.Data;
        if (inventory.GetSpaceFor(data) < 1)
        {
            reason = string.Format(bagFullMessage, data.itemName);
            return false;
        }

        if (!inventory.AddItem(data, 1))
        {
            reason = string.Format(bagFullMessage, data.itemName);
            return false;
        }

        piece.gameObject.SetActive(false);
        AfterChange();

        if (verboseLog)
        {
            Debug.Log($"FurnitureManager: Picked up {data.itemName} ({piece.FurnitureId}).");
        }

        if (!string.IsNullOrWhiteSpace(data.storedWarning))
        {
            NotificationUI.Post(data.storedWarning);
        }
        return true;
    }

    // ---------- วาง ----------

    // เช็กว่าวางชนิดนี้ที่ช่องมุมซ้ายล่าง + ทิศนี้ได้ไหม
    public bool CanPlace(FurnitureData data, Vector2Int cell, int rotation, Vector2Int playerCell, out string reason)
    {
        reason = null;
        if (data == null)
        {
            return false;
        }

        if (!CanEdit(out reason))
        {
            return false;
        }

        RectInt rect = new RectInt(cell, data.GetSize(rotation));

        // 1) ทุกช่องต้องเป็นพื้นในบ้าน ไม่มีผนัง
        foreach (Vector2Int c in rect.allPositionsWithin)
        {
            if (!IsFloor(c))
            {
                reason = notFloorMessage;
                return false;
            }
        }

        // 2) ไม่ทับของอื่นในชั้นเดียวกัน (กันทาง/แบน)
        foreach (PlacedFurniture other in pieces)
        {
            if (other == null || !other.IsPlaced || other.Data.blocksMovement != data.blocksMovement)
            {
                continue;
            }
            if (other.Footprint.Overlaps(rect))
            {
                reason = occupiedMessage;
                return false;
            }
        }

        if (!data.blocksMovement)
        {
            return true; // พรมไม่กันทาง จึงไม่ต้องเช็กประตูและทางเดิน
        }

        // 3) ไม่ทับประตู / ช่องหน้าประตู
        if (CoversAny(rect, entryPoints) || CoversAny(rect, reservedPoints))
        {
            reason = doorwayMessage;
            return false;
        }

        // 4) ไม่ทับตัวผู้เล่น
        if (rect.Contains(playerCell))
        {
            reason = playerMessage;
            return false;
        }

        // 5) ทางเดินที่เคยถึงได้ ต้องยังถึงได้ + ของที่จะวางต้องเดินถึงได้ (ถ้าเป็นของจำเป็น/โต๊ะลูกค้า)
        BuildBlockedCells(null, default, 0);
        CollectTargets(targetsBefore, null, default, 0);
        FloodFrom(entryPoints);
        HashSet<string> reachedBefore = new HashSet<string>();
        foreach (Target t in targetsBefore)
        {
            if (IsReached(t)) reachedBefore.Add(t.key);
        }

        BuildBlockedCells(data, cell, rotation);
        CollectTargets(targetsAfter, data, cell, rotation);
        FloodFrom(entryPoints);
        foreach (Target t in targetsAfter)
        {
            bool isNewPiece = t.key.StartsWith("new:");
            if (!IsReached(t) && (isNewPiece || reachedBefore.Contains(t.key)))
            {
                reason = t.bedSide ? bedSideMessage : pathMessage;
                return false;
            }
        }

        return true;
    }

    // วางชนิดนี้ (ใช้ชิ้นที่เก็บไว้ก่อน ไม่มี = สร้างจาก prefab) แล้วเอาออกจากกระเป๋า 1 ชิ้น
    public bool TryPlace(FurnitureData data, Vector2Int cell, int rotation, Vector2Int playerCell, Inventory inventory, out string reason)
    {
        if (!CanPlace(data, cell, rotation, playerCell, out reason))
        {
            return false;
        }

        if (inventory == null || inventory.GetCount(data) < 1)
        {
            reason = string.Format(noPieceMessage, data.itemName);
            return false;
        }

        PlacedFurniture piece = FindStoredPiece(data);
        if (piece == null)
        {
            piece = CreatePiece(data, Guid.NewGuid().ToString("N"));
        }
        if (piece == null)
        {
            reason = string.Format(noPieceMessage, data.itemName);
            Debug.LogWarning($"FurnitureManager: No stored piece and no prefab for {data.itemName}.");
            return false;
        }

        if (!inventory.RemoveItem(data, 1))
        {
            reason = string.Format(noPieceMessage, data.itemName);
            return false;
        }

        piece.ApplyPlacement(cell, rotation);
        piece.gameObject.SetActive(true);
        FixFollowers(piece);
        AfterChange();

        if (verboseLog)
        {
            Debug.Log($"FurnitureManager: Placed {data.itemName} at {cell} (rotation {piece.Rotation}).");
        }
        return true;
    }

    private PlacedFurniture FindStoredPiece(FurnitureData data)
    {
        foreach (PlacedFurniture piece in pieces)
        {
            if (piece != null && piece.Data == data && !piece.IsPlaced)
            {
                return piece;
            }
        }
        return null;
    }

    private PlacedFurniture CreatePiece(FurnitureData data, string id)
    {
        if (data.prefab == null)
        {
            return null;
        }

        GameObject go = Instantiate(data.prefab, newPieceParent);
        go.name = $"{data.name}_{id.Substring(0, Mathf.Min(6, id.Length))}";
        go.SetActive(false);

        PlacedFurniture piece = go.GetComponent<PlacedFurniture>();
        if (piece == null)
        {
            piece = go.AddComponent<PlacedFurniture>();
        }
        piece.Initialize(data, id);
        Register(piece);
        return piece;
    }

    private void AfterChange()
    {
        if (GridPathfinder.Instance != null)
        {
            GridPathfinder.Instance.ClearCache();
        }
        OnChanged?.Invoke();
    }

    // ---------- ช่อง ----------

    public Vector2Int WorldToCell(Vector3 world)
    {
        if (groundTilemap != null)
        {
            Vector3Int c = groundTilemap.WorldToCell(world);
            return new Vector2Int(c.x, c.y);
        }
        return new Vector2Int(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.y));
    }

    public bool IsFloor(Vector2Int cell)
    {
        if (groundTilemap == null)
        {
            return false;
        }

        Vector3Int c = new Vector3Int(cell.x, cell.y, 0);
        if (obstaclesTilemap != null && obstaclesTilemap.HasTile(c))
        {
            return false;
        }

        TileBase tile = groundTilemap.GetTile(c);
        return tile != null && Array.IndexOf(floorTiles, tile) >= 0;
    }

    private bool CoversAny(RectInt rect, Transform[] points)
    {
        if (points == null)
        {
            return false;
        }
        foreach (Transform point in points)
        {
            if (point != null && rect.Contains(WorldToCell(point.position)))
            {
                return true;
            }
        }
        return false;
    }

    // ---------- เช็กทางเดิน ----------

    // ช่องที่เดินไม่ได้เพราะเฟอร์นิเจอร์ (โต๊ะลูกค้า: ช่องที่นั่งเดินได้) + ชิ้นที่กำลังจะวาง (ถ้ามี)
    private void BuildBlockedCells(FurnitureData extra, Vector2Int extraCell, int extraRotation)
    {
        blockedCells.Clear();
        foreach (PlacedFurniture piece in pieces)
        {
            if (piece != null && piece.IsPlaced && piece.Data.blocksMovement)
            {
                AddBlocked(piece.Data, piece.Anchor, piece.Rotation);
            }
        }

        if (extra != null && extra.blocksMovement)
        {
            AddBlocked(extra, extraCell, extraRotation);
        }
    }

    private void AddBlocked(FurnitureData data, Vector2Int cell, int rotation)
    {
        data.GetSeatCells(rotation, seatBuffer);
        RectInt rect = new RectInt(cell, data.GetSize(rotation));
        foreach (Vector2Int c in rect.allPositionsWithin)
        {
            if (!seatBuffer.Contains(c - cell))
            {
                blockedCells.Add(c);
            }
        }
    }

    // เป้าหมาย: ข้างของจำเป็น / ที่นั่งลูกค้าแต่ละที่ / จุดเข้าห้องทุกจุด
    private void CollectTargets(List<Target> result, FurnitureData extra, Vector2Int extraCell, int extraRotation)
    {
        result.Clear();

        foreach (PlacedFurniture piece in pieces)
        {
            if (piece != null && piece.IsPlaced)
            {
                AddPieceTargets(result, piece.FurnitureId, piece.Data, piece.Anchor, piece.Rotation);
            }
        }

        if (extra != null)
        {
            AddPieceTargets(result, "new:", extra, extraCell, extraRotation);
        }

        if (entryPoints != null)
        {
            for (int i = 0; i < entryPoints.Length; i++)
            {
                if (entryPoints[i] == null) continue;
                Target t = new Target { key = $"entry:{i}" };
                t.cells.Add(WorldToCell(entryPoints[i].position));
                result.Add(t);
            }
        }
    }

    private void AddPieceTargets(List<Target> result, string key, FurnitureData data, Vector2Int cell, int rotation)
    {
        if (data.role == FurnitureRole.DiningTable)
        {
            data.GetSeatCells(rotation, seatBuffer);
            for (int i = 0; i < seatBuffer.Count; i++)
            {
                Target seat = new Target { key = $"{key}seat{i}" };
                seat.cells.Add(cell + seatBuffer[i]);
                result.Add(seat);
            }
            return;
        }

        if (!data.IsEssential)
        {
            return;
        }

        // [12 ธ.ค. รอบ 4 ผู้ใช้] เตียง: ด้านซ้ายหรือด้านขวาต้องว่าง "ทุกช่องตลอดความยาวเตียง" และเดินถึงได้ (ไว้ลุกจากเตียงตอนเช้า) ปลายเตียงไม่นับ
        if (data.role == FurnitureRole.Bed)
        {
            RectInt bed = new RectInt(cell, data.GetSize(rotation));
            Target side = new Target { key = key, bedSide = true, groupSize = bed.height };
            AddBedSide(side.cells, bed, true);
            AddBedSide(side.cells, bed, false);
            result.Add(side);
            return;
        }

        // ช่องรอบตัวของจำเป็น ช่องใดก็ได้
        Target t = new Target { key = key };
        RectInt rect = new RectInt(cell, data.GetSize(rotation));
        foreach (Vector2Int c in rect.allPositionsWithin)
        {
            foreach (Vector2Int d in Dirs4)
            {
                Vector2Int n = c + d;
                if (!rect.Contains(n))
                {
                    t.cells.Add(n);
                }
            }
        }
        result.Add(t);
    }

    // ไล่ช่องที่เดินถึงได้จากจุดเข้าห้อง
    private void FloodFrom(Transform[] starts)
    {
        reachable.Clear();
        queue.Clear();

        if (starts != null)
        {
            foreach (Transform start in starts)
            {
                if (start == null) continue;
                Vector2Int c = WorldToCell(start.position);
                if (IsWalkable(c) && reachable.Add(c))
                {
                    queue.Enqueue(c);
                }
            }
        }

        while (queue.Count > 0 && reachable.Count < maxSearchCells)
        {
            Vector2Int c = queue.Dequeue();
            foreach (Vector2Int d in Dirs4)
            {
                Vector2Int n = c + d;
                if (!reachable.Contains(n) && IsWalkable(n))
                {
                    reachable.Add(n);
                    queue.Enqueue(n);
                }
            }
        }
    }

    private bool IsWalkable(Vector2Int cell)
    {
        return IsFloor(cell) && !blockedCells.Contains(cell);
    }

    private bool IsReached(Target t)
    {
        // กลุ่ม: ต้องถึงครบทุกช่องของกลุ่มใดกลุ่มหนึ่ง
        if (t.groupSize > 0)
        {
            for (int start = 0; start + t.groupSize <= t.cells.Count; start += t.groupSize)
            {
                if (AllReached(t.cells, start, t.groupSize, true)) return true;
            }
            return false;
        }

        foreach (Vector2Int c in t.cells)
        {
            if (reachable.Contains(c)) return true;
        }
        return false;
    }

    // needReached = ต้องเดินถึงจากประตูด้วย / false = แค่เดินได้ (ว่าง)
    private bool AllReached(List<Vector2Int> cells, int start, int count, bool needReached)
    {
        for (int i = start; i < start + count; i++)
        {
            Vector2Int c = cells[i];
            if (!IsWalkable(c) || (needReached && !reachable.Contains(c))) return false;
        }
        return true;
    }

    // ช่องด้านขวา (right = true) หรือซ้ายของเตียง เรียงจากแถวล่างขึ้นบน
    private static void AddBedSide(List<Vector2Int> result, RectInt bed, bool right)
    {
        int x = right ? bed.xMax : bed.xMin - 1;
        for (int y = bed.yMin; y < bed.yMax; y++)
        {
            result.Add(new Vector2Int(x, y));
        }
    }

    // ---------- [แผนขยายร้าน 20 ธ.ค.] ห้องโต / เตียงคู่ ----------

    // พื้นหรือผนังในบ้านเปลี่ยน (ShopExpansion ทาห้องเลเวลใหม่): คิดจุดตื่นข้างเตียงใหม่ + แจ้ง UI / ทางเดินลูกค้า
    public void RefreshAfterRoomChange()
    {
        FixAllFollowers();
        AfterChange();
    }

    // จุดตื่นของเตียงที่วางอยู่ (DayEndManager ใช้แทนจุดตื่นเดิมในฉาก) ไม่มีเตียงที่วางอยู่ = null
    // วางไว้หลายเตียง = เลือกเตียงที่ใหญ่ที่สุด (เตียงคู่) เตียงเท่ากัน = ตัวแรกในรายการ
    public Transform GetPlacedBedWakePoint()
    {
        PlacedFurniture best = null;
        int bestArea = 0;
        foreach (PlacedFurniture piece in pieces)
        {
            if (piece == null || !piece.IsPlaced || piece.Data == null || piece.Data.role != FurnitureRole.Bed || piece.FollowerCount == 0)
            {
                continue;
            }

            int area = piece.Size.x * piece.Size.y;
            if (best == null || area > bestArea)
            {
                best = piece;
                bestArea = area;
            }
        }
        return best != null ? best.GetFollower(0) : null;
    }

    // ---------- จุดตื่นข้างเตียง ----------

    private void FixAllFollowers()
    {
        foreach (PlacedFurniture piece in pieces)
        {
            if (piece != null && piece.IsPlaced)
            {
                FixFollowers(piece);
            }
        }
    }

    // [แก้ 12 ธ.ค. รอบ 4 ผู้ใช้] จุดตื่นข้างเตียง: ด้านขวาของเตียงก่อน → ด้านซ้าย (ปลายเตียงไม่ใช้แล้ว) / ด้านนั้นต้องว่างทุกช่องตลอดความยาวเตียง
    // - ช่องต้องเป็นพื้นว่าง และเดินถึงได้จากประตู (ช่องที่เดินถึงไม่ได้ = ใช้เมื่อไม่มีช่องอื่นเลย)
    // - ในแต่ละด้านไล่จากแถวล่างขึ้นบน
    // - การวางเตียงบังคับไว้แล้วว่าซ้ายหรือขวาต้องว่าง (CanPlace) ถ้ายังไม่เจอ = เซฟเก่าที่วางไว้ก่อนกฎนี้ ใช้ช่องว่างใกล้สุดแทน
    private void FixFollowers(PlacedFurniture piece)
    {
        if (piece == null || piece.Data == null || piece.Data.role != FurnitureRole.Bed || piece.FollowerCount == 0)
        {
            return;
        }

        BuildBlockedCells(null, default, 0);
        FloodFrom(entryPoints);
        RectInt bed = piece.Footprint;

        // ด้านที่ว่างครบทุกช่อง: ขวาก่อน → ซ้าย (เดินถึงได้ก่อน แล้วค่อยแค่ว่าง) / จุดตื่น = ช่องล่างสุดของด้านนั้น
        List<Vector2Int> right = new List<Vector2Int>();
        List<Vector2Int> left = new List<Vector2Int>();
        AddBedSide(right, bed, true);
        AddBedSide(left, bed, false);

        Vector2Int best = default;
        bool found = false;
        foreach (bool needReached in new[] { true, false })
        {
            if (AllReached(right, 0, right.Count, needReached)) { best = right[0]; found = true; break; }
            if (AllReached(left, 0, left.Count, needReached)) { best = left[0]; found = true; break; }
        }

        // [13 ธ.ค. รอบ 5] เจอด้านที่ว่างครบ = ขยับจุดตื่นขึ้นจากช่องล่างสุด (ทั้งด้านว่างอยู่แล้ว ขยับได้ไม่เกินกลางช่องบนสุด)
        float raise = found ? Mathf.Clamp(wakePointRaise, 0f, Mathf.Max(0f, bed.height - 1f)) : 0f;

        // เซฟเก่า (วางก่อนกฎนี้): ช่องว่างช่องแรกด้านขวา → ซ้าย
        if (!found)
        {
            List<Vector2Int> order = new List<Vector2Int>(right);
            order.AddRange(left);
            found = TryPickSide(order, false, out best);
        }

        // ทางสุดท้าย (เซฟเก่า): ช่องว่างใกล้กลางเตียงที่สุด ห่างไม่เกิน 2 ช่อง
        if (!found)
        {
            Vector2 center = bed.center;
            float bestDistance = float.MaxValue;
            for (int x = bed.xMin - 2; x < bed.xMax + 2; x++)
            {
                for (int y = bed.yMin - 2; y < bed.yMax + 2; y++)
                {
                    Vector2Int c = new Vector2Int(x, y);
                    if (bed.Contains(c) || !IsWalkable(c))
                    {
                        continue;
                    }

                    float distance = (new Vector2(x + 0.5f, y + 0.5f) - center).sqrMagnitude;
                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        best = c;
                        found = true;
                    }
                }
            }
        }

        if (!found)
        {
            Debug.LogWarning($"FurnitureManager: No free cell next to {piece.Data.itemName} for the wake point.", piece);
            return;
        }

        for (int i = 0; i < piece.FollowerCount; i++)
        {
            piece.MoveFollower(i, new Vector2(best.x + 0.5f, best.y + 0.5f + raise));
        }

        if (verboseLog)
        {
            Debug.Log($"FurnitureManager: Wake point next to {piece.Data.itemName} set to {best} (raised {raise:0.##}).");
        }
    }

    // ช่องแรกในรายการที่เดินได้ (needReached = ต้องเดินถึงจากประตูด้วย)
    private bool TryPickSide(List<Vector2Int> order, bool needReached, out Vector2Int result)
    {
        foreach (Vector2Int c in order)
        {
            if (IsWalkable(c) && (!needReached || reachable.Contains(c)))
            {
                result = c;
                return true;
            }
        }

        result = default;
        return false;
    }

    // ---------- เซฟ ----------

    public void CaptureState(SaveData data)
    {
        data.furnitureIds.Clear();
        data.furnitureItemIds.Clear();
        data.furnitureX.Clear();
        data.furnitureY.Clear();
        data.furnitureRotations.Clear();
        data.furniturePlaced.Clear();

        foreach (PlacedFurniture piece in pieces)
        {
            if (piece == null || piece.Data == null || string.IsNullOrWhiteSpace(piece.FurnitureId))
            {
                continue;
            }

            data.furnitureIds.Add(piece.FurnitureId);
            data.furnitureItemIds.Add(piece.Data.itemId);
            data.furnitureX.Add(piece.Anchor.x);
            data.furnitureY.Add(piece.Anchor.y);
            data.furnitureRotations.Add(piece.Rotation);
            data.furniturePlaced.Add(piece.IsPlaced);
        }
    }

    // เซฟเก่าที่ไม่มีรายการ = ใช้ตำแหน่งในฉากตามเดิม
    public void RestoreState(SaveData data)
    {
        if (data == null || data.furnitureIds == null || data.furnitureIds.Count == 0)
        {
            return;
        }

        int restored = 0;
        int count = data.furnitureIds.Count;
        for (int i = 0; i < count; i++)
        {
            string id = data.furnitureIds[i];
            string itemId = i < data.furnitureItemIds.Count ? data.furnitureItemIds[i] : "";
            if (!piecesById.TryGetValue(id, out PlacedFurniture piece))
            {
                // ชิ้นที่สร้างใหม่ระหว่างเล่น: สร้างจาก prefab อีกครั้ง
                FurnitureData furnitureData = ItemDatabase.Active != null ? ItemDatabase.Active.GetById(itemId) as FurnitureData : null;
                piece = furnitureData != null ? CreatePiece(furnitureData, id) : null;
                if (piece == null)
                {
                    Debug.LogWarning($"FurnitureManager: Saved furniture '{id}' ({itemId}) can't be restored. Skipped.");
                    continue;
                }
            }

            int x = i < data.furnitureX.Count ? data.furnitureX[i] : piece.Anchor.x;
            int y = i < data.furnitureY.Count ? data.furnitureY[i] : piece.Anchor.y;
            int rotation = i < data.furnitureRotations.Count ? data.furnitureRotations[i] : 0;
            bool placed = i >= data.furniturePlaced.Count || data.furniturePlaced[i];

            piece.ApplyPlacement(new Vector2Int(x, y), rotation);
            piece.gameObject.SetActive(placed);
            restored++;
        }
        FixAllFollowers();

        AfterChange();
        if (verboseLog)
        {
            Debug.Log($"FurnitureManager: Restored {restored}/{count} pieces of furniture from save.");
        }
    }
}
