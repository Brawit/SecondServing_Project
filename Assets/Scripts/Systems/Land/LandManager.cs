using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

// [เฟส 2 ข้อ 5+6] ที่ดินของผู้เล่น + ผลของเครื่องมือ (ขวาน ค้อน เคียว จอบ)
// - เป้าหมายแบบเดียวกับการเก็บของป่า: เมาส์ในตาราง 3 x 3 รอบตัว → ไม่มี = ช่องข้างหน้า
// - ขวาน = ต้นไม้ ตอไม้ ท่อนไม้ กิ่งไม้ ต้นอ่อน / ค้อน = หิน + เกลี่ยดินที่ขุดกลับเป็นหญ้า / เคียว = หญ้ารก 3 ช่องพร้อมกัน / จอบ = ขุดแปลง
// - [26 ธ.ค. ผู้ใช้] เหวี่ยงได้ตลอด โดนหรือไม่โดนก็เสีย Stamina / ไม่มีกรอบเป้าหมาย / หญ้ารกเดินผ่านได้
// - ผู้ใช้ตกลง 23 ธ.ค.: ของในที่ดินเคลียร์แล้วไม่กลับมา / ต้นไม้ในป่าและทุ่งกลับมาใน 7 วัน
// - [26 ธ.ค. ผู้ใช้] เริ่มเกมใหม่ = สุ่มผังของในที่ดิน (LandLayout) แล้วคงที่ตลอดเซฟนั้น
// - [26 ธ.ค. ผู้ใช้] ดินที่ขุดแล้วไม่ปลูกอะไร ผ่านไปหลายวันสุ่มกลับเป็นหญ้า / พายุทำให้ดินว่างบางส่วนกลับเป็นหญ้า ของตกทับดินว่างได้ และฟ้าผ่าต้นไม้
//   + มีงานเพิ่มเป็นรอบ: คืนพายุทุก 28 วัน พัดกิ่งไม้ หิน หญ้ารก และต้นอ่อนมาตกในที่ดิน (เข้ากับตำนานคืนพายุของ Lanternrest)
//   พายุไม่ลงบนช่องที่มีพืช ทางเดิน และรอบบ้าน
// - ปลูกพืชจริง = เฟส 3 (ใช้ SoilCells ต่อได้)
// ทำงานหลัง SaveManager (-100) และก่อน GameClock (0) เพื่อไม่พลาดเช้าวันแรก
[DefaultExecutionOrder(-40)]
public class LandManager : MonoBehaviour
{
    public static LandManager Instance { get; private set; }

    [Header("Tilemaps")]
    [SerializeField] private Tilemap groundTilemap;
    [SerializeField] private Tilemap obstaclesTilemap;
    [Tooltip("World_Detail (ถนน เงา และดินที่ขุด)")]
    [SerializeField] private Tilemap detailTilemap;

    [Header("Land")]
    [Tooltip("กรอบที่ดินของผู้เล่น (ช่อง) ขุดแปลงได้เฉพาะในนี้")]
    [SerializeField] private RectInt landArea = new RectInt(110, 55, 80, 65);

    [Tooltip("พื้นที่ขุดได้")]
    [SerializeField] private TileBase[] tillableGround = new TileBase[0];

    [Tooltip("สนามหญ้ารอบบ้าน: ขุดไม่ได้ แต่มีต้นไม้ หิน และของจากพายุได้")]
    [SerializeField] private TileBase lawnTile;

    [Tooltip("ดินที่ขุดแล้ว")]
    [SerializeField] private TileBase soilTile;

    [Tooltip("ตัวบ้านกับลานหน้าประตู (ช่อง) ไม่สุ่มของมาวาง และพายุไม่พัดของมาตก")]
    [SerializeField] private RectInt houseArea = new RectInt(143, 71, 15, 16);

    [Header("Objects")]
    [Tooltip("วัตถุแม่ของสิ่งกีดขวางในที่ดิน")]
    [SerializeField] private Transform clearableRoot;

    [Tooltip("วัตถุแม่ของดอกไม้/หญ้าตกแต่งในที่ดิน (ขุดทับ = ซ่อน)")]
    [SerializeField] private Transform decorRoot;

    [Tooltip("ของตกแต่งในที่ดินที่ซ่อนไว้ (ชื่อขึ้นต้นด้วยคำเหล่านี้) เพราะดูเหมือนหญ้าที่ตัดได้ / ลบรายการ = แสดงเหมือนเดิม")]
    [SerializeField] private string[] hiddenDecor = { "Decor_Grass", "Decor_Fern" };

    [Tooltip("สิ่งกีดขวางทุกชนิด (ใช้โหลดเซฟและคืนพายุ)")]
    [SerializeField] private List<ClearableData> catalog = new List<ClearableData>();

    [SerializeField] private Material spriteMaterial;
    [SerializeField] private int objectSortingOrder = 5;

    [Header("Days")]
    [Tooltip("ต้นไม้ในป่า/ทุ่งกลับมาหลังถูกตัดกี่วัน")]
    [Min(1)] [SerializeField] private int worldRegrowDays = 7;

    [Tooltip("มีพายุทุกกี่วัน (28 = เดือนละครั้ง / 0 = ไม่มีพายุ)")]
    [Min(0)] [SerializeField] private int stormEveryDays = 28;

    [Tooltip("ถ้าในที่ดินมีของเกินจำนวนนี้แล้ว พายุไม่พัดมาเพิ่ม")]
    [Min(0)] [SerializeField] private int maxLandObjects = 420;

    [Header("New Game Layout")]
    [Tooltip("รุ่นของผังที่ดินในฉาก (เมนู Move Home South ตั้งให้) เซฟที่รุ่นไม่ตรง = สุ่มของในที่ดินใหม่")]
    [Min(0)] [SerializeField] private int layoutVersion = 0;

