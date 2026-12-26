using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// ตัวรับปุ่ม "ใช้ของ" ของผู้เล่น ทำงานตามของในช่อง Hotbar ที่เลือก
//
// | ปุ่ม           | ถืออาหาร | ถือเครื่องมือ | ถืออาวุธ     |
// | คลิกซ้าย       | -        | ใช้เครื่องมือ (กดค้าง = ทำต่อเนื่อง) | Attack |
// | คลิกขวา        | กิน      | -             | Heavy Attack |
// | F (ค้าง)       | -        | -             | Block        |
// | R              | -        | -             | Skill        |
// | ค้าง F แล้วกด R | -        | -             | Ultimate     |
//
// เลือกช่อง: ลูกกลิ้งเมาส์ หรือปุ่ม 1–9, 0
// ยังไม่มีการโจมตีจริง (เฟส 3) ตอนนี้หัก Stamina/Mana/FEVER แล้วแจ้ง event + Debug.Log
// [v2 แบบ Stardew] อาวุธไม่ใช้ Stamina (ค่า = 0) / Skill ใช้ Mana / เครื่องมือใช้ Stamina
// ใช้ของไม่ได้ระหว่าง: เปิดกระเป๋า, เปิดร้าน (Hotbar ล็อก), หน้าสรุปวัน, เมาส์ชี้อยู่บน UI (เฉพาะคลิก)
// [A2] คลิกขวาที่ของซึ่งใช้งานได้ในระยะ 3 x 3 ช่อง = PlayerInteractor ใช้ของนั้น → ไม่กิน ไม่ Heavy Attack
[RequireComponent(typeof(Hotbar))]
[RequireComponent(typeof(PlayerStats))]
public class PlayerActionController : MonoBehaviour
{
    [Header("Weapon Costs (Stardew style: no Stamina)")]
    [Tooltip("Stamina ที่ใช้ต่อการตีธรรมดา แบบ Stardew = 0")]
    [Min(0f)] [SerializeField] private float attackStaminaCost = 0f;

    [Tooltip("Stamina ที่ใช้ต่อการตีหนัก แบบ Stardew = 0")]
    [Min(0f)] [SerializeField] private float heavyAttackStaminaCost = 0f;

    [Tooltip("Stamina ที่ใช้ตอนเริ่มป้องกัน แบบ Stardew = 0")]
    [Min(0f)] [SerializeField] private float blockStaminaCost = 0f;

    [Tooltip("Mana ที่ใช้ต่อการใช้สกิล")]
    [Min(0f)] [SerializeField] private float skillManaCost = 20f;

    [Header("Tool Costs")]
    [Tooltip("[เฟส 2 ข้อ 6] ไม่ใช้แล้ว: ค่า Stamina อยู่ในไฟล์ไอเทมของเครื่องมือแต่ละชิ้น (Tool Stamina) ช่องนี้เหลือไว้ให้เมนู Debug ของ PlayerStats อ่าน")]
    [Min(0f)] [SerializeField] private float toolStaminaCost = 2f;

    [Header("Cooldowns (seconds)")]
    [Min(0f)] [SerializeField] private float attackCooldown = 0.4f;
    [Min(0f)] [SerializeField] private float heavyAttackCooldown = 0.9f;
    [Min(0f)] [SerializeField] private float skillCooldown = 1.0f;
    [Min(0f)] [SerializeField] private float toolCooldown = 0.5f;
    [Min(0f)] [SerializeField] private float eatCooldown = 0.5f;

    [Header("Hotbar")]
    [Tooltip("[v2] กินจากช่อง Hotbar จนของในช่องหมด = เอาของออกจากช่องนั้นเลย (ไม่ติ๊ก = ช่องยังอยู่ ไอคอนสีเทา)")]
    [SerializeField] private bool clearSlotWhenEatenUp = true;

    [Header("Eat Confirm")]
    [Tooltip("[A2] คลิกขวากินจาก Hotbar = ถามยืนยันก่อน (หน้าต่าง Yes / No) / ปุ่ม Eat ในกระเป๋าไม่ถาม")]
    [SerializeField] private bool confirmBeforeEating = true;

