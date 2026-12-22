using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// [เฟอร์นิเจอร์ F2–F3] ปุ่มของผู้เล่นสำหรับเฟอร์นิเจอร์ แบบ Stardew
// | ปุ่ม      | ถือเฟอร์นิเจอร์ (ช่อง Hotbar ที่เลือก)               | ไม่ได้ถือ (มือว่าง / ถืออาหาร)  |
// | คลิกซ้าย  | วางตรงช่องเป้าหมาย (ช่องวางไม่ได้ + มีของ = เก็บชิ้นนั้น) | เก็บเฟอร์นิเจอร์ที่ช่องเป้าหมาย |
// | R         | หมุน (เฉพาะชิ้นที่หมุนได้)                            | -                               |
// - [แก้ 12 ธ.ค. แบบ Stardew] ในบ้านวางได้ทุกที่ที่เมาส์ชี้ (เมาส์อยู่บน UI = ใช้ช่องตรงหน้าผู้เล่น)
// - [แก้ 12 ธ.ค. รอบ 4 ผู้ใช้] เก็บได้เฉพาะชิ้นที่อยู่ห่างตัวไม่เกิน 1 ช่อง (กันเผลอเก็บ)
// - ของที่ถืออยู่ติดเมาส์โดยให้กลางชิ้นอยู่ใกล้เมาส์ที่สุด (ขึ้น/ลง/ซ้าย/ขวา ระยะเท่ากัน)
// - วางชิ้นสุดท้ายแล้ว = เอาออกจากช่อง Hotbar
// - [แขวนผนัง 22 ธ.ค.] ของแขวนผนังใช้ปุ่มเดิม ชี้ที่หน้าผนังแล้วคลิกซ้าย / เก็บ = ยืนใต้ชิ้นนั้นใกล้ผนังแล้วคลิกซ้าย
// - ถืออาวุธหรือเครื่องมือ = คลิกซ้ายเป็นการโจมตี/ใช้เครื่องมือตามเดิม (ไม่เก็บเฟอร์นิเจอร์)
// - คลิกขวา / E ที่เตา เคาน์เตอร์ เตียง โต๊ะคอม = ใช้งานตามเดิม
// - ไม่ต้องวางในฉาก: ถ้าผู้เล่นยังไม่มีคอมโพเนนต์นี้ จะเพิ่มให้เองตอนเริ่มเกม (มี FurnitureManager ในฉากเท่านั้น)
[RequireComponent(typeof(Hotbar))]
public class FurnitureController : MonoBehaviour
{
    [Header("Reach")]
    [Tooltip("ระยะสูงสุดจากตัวผู้เล่นเป็นช่อง (0 = ไม่จำกัด แบบ Stardew ในบ้าน) เกินระยะ = ใช้ช่องตรงหน้าผู้เล่น")]
    [Min(0)] [SerializeField] private int maxDistanceCells = 0;

    [Tooltip("[12 ธ.ค. รอบ 4 ผู้ใช้] เก็บเฟอร์นิเจอร์ได้เมื่อชิ้นนั้นอยู่ห่างตัวไม่เกินกี่ช่อง (1 = 8 ช่องรอบตัว เหมือนเก็บของทั่วไป) / การวางยังใช้ระยะด้านบน")]
    [Min(0)] [SerializeField] private int pickUpReachCells = 1;

    [Tooltip("[แขวนผนัง 22 ธ.ค.] เก็บของแขวนผนังได้เมื่อมีช่องว่างระหว่างตัวผู้เล่นกับผนังไม่เกินกี่ช่อง (ในร้าน ตู้และเตาอยู่ห่างผนัง 1 ช่อง จึงต้องเผื่อ) / แนวนอนใช้ Pick Up Reach Cells")]
    [Min(0)] [SerializeField] private int wallGapCells = 2;

    [Header("Hotbar")]
    [Tooltip("วางชิ้นสุดท้ายแล้ว เอาเฟอร์นิเจอร์ออกจากช่อง Hotbar")]
    [SerializeField] private bool clearSlotWhenPlacedAll = true;

    [Header("Preview")]
    [SerializeField] private Color validColor = new Color(0.3f, 1f, 0.4f, 0.35f);
    [SerializeField] private Color invalidColor = new Color(1f, 0.3f, 0.3f, 0.4f);
    [Range(0f, 1f)] [SerializeField] private float ghostAlpha = 0.6f;
    [SerializeField] private int previewSortingOrder = 50;

