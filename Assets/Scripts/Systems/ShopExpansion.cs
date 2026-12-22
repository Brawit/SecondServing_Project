using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// [แผนขยายร้าน E2–E6 20 ธ.ค. / แก้งาน 2+3 20 ธ.ค. ค่ำ] ห้องร้านโตตามเลเวลร้าน + ห้องนอนโตตามขั้นบ้าน + ของรางวัล
// ผู้ใช้ตกลง (ฉบับแก้ 20 ธ.ค. ค่ำ):
// - ผนังสูง 3 ช่องทุกห้อง (ต่อขึ้นด้านบน พื้นที่วางของเท่าเดิม)
// - ร้าน: Lv1 16 x 11 / Lv2 22 x 12 (ทุบผนังขวา) / Lv3 25 x 14 + หน้าร้านโค้งยื่นลง 4 แถว / Lv4 แปดเหลี่ยม 26 x 22 ตัดมุม 4 ช่อง
//   ทุกเลเวลครอบพื้นเลเวลก่อนหน้าทุกช่อง (เฟอร์นิเจอร์ไม่ต้องย้าย) / ผนังซ้ายอยู่ที่เดิม = ห้องนอนอยู่ที่เดิม
//   ของติดผนังบนเลื่อนขึ้นตามผนังของคอลัมน์ที่มันอยู่ (ค่าเลื่อนคิดไว้แล้วตอนกด Setup Shop Expansion)
//   ประตูหน้าในร้านเลื่อนไปกลางผนังล่างของห้องใหม่ (Lv3–4) ประตูด้านนอกบ้านไม่เปลี่ยน
// - ห้องนอน: ขั้น 1 9 x 8 / ขั้น 2 12 x 9 / ขั้น 3 15 x 10 โตไปทางซ้ายและด้านล่าง ประตูหลังเลื่อนตามผนังซ้าย
// - บ้านด้านนอกไม่ขยายแล้ว (ผู้ใช้ 20 ธ.ค. ค่ำ: เปลี่ยนแค่หน้าตา = งาน 4) → Setup ตั้งความกว้างปีกใหม่เป็น 0 ทุกเลเวล (โค้ดปีกยังอยู่ รอแก้ในงาน 4)
// - ของรางวัล (เข้ากระเป๋าแท็บ Furniture ให้ผู้เล่นวางเอง): ร้าน Lv2 Dining Table Set / Lv3 Fine Wood Table / Lv4 Linen Table
//   ห้องนอนขั้น 3 = Double Bed (เตียงเดิมยังอยู่ ผู้เล่นสลับเอง)
// วิธีทำ: เก็บผังห้องทุกเลเวลไว้ใน RoomLayoutSet แล้วทา tile ทั้งกรอบตอนเล่น
// - ตอนเริ่มเกม / โหลดเซฟ / เลเวลเปลี่ยน = ทาตามเลเวลปัจจุบัน เซฟไม่ต้องเก็บผัง (ร้านรู้เลเวลอยู่แล้ว / ขั้นห้องนอนเก็บใน SaveData.bedroomLevel)
// - ของรางวัลให้ "ตอนเลเวลขึ้นจริง" เท่านั้น (OnLevelUp / งานช่างห้องนอนเสร็จ) โหลดเซฟไม่ให้ซ้ำ
// สร้างและผูกอัตโนมัติจาก Tools > Second Serving > Setup Shop Expansion
public class ShopExpansion : MonoBehaviour
{
    public static ShopExpansion Instance { get; private set; }

    [Header("Layouts")]
    [Tooltip("ผังห้องทุกเลเวล (Assets/Construction/ShopExpansionLayouts.asset)")]
    [SerializeField] private RoomLayoutSet layouts;

    [Header("Tilemaps")]
    [SerializeField] private Tilemap groundTilemap;
    [Tooltip("Tilemap ผนัง (ชื่อในฉาก Obstables)")]
    [SerializeField] private Tilemap obstaclesTilemap;
    [Tooltip("Tilemap World_Detail (ความมืดนอกห้อง)")]
    [SerializeField] private Tilemap detailTilemap;