    [Tooltip("ข้อความถาม ({0} = ชื่อ)")]
    [SerializeField] private string eatConfirmFormat = "Eat {0}?";

    [Tooltip("ข้อความถามของจานที่ช่องจำคุณภาพไว้ ({0} = ชื่อ, {1} = คุณภาพ)")]
    [SerializeField] private string eatConfirmQualityFormat = "Eat {0} ({1})?";

    [Header("Scroll")]
    [Tooltip("กลับทิศลูกกลิ้งเมาส์ (เลื่อนลง = ช่องซ้าย)")]
    [SerializeField] private bool invertScroll = false;

    [Tooltip("[13 ธ.ค.] ข้อความตอน Shift + ลูกล้อ สลับแบบ/คุณภาพจานหมวดใน Hotbar ({0} = ชื่อจาน, {1} = คุณภาพ / ไม่ระบุ = ว่าง)")]
    [SerializeField] private string variantSwitchedFormat = "{0}{1}";

    [Tooltip("[13 ธ.ค.] ข้อความตอนไม่มีแบบอื่นให้สลับ ({0} = ชื่อจาน)")]
    [SerializeField] private string noOtherVariantFormat = "No other kind of {0} to switch to.";

    [Tooltip("[13 ธ.ค. รอบ 5] ข้อความตอนไม่มีคุณภาพอื่นให้สลับ ({0} = ชื่อจาน)")]
    [SerializeField] private string noOtherQualityFormat = "No other quality of {0} to switch to.";

    [Header("Messages")]
    [Tooltip("ข้อความตอนกดใช้ของระหว่างเปิดร้าน")]
    [SerializeField] private string lockedMessage = "Hotbar is locked while the shop is open.";

    [Tooltip("ข้อความตอน FEVER ยังไม่เต็ม ({0} = ค่าปัจจุบัน, {1} = ค่าสูงสุด)")]
    [SerializeField] private string feverNotFullFormat = "FEVER not full yet ({0}/{1}).";

    [Tooltip("ข้อความตอนของในช่องหมด ({0} = ชื่อ)")]
    [SerializeField] private string noItemLeftFormat = "No {0} left.";

    private bool isToolHeld; // [เฟส 2 ข้อ 6] กดเมาส์ซ้ายค้างไว้ตั้งแต่ใช้เครื่องมือครั้งแรก

    private Hotbar hotbar;
    private PlayerStats stats;
    private InventoryUI inventoryUI;
    private PlayerInteractor interactor; // [A2] ถามว่าคลิกขวาถูกใช้กับของแล้วหรือยัง

    private float nextActionTime;
    private float lastLockedMessageTime = -10f;

    // [13 ธ.ค. รอบ 5] Shift ที่กดค้างอยู่ใช้เลื่อนช่องไปแล้ว = เลื่อนผ่านช่องจานหมวดตามปกติ จนกว่าจะปล่อย Shift
    private bool shiftScrollPassThrough;

    // ---------- ข้อมูลให้ระบบอื่นอ่าน ----------

    // ค่า Stamina ของแต่ละท่า (ให้เมนู Debug ของ PlayerStats อ่าน)
    public float AttackStaminaCost => attackStaminaCost;
    public float HeavyAttackStaminaCost => heavyAttackStaminaCost;
    public float BlockStaminaCost => blockStaminaCost;
    public float ToolStaminaCost => toolStaminaCost;

    // กำลังป้องกันอยู่หรือไม่ (ระบบต่อสู้เฟส 3 จะใช้เช็กตอนโดนโจมตี)
    public bool IsBlocking { get; private set; }

    // ---------- Events (ระบบต่อสู้/เครื่องมือในเฟส 3 มาฟังได้) ----------

    public event Action<ItemData> OnAttack;
    public event Action<ItemData> OnHeavyAttack;
    public event Action<ItemData> OnBlockStarted;
    public event Action<ItemData> OnBlockEnded;
    public event Action<ItemData> OnSkill;
    public event Action<ItemData> OnUltimate;
    public event Action<ItemData> OnToolUsed;
    public event Action<ItemData> OnItemEaten;

    private void Awake()
    {
        hotbar = GetComponent<Hotbar>();
        stats = GetComponent<PlayerStats>();
        interactor = GetComponent<PlayerInteractor>();
    }