    [Header("Messages")]
    [SerializeField] private string cannotRotateFormat = "{0} can't be rotated.";
    [Tooltip("ข้อความตอนกดเก็บเฟอร์นิเจอร์ที่อยู่ไกลเกิน ({0} = ชื่อ)")]
    [SerializeField] private string tooFarFormat = "Move closer to pick up the {0}.";

    [Header("Debug")]
    [SerializeField] private bool verboseLog = false;

    private Hotbar hotbar;
    private Inventory inventory;
    private PlayerController playerController;
    private InventoryUI inventoryUI;

    // ทิศที่จะวาง (กด R สลับ)
    private int rotation;

    // ภาพตัวอย่าง
    private Transform previewRoot;
    private SpriteRenderer ghost;
    private SpriteRenderer[] cellMarks = new SpriteRenderer[0];
    private Sprite squareSprite;

    // [12 ธ.ค. รอบ 4] ตำแหน่งเมาส์ล่าสุดในโลก (เมาส์ไปอยู่บน UI เช่น ข้อความเตือน = ภาพตัวอย่างค้างที่เดิม ไม่เด้งไปหน้าตัวละคร)
    private Vector2 lastMouseWorld;
    private bool hasLastMouseWorld;

    // เตือนซ้ำไม่ถี่เกิน
    private string lastReason;
    private float lastReasonTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoAttach()
    {
        if (FindFirstObjectByType<FurnitureManager>() == null)
        {
            return;
        }

        Hotbar player = FindFirstObjectByType<Hotbar>();
        if (player != null && player.GetComponent<FurnitureController>() == null)
        {
            player.gameObject.AddComponent<FurnitureController>();
        }
    }

    private void Awake()
    {
        hotbar = GetComponent<Hotbar>();
        inventory = GetComponent<Inventory>();
        playerController = GetComponent<PlayerController>();
        CreatePreview();
    }

    private void Start()
    {
        inventoryUI = FindFirstObjectByType<InventoryUI>(FindObjectsInactive.Include);
    }

    private void OnDestroy()
    {
        if (previewRoot != null)
        {
            Destroy(previewRoot.gameObject);
        }
    }

    private void Update()
    {
        FurnitureManager manager = FurnitureManager.Instance;
        if (manager == null || IsBusy())
        {
            HidePreview();
            return;
        }

        FurnitureData held = GetHeldFurniture();
        Vector2 targetWorld = GetTargetWorld(manager);
        Vector2Int target = manager.WorldToCell(targetWorld);
        Vector2Int playerCell = manager.WorldToCell(transform.position);

        Keyboard keyboard = Keyboard.current;
        if (held != null && keyboard != null && keyboard.rKey.wasPressedThisFrame)
        {
            Rotate(held);
        }

        // ภาพตัวอย่าง
        Vector2Int anchor = default;
        bool canPlace = false;
        string reason = null;
        if (held != null)
        {
            anchor = AnchorFor(held, targetWorld);
            canPlace = manager.CanPlace(held, anchor, rotation, playerCell, out reason);
            ShowPreview(held, anchor, canPlace);
        }
        else
        {
            HidePreview();
        }

        // คลิกซ้าย
        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame || IsPointerOverUI() || IsUsingWeaponOrTool())
        {
            return;
        }

        if (held != null && canPlace)
        {
            int slot = hotbar.SelectedIndex;
            if (manager.TryPlace(held, anchor, rotation, playerCell, inventory, out reason))
            {
                FaceToward(anchor, held);

                // วางชิ้นสุดท้ายของช่องนี้แล้ว = ล้างช่อง
                if (clearSlotWhenPlacedAll && hotbar.GetSlot(slot) == held && hotbar.GetCount(slot) <= 0)
                {
                    hotbar.ClearSlot(slot);
                }
            }
            else
            {
                Warn(reason);
            }
            return;
        }

        PlacedFurniture piece = manager.FindAt(target);
        if (piece != null)
        {
            // [12 ธ.ค. รอบ 4] ต้องยืนใกล้ก่อนถึงจะเก็บได้ (กันเผลอเก็บ)
            // [แขวนผนัง] ของแขวนอยู่สูงกว่าพื้น จึงนับระยะจากโคนผนังแทน
            bool inReach = piece.Data.hangsOnWall
                ? manager.IsInWallReach(piece, playerCell, pickUpReachCells, wallGapCells)
                : IsInPickUpReach(piece, playerCell);
            if (!inReach)
            {
                Warn(string.Format(tooFarFormat, piece.Data.itemName));
                return;
            }

            if (manager.TryPickUp(piece, inventory, out string pickReason))
            {
                // [12 ธ.ค. รอบ 4] เข้า Hotbar ด้วย (มีอยู่แล้ว = ช่องเดิม / ใหม่ = ช่องว่างถัดไป)
                hotbar.AddPickedUp(piece.Data);

                // ถือชนิดเดียวกันอยู่ = จำทิศของชิ้นที่เก็บ จะได้วางคืนทิศเดิม
                if (held == piece.Data)
                {
                    rotation = piece.Rotation;
                }
            }
            else
            {
                Warn(pickReason);
            }
            return;
        }