    [Header("Shop Room")]
    [Tooltip("[เลิกใช้ 22 ธ.ค.] ของติดผนังแบบอยู่กับที่ / ตอนนี้ของแขวนเป็นเฟอร์นิเจอร์ FurnitureManager เลื่อนตามผนังให้ (Setup Wall Furniture ล้างรายการนี้)")]
    [SerializeField] private Transform[] shopWallDecor = new Transform[0];

    [Tooltip("ตำแหน่งเดิมของของติดผนัง (ตอนร้านเลเวล 1) ลำดับเดียวกับด้านบน")]
    [SerializeField] private Vector2[] shopWallDecorBase = new Vector2[0];

    [Tooltip("ผนังบนเลื่อนขึ้นกี่ช่องในแต่ละเลเวล (index 0 = เลเวล 1) ใช้เมื่อไม่มีค่าเลื่อนรายชิ้นด้านล่าง")]
    [SerializeField] private int[] shopWallRaise = { 0, 1, 2, 3 };

    [Tooltip("[งาน 2+3] ค่าเลื่อนขึ้นของของติดผนังรายชิ้น ทุกเลเวล: index = (เลเวล - 1) x จำนวนชิ้น + ลำดับชิ้น (Setup คิดให้จากผนังของคอลัมน์ที่ของอยู่)")]
    [SerializeField] private float[] shopWallDecorOffsets = new float[0];

    [Header("Front Door")]
    [Tooltip("[งาน 2+3] ประตูหน้าในร้าน (DoorFrontInside, ShopEntryFront, ภาพประตู DoorSouth_1) เลื่อนไปกลางผนังล่างของห้องใหม่")]
    [SerializeField] private Transform[] frontDoorParts = new Transform[0];

    [Tooltip("ตำแหน่งเดิมของประตูหน้า (ตอนร้านเลเวล 1) ลำดับเดียวกับด้านบน")]
    [SerializeField] private Vector2[] frontDoorBase = new Vector2[0];

    [Tooltip("ประตูหน้าเลื่อนกี่ช่องในแต่ละเลเวล (index 0 = เลเวล 1)")]
    [SerializeField] private Vector2[] frontDoorOffsets = { Vector2.zero, Vector2.zero, new Vector2(4f, -4f), new Vector2(4f, -4f) };

    [Header("Bedroom")]
    [Tooltip("ประตูหลังในห้องนอน (DoorBackInside, ShopEntryBack, ภาพประตู DoorSide_1) เลื่อนตามผนังซ้าย")]
    [SerializeField] private Transform[] bedroomDoorParts = new Transform[0];

    [Tooltip("ตำแหน่งเดิมของประตูหลัง (ตอนห้องนอนขั้น 1) ลำดับเดียวกับด้านบน")]
    [SerializeField] private Vector2[] bedroomDoorBase = new Vector2[0];

    [Tooltip("ผนังซ้ายของห้องนอนเลื่อนกี่ช่อง (ลบ = ไปทางซ้าย) ในแต่ละขั้น (index 0 = ขั้น 1)")]
    [SerializeField] private int[] bedroomWallShiftX = { 0, -3, -6 };

    [Header("Outside")]
    [Tooltip("ภาพปีกใหม่ข้างร้าน (ลูกของอาคารร้าน)")]
    [SerializeField] private SpriteRenderer wingRenderer;

    [Tooltip("ตัวกันทางของปีกใหม่")]
    [SerializeField] private BoxCollider2D wingCollider;

    [Tooltip("ภาพปีกใหม่แต่ละเลเวล (index 0 = เลเวล 1 ไม่มีปีก)")]
    [SerializeField] private Sprite[] wingSprites = new Sprite[4];