    [Tooltip("ชนิดและจำนวนของตอนเริ่มเกมใหม่ (ว่าง = เท่าที่วางในฉาก)")]
    [SerializeField] private List<LandCount> newGameCounts = new List<LandCount>();

    [Tooltip("เริ่มเกมใหม่ = สุ่มตำแหน่งต้นไม้ หิน ฯลฯ ในที่ดิน (จำนวนเท่าที่วางในฉาก) / ไม่ติ๊ก = ใช้ตำแหน่งในฉาก")]
    [SerializeField] private bool shuffleOnNewGame = true;

    [Tooltip("ทางเดินหลักที่ไม่วางของ (ช่อง) ให้เดินไปทุกทางออกได้โดยไม่ต้องเคลียร์ก่อน")]
    [SerializeField] private RectInt[] keepClear =
    {
        new RectInt(148, 55, 4, 20),  // ลงใต้
        new RectInt(110, 70, 80, 4),  // ซ้าย–ขวา
        new RectInt(158, 86, 4, 16),  // บ้าน → เหนือ
        new RectInt(160, 99, 16, 3),  // สะพาน
    };

    [Header("Idle Soil")]
    [Tooltip("ดินที่ขุดแล้วไม่ปลูกอะไร อยู่ได้แน่ๆ กี่วัน")]
    [Min(0)] [SerializeField] private int soilIdleDays = 3;

    [Tooltip("หลังจากนั้น แต่ละช่องมีโอกาสกลับเป็นหญ้าทุกเช้า (0 = ไม่กลับ)")]
    [Range(0f, 1f)] [SerializeField] private float soilRevertChance = 0.25f;

    [Tooltip("คืนพายุ: โอกาสที่ดินว่างแต่ละช่องกลับเป็นหญ้า")]
    [Range(0f, 1f)] [SerializeField] private float stormSoilRevertChance = 0.4f;

    [Tooltip("คืนพายุ: ฟ้าผ่าต้นไม้ในที่ดินกี่ต้น (เหลือแต่ตอ)")]
    [Min(0)] [SerializeField] private int lightningStrikes = 2;

    [Header("Swing")]
    [Tooltip("คลิกห่างจากตัวได้กี่ช่อง ตัวละครถึงหันตามเมาส์ (ระยะฟันและทุบไม่เปลี่ยน)")]
    [Min(1)] [SerializeField] private int faceMouseRange = 2;

    [Tooltip("หยุดเดินกี่วินาทีตอนเหวี่ยง")]
    [Min(0f)] [SerializeField] private float swingPause = 0.2f;

    [Header("Target Frame")]
    [Tooltip("ถือเครื่องมืออยู่ = แสดงกรอบที่ช่องเป้าหมาย (ปิดไว้ตามที่ผู้ใช้ขอ 26 ธ.ค.)")]
    [SerializeField] private bool showAimFrame = false;
    [SerializeField] private Color frameColor = new Color(1f, 0.97f, 0.85f, 0.85f);

    [Header("Text")]
    [SerializeField] private string stormMessage = "A storm passed in the night. It left branches and stones on your land.";
    [SerializeField] private string lightningMessage = "Lightning struck your land. A tree or two came down.";
    [SerializeField] private string needAxeMessage = "This one needs an axe.";
    [SerializeField] private string needHammerMessage = "This one needs a hammer.";
    [SerializeField] private string needScytheMessage = "A scythe would clear this.";
    [SerializeField] private string cannotTillMessage = "You can only dig soil on your own grass.";

    [Header("Debug")]
    [SerializeField] private bool verboseLog = true;

    [Serializable]
    public class LandCount
    {
        public ClearableData data;
        [Min(0)] public int count;
    }

    public int LayoutVersion => layoutVersion;

    // ผลการหาเป้าหมายของเครื่องมือ 1 ครั้ง
    public struct ToolUse
    {
        public bool isValid;
        public Vector2Int cell;
        public Clearable target;
        public string message; // เหตุผลที่ใช้ไม่ได้ (ว่าง = เหวี่ยงลมเฉยๆ)
    }

    private readonly Dictionary<Vector2Int, Clearable> byCell = new Dictionary<Vector2Int, Clearable>();
    private readonly List<Clearable> landObjects = new List<Clearable>();
    private readonly List<Clearable> worldObjects = new List<Clearable>();
    private readonly Dictionary<Vector2Int, int> soil = new Dictionary<Vector2Int, int>(); // ช่อง → วันที่ขุด
    private readonly List<Collider2D> hits = new List<Collider2D>();

    private Transform player;
    private PlayerController playerController;
    private Inventory inventory;
    private Hotbar hotbar;
    private PickupAnimator pickupAnimator;
    private InteractTargetFrame frame;
    private bool isCollected;
    private bool isRestored;
    private bool isSubscribed;

    // ช่องที่ขุดแล้ว (เฟส 3 ปลูกพืชใช้ต่อ)
    public IReadOnlyCollection<Vector2Int> SoilCells => soil.Keys;