    private void Start()
    {
        inventoryUI = FindFirstObjectByType<InventoryUI>(FindObjectsInactive.Include);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;

        // ระหว่างเปิดกระเป๋า / หน้าสรุปวัน / หน้าต่างเลือกเมนู / [2.5] หน้าต่างทำอาหารและมินิเกม / [v2] กำลังสลบ: ไม่รับปุ่มใดๆ ของ Hotbar
        if (IsInventoryOpen() || IsDayEnding() || MenuSelectionUI.IsAnyOpen || CookingMenuUI.IsAnyOpen || CookingSession.IsBusy || MailUI.IsAnyOpen || ConstructionUI.IsAnyOpen || ShopUI.IsAnyOpen || ShippingBoxUI.IsAnyOpen || ExhaustionCollapse.IsCollapsed || ConfirmDialog.IsAnyOpen)
        {
            StopBlocking();
            return;
        }

        // [2.5] ระหว่างเปิดร้าน Hotbar ถูกซ่อน: เลือกช่องไม่ได้ (ปุ่ม 1–0 / scroll) และใช้ของไม่ได้
        // ไม่ขึ้นข้อความเตือน เพราะคลิกซ้าย / scroll ใช้กับแถบเลือกคุณภาพตอนเสิร์ฟ
        if (IsShopServing())
        {
            StopBlocking();
            return;
        }

        HandleSelectionInput(keyboard, mouse);

        HandleUseInput(keyboard, mouse);
    }

    // ---------- เลือกช่อง ----------