    [Tooltip("ความกว้างปีกใหม่ (ช่อง) แต่ละเลเวล (index 0 = เลเวล 1)")]
    [SerializeField] private int[] wingWidths = { 0, 0, 0, 0 };

    [Tooltip("ขอบซ้ายของปีกใหม่ = ขอบขวาของตัวร้าน (ตำแหน่ง x ในโลก)")]
    [SerializeField] private float wingLeftX = 154f;

    [Tooltip("ความสูงตัวกันทางของปีก (ช่อง)")]
    [Min(1f)] [SerializeField] private float wingColliderHeight = 3f;

    [Tooltip("ของทางขวาของร้านที่เลื่อนตามปีกใหม่ (ปีกห้องนอน ประตูหลังด้านนอก จุดโผล่)")]
    [SerializeField] private Transform[] outsideRightParts = new Transform[0];

    [Tooltip("ตำแหน่งเดิมของของทางขวา (ตอนเลเวล 1) ลำดับเดียวกับด้านบน")]
    [SerializeField] private Vector2[] outsideRightBase = new Vector2[0];

    [Header("Rewards")]
    [Tooltip("รหัสไอเทมเฟอร์นิเจอร์ที่ได้ตอนร้านขึ้นเลเวล (index 0 = เลเวล 1 ว่าง)")]
    [SerializeField] private string[] shopRewardItemIds = { "", "furn_dining_table", "furn_table_fine_wood", "furn_table_linen" };

    [Tooltip("รหัสไอเทมเฟอร์นิเจอร์ที่ได้ตอนห้องนอนขยาย (index 0 = ขั้น 1 ว่าง)")]
    [SerializeField] private string[] bedroomRewardItemIds = { "", "", "furn_double_bed" };

    [Tooltip("กระเป๋าผู้เล่น (เว้นว่าง = หาบนตัว Player)")]
    [SerializeField] private Inventory inventory;

    [Header("Text")]
    [Tooltip("บรรทัดในหน้าต่างร้านขึ้นเลเวล")]
    [SerializeField] private string shopRoomText = "The dining room is bigger now.";

    [Tooltip("{0} = ชื่อเฟอร์นิเจอร์")]
    [SerializeField] private string giftFormat = "Gift: {0} (Furniture tab in your bag)";

    [Tooltip("{0} = ชื่อเฟอร์นิเจอร์ (กระเป๋าเต็ม)")]
    [SerializeField] private string giftBagFullFormat = "No room in your bag for the gift: {0}.";

    [SerializeField] private string bedroomUpgradedText = "Your bedroom is bigger now!";

    [Header("Debug")]
    [SerializeField] private bool verboseLog = true;

    // ขั้นห้องนอน (1..MaxHouseLevel)
    public int HouseLevel { get; private set; } = 1;
    public int MaxHouseLevel => layouts != null && layouts.bedroomLevels.Count > 0 ? layouts.bedroomLevels.Count : 1;
    public bool IsMaxHouseLevel => HouseLevel >= MaxHouseLevel;

    // ส่งสัญญาณเมื่อขั้นห้องนอนเปลี่ยน
    public event Action OnHouseChanged;