    private int Today => GameClock.Instance != null ? GameClock.Instance.Day : 1;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("LandManager: Duplicate instance found, destroying this one.");
            Destroy(this);
            return;
        }
        Instance = this;

        if (groundTilemap == null || obstaclesTilemap == null || detailTilemap == null || soilTile == null || clearableRoot == null)
        {
            Debug.LogWarning("LandManager: Some references are missing. Run Tools > Second Serving > Finish Phase 2 Setup.", this);
        }
        FindPlayer();
    }

    private void OnEnable() { Subscribe(); }

    private void Start()
    {
        EnsureCollected();
        // SaveManager โหลดเสร็จก่อนถึงตรงนี้ (-100) ไม่มีที่ดินในเซฟ = เกมใหม่
        if (shuffleOnNewGame && !isRestored) ShuffleLand();
        Subscribe();
    }

    private void OnDisable()
    {
        if (isSubscribed && GameClock.Instance != null) GameClock.Instance.OnDayStarted -= HandleDayStarted;
        isSubscribed = false;
        if (frame != null) frame.Hide();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (frame != null) Destroy(frame.gameObject);
    }

    private void Subscribe()
    {
        if (isSubscribed || GameClock.Instance == null) return;
        GameClock.Instance.OnDayStarted += HandleDayStarted;
        isSubscribed = true;
    }

    private void FindPlayer()
    {
        PlayerInteractor found = FindFirstObjectByType<PlayerInteractor>(FindObjectsInactive.Include);
        if (found == null)
        {
            Debug.LogWarning("LandManager: Player not found. Tools will not work.", this);
            return;
        }
        player = found.transform;
        playerController = found.GetComponent<PlayerController>();
        inventory = found.GetComponent<Inventory>();
        hotbar = found.GetComponent<Hotbar>();
        pickupAnimator = found.GetComponent<PickupAnimator>();
    }

    // จดสิ่งกีดขวางทั้งหมดในฉากครั้งเดียว (SaveManager อาจเรียกก่อน Start)
    private void EnsureCollected()
    {
        if (isCollected) return;
        isCollected = true;

        foreach (Clearable clearable in FindObjectsByType<Clearable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (clearable.Data == null)
            {
                Debug.LogWarning($"LandManager: '{clearable.name}' has no Clearable Data.", clearable);
                continue;
            }
            Register(clearable);
        }

        if (decorRoot != null)
        {
            foreach (Transform decor in decorRoot)
            {
                if (IsHiddenDecor(decor)) decor.gameObject.SetActive(false);
            }
        }

        if (verboseLog) Debug.Log($"LandManager: {landObjects.Count} objects on your land, {worldObjects.Count} trees and logs in the wild.");
    }

    private bool IsHiddenDecor(Transform decor)
    {
        foreach (string prefix in hiddenDecor)
        {
            if (!string.IsNullOrEmpty(prefix) && decor.name.StartsWith(prefix)) return true;
        }
        return false;
    }

    private void Register(Clearable clearable)
    {
        clearable.ApplyBlocking();
        (clearable.IsWorld ? worldObjects : landObjects).Add(clearable);
        if (byCell.ContainsKey(clearable.Cell))
        {
            Debug.LogWarning($"LandManager: Two objects share cell {clearable.Cell}.", clearable);
        }
        byCell[clearable.Cell] = clearable;
    }

    private Clearable GetAt(Vector2Int cell)
    {
        return byCell.TryGetValue(cell, out Clearable clearable) && clearable != null && !clearable.IsCleared ? clearable : null;
    }

    // ---------- ใช้เครื่องมือ ----------

    // [26 ธ.ค. ผู้ใช้] หันตัวไปทางเมาส์ (4 ทิศ) เฉพาะตอนเมาส์อยู่ใน Face Mouse Range ช่องรอบตัว / ไกลกว่านั้น ชี้ช่องที่ยืนอยู่ หรือชี้ UI = ทิศเดิม
    public void FaceMouse()
    {
        if (player == null || playerController == null) return;
        if (!TryGetMouseWorld(out Vector2 point)) return;

        Vector2Int offset = ToCell(point) - ToCell(player.position);
        if (offset == Vector2Int.zero || Mathf.Abs(offset.x) > faceMouseRange || Mathf.Abs(offset.y) > faceMouseRange) return;
        playerController.FaceToward(point - new Vector2(0f, 0.3f)); // เทียบกับช่วงเอว ไม่ใช่เท้า
    }

    // หาเป้าหมายของเครื่องมือตอนนี้ (ยังไม่ทำอะไร) isRepeat = กดเมาส์ค้างอยู่
    // ไม่มีเป้าหมาย = isValid เป็น false แต่ cell ยังบอกช่องที่จะเหวี่ยงใส่
    public ToolUse FindUse(ItemData tool, bool isRepeat)
    {
        // เคียวกวาด 6 ช่องตามทิศที่หัน ไม่เล็งทีละช่อง
        if (tool != null && player != null && tool.toolKind == ToolKind.Scythe)
        {
            EnsureCollected();
            Vector2Int ahead = ToCell(player.position) + (playerController != null ? playerController.Facing : Vector2Int.down);
            foreach (Vector2Int cell in GetScytheCells())
            {
                Clearable grass = GetAt(cell);
                if (grass != null && grass.Data.tool == ToolKind.Scythe) return new ToolUse { cell = ahead, target = grass, isValid = true };
            }
            return CheckCell(ToolKind.Scythe, ahead, isRepeat); // ไม่มีหญ้า = เหวี่ยงลม หรือเตือนว่าต้องใช้เครื่องมืออื่น
        }

        ToolUse use = FindAimedUse(tool, isRepeat);
        if (use.isValid || tool == null || player == null || tool.toolKind == ToolKind.Hoe) return use;

        // หญ้ารกเดินทับได้ = ช่องที่ยืนอยู่ก็เป็นเป้าหมายได้ (ข้างหน้ามีก่อน = ฟันข้างหน้า)
        Vector2Int standing = ToCell(player.position);
        Clearable underfoot = GetAt(standing);
        if (underfoot != null && underfoot.Data.tool == tool.toolKind) return CheckCell(tool.toolKind, standing, isRepeat);

        Clearable near = FindInSwing(tool.toolKind, standing);
        return near != null ? CheckCell(tool.toolKind, near.Cell, isRepeat) : use;
    }

    // [26 ธ.ค. ผู้ใช้] ช่องที่เล็งไม่มีอะไร แต่มีของอยู่ในระยะเหวี่ยงด้านหน้า (ยืนเยื้องครึ่งช่อง หรือของภาพกว้าง 2 ช่อง) = โดนด้วย
    private Clearable FindInSwing(ToolKind kind, Vector2Int standing)
    {
        Vector2 facing = playerController != null ? (Vector2)playerController.Facing : Vector2.down;
        Vector2 feet = (Vector2)player.position + new Vector2(0f, -0.2f);
        Clearable best = null;
        float bestDistance = float.MaxValue;
        for (int x = -2; x <= 2; x++)
        {
            for (int y = -2; y <= 2; y++)
            {
                Clearable clearable = GetAt(standing + new Vector2Int(x, y));
                if (clearable == null || clearable.Data.tool != kind) continue;

                Vector2 offset = (Vector2)clearable.transform.position + new Vector2(0f, 0.3f) - feet;
                float forward = Vector2.Dot(offset, facing);
                float side = Mathf.Abs(offset.x * facing.y - offset.y * facing.x);
                float reachSide = clearable.Data.blockerSize.x > 0.8f ? 1.1f : 0.75f;
                if (forward < 0f || forward > 1.4f || side > reachSide || forward + side >= bestDistance) continue;
                best = clearable;
                bestDistance = forward + side;
            }
        }
        return best;
    }

    // [26 ธ.ค. ผู้ใช้] ระยะเคียว 3 x 2 ช่อง: แถวที่ยืนอยู่ (ซ้าย ตัวเอง ขวา) + แถวถัดไปข้างหน้า หมุนตามทิศที่หัน
    private List<Vector2Int> GetScytheCells()
    {
        Vector2Int facing = playerController != null ? playerController.Facing : Vector2Int.down;
        Vector2Int side = new Vector2Int(facing.y, facing.x);
        Vector2Int standing = ToCell(player.position);
        List<Vector2Int> cells = new List<Vector2Int>(6);
        for (int row = 0; row <= 1; row++)
        {
            for (int column = -1; column <= 1; column++) cells.Add(standing + facing * row + side * column);
        }
        return cells;
    }

    private ToolUse FindAimedUse(ItemData tool, bool isRepeat)
    {
        ToolUse none = default;
        if (tool == null || player == null) return none;
        EnsureCollected();

        Vector2Int standing = ToCell(player.position);
        Vector2Int facing = standing + (playerController != null ? playerController.Facing : Vector2Int.down);

        if (TryGetMouseCell(out Vector2Int mouseCell) && Mathf.Abs(mouseCell.x - standing.x) <= 1 && Mathf.Abs(mouseCell.y - standing.y) <= 1)
        {
            ToolUse byMouse = CheckCell(tool.toolKind, mouseCell, isRepeat);
            if (byMouse.isValid) return byMouse;

            // เมาส์ชี้ช่องอื่นที่ไม่ใช่ตัวเอง: จอบไม่ขุดช่องข้างหน้าแทน (กันขุดผิดช่อง)
            if (tool.toolKind == ToolKind.Hoe && mouseCell != standing) return byMouse;

            ToolUse byFacing = CheckCell(tool.toolKind, facing, isRepeat);
            return byFacing.isValid || string.IsNullOrEmpty(byMouse.message) ? byFacing : byMouse;
        }

        return CheckCell(tool.toolKind, facing, isRepeat);
    }

    private ToolUse CheckCell(ToolKind kind, Vector2Int cell, bool isRepeat)
    {
        ToolUse use = new ToolUse { cell = cell };
        Clearable clearable = GetAt(cell);

        switch (kind)
        {
            case ToolKind.Axe:
            case ToolKind.Hammer:
            case ToolKind.Scythe:
                if (clearable != null)
                {
                    use.target = clearable;
                    use.isValid = clearable.Data.tool == kind;
                    if (!use.isValid) use.message = NeedToolMessage(clearable.Data.tool);
                }
                else if (kind == ToolKind.Hammer && !isRepeat && soil.ContainsKey(cell))
                {
                    use.isValid = true; // เกลี่ยดินกลับเป็นหญ้า (ต้องกดทีละครั้ง กันกดค้างแล้วแปลงหาย)
                }
                break;

            case ToolKind.Hoe:
                if (soil.ContainsKey(cell)) break;
                if (clearable != null) use.message = NeedToolMessage(clearable.Data.tool);
                else if (CanUseCell(cell)) use.isValid = true;
                else use.message = cannotTillMessage;
                break;
        }
        return use;
    }

    private string NeedToolMessage(ToolKind kind)
    {
        switch (kind)
        {
            case ToolKind.Axe: return needAxeMessage;
            case ToolKind.Hammer: return needHammerMessage;
            case ToolKind.Scythe: return needScytheMessage;
            default: return "";
        }
    }

    // ลงมือใช้เครื่องมือกับเป้าหมายที่หาไว้ (หัก Stamina แล้วโดย PlayerActionController)
    public void Apply(ItemData tool, ToolUse use)
    {
        if (tool == null || player == null) return;

        if (playerController != null)
        {
            if (use.cell != ToCell(player.position)) playerController.FaceToward(CellCenter(use.cell));
            playerController.PauseMovement(swingPause);
        }
        PlaySwing(tool, use.cell);
        if (!use.isValid)
        {
            GameSfx.Play("swing", 0.6f, 0.08f); // เหวี่ยงลม หรือใช้เครื่องมือผิดชนิด
            return;
        }

        switch (tool.toolKind)
        {
            case ToolKind.Hoe:
                SetSoil(use.cell, true);
                GameSfx.Play("dig");
                break;

            case ToolKind.Hammer when use.target == null:
                SetSoil(use.cell, false);
                GameSfx.Play("dig", 0.8f);
                break;

            case ToolKind.Scythe:
                bool playSound = true; // โดนหลายช่องพร้อมกัน = เสียงเดียว
                foreach (Vector2Int cell in GetScytheCells())
                {
                    if (HitIfTool(cell, ToolKind.Scythe, playSound)) playSound = false;
                }
                break;

            default:
                HitIfTool(use.cell, tool.toolKind);
                break;
        }
    }

    // คืนค่า = โดนของไหม
    private bool HitIfTool(Vector2Int cell, ToolKind kind, bool playSound = true)
    {
        Clearable clearable = GetAt(cell);
        if (clearable == null || clearable.Data.tool != kind) return false;

        if (playSound) GameSfx.Play(kind == ToolKind.Axe ? "chop" : kind == ToolKind.Hammer ? "stone" : "grass", 0.9f, 0.08f);
        if (!clearable.Hit()) return true;

        ClearableData data = clearable.Data;
        Vector3 position = clearable.transform.position + new Vector3(0f, 0.4f, 0f);

        if (!clearable.IsStump && data.leavesStump)
        {
            GameSfx.Play("tree_fall");
            clearable.BecomeStump(Today);
            GiveDrops(data.drops, position);
            return true;
        }

        GiveDrops(clearable.IsStump ? data.stumpDrops : data.drops, position);
        if (clearable.IsWorld)
        {
            clearable.ClearWorld(Today);
        }
        else
        {
            RemoveLandObject(clearable);
        }
        return true;
    }

    private void RemoveLandObject(Clearable clearable)
    {
        landObjects.Remove(clearable);
        byCell.Remove(clearable.Cell);
        clearable.gameObject.SetActive(false); // ปิดก่อน ตัวกันทางหายทันทีในเฟรมนี้
        Destroy(clearable.gameObject);
    }

    // ของเข้ากระเป๋าทันที + ภาพลอยเข้าตัวแบบเก็บของป่า
    private void GiveDrops(List<ClearableDrop> drops, Vector3 position)
    {
        if (inventory == null || drops == null) return;
        foreach (ClearableDrop drop in drops)
        {
            if (drop == null || drop.item == null) continue;
            int amount = Mathf.Min(Random.Range(drop.min, Mathf.Max(drop.min, drop.max) + 1), inventory.GetSpaceFor(drop.item));
            if (amount <= 0 || !inventory.AddItem(drop.item, amount)) continue;

            if (verboseLog) Debug.Log($"LandManager: Got {drop.item.itemName} x{amount}.");
            if (pickupAnimator == null || drop.item.icon == null) continue;

            GameObject source = new GameObject("DropSource");
            source.transform.position = position;
            SpriteRenderer sprite = source.AddComponent<SpriteRenderer>();
            sprite.sprite = drop.item.icon;
            if (spriteMaterial != null) sprite.sharedMaterial = spriteMaterial;
            pickupAnimator.PlayPickup(sprite, position);
            sprite.enabled = false;
            Destroy(source);
        }
    }

    // ---------- ดิน ----------

    private void SetSoil(Vector2Int cell, bool isSoil)
    {
        if (isSoil == soil.ContainsKey(cell)) return;
        if (isSoil) soil[cell] = Today;
        else soil.Remove(cell);
        if (detailTilemap != null) detailTilemap.SetTile((Vector3Int)cell, isSoil ? soilTile : null);
        SetDecorVisible(cell, !isSoil);
    }

    private void SetDecorVisible(Vector2Int cell, bool visible)
    {
        if (decorRoot == null) return;
        foreach (Transform decor in decorRoot)
        {
            if (ToCell(decor.position + new Vector3(0f, 0.01f, 0f)) == cell && !IsHiddenDecor(decor)) decor.gameObject.SetActive(visible);
        }
    }

    // เฟส 3: คืน true เมื่อช่องนี้มีพืชปลูกอยู่ (พืชกันดินกลับเป็นหญ้า และกันของจากพายุ)
    private bool HasCrop(Vector2Int cell)
    {
        return false;
    }

    // แต่ละช่องดินว่างที่ขุดมาแล้วอย่างน้อย minDays วัน มีโอกาส chance กลับเป็นหญ้า
    private int RevertIdleSoil(int day, int minDays, float chance)
    {
        List<Vector2Int> reverted = new List<Vector2Int>();
        foreach (KeyValuePair<Vector2Int, int> entry in soil)
        {
            if (day - entry.Value >= minDays && !HasCrop(entry.Key) && Random.value < chance) reverted.Add(entry.Key);
        }
        foreach (Vector2Int cell in reverted) SetSoil(cell, false);
        return reverted.Count;
    }

    // ช่องหญ้าว่างในที่ดินตัวเอง (ขุดได้) / allowSoil = นับดินว่างที่ไม่มีพืชด้วย (พายุพัดของมาตก) / allowLawn = นับสนามหญ้ารอบบ้านด้วย
    private bool CanUseCell(Vector2Int cell, bool allowSoil = false, bool allowLawn = false)
    {
        if (!landArea.Contains(cell) || groundTilemap == null || GetAt(cell) != null) return false;
        bool isSoil = soil.ContainsKey(cell);
        if (isSoil && (!allowSoil || HasCrop(cell))) return false;

        Vector3Int tileCell = (Vector3Int)cell;
        if (Array.IndexOf(tillableGround, groundTilemap.GetTile(tileCell)) < 0) return false;
        if (obstaclesTilemap != null && obstaclesTilemap.HasTile(tileCell)) return false;
        TileBase detail = !isSoil && detailTilemap != null ? detailTilemap.GetTile(tileCell) : null;
        if (detail != null && !(allowLawn && detail == lawnTile)) return false;

        // บ้าน ตู้จดหมาย กล่องขาย แถบวาร์ป ฯลฯ (ไม่นับผู้เล่นกับกรอบกล้อง)
        ContactFilter2D filter = ContactFilter2D.noFilter;
        filter.useTriggers = true;
        Physics2D.OverlapBox(CellCenter(cell), new Vector2(0.9f, 0.9f), 0f, filter, hits);
        foreach (Collider2D hit in hits)
        {
            if (hit == null || hit.name.StartsWith("CameraBounds") || hit.GetComponent<Tilemap>() != null) continue;
            if (player != null && hit.transform.IsChildOf(player)) continue;
            return false;
        }
        return true;
    }

    // ---------- วันใหม่ ----------

    private void HandleDayStarted(int day)
    {
        EnsureCollected();
        RegrowWorld(day, false);
        GrowSaplings(day);

        int reverted = RevertIdleSoil(day, soilIdleDays, soilRevertChance);
        if (reverted > 0 && verboseLog) Debug.Log($"LandManager: {reverted} empty soil cell(s) turned back to grass (day {day}).");

        if (stormEveryDays > 0 && day > 1 && (day - 1) % stormEveryDays == 0)
        {
            RunStorm(day);
        }
    }

    private void RegrowWorld(int day, bool force)
    {
        int count = 0;
        foreach (Clearable clearable in worldObjects)
        {
            if (clearable == null || (!clearable.IsCleared && !clearable.IsStump)) continue;
            if (!force && day - clearable.Day < worldRegrowDays) continue;
            // ผู้เล่นยืนทับอยู่ = รอวันถัดไป
            if (player != null && Vector2.Distance(player.position, clearable.transform.position) < 1.5f) continue;
            clearable.Regrow();
            count++;
        }
        if (count > 0 && verboseLog) Debug.Log($"LandManager: {count} wild tree(s) grew back (day {day}).");
    }

    private void GrowSaplings(int day)
    {
        List<Clearable> grown = null;
        foreach (Clearable clearable in landObjects)
        {
            ClearableData data = clearable.Data;
            if (data.growsInto == null || data.growsInto.Length == 0 || day - clearable.Day < data.growDays) continue;
            (grown ??= new List<Clearable>()).Add(clearable);
        }
        if (grown == null) return;

        foreach (Clearable sapling in grown)
        {
            ClearableData next = sapling.Data.growsInto[Random.Range(0, sapling.Data.growsInto.Length)];
            Vector2Int cell = sapling.Cell;
            if (next == null || (player != null && ToCell(player.position) == cell)) continue;
            RemoveLandObject(sapling);
            Spawn(next, 0, cell, day);
        }
        PlayerDepth.NotifyWorldObjectsChanged();
        if (verboseLog) Debug.Log($"LandManager: {grown.Count} sapling(s) grew into trees (day {day}).");
    }

    private void RunStorm(int day)
    {
        int reverted = RevertIdleSoil(day, 0, stormSoilRevertChance);
        int struck = StrikeTrees(day);
        int placed = 0;
        foreach (ClearableData data in catalog)
        {
            if (data == null) continue;
            for (int i = 0; i < data.stormAmount && landObjects.Count < maxLandObjects; i++)
            {
                if (TryFindStormCell(data, out Vector2Int cell))
                {
                    SetSoil(cell, false); // ตกทับดินว่าง = ดินตรงนั้นกลับเป็นหญ้า
                    Spawn(data, Random.Range(0, Mathf.Max(1, data.sprites.Length)), cell, day);
                    placed++;
                }
            }
        }

        Debug.Log($"LandManager: Storm on day {day} left {placed} object(s), reverted {reverted} soil cell(s), struck {struck} tree(s).");
        if (placed > 0)
        {
            PlayerDepth.NotifyWorldObjectsChanged();
            NotificationUI.Post(stormMessage, 6f);
        }
        if (struck > 0) NotificationUI.Post(lightningMessage, 6f);
    }

    // ฟ้าผ่า: ต้นไม้ใหญ่ในที่ดินเหลือแต่ตอ (ไม่ได้ไม้)
    private int StrikeTrees(int day)
    {
        List<Clearable> trees = landObjects.FindAll(c => c != null && c.Data.leavesStump && !c.IsStump);
        int struck = 0;
        while (struck < lightningStrikes && trees.Count > 0)
        {
            int index = Random.Range(0, trees.Count);
            trees[index].BecomeStump(day);
            trees.RemoveAt(index);
            struck++;
        }
        return struck;
    }

    // ---------- สุ่มผังตอนเริ่มเกมใหม่ ----------

    // ชนิดและจำนวนจาก New Game Counts (ว่าง = เท่าที่วางในฉาก)
    private void ShuffleLand()
    {
        List<ClearableData> kinds = new List<ClearableData>();
        List<LandLayout.Piece> pieces = new List<LandLayout.Piece>();
        if (newGameCounts.Count > 0)
        {
            foreach (LandCount entry in newGameCounts)
            {
                for (int i = 0; entry.data != null && i < entry.count; i++) kinds.Add(entry.data);
            }
        }
        else
        {
            foreach (Clearable clearable in landObjects) kinds.Add(clearable.Data);
        }
        for (int i = 0; i < kinds.Count; i++)
        {
            ClearableData data = kinds[i];
            bool isWide = data.blockerSize.x > 0.8f;
            pieces.Add(new LandLayout.Piece { id = i, group = (int)data.tool, isLarge = data.leavesStump || isWide, isWide = isWide });
        }
        if (pieces.Count == 0) return;
        foreach (Clearable clearable in landObjects.ToArray()) RemoveLandObject(clearable);

        List<Vector2Int> free = FindLayoutCells();
        int seed = Random.Range(1, int.MaxValue);
        List<LandLayout.Spot> spots = LandLayout.Build(pieces, free, houseArea.center, seed);
        foreach (LandLayout.Spot spot in spots)
        {
            ClearableData data = kinds[spot.id];
            Spawn(data, Random.Range(0, Mathf.Max(1, data.sprites.Length)), spot.cell, Today);
        }

        PlayerDepth.NotifyWorldObjectsChanged();
        Debug.Log($"LandManager: New land layout (seed {seed}): {spots.Count}/{kinds.Count} objects on {free.Count} free cells.");
    }

    private List<Vector2Int> FindLayoutCells()
    {
        HashSet<Vector2Int> decorCells = new HashSet<Vector2Int>();
        if (decorRoot != null)
        {
            foreach (Transform decor in decorRoot)
            {
                if (!IsHiddenDecor(decor)) decorCells.Add(ToCell(decor.position + new Vector3(0f, 0.01f, 0f)));
            }
        }

        List<Vector2Int> cells = new List<Vector2Int>();
        Vector2Int playerCell = player != null ? ToCell(player.position) : default;
        foreach (Vector2Int cell in landArea.allPositionsWithin)
        {
            if (houseArea.Contains(cell) || decorCells.Contains(cell) || (player != null && cell == playerCell) || IsKeptClear(cell)) continue;
            if (CanUseCell(cell, false, true)) cells.Add(cell);
        }
        return cells;
    }

    private bool IsKeptClear(Vector2Int cell)
    {
        foreach (RectInt area in keepClear)
        {
            if (area.Contains(cell)) return true;
        }
        return false;
    }

    private bool TryFindStormCell(ClearableData data, out Vector2Int cell)
    {
        bool needsRoom = data.growsInto != null && data.growsInto.Length > 0; // ต้นอ่อนต้องมีที่รอบตัวไว้โต
        for (int attempt = 0; attempt < 40; attempt++)
        {
            cell = new Vector2Int(Random.Range(landArea.xMin, landArea.xMax), Random.Range(landArea.yMin, landArea.yMax));
            if (houseArea.Contains(cell) || !CanUseCell(cell, true, true)) continue;
            if (needsRoom && !HasRoomAround(cell)) continue;
            return true;
        }
        cell = default;
        return false;
    }

    private bool HasRoomAround(Vector2Int cell)
    {
        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                Vector2Int near = cell + new Vector2Int(x, y);
                if (GetAt(near) != null || HasCrop(near)) return false;
            }
        }
        return true;
    }

    private Clearable Spawn(ClearableData data, int variant, Vector2Int cell, int day)
    {
        Clearable clearable = Clearable.Create(data, variant, cell, clearableRoot, spriteMaterial, objectSortingOrder);
        clearable.Day = day;
        Register(clearable);
        return clearable;
    }

    // ---------- กรอบเป้าหมาย + ภาพเหวี่ยง ----------

    private void LateUpdate()
    {
        if (!showAimFrame) return;

        ItemData tool = hotbar != null && hotbar.SelectedCount > 0 ? hotbar.SelectedItem : null;
        bool show = tool != null && tool.itemType == ItemType.Tool && tool.toolKind != ToolKind.None
            && playerController != null && playerController.CanMove
            && (ShopManager.Instance == null || !ShopManager.Instance.IsServing);
        ToolUse use = show ? FindUse(tool, false) : default;
        if (!use.isValid)
        {
            if (frame != null) frame.Hide();
            return;
        }

        if (frame == null)
        {
            SpriteRenderer playerRenderer = player.GetComponent<SpriteRenderer>();
            frame = InteractTargetFrame.Create(spriteMaterial != null ? spriteMaterial : (playerRenderer != null ? playerRenderer.sharedMaterial : null),
                playerRenderer != null ? playerRenderer.sortingLayerID : 0, 100);
        }
        frame.Show(new Bounds(CellCenter(use.cell), new Vector3(0.9f, 0.9f, 0f)), 0.05f, 0f, frameColor);
    }

    // ภาพเครื่องมือหมุนตอนเหวี่ยง (ชั่วคราวจนกว่าจะมีท่าทางตัวละคร เฟส 4)
    private void PlaySwing(ItemData tool, Vector2Int cell)
    {
        if (tool.icon == null) return;
        StartCoroutine(SwingRoutine(tool.icon, cell));
    }

    private IEnumerator SwingRoutine(Sprite icon, Vector2Int cell)
    {
        GameObject go = new GameObject("ToolSwing");
        SpriteRenderer sprite = go.AddComponent<SpriteRenderer>();
        sprite.sprite = icon;
        sprite.sortingOrder = 101;
        if (spriteMaterial != null) sprite.sharedMaterial = spriteMaterial;

        Vector2 toTarget = CellCenter(cell) - (Vector2)player.position;
        bool left = toTarget.x < -0.1f;
        sprite.flipX = left;
        const float duration = 0.18f;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float u = t / duration;
            float angle = Mathf.Lerp(50f, -60f, u * u) * (left ? -1f : 1f);
            go.transform.position = player.position + (Vector3)(toTarget * 0.45f) + new Vector3(0f, 0.1f, 0f);
            go.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            yield return null;
        }
        Destroy(go);
    }

    // ---------- ช่วย ----------

    private static Vector2Int ToCell(Vector3 world)
    {
        return new Vector2Int(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.y));
    }

    private static Vector2 CellCenter(Vector2Int cell)
    {
        return new Vector2(cell.x + 0.5f, cell.y + 0.5f);
    }

    private static bool TryGetMouseCell(out Vector2Int cell)
    {
        bool found = TryGetMouseWorld(out Vector2 point);
        cell = found ? ToCell(point) : default;
        return found;
    }

    private static bool TryGetMouseWorld(out Vector2 point)
    {
        point = default;
        Mouse mouse = Mouse.current;
        Camera cam = Camera.main;
        if (mouse == null || cam == null) return false;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return false;

        Vector3 screen = mouse.position.ReadValue();
        screen.z = Mathf.Abs(cam.transform.position.z);
        point = cam.ScreenToWorldPoint(screen);
        return true;
    }

    // ---------- เซฟ / โหลด ----------

    public void CaptureState(SaveData data)
    {
        EnsureCollected();
        data.landSaved = true;
        data.landLayoutVersion = layoutVersion;
        foreach (Clearable clearable in landObjects)
        {
            data.landObjectIds.Add(clearable.Data.clearableId);
            data.landObjectX.Add(clearable.Cell.x);
            data.landObjectY.Add(clearable.Cell.y);
            data.landObjectVariants.Add(clearable.Variant);
            data.landObjectDays.Add(clearable.Day);
            data.landObjectStumps.Add(clearable.IsStump);
        }

        foreach (KeyValuePair<Vector2Int, int> entry in soil)
        {
            data.soilX.Add(entry.Key.x);
            data.soilY.Add(entry.Key.y);
            data.soilDays.Add(entry.Value);
        }

        foreach (Clearable clearable in worldObjects)
        {
            if (clearable == null || (!clearable.IsCleared && !clearable.IsStump)) continue;
            data.wildClearedIds.Add(clearable.WorldId);
            data.wildClearedDays.Add(clearable.Day);
            data.wildClearedStumps.Add(clearable.IsStump);
        }
    }

    // เซฟเก่าที่ยังไม่มีที่ดินใหม่ (landSaved = false) = สุ่มผังใหม่ใน Start
    public void RestoreState(SaveData data)
    {
        EnsureCollected();
        if (data == null || !data.landSaved) return;

        // ผังในฉากเปลี่ยนไปแล้ว = ตำแหน่งเก่าใช้ไม่ได้ (Start จะสุ่มใหม่) คืนเฉพาะต้นไม้ในป่า
        isRestored = data.landLayoutVersion == layoutVersion;
        int skipped = isRestored ? RestoreLand(data) : 0;

        for (int i = 0; i < data.wildClearedIds.Count; i++)
        {
            Clearable clearable = worldObjects.Find(c => c != null && c.WorldId == data.wildClearedIds[i]);
            if (clearable == null) continue;
            if (data.wildClearedStumps[i]) clearable.BecomeStump(data.wildClearedDays[i]);
            else clearable.ClearWorld(data.wildClearedDays[i]);
        }

        if (!isRestored) Debug.Log($"LandManager: The land map changed (save {data.landLayoutVersion}, scene {layoutVersion}). The land will be shuffled once.");
        Debug.Log($"LandManager: Restored {landObjects.Count} land objects, {soil.Count} soil cells, {data.wildClearedIds.Count} cleared wild objects ({skipped} skipped).");
    }

    // ของและดินในที่ดิน คืนค่า = จำนวนที่ข้าม
    private int RestoreLand(SaveData data)
    {
        foreach (Clearable clearable in landObjects.ToArray()) RemoveLandObject(clearable);

        int skipped = 0;
        for (int i = 0; i < data.landObjectIds.Count; i++)
        {
            ClearableData kind = catalog.Find(c => c != null && c.clearableId == data.landObjectIds[i]);
            Vector2Int cell = new Vector2Int(data.landObjectX[i], data.landObjectY[i]);
            if (kind == null || byCell.ContainsKey(cell))
            {
                skipped++;
                continue;
            }
            Clearable clearable = Spawn(kind, data.landObjectVariants[i], cell, data.landObjectDays[i]);
            if (data.landObjectStumps[i]) clearable.BecomeStump(data.landObjectDays[i]);
        }

        foreach (Vector2Int cell in new List<Vector2Int>(soil.Keys)) SetSoil(cell, false);
        for (int i = 0; i < data.soilX.Count; i++)
        {
            Vector2Int cell = new Vector2Int(data.soilX[i], data.soilY[i]);
            SetSoil(cell, true);
            soil[cell] = data.soilDays != null && i < data.soilDays.Count ? data.soilDays[i] : data.day;
        }

        return skipped;
    }

    // ---------- Debug (คลิกขวาที่หัวคอมโพเนนต์ระหว่าง Play) ----------

    [ContextMenu("Debug: Storm Now")]
    private void DebugStorm()
    {
        if (Application.isPlaying) RunStorm(Today);
    }

    [ContextMenu("Debug: Regrow Wild Trees Now")]
    private void DebugRegrow()
    {
        if (Application.isPlaying) RegrowWorld(Today, true);
    }

    [ContextMenu("Debug: Idle Soil Morning Now")]
    private void DebugSoil()
    {
        if (Application.isPlaying) Debug.Log($"LandManager: {RevertIdleSoil(Today, 0, soilRevertChance)} soil cell(s) turned back to grass.");
    }

    // ดูผังแบบอื่นโดยไม่ต้องลบเซฟ (นอนแล้วผังนี้จะถูกเซฟ)
    [ContextMenu("Debug: Shuffle Land Now")]
    private void DebugShuffle()
    {
        if (Application.isPlaying) ShuffleLand();
    }

    [ContextMenu("Debug: Print Land")]
    private void DebugPrint()
    {
        int wild = worldObjects.FindAll(c => c != null && (c.IsCleared || c.IsStump)).Count;
        int nextStorm = stormEveryDays > 0 ? ((Today - 1) / stormEveryDays + 1) * stormEveryDays + 1 : 0;
        Debug.Log($"LandManager: Day {Today}, {landObjects.Count} land objects, {soil.Count} soil cells, {wild} wild objects cleared, next storm morning = day {nextStorm}.");
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(landArea.center, (Vector2)landArea.size);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(houseArea.center, (Vector2)houseArea.size);
    }
}