    private void HandleSelectionInput(Keyboard keyboard, Mouse mouse)
    {
        if (keyboard != null)
        {
            // ปุ่ม 1–9 = ช่อง 1–9, ปุ่ม 0 = ช่อง 10
            if (keyboard.digit1Key.wasPressedThisFrame) hotbar.Select(0);
            else if (keyboard.digit2Key.wasPressedThisFrame) hotbar.Select(1);
            else if (keyboard.digit3Key.wasPressedThisFrame) hotbar.Select(2);
            else if (keyboard.digit4Key.wasPressedThisFrame) hotbar.Select(3);
            else if (keyboard.digit5Key.wasPressedThisFrame) hotbar.Select(4);
            else if (keyboard.digit6Key.wasPressedThisFrame) hotbar.Select(5);
            else if (keyboard.digit7Key.wasPressedThisFrame) hotbar.Select(6);
            else if (keyboard.digit8Key.wasPressedThisFrame) hotbar.Select(7);
            else if (keyboard.digit9Key.wasPressedThisFrame) hotbar.Select(8);
            else if (keyboard.digit0Key.wasPressedThisFrame) hotbar.Select(9);
        }

        bool shift = keyboard != null && keyboard.shiftKey.isPressed;
        if (!shift)
        {
            shiftScrollPassThrough = false;
        }

        if (mouse != null)
        {
            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                // [13 ธ.ค. รอบ 5 ผู้ใช้] Shift + ลูกล้อ ที่ช่องจานหมวด "ที่เลือกอยู่ก่อนแล้ว" (ไม่เปลี่ยนช่อง):
                //   เลื่อนขึ้น = สลับวัตถุดิบ (ใช้คุณภาพต่ำสุดที่มี) / เลื่อนลง = สลับคุณภาพ
                //   ถ้า Shift ครั้งนี้เลื่อนช่องมาแล้ว = เลื่อนผ่านช่องจานหมวดไปตามปกติ (ไม่ติดที่ช่องจานหมวด)
                //   (ไม่ยกเลิกการสลับเดิน/วิ่งจาก Shift แล้ว ผู้ใช้: วิ่งไปสลับไปได้)
                if (shift && !shiftScrollPassThrough && TryCycleSelectedCategoryDish(scroll > 0f))
                {
                    return;
                }

                // เลื่อนขึ้น = ช่องขวา (ปรับกลับทิศได้ใน Inspector)
                int direction = scroll > 0f ? 1 : -1;
                if (invertScroll) direction = -direction;

                hotbar.SelectOffset(direction);
                if (shift)
                {
                    shiftScrollPassThrough = true;
                }
            }
        }
    }

    // [13 ธ.ค. รอบ 5] ช่องที่เลือกเป็นจานหมวด: ขึ้น = สลับวัตถุดิบ / ลง = สลับคุณภาพ คืน false = ไม่ใช่จานหมวด (ให้เลื่อนช่องตามปกติ)
    private bool TryCycleSelectedCategoryDish(bool scrollUp)
    {
        ItemData before = hotbar.SelectedItem;
        string beforeName = before != null ? before.itemName : "";

        if (scrollUp)
        {
            if (!hotbar.CycleDishVariant(hotbar.SelectedIndex, out ItemData newItem))
            {
                return false;
            }

            if (newItem == null)
            {
                NotificationUI.Post(string.Format(noOtherVariantFormat, beforeName));
                return true;
            }

            PostSwitched(newItem);
            Debug.Log($"PlayerAction: Hotbar slot {hotbar.SelectedIndex + 1} switched to {newItem.itemName} ({hotbar.SelectedQuality}).");
            return true;
        }

        if (!hotbar.CycleDishQuality(hotbar.SelectedIndex, out DishQuality? newQuality))
        {
            return false;
        }

        if (!newQuality.HasValue)
        {
            NotificationUI.Post(string.Format(noOtherQualityFormat, beforeName));
            return true;
        }

        PostSwitched(hotbar.SelectedItem);
        Debug.Log($"PlayerAction: Hotbar slot {hotbar.SelectedIndex + 1} switched to quality {newQuality.Value}.");
        return true;
    }

    // ข้อความมุมจอหลังสลับ: ชื่อจาน · คุณภาพ
    private void PostSwitched(ItemData item)
    {
        DishQuality? quality = hotbar.SelectedQuality;
        string qualityText = quality.HasValue ? $" · {DishQualityUtil.ColoredLabel(quality.Value)}" : "";
        NotificationUI.Post(string.Format(variantSwitchedFormat, item != null ? item.itemName : "", qualityText));
    }

    // ---------- ใช้ของ ----------

    private void HandleUseInput(Keyboard keyboard, Mouse mouse)
    {
        ItemData item = hotbar.SelectedItem;
        bool hasItem = item != null && hotbar.SelectedCount > 0;
        bool isWeapon = hasItem && item.itemType == ItemType.Weapon;
        bool pointerOverUI = IsPointerOverUI();

        // ---- Block (ค้าง F) ----
        bool fHeld = keyboard != null && keyboard.fKey.isPressed;
        if (isWeapon && fHeld)
        {
            if (!IsBlocking)
            {
                StartBlocking(item);
            }
        }
        else
        {
            StopBlocking();
        }

        // ---- R: Skill หรือ Ultimate (ถ้าค้าง F อยู่) ----
        if (keyboard != null && keyboard.rKey.wasPressedThisFrame && isWeapon)
        {
            if (fHeld) DoUltimate(item);
            else DoSkill(item);
        }

        // [เฟส 2 ข้อ 6] ปล่อยเมาส์ หรือเปลี่ยนไปถือของอื่น = เลิกใช้เครื่องมือต่อเนื่อง
        if (mouse == null || !mouse.leftButton.isPressed || !hasItem || item.itemType != ItemType.Tool)
        {
            isToolHeld = false;
        }

        if (mouse == null || pointerOverUI)
        {
            return;
        }

        // ---- คลิกซ้าย ----
        if (mouse.leftButton.wasPressedThisFrame && hasItem && !IsBlocking)
        {
            if (item.itemType == ItemType.Weapon) DoAttack(item);
            else if (item.itemType == ItemType.Tool)
            {
                isToolHeld = true;
                DoUseTool(item, false);
            }
        }
        else if (isToolHeld)
        {
            DoUseTool(item, true);
        }

        // ---- คลิกขวา ----
        // [A2] คลิกขวาที่ของในระยะ = ใช้ของนั้นแทน (PlayerInteractor ทำ) ข้ามการกิน / Heavy Attack
        if (mouse.rightButton.wasPressedThisFrame && !IsBlocking && !IsRightClickUsedByInteractor())
        {
            if (item == null)
            {
                return;
            }

            if (item.itemType == ItemType.Weapon)
            {
                if (hasItem) DoHeavyAttack(item);
            }
            else if (item.itemType == ItemType.Ingredient || item.itemType == ItemType.Dish)
            {
                DoEat(item, hasItem);
            }
        }
    }

    private void DoAttack(ItemData weapon)
    {
        if (!IsReady() || !stats.TrySpend(StatType.Stamina, attackStaminaCost)) return;

        SetCooldown(attackCooldown);
        Debug.Log($"PlayerAction: Attack with {weapon.itemName}.");
        OnAttack?.Invoke(weapon);
    }

    private void DoHeavyAttack(ItemData weapon)
    {
        if (!IsReady() || !stats.TrySpend(StatType.Stamina, heavyAttackStaminaCost)) return;

        SetCooldown(heavyAttackCooldown);
        Debug.Log($"PlayerAction: Heavy attack with {weapon.itemName}.");
        OnHeavyAttack?.Invoke(weapon);
    }

    private void StartBlocking(ItemData weapon)
    {
        // Stamina ไม่พอ = ป้องกันไม่ได้ (แจ้งเตือนครั้งเดียวตอนกด F)
        Keyboard keyboard = Keyboard.current;
        bool justPressed = keyboard != null && keyboard.fKey.wasPressedThisFrame;
        if (!stats.TrySpend(StatType.Stamina, blockStaminaCost, justPressed))
        {
            return;
        }

        IsBlocking = true;
        Debug.Log($"PlayerAction: Block started ({weapon.itemName}).");
        OnBlockStarted?.Invoke(weapon);
    }

    private void StopBlocking()
    {
        if (!IsBlocking)
        {
            return;
        }

        IsBlocking = false;
        ItemData weapon = hotbar != null ? hotbar.SelectedItem : null;
        Debug.Log("PlayerAction: Block ended.");
        OnBlockEnded?.Invoke(weapon);
    }

    private void DoSkill(ItemData weapon)
    {
        if (!IsReady() || !stats.TrySpend(StatType.Mana, skillManaCost)) return;

        SetCooldown(skillCooldown);
        Debug.Log($"PlayerAction: Skill with {weapon.itemName}.");
        OnSkill?.Invoke(weapon);
    }

    private void DoUltimate(ItemData weapon)
    {
        if (!stats.IsFeverFull)
        {
            NotificationUI.Post(string.Format(feverNotFullFormat, Mathf.FloorToInt(stats.Fever), stats.MaxFever));
            return;
        }

        if (!IsReady() || !stats.TryUseFever()) return;

        SetCooldown(skillCooldown);
        Debug.Log($"PlayerAction: ULTIMATE with {weapon.itemName}!");
        OnUltimate?.Invoke(weapon);
    }

    // [เฟส 2 ข้อ 6] ใช้เครื่องมือกับเป้าหมาย (LandManager หาเป้าหมายและทำให้เกิดผล)
    // [26 ธ.ค. ผู้ใช้] เหวี่ยงได้ตลอด ไม่ต้องมีเป้าหมาย: โดนหรือไม่โดนก็เสีย Stamina และเล่นท่าเหวี่ยง
    // isRepeat = กดเมาส์ค้าง (ไม่ขึ้นข้อความเตือนซ้ำ)
    private void DoUseTool(ItemData tool, bool isRepeat)
    {
        if (!IsReady()) return;

        LandManager land = LandManager.Instance;
        if (land == null || tool.toolKind == ToolKind.None)
        {
            if (!isRepeat) Debug.Log($"PlayerAction: Used tool {tool.itemName} (no effect).");
            return;
        }

        land.FaceMouse(); // หันไปทางที่คลิกเสมอ ไม่ว่าตรงนั้นจะมีของหรือไม่
        LandManager.ToolUse use = land.FindUse(tool, isRepeat);
        if (!stats.TrySpend(StatType.Stamina, tool.toolStamina, !isRepeat)) return;

        if (!use.isValid && !isRepeat && !string.IsNullOrEmpty(use.message)) NotificationUI.Post(use.message);
        SetCooldown(toolCooldown);
        land.Apply(tool, use);
        OnToolUsed?.Invoke(tool);
    }

    private void DoEat(ItemData food, bool hasItem)
    {
        if (!hasItem)
        {
            NotificationUI.Post(string.Format(noItemLeftFormat, food.itemName));
            return;
        }

        if (!IsReady()) return;

        if (!confirmBeforeEating)
        {
            EatNow(food);
            return;
        }

        // [A2] ถามก่อนกิน / จำช่องไว้ ตอบ Yes แล้วเช็กซ้ำว่ายังเป็นของเดิมและยังมีอยู่
        int slot = hotbar.SelectedIndex;
        DishQuality? quality = hotbar.SelectedQuality;
        string message = food.itemType == ItemType.Dish && quality.HasValue
            ? string.Format(eatConfirmQualityFormat, food.itemName, DishQualityUtil.Label(quality.Value))
            : string.Format(eatConfirmFormat, food.itemName);

        ConfirmDialog.Show(message, () =>
        {
            if (hotbar.SelectedIndex != slot || hotbar.SelectedItem != food || hotbar.SelectedCount <= 0)
            {
                NotificationUI.Post(string.Format(noItemLeftFormat, food.itemName));
                return;
            }

            EatNow(food);
        });
    }

    // กินของในช่องที่เลือกทันที (ไม่ถาม)
    private void EatNow(ItemData food)
    {
        // [v2] ช่องที่จำคุณภาพไว้ = กินคุณภาพนั้น / ไม่ระบุ = ต่ำสุดก่อน
        if (stats.TryEat(food, hotbar.Inventory, hotbar.SelectedQuality))
        {
            SetCooldown(eatCooldown);
            OnItemEaten?.Invoke(food);

            // [v2] กินชิ้นสุดท้ายของช่องนี้แล้ว = ล้างช่อง
            if (clearSlotWhenEatenUp && hotbar.SelectedItem == food && hotbar.SelectedCount <= 0)
            {
                Debug.Log($"PlayerAction: Ate the last {food.itemName}. Cleared hotbar slot {hotbar.SelectedIndex + 1}.");
                hotbar.ClearSlot(hotbar.SelectedIndex);
            }
        }
    }

    // ---------- เงื่อนไข ----------

    // [A2] คลิกขวาเฟรมนี้ถูกใช้กับของ (ของป่า ประตู ฯลฯ) ไปแล้วหรือยัง
    private bool IsRightClickUsedByInteractor()
    {
        return interactor != null && interactor.IsRightClickUsedThisFrame();
    }

    private bool IsReady()
    {
        return Time.time >= nextActionTime;
    }

    private void SetCooldown(float seconds)
    {
        nextActionTime = Time.time + seconds;
    }

    private bool IsInventoryOpen()
    {
        return inventoryUI != null && inventoryUI.IsOpen;
    }

    private static bool IsShopServing()
    {
        return ShopManager.Instance != null && ShopManager.Instance.IsServing;
    }

    private static bool IsDayEnding()
    {
        return DayEndManager.Instance != null && DayEndManager.Instance.IsDayEnding;
    }

    // เมาส์ชี้อยู่บน UI ที่รับคลิก (ปุ่ม ช่อง ฯลฯ) หรือไม่
    private static bool IsPointerOverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    // ไม่นับคลิกซ้าย เพราะระหว่างเปิดร้านอาจใช้คลิกซ้ายกับระบบร้าน (เสิร์ฟ ฯลฯ)
    private bool PressedAnyUseButton(Keyboard keyboard, Mouse mouse)
    {
        if (hotbar.SelectedItem == null)
        {
            return false;
        }

        bool key = keyboard != null && (keyboard.fKey.wasPressedThisFrame || keyboard.rKey.wasPressedThisFrame);
        bool click = mouse != null && mouse.rightButton.wasPressedThisFrame && !IsPointerOverUI();
        return key || click;
    }

    // แจ้งเตือนว่าล็อกอยู่ (เว้นระยะ ไม่ให้เด้งรัวๆ)
    private void PostLockedMessage()
    {
        if (Time.unscaledTime - lastLockedMessageTime < 2f)
        {
            return;
        }

        lastLockedMessageTime = Time.unscaledTime;
        NotificationUI.Post(lockedMessage);
    }
}