    private int appliedShopLevel;
    private int appliedHouseLevel;
    private bool isSubscribed;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("ShopExpansion: Duplicate instance found, destroying this one.");
            Destroy(this);
            return;
        }
        Instance = this;

        if (inventory == null)
        {
            PlayerInteractor player = FindFirstObjectByType<PlayerInteractor>(FindObjectsInactive.Include);
            if (player != null) inventory = player.GetComponent<Inventory>();
        }

        if (layouts == null) Debug.LogWarning("ShopExpansion: Layouts is not assigned. Rooms will not grow.", this);
        if (groundTilemap == null || obstaclesTilemap == null || detailTilemap == null)
        {
            Debug.LogWarning("ShopExpansion: Ground, Obstables or World_Detail tilemap is not assigned.", this);
        }
    }

    private void OnEnable() { Subscribe(); }

    private void Start()
    {
        Subscribe();
        ApplyAll(); // เกมใหม่ = เลเวล 1 / มีเซฟ = SaveManager เรียก RestoreState อีกที ทาซ้ำไม่เป็นไร
    }

    private void OnDisable()
    {
        if (isSubscribed && ShopProgress.Instance != null)
        {
            ShopProgress.Instance.OnLevelUp -= HandleShopLevelUp;
            ShopProgress.Instance.OnProgressChanged -= HandleProgressChanged;
        }
        isSubscribed = false;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Subscribe()
    {
        if (isSubscribed || ShopProgress.Instance == null) return;
        ShopProgress.Instance.OnLevelUp += HandleShopLevelUp;
        ShopProgress.Instance.OnProgressChanged += HandleProgressChanged;
        isSubscribed = true;
    }

    private int ShopLevel => ShopProgress.Instance != null ? ShopProgress.Instance.Level : 1;

    // ---------- ร้าน ----------

    // ร้านเลเวลขึ้นจริง (ช่างสร้างเสร็จ / Debug Level +1) = ทาห้อง + ให้ของรางวัล
    private void HandleShopLevelUp(int level)
    {
        ApplyShop(level);
        GiveReward(GetEntry(shopRewardItemIds, level), $"shop level {level}");
    }

    // โหลดเซฟ / Debug Apply Values = ทาห้องตามเลเวลอย่างเดียว ไม่ให้ของ
    private void HandleProgressChanged()
    {
        if (ShopLevel != appliedShopLevel) ApplyShop(ShopLevel);
    }

    private void ApplyShop(int level)
    {
        RoomLayout layout = layouts != null ? layouts.GetShop(level) : null;
        if (layout == null)
        {
            Debug.LogWarning($"ShopExpansion: No shop layout for level {level}.");
            return;
        }

        PaintRoom(layout);

        int raise = GetEntry(shopWallRaise, level);
        int count = shopWallDecor.Length;
        bool perPiece = shopWallDecorOffsets != null && shopWallDecorOffsets.Length >= count * level && count > 0;
        for (int i = 0; i < count; i++)
        {
            if (shopWallDecor[i] == null || i >= shopWallDecorBase.Length) continue;
            if (IsWallFurniture(shopWallDecor[i])) continue; // [แขวนผนัง] FurnitureManager เลื่อนให้แล้ว
            float offset = perPiece ? shopWallDecorOffsets[(level - 1) * count + i] : raise;
            SetXY(shopWallDecor[i], shopWallDecorBase[i] + new Vector2(0f, offset));
        }

        // [งาน 2+3] ประตูหน้าในร้าน
        Vector2 doorOffset = frontDoorOffsets != null && frontDoorOffsets.Length > 0
            ? frontDoorOffsets[Mathf.Clamp(level - 1, 0, frontDoorOffsets.Length - 1)] : Vector2.zero;
        for (int i = 0; i < frontDoorParts.Length; i++)
        {
            if (frontDoorParts[i] == null || i >= frontDoorBase.Length) continue;
            SetXY(frontDoorParts[i], frontDoorBase[i] + doorOffset);
        }

        ApplyOutside(level);
        appliedShopLevel = level;
        AfterRoomChange();

        if (verboseLog) Debug.Log($"ShopExpansion: Shop room set to level {level} (front door offset {doorOffset}, outside wing {GetEntry(wingWidths, level)} tile(s)).");
    }

    // บ้านด้านนอก: ปีกใหม่ข้างร้าน + เลื่อนปีกห้องนอนและประตูหลังไปทางขวา
    private void ApplyOutside(int level)
    {
        int width = Mathf.Max(0, GetEntry(wingWidths, level));
        Sprite sprite = level - 1 >= 0 && level - 1 < wingSprites.Length ? wingSprites[level - 1] : null;

        if (wingRenderer != null)
        {
            wingRenderer.sprite = sprite;
            wingRenderer.enabled = width > 0 && sprite != null;
            Transform wing = wingRenderer.transform;
            wing.position = new Vector3(wingLeftX + width * 0.5f, wing.position.y, wing.position.z);
        }
        if (wingCollider != null)
        {
            wingCollider.enabled = width > 0;
            wingCollider.size = new Vector2(Mathf.Max(0.1f, width), wingColliderHeight);
            wingCollider.offset = new Vector2(0f, wingColliderHeight * 0.5f);
        }

        for (int i = 0; i < outsideRightParts.Length; i++)
        {
            if (outsideRightParts[i] == null || i >= outsideRightBase.Length) continue;
            SetXY(outsideRightParts[i], outsideRightBase[i] + new Vector2(width, 0f));
        }
    }

    // บรรทัดเพิ่มในหน้าต่างร้านขึ้นเลเวล (ConstructionManager เรียก)
    public void AppendShopLevelUpLines(int level, List<string> lines)
    {
        if (lines == null || level <= 1) return;
        if (!string.IsNullOrEmpty(shopRoomText)) lines.Add(shopRoomText);
        string gift = GetGiftText(GetEntry(shopRewardItemIds, level));
        if (!string.IsNullOrEmpty(gift)) lines.Add(gift);
    }

    // ข้อความของรางวัลร้านเลเวลนี้ (แจ้งเตือนตอนเช้า) ว่าง = ไม่มีของรางวัล
    public string GetShopGiftText(int level)
    {
        return GetGiftText(GetEntry(shopRewardItemIds, level));
    }

    // ---------- ห้องนอน ----------

    // งานช่างห้องนอนเสร็จ: ขั้น +1 + ทาห้อง + ของรางวัล คืนค่า false ถ้าขั้นสูงสุดแล้ว
    public bool UpgradeHouse()
    {
        if (IsMaxHouseLevel)
        {
            Debug.LogWarning("ShopExpansion: Bedroom is already at max level.");
            return false;
        }

        HouseLevel++;
        ApplyBedroom(HouseLevel);
        GiveReward(GetEntry(bedroomRewardItemIds, HouseLevel), $"bedroom level {HouseLevel}");
        OnHouseChanged?.Invoke();
        return true;
    }

    // ข้อความแจ้งเตือนตอนห้องนอนขยายเสร็จ (+ ของรางวัล)
    public string GetHouseUpgradedText(int level)
    {
        string gift = GetGiftText(GetEntry(bedroomRewardItemIds, level));
        return string.IsNullOrEmpty(gift) ? bedroomUpgradedText : $"{bedroomUpgradedText}\n{gift}";
    }

    private void ApplyBedroom(int level)
    {
        RoomLayout layout = layouts != null ? layouts.GetBedroom(level) : null;
        if (layout == null)
        {
            Debug.LogWarning($"ShopExpansion: No bedroom layout for level {level}.");
            return;
        }

        PaintRoom(layout);

        int shift = GetEntry(bedroomWallShiftX, level);
        for (int i = 0; i < bedroomDoorParts.Length; i++)
        {
            if (bedroomDoorParts[i] == null || i >= bedroomDoorBase.Length) continue;
            SetXY(bedroomDoorParts[i], bedroomDoorBase[i] + new Vector2(shift, 0f));
        }

        appliedHouseLevel = level;
        AfterRoomChange();

        if (verboseLog) Debug.Log($"ShopExpansion: Bedroom set to level {level} (back door shift {shift}).");
    }

    // ---------- ทาห้อง ----------

    private void ApplyAll()
    {
        ApplyShop(ShopLevel);
        ApplyBedroom(HouseLevel);
    }

    // [แขวนผนัง 22 ธ.ค.] ทาห้อง + ให้ของแขวนผนังเลื่อนตามผนังใหม่
    private void PaintRoom(RoomLayout layout)
    {
        RectInt area = new RectInt(layout.bounds.xMin, layout.bounds.yMin, layout.bounds.size.x, layout.bounds.size.y);
        FurnitureManager furniture = FurnitureManager.Instance;
        if (furniture != null) furniture.CaptureWallHeights(area);
        PaintLayout(layout);
        if (furniture != null) furniture.MoveWallPieces(area, inventory);
    }

    private static bool IsWallFurniture(Transform target)
    {
        PlacedFurniture piece = target.GetComponent<PlacedFurniture>();
        return piece != null && piece.Data != null && piece.Data.hangsOnWall;
    }

    private void PaintLayout(RoomLayout layout)
    {
        if (!layout.IsValid)
        {
            Debug.LogWarning($"ShopExpansion: Layout at {layout.bounds.position} has the wrong number of tiles. Run Setup Shop Expansion again.");
            return;
        }

        if (groundTilemap != null) groundTilemap.SetTilesBlock(layout.bounds, layout.ground);
        if (detailTilemap != null) detailTilemap.SetTilesBlock(layout.bounds, layout.detail);
        if (obstaclesTilemap != null) obstaclesTilemap.SetTilesBlock(layout.bounds, layout.solid);

        // [20 ธ.ค. ค่ำ] ล้างสีย้อมรายช่องที่ติดมาจากฉากเดิม (เช่น ผนังล่างแถวหน้าที่ย้อมน้ำตาลเข้ม) ให้ทุกช่องในกรอบเป็นสีของภาพจริง
        ClearTint(groundTilemap, layout.bounds);
        ClearTint(obstaclesTilemap, layout.bounds);
        ClearTint(detailTilemap, layout.bounds);
    }

    // ตั้งสีทุกช่องที่มี tile ในกรอบเป็นสีขาว (ปลดล็อกสีชั่วคราวถ้าช่องนั้นล็อกไว้)
    public static void ClearTint(Tilemap tilemap, BoundsInt bounds)
    {
        if (tilemap == null) return;
        foreach (Vector3Int cell in bounds.allPositionsWithin)
        {
            if (!tilemap.HasTile(cell) || tilemap.GetColor(cell) == Color.white) continue;
            TileFlags flags = tilemap.GetTileFlags(cell);
            bool locked = (flags & TileFlags.LockColor) != 0;
            if (locked) tilemap.SetTileFlags(cell, flags & ~TileFlags.LockColor);
            tilemap.SetColor(cell, Color.white);
            if (locked) tilemap.SetTileFlags(cell, flags);
        }
    }

    // หลังพื้น/ผนังเปลี่ยน: ลูกค้าคิดทางเดินใหม่ + จุดตื่นข้างเตียงคิดใหม่
    private void AfterRoomChange()
    {
        if (GridPathfinder.Instance != null) GridPathfinder.Instance.ClearCache();
        if (FurnitureManager.Instance != null) FurnitureManager.Instance.RefreshAfterRoomChange();
    }

    // ---------- ของรางวัล ----------

    private void GiveReward(string itemId, string reason)
    {
        if (string.IsNullOrEmpty(itemId)) return;

        ItemData item = ItemDatabase.Active != null ? ItemDatabase.Active.GetById(itemId) : null;
        if (item == null)
        {
            Debug.LogWarning($"ShopExpansion: Reward item '{itemId}' for {reason} was not found in the ItemDatabase.");
            return;
        }
        if (inventory == null)
        {
            Debug.LogWarning($"ShopExpansion: No inventory. Reward {item.itemName} for {reason} was not given.");
            return;
        }

        if (inventory.AddItem(item, 1))
        {
            Debug.Log($"ShopExpansion: Gave {item.itemName} for {reason}.");
        }
        else
        {
            NotificationUI.Post(string.Format(giftBagFullFormat, item.itemName));
            Debug.LogWarning($"ShopExpansion: Bag full. Reward {item.itemName} for {reason} was not given.");
        }
    }

    private string GetGiftText(string itemId)
    {
        if (string.IsNullOrEmpty(itemId)) return "";
        ItemData item = ItemDatabase.Active != null ? ItemDatabase.Active.GetById(itemId) : null;
        return item != null ? string.Format(giftFormat, item.itemName) : "";
    }

    // ---------- เซฟ / โหลด ----------

    public void CaptureState(SaveData data)
    {
        data.bedroomLevel = HouseLevel;
    }

    // เซฟเก่าที่ไม่มีค่า = ขั้น 1 / เรียกหลังคืนเลเวลร้านและเฟอร์นิเจอร์แล้ว (ทาห้องตามเลเวล แล้วคิดจุดตื่นใหม่)
    public void RestoreState(SaveData data)
    {
        int level = data != null ? data.bedroomLevel : 1;
        HouseLevel = Mathf.Clamp(level, 1, MaxHouseLevel);
        ApplyAll();
        // [แขวนผนัง] ทาห้องครบแล้ว = จบการคืนเฟอร์นิเจอร์จากเซฟ
        if (FurnitureManager.Instance != null) FurnitureManager.Instance.FinishRestore(inventory);
        OnHouseChanged?.Invoke();
    }

    // ---------- ช่วย ----------

    private static int GetEntry(int[] values, int level)
    {
        int index = level - 1;
        if (values == null || values.Length == 0) return 0;
        return values[Mathf.Clamp(index, 0, values.Length - 1)];
    }

    private static string GetEntry(string[] values, int level)
    {
        int index = level - 1;
        return values != null && index >= 0 && index < values.Length ? values[index] : "";
    }

    private static void SetXY(Transform target, Vector2 position)
    {
        target.position = new Vector3(position.x, position.y, target.position.z);
    }

    // ---------- Debug (คลิกขวาที่หัวคอมโพเนนต์ระหว่าง Play) ----------

    [ContextMenu("Debug: Shop Level +1 (with gift)")]
    private void DebugShopLevelUp()
    {
        if (ShopProgress.Instance != null) ShopProgress.Instance.LevelUp();
        DebugPrint();
    }

    [ContextMenu("Debug: Bedroom Level +1 (with gift)")]
    private void DebugHouseUp()
    {
        if (UpgradeHouse()) NotificationUI.PostMajor(GetHouseUpgradedText(HouseLevel));
        DebugPrint();
    }

    [ContextMenu("Debug: Bedroom Back To Level 1")]
    private void DebugHouseReset()
    {
        HouseLevel = 1;
        ApplyBedroom(1);
        OnHouseChanged?.Invoke();
        DebugPrint();
    }

    // ทดสอบงานช่างห้องนอนครบวงจร (หักเงิน ช่างเริ่มพรุ่งนี้ เสร็จตามจำนวนวัน) ระหว่างที่หน้าต่างช่างยังไม่มีปุ่มห้องนอน
    [ContextMenu("Debug: Hire Builder For Next Bedroom Upgrade")]
    private void DebugHireHouseUpgrade()
    {
        ConstructionManager manager = ConstructionManager.Instance;
        ConstructionProject project = manager != null ? manager.NextHouseUpgrade() : null;
        if (project == null)
        {
            Debug.Log("ShopExpansion: No bedroom upgrade left (or no ConstructionManager).");
            return;
        }
        if (!manager.CanStart(project, out string reason))
        {
            Debug.Log($"ShopExpansion: Can't hire for {project.displayName}: {reason}");
            NotificationUI.Post(reason);
            return;
        }
        if (manager.TryStart(project))
        {
            NotificationUI.Post($"Deal! The builder will start tomorrow. It takes {project.days} day(s).");
        }
    }

    [ContextMenu("Debug: Print Expansion")]
    private void DebugPrint()
    {
        Debug.Log($"ShopExpansion: Shop level {ShopLevel} (room painted {appliedShopLevel}), bedroom level {HouseLevel}/{MaxHouseLevel} (painted {appliedHouseLevel}).");
    }
}