        if (held != null)
        {
            Warn(reason);
        }
    }

    // ---------- เงื่อนไข ----------

    // [12 ธ.ค. รอบ 4] ช่องของชิ้นนี้ที่ใกล้ผู้เล่นที่สุด ห่างไม่เกิน pickUpReachCells (นับแนวทแยงเป็น 1 ช่อง)
    private bool IsInPickUpReach(PlacedFurniture piece, Vector2Int playerCell)
    {
        RectInt rect = piece.Footprint;
        int nearestX = Mathf.Clamp(playerCell.x, rect.xMin, rect.xMax - 1);
        int nearestY = Mathf.Clamp(playerCell.y, rect.yMin, rect.yMax - 1);
        return Mathf.Abs(nearestX - playerCell.x) <= pickUpReachCells && Mathf.Abs(nearestY - playerCell.y) <= pickUpReachCells;
    }

    private bool IsBusy()
    {
        return (inventoryUI != null && inventoryUI.IsOpen)
            || (DayEndManager.Instance != null && DayEndManager.Instance.IsDayEnding)
            || (ShopManager.Instance != null && ShopManager.Instance.IsServing)
            || MenuSelectionUI.IsAnyOpen || CookingMenuUI.IsAnyOpen || CookingSession.IsBusy
            || MailUI.IsAnyOpen || ConstructionUI.IsAnyOpen || ShopUI.IsAnyOpen || ShippingBoxUI.IsAnyOpen
            || ExhaustionCollapse.IsCollapsed || ConfirmDialog.IsAnyOpen || Stove.OpenPicker != null;
    }

    private bool IsUsingWeaponOrTool()
    {
        ItemData item = hotbar.SelectedItem;
        return item != null && hotbar.SelectedCount > 0 &&
               (item.itemType == ItemType.Weapon || item.itemType == ItemType.Tool);
    }

    private static bool IsPointerOverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    // เฟอร์นิเจอร์ในช่อง Hotbar ที่เลือก (ต้องมีในกระเป๋าอย่างน้อย 1 ชิ้น)
    private FurnitureData GetHeldFurniture()
    {
        FurnitureData data = hotbar.SelectedItem as FurnitureData;
        if (data == null || hotbar.SelectedCount <= 0)
        {
            return null;
        }

        if (!data.rotatable)
        {
            rotation = 0;
        }
        return data;
    }

    // ---------- ช่องเป้าหมาย ----------

    // จุดเป้าหมายในโลก: ตำแหน่งเมาส์ (ไม่จำกัดระยะ แบบ Stardew)
    // [12 ธ.ค. รอบ 4 ผู้ใช้] เมาส์บน UI = ใช้ตำแหน่งเมาส์ล่าสุด (ภาพตัวอย่างไม่เด้งเอง) / ยังไม่เคยมี หรือไกลเกิน = กลางช่องตรงหน้าผู้เล่น
    private Vector2 GetTargetWorld(FurnitureManager manager)
    {
        Vector2Int playerCell = manager.WorldToCell(transform.position);

        Mouse mouse = Mouse.current;
        Camera cam = Camera.main;
        if (mouse != null && cam != null && IsPointerOverUI() && hasLastMouseWorld)
        {
            return lastMouseWorld;
        }

        if (mouse != null && cam != null && !IsPointerOverUI())
        {
            Vector3 screen = mouse.position.ReadValue();
            screen.z = Mathf.Abs(cam.transform.position.z);
            Vector2 world = cam.ScreenToWorldPoint(screen);
            Vector2Int mouseCell = manager.WorldToCell(world);
            bool inRange = maxDistanceCells <= 0 ||
                (Mathf.Abs(mouseCell.x - playerCell.x) <= maxDistanceCells && Mathf.Abs(mouseCell.y - playerCell.y) <= maxDistanceCells);
            if (inRange)
            {
                lastMouseWorld = world;
                hasLastMouseWorld = true;
                return world;
            }
        }

        Vector2Int facing = playerController != null ? playerController.Facing : Vector2Int.down;
        Vector2Int cell = playerCell + facing;
        return new Vector2(cell.x + 0.5f, cell.y + 0.5f);
    }

    // ช่องมุมซ้ายล่างที่ทำให้กลางชิ้นอยู่ใกล้จุดเป้าหมายที่สุด (ระยะทุกทิศเท่ากัน)
    private Vector2Int AnchorFor(FurnitureData data, Vector2 targetWorld)
    {
        Vector2Int s = data.GetSize(rotation);
        return new Vector2Int(
            Mathf.FloorToInt(targetWorld.x - s.x * 0.5f + 0.5f),
            Mathf.FloorToInt(targetWorld.y - s.y * 0.5f + 0.5f));
    }

    private void Rotate(FurnitureData data)
    {
        if (!data.rotatable)
        {
            Warn(string.Format(cannotRotateFormat, data.itemName));
            return;
        }

        rotation = (rotation + 1) % 2;
        if (verboseLog)
        {
            Debug.Log($"FurnitureController: Rotation {rotation}.");
        }
    }

    private void FaceToward(Vector2Int anchor, FurnitureData data)
    {
        if (playerController == null)
        {
            return;
        }
        Vector2Int s = data.GetSize(rotation);
        playerController.FaceToward(new Vector2(anchor.x + s.x * 0.5f, anchor.y + s.y * 0.5f));
    }

    private void Warn(string reason)
    {
        if (string.IsNullOrEmpty(reason))
        {
            return;
        }
        if (reason == lastReason && Time.unscaledTime - lastReasonTime < 1f)
        {
            return;
        }
        lastReason = reason;
        lastReasonTime = Time.unscaledTime;
        NotificationUI.Post(reason);
    }

    // ---------- ภาพตัวอย่าง ----------

    private void CreatePreview()
    {
        Texture2D texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, Color.white);
        texture.filterMode = FilterMode.Point;
        texture.Apply();
        squareSprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);

        GameObject root = new GameObject("FurniturePreview");
        previewRoot = root.transform;

        GameObject ghostGo = new GameObject("Ghost");
        ghostGo.transform.SetParent(previewRoot, false);
        ghost = ghostGo.AddComponent<SpriteRenderer>();
        ghost.sortingOrder = previewSortingOrder + 1;

        root.SetActive(false);
    }

    private void ShowPreview(FurnitureData data, Vector2Int anchor, bool valid)
    {
        Vector2Int s = data.GetSize(rotation);
        EnsureCellMarks(s.x * s.y);

        previewRoot.gameObject.SetActive(true);

        int i = 0;
        for (int y = 0; y < s.y; y++)
        {
            for (int x = 0; x < s.x; x++)
            {
                SpriteRenderer mark = cellMarks[i++];
                mark.gameObject.SetActive(true);
                mark.transform.position = new Vector3(anchor.x + x + 0.5f, anchor.y + y + 0.5f, 0f);
                mark.color = valid ? validColor : invalidColor;
            }
        }
        for (; i < cellMarks.Length; i++)
        {
            cellMarks[i].gameObject.SetActive(false);
        }

        // ภาพทุกชิ้นมีจุดหมุนกลางขอบล่าง วางที่กลางขอบล่างของพื้นที่
        ghost.sprite = data.GetSprite(rotation);
        // [แขวนผนัง] ของแขวน = ตำแหน่งเดียวกับตอนแขวนจริง (กลางพื้นที่บนผนัง)
        ghost.transform.position = data.hangsOnWall
            ? PlacedFurniture.PositionFor(data, anchor, rotation, 0f)
            : new Vector3(anchor.x + s.x * 0.5f, anchor.y, 0f);
        ghost.color = new Color(1f, 1f, 1f, valid ? ghostAlpha : ghostAlpha * 0.6f);
    }

    private void EnsureCellMarks(int count)
    {
        if (cellMarks.Length >= count)
        {
            return;
        }

        SpriteRenderer[] marks = new SpriteRenderer[count];
        for (int i = 0; i < count; i++)
        {
            if (i < cellMarks.Length)
            {
                marks[i] = cellMarks[i];
                continue;
            }

            GameObject go = new GameObject($"Cell{i}");
            go.transform.SetParent(previewRoot, false);
            go.transform.localScale = new Vector3(0.94f, 0.94f, 1f);
            SpriteRenderer mark = go.AddComponent<SpriteRenderer>();
            mark.sprite = squareSprite;
            mark.sortingOrder = previewSortingOrder;
            marks[i] = mark;
        }
        cellMarks = marks;
    }

    private void HidePreview()
    {
        if (previewRoot != null && previewRoot.gameObject.activeSelf)
        {
            previewRoot.gameObject.SetActive(false);
        }
    }
}
