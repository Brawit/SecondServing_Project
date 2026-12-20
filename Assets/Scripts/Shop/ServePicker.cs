using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// [2.5] แถบเลือกจานตอนเสิร์ฟ (แสดงในข้อความเหนือหัวลูกค้า)
// [15 ธ.ค. ผู้ใช้ S1] เลือกได้ทุกจานในกระเป๋าที่อยู่ในเมนูวันนี้ (ไม่ใช่แค่จานที่ลูกค้าสั่ง) ในแถบเดียว ไม่ต้องเข้าออกทีละชั้น:
// [15 ธ.ค. ผู้ใช้] หน้าตา = หน้าต่าง ServeBarUI กลางล่างจอ (บน: วัตถุดิบ W / กลาง: จาน 3 ช่อง A D / ล่าง: คุณภาพ 3 ระดับเรียงลง S)
//   ไม่มีหน้าต่าง (หาจอ UI ไม่เจอ) = แสดงเป็นข้อความเหนือหัวลูกค้าแบบเดิม
//   - A / ลูกศรซ้าย, D / ลูกศรขวา = เลือกชนิดจาน (สูตร) / [19 ธ.ค. ผู้ใช้] เรียงตามลำดับเมนูวันนี้ที่เลือกก่อนเปิดร้านเสมอ (ตำแหน่งคงที่ จำได้)
//     จานที่ลูกค้าสั่งมีป้าย Ordered (เดิม: จานที่สั่งย้ายมาตัวแรก)
//   - [17 ธ.ค. ผู้ใช้] W / S (ลูกศรขึ้น / ลง) = เลือกคุณภาพขึ้น / ลง (เรียงบนลงล่าง OK → Good → Perfect) ข้ามระดับที่ไม่มีของ
//   - [17 ธ.ค. ผู้ใช้] Shift + W / Shift + S = เลือกวัตถุดิบของจานหมวดขึ้น / ลง (วงล้อเรียง A → Z จากล่างขึ้นบน: ขึ้น = ตัวถัดไป)
//     จานหมวดมีไม่บ่อย จึงใช้ Shift (เหมือนพิมพ์ที่ไม่ค่อยกด Shift) / เปลี่ยนวัตถุดิบแล้วใช้คุณภาพต่ำสุดที่มี
//   - ทั้งสองแบบไม่วนรอบ สุดแล้วหยุด (กันกดลนแล้ววนกลับ)
//   - E = เสิร์ฟ (จานที่สั่ง / จานแทน / ระหว่างรอ ตัดสินที่ Customer.TryServeChoice) / Esc = ปิด
//   - [19 ธ.ค. ผู้ใช้] เปิดแถบ = จานแรกของรายการเสมอ (ผู้เล่นจำตำแหน่งในเมนูแล้วเลื่อนหาเอง มีป้าย Ordered บอก)
//   - [19 ธ.ค. ผู้ใช้] กด A / D ค้าง = เลื่อนต่อเอง (แบบหน้าต่าง Cook: รอ Repeat Delay แล้วเลื่อนทุก Repeat Interval)
//   - [17 ธ.ค. ผู้ใช้] เลือกชนิดจาน = เริ่มที่วัตถุดิบตัวแรก (A → Z) คุณภาพต่ำสุดที่มี (ไม่วนรอบ จึงไปถึงทุกตัวด้วย W / S อย่างเดียว)
//   - เมาส์: scroll = A/D / คลิกลูกศร < > = A/D / คลิกชื่อจาน = เสิร์ฟ
// - [14 ธ.ค.] ระหว่างแถบเปิด ตัวละครหยุดเดิน / รับ E เอง (ตอนหยุดเดิน ระบบปุ่ม E ของตัวละครไม่ทำงาน)
// - ปิดเอง: ลูกค้าไม่ได้รออาหารแล้ว / เดินห่าง / ไม่มีจานในกระเป๋าแล้ว
// ไม่ต้องวางในฉาก: Customer สร้างให้เองตอนใช้ครั้งแรก
public class ServePicker : MonoBehaviour
{
    public static ServePicker Instance { get; private set; }

    // จานในกระเป๋า 1 ชนิด (สูตร) + แบบทั้งหมดที่มี (จานแม่ / จานแบบ)
    private class Group
    {
        public RecipeData recipe;
        public readonly List<ItemData> variants = new List<ItemData>();
    }

    [Header("Close")]
    [Tooltip("เดินห่างจากลูกค้าเกินระยะนี้ (หน่วย) = ปิดแถบเลือก")]
    [Min(0.5f)] [SerializeField] private float closeDistance = 1.8f;

    [Header("Input")]
    [Tooltip("ปกติ scroll ขึ้น = เลื่อนไปทางซ้าย ติ๊กเพื่อกลับทิศ")]
    [SerializeField] private bool invertScroll = false;

    [Tooltip("[14 ธ.ค.] ระหว่างแถบเลือกเปิด ตัวละครหยุดเดิน (A/D/W/S ใช้เลือกแทน)")]
    [SerializeField] private bool lockMovementWhileOpen = true;

    [Tooltip("[19 ธ.ค.] กด A / D ค้างนานเท่านี้ (วินาที) ถึงเริ่มเลื่อนชนิดจานต่อเอง")]
    [Min(0.05f)] [SerializeField] private float repeatDelay = 0.35f;

    [Tooltip("[19 ธ.ค.] ตอนกดค้าง เลื่อน 1 จานทุกๆ กี่วินาที (0.08 = ประมาณ 12 จานต่อวินาที)")]
    [Min(0.02f)] [SerializeField] private float repeatInterval = 0.08f;

    [Header("Text")]
    [Tooltip("ข้อความบอกวิธีใช้ใต้ตัวเลือก (เว้นว่าง = ไม่แสดง)")]
    [SerializeField] private string hintText = "A/D dish · W/S quality · Shift+W/S ingredient · E serve · Esc";

    [Tooltip("ตัวเลือก {0} = ชื่อจาน (รวมวัตถุดิบ), {1} = คุณภาพ, {2} = จำนวน")]
    [SerializeField] private string optionFormat = "{0} · {1} x{2}";

    [Tooltip("ป้ายหลังจานที่ลูกค้าสั่ง")]
    [SerializeField] private string orderedTag = "<color=#9BE89B>Ordered</color>";

    [Tooltip("ป้ายบอกว่าจานหมวดนี้มีวัตถุดิบให้เลือกกี่แบบ ({0} = จำนวน) แสดงเมื่อมี 2 แบบขึ้นไป")]
    [SerializeField] private string variantCountFormat = "<size=70%>W: {0} kinds</size>";

    [Tooltip("ตัวบอกตำแหน่งชนิดจาน ({0} = ลำดับ, {1} = ทั้งหมด) เว้นว่าง = ไม่แสดง")]
    [SerializeField] private string positionFormat = "{0}/{1}";

    // ลูกค้าที่เปิดแถบเลือกอยู่ (null = ปิด)
    public Customer Target { get; private set; }
    public bool IsOpen => Target != null;

    private readonly List<Group> groups = new List<Group>();
    private int groupIndex;
    private ItemData selectedDish;
    private DishQuality selectedQuality = DishQuality.Good;
    private Transform player;
    private Inventory inventory;

    // [14 ธ.ค.] ตัวละครที่แถบนี้สั่งหยุดเดินไว้ / เฟรมที่เปิดแถบ (E ที่กดเปิดต้องไม่เสิร์ฟทันที)
    private PlayerController lockedController;
    private int openedFrame = -1;

    // [19 ธ.ค.] กด A / D ค้าง: ทิศที่กดอยู่ (-1 / 0 / 1) + เวลาถึงการเลื่อนครั้งถัดไป
    private int heldDirection;
    private float repeatTimer;

    private readonly List<DishQuality> qualityBuffer = new List<DishQuality>();

    // หาตัวที่มีอยู่ หรือสร้างใหม่
    public static ServePicker GetOrCreate()
    {
        if (Instance == null)
        {
            ServePicker existing = FindFirstObjectByType<ServePicker>();
            if (existing != null)
            {
                Instance = existing;
            }
            else
            {
                new GameObject("ServePicker").AddComponent<ServePicker>();
            }
        }
        return Instance;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    // ---------- ตัวเลือก ----------

    // [15 ธ.ค.] นับตัวเลือกทั้งหมด (จาน × คุณภาพ) ในกระเป๋า + บอกว่าตัวเลือกเดียวนั้นเป็นจานที่สั่งไหม (Customer ใช้ตัดสินว่าเสิร์ฟเลยหรือเปิดแถบ)
    public static int CountOptions(RecipeData order, Inventory bag, out ItemData onlyDish, out DishQuality onlyQuality, out bool onlyIsOrder)
    {
        onlyDish = null;
        onlyQuality = DishQuality.Good;
        onlyIsOrder = false;
        if (bag == null)
        {
            return 0;
        }

        int count = 0;
        List<DishQuality> qualities = new List<DishQuality>();
        foreach (KeyValuePair<ItemData, int> pair in bag.Items)
        {
            ItemData item = pair.Key;
            if (item == null || item.itemType != ItemType.Dish || pair.Value <= 0 || !IsOnTodaysMenu(item))
            {
                continue;
            }

            bag.GetAvailableQualities(item, qualities);
            foreach (DishQuality q in qualities)
            {
                count++;
                onlyDish = item;
                onlyQuality = q;
            }
        }

        onlyIsOrder = count == 1 && onlyDish != null && DishVariantRegistry.RecipeOf(onlyDish) == order;
        return count;
    }

    // จัดกลุ่มจานในกระเป๋าตามสูตร / เรียง: ลำดับเมนูวันนี้ → ชื่อ (19 ธ.ค. ไม่ย้ายจานที่สั่งขึ้นก่อนแล้ว) / แบบในกลุ่มเรียงตามชื่อวัตถุดิบ
    private void BuildGroups(RecipeData order)
    {
        groups.Clear();
        if (inventory == null)
        {
            return;
        }

        Dictionary<RecipeData, Group> byRecipe = new Dictionary<RecipeData, Group>();
        foreach (KeyValuePair<ItemData, int> pair in inventory.Items)
        {
            ItemData item = pair.Key;
            if (item == null || item.itemType != ItemType.Dish || pair.Value <= 0)
            {
                continue;
            }

            RecipeData recipe = DishVariantRegistry.RecipeOf(item);
            if (recipe == null || !IsOnTodaysMenu(item))
            {
                continue;
            }

            if (!byRecipe.TryGetValue(recipe, out Group group))
            {
                group = new Group { recipe = recipe };
                byRecipe.Add(recipe, group);
                groups.Add(group);
            }
            group.variants.Add(item);
        }

        DailyMenu menu = DailyMenu.Instance;
        groups.Sort((a, b) =>
        {
            int ia = menu != null ? menu.IndexOf(a.recipe) : -1;
            int ib = menu != null ? menu.IndexOf(b.recipe) : -1;
            if (ia < 0) ia = int.MaxValue;
            if (ib < 0) ib = int.MaxValue;
            int c = ia.CompareTo(ib);
            if (c != 0) return c;
            return string.Compare(a.recipe.recipeName, b.recipe.recipeName, System.StringComparison.OrdinalIgnoreCase);
        });

        foreach (Group group in groups)
        {
            group.variants.Sort((a, b) => string.Compare(VariantName(a), VariantName(b), System.StringComparison.OrdinalIgnoreCase));
        }
    }

    // [15 ธ.ค. ผู้ใช้] แถบเสิร์ฟแสดงเฉพาะจานในเมนูวันนี้ (ช่วงท้ายเกมของในกระเป๋าเยอะ เลือกไม่ไหว) / จานนอกเมนูยังเสิร์ฟได้จากมือ
    private static bool IsOnTodaysMenu(ItemData dish)
    {
        DailyMenu menu = DailyMenu.Instance;
        RecipeData recipe = DishVariantRegistry.RecipeOf(dish);
        return menu != null && recipe != null && menu.IndexOf(recipe) >= 0;
    }

    private static string VariantName(ItemData dish)
    {
        return dish.variantIngredient != null ? dish.variantIngredient.itemName : dish.itemName;
    }

    // [17 ธ.ค. ผู้ใช้] จานเริ่มต้นของกลุ่ม: แบบแรกตามชื่อวัตถุดิบ (A → Z) ที่มีของ + คุณภาพต่ำสุดที่มี
    private void SelectStartOf(Group group)
    {
        selectedDish = null;
        foreach (ItemData dish in group.variants)
        {
            if (TryLowestQuality(dish, out DishQuality q))
            {
                selectedDish = dish;
                selectedQuality = q;
                return;
            }
        }
    }

    // คุณภาพต่ำสุดที่มีของจานนี้ (ไม่มี = false)
    private bool TryLowestQuality(ItemData dish, out DishQuality quality)
    {
        quality = DishQuality.Good;
        if (dish == null || inventory == null) return false;
        inventory.GetAvailableQualities(dish, qualityBuffer);
        if (qualityBuffer.Count == 0) return false;
        quality = qualityBuffer[0];
        foreach (DishQuality q in qualityBuffer)
        {
            if ((int)q < (int)quality) quality = q;
        }
        return true;
    }

    private Group CurrentGroup => groupIndex >= 0 && groupIndex < groups.Count ? groups[groupIndex] : null;

    // ---------- เปิด / ปิด ----------

    // เปิดแถบเลือกให้ลูกค้าคนนี้ คืนค่า false ถ้าไม่มีจานในกระเป๋าเลย
    public bool Open(Customer customer, Transform playerTransform, Inventory bag)
    {
        if (customer == null || customer.Order == null || bag == null)
        {
            return false;
        }

        // ปิดของลูกค้าคนเดิมก่อน (ให้ข้อความเหนือหัวกลับเป็นปกติ)
        Customer previous = Target;
        inventory = bag;
        BuildGroups(customer.Order);
        if (groups.Count == 0)
        {
            return false;
        }

        Target = customer;
        player = playerTransform;
        // [19 ธ.ค. ผู้ใช้] เปิดมาที่จานแรกของรายการเสมอ (ผู้เล่นเลื่อนหาจานที่สั่งเอง)
        groupIndex = 0;
        SelectStartOf(groups[0]);

        // A / D ที่กดค้างมาจากการเดิน (เช่น เดินไปทางขวาแล้วกด E) ไม่นับ จนกว่าจะปล่อยแล้วกดใหม่
        Keyboard openKeyboard = Keyboard.current;
        heldDirection = openKeyboard == null ? 0
            : (openKeyboard.aKey.isPressed || openKeyboard.leftArrowKey.isPressed ? -1 : 0)
              + (openKeyboard.dKey.isPressed || openKeyboard.rightArrowKey.isPressed ? 1 : 0);
        repeatTimer = float.MaxValue;
        openedFrame = Time.frameCount;
        if (previous != null && previous != customer) previous.RefreshBubble();

        // [14 ธ.ค.] หยุดเดินระหว่างเลือก
        if (lockMovementWhileOpen && lockedController == null && playerTransform != null)
        {
            PlayerController controller = playerTransform.GetComponent<PlayerController>();
            if (controller != null && controller.CanMove)
            {
                controller.SetCanMove(false);
                lockedController = controller;
            }
        }

        customer.RefreshBubble();
        UpdateBar();
        return true;
    }

    public void Close()
    {
        Customer previous = Target;
        Target = null;
        groups.Clear();
        selectedDish = null;
        if (previous != null) previous.RefreshBubble();
        ServeBarUI.HideIfShown();

        // [14 ธ.ค.] คืนการเดิน (ยกเว้นกำลังจบวัน ซึ่งปิดการเดินไว้เอง)
        if (lockedController != null)
        {
            bool dayEnding = DayEndManager.Instance != null && DayEndManager.Instance.IsDayEnding;
            if (!dayEnding)
            {
                lockedController.SetCanMove(true);
            }
            lockedController = null;
        }
    }

    private void OnDisable()
    {
        // ถูกปิด/ลบระหว่างเปิดแถบ = ไม่ให้ตัวละครค้างเดินไม่ได้
        if (IsOpen)
        {
            Close();
        }
    }

    public bool IsOpenFor(Customer customer)
    {
        return customer != null && Target == customer;
    }

    private bool HasSelection => IsOpen && selectedDish != null && inventory != null && inventory.GetCount(selectedDish, selectedQuality) > 0;

    // คุณภาพที่เลือกอยู่
    public DishQuality? SelectedQuality => HasSelection ? selectedQuality : (DishQuality?)null;

    // จานที่เลือกอยู่
    public ItemData SelectedDish => HasSelection ? selectedDish : null;

    // เสิร์ฟตัวที่เลือก (กด E หรือคลิกชื่อจาน)
    public void Confirm()
    {
        if (!IsOpen)
        {
            return;
        }

        Customer customer = Target;
        ItemData dish = SelectedDish;
        DishQuality quality = selectedQuality;
        Close();

        if (customer != null && dish != null)
        {
            customer.TryServeChoice(dish, quality, null);
        }
    }

    // [19 ธ.ค.] กดครั้งแรก = เลื่อนทันที / กดค้างเกิน repeatDelay = เลื่อนทุก repeatInterval / ปล่อย = หยุด (เวลาจริง unscaled)
    private bool RepeatStep(int direction, bool justPressed)
    {
        if (direction == 0)
        {
            heldDirection = 0;
            return false;
        }

        if (justPressed || direction != heldDirection)
        {
            heldDirection = direction;
            repeatTimer = repeatDelay;
            return true;
        }

        repeatTimer -= Time.unscaledDeltaTime;
        if (repeatTimer <= 0f)
        {
            repeatTimer += repeatInterval;
            if (repeatTimer < 0f) repeatTimer = repeatInterval; // เฟรมกระตุกนาน ไม่เลื่อนรัวชดเชย
            return true;
        }
        return false;
    }

    // ---------- เลือก ----------

    // A / D: ชนิดจานถัดไป (ไม่วนรอบ เหมือนลูกศร < > ที่จางเมื่อสุดแล้ว)
    private void MoveGroup(int direction)
    {
        int next = Mathf.Clamp(groupIndex + direction, 0, groups.Count - 1);
        if (next == groupIndex) return;
        groupIndex = next;
        SelectStartOf(groups[groupIndex]);
    }

    // [17 ธ.ค. ผู้ใช้] Shift + W: วัตถุดิบถัดไป (direction = 1) / Shift + S: ก่อนหน้า (direction = -1)
    // ไม่วนรอบ: สุดรายการแล้วไม่ทำอะไร / ข้ามแบบที่ไม่มีของ / เปลี่ยนแล้วใช้คุณภาพต่ำสุดที่มี
    private void StepVariant(int direction)
    {
        Group group = CurrentGroup;
        if (group == null || group.variants.Count < 2) return;
        int index = group.variants.IndexOf(selectedDish);
        for (int i = index + direction; i >= 0 && i < group.variants.Count; i += direction)
        {
            ItemData candidate = group.variants[i];
            if (TryLowestQuality(candidate, out DishQuality q))
            {
                selectedDish = candidate;
                selectedQuality = q;
                return;
            }
        }
    }

    // [17 ธ.ค. ผู้ใช้] S: คุณภาพระดับล่างที่มีของ OK → Good → Perfect (direction = 1) / W: ระดับบน (direction = -1)
    // ไม่วนรอบ: สุดแล้วไม่ทำอะไร
    private void StepQuality(int direction)
    {
        if (selectedDish == null || inventory == null) return;
        for (int i = (int)selectedQuality + direction; i >= 0 && i < DishQualityUtil.Count; i += direction)
        {
            DishQuality q = (DishQuality)i;
            if (inventory.GetCount(selectedDish, q) > 0)
            {
                selectedQuality = q;
                return;
            }
        }
    }

    // ---------- อัปเดต ----------

    private void Update()
    {
        if (!IsOpen)
        {
            return;
        }

        // ลูกค้าไม่ได้รออาหารแล้ว / ผู้เล่นเดินห่าง = ปิด
        if (Target == null || Target.State != CustomerState.WaitingForFood || Target.Order == null || player == null ||
            Vector2.Distance(player.position, Target.transform.position) > closeDistance)
        {
            Close();
            return;
        }

        // ของในกระเป๋าเปลี่ยนได้ระหว่างนี้ (เสิร์ฟคนอื่น) ตรวจใหม่ทุกเฟรม จำตัวที่เลือกไว้
        RecipeData keepRecipe = CurrentGroup != null ? CurrentGroup.recipe : null;
        BuildGroups(Target.Order);
        if (groups.Count == 0)
        {
            Close();
            return;
        }

        int kept = groups.FindIndex(g => g.recipe == keepRecipe);
        if (kept < 0)
        {
            groupIndex = Mathf.Clamp(groupIndex, 0, groups.Count - 1);
            SelectStartOf(groups[groupIndex]);
        }
        else
        {
            groupIndex = kept;
            if (selectedDish == null || !groups[kept].variants.Contains(selectedDish) || inventory.GetCount(selectedDish, selectedQuality) <= 0)
            {
                // แบบเดิมยังอยู่แต่คุณภาพนั้นหมด = ใช้คุณภาพต่ำสุดที่เหลือของแบบเดิม / แบบหมด = ตัวเริ่มต้นของกลุ่ม
                if (!(groups[kept].variants.Contains(selectedDish) && TryLowestQuality(selectedDish, out selectedQuality)))
                {
                    SelectStartOf(groups[kept]);
                }
            }
        }

        bool changed = false;
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            // Esc = ยกเลิก
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                Close();
                return;
            }

            // E = เสิร์ฟ (ไม่นับ E ที่กดเปิดแถบในเฟรมเดียวกัน)
            if (keyboard.eKey.wasPressedThisFrame && Time.frameCount != openedFrame)
            {
                Confirm();
                return;
            }

            // [17 ธ.ค. ผู้ใช้] W / S = คุณภาพ / Shift + W / S = วัตถุดิบ
            bool shift = keyboard.shiftKey.isPressed;
            int horizontal = (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? -1 : 0)
                           + (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1 : 0);
            bool horizontalPressed = keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame
                                  || keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame;
            if (RepeatStep(horizontal, horizontalPressed)) { MoveGroup(horizontal); changed = true; }
            else if (keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame)
            {
                // ขึ้น: วัตถุดิบตัวถัดไป (อยู่บนในวงล้อ) / คุณภาพระดับบน (ไปทาง OK)
                if (shift) StepVariant(1); else StepQuality(-1);
                changed = true;
            }
            else if (keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame)
            {
                // ลง: วัตถุดิบตัวก่อนหน้า (อยู่ล่างในวงล้อ) / คุณภาพระดับล่าง (ไปทาง Perfect)
                if (shift) StepVariant(-1); else StepQuality(1);
                changed = true;
            }
        }

        Mouse mouse = Mouse.current;
        if (mouse != null)
        {
            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                // scroll ขึ้น = ไปทางซ้าย
                int direction = scroll > 0f ? -1 : 1;
                if (invertScroll) direction = -direction;
                MoveGroup(direction);
                changed = true;
            }

            // คลิกลูกศร = เลื่อนชนิดจาน / คลิกชื่อจาน = เสิร์ฟ
            if (mouse.leftButton.wasPressedThisFrame)
            {
                string link = FindClickedLink(mouse.position.ReadValue());
                if (link == "prev") { MoveGroup(-1); changed = true; }
                else if (link == "next") { MoveGroup(1); changed = true; }
                else if (link == "cur")
                {
                    Confirm();
                    return;
                }
            }
        }

        if (changed)
        {
            Target.RefreshBubble();
        }

        UpdateBar();
    }

    // [15 ธ.ค.] ส่งข้อมูลที่เลือกอยู่ให้หน้าต่างแถบเสิร์ฟ (ทุกเฟรมที่เปิด ของในกระเป๋าเปลี่ยนได้)
    private void UpdateBar()
    {
        Group group = CurrentGroup;
        if (group == null || selectedDish == null || inventory == null)
        {
            return;
        }

        ServeBarUI.View view = new ServeBarUI.View();
        view.dish = selectedDish;
        view.previousDish = groupIndex > 0 ? FirstOf(groups[groupIndex - 1]) : null;
        view.nextDish = groupIndex < groups.Count - 1 ? FirstOf(groups[groupIndex + 1]) : null;
        view.dishName = selectedDish.itemName;
        view.isOrdered = group.recipe == Target.Order;
        view.ingredient = selectedDish.variantIngredient;
        view.variantIndex = group.variants.IndexOf(selectedDish);
        view.variantCount = group.variants.Count;
        // [17 ธ.ค.] วงล้อวัตถุดิบ: แบบก่อนหน้า / ถัดไป (ไม่วนรอบ สุดแล้ว = null) + จำนวนรวมทุกคุณภาพ
        int variantIndex = view.variantIndex;
        view.previousVariant = variantIndex > 0 ? group.variants[variantIndex - 1] : null;
        view.nextVariant = variantIndex >= 0 && variantIndex < group.variants.Count - 1 ? group.variants[variantIndex + 1] : null;
        view.variantTotal = inventory.GetCount(selectedDish);
        view.previousVariantTotal = inventory.GetCount(view.previousVariant);
        view.nextVariantTotal = inventory.GetCount(view.nextVariant);
        view.groupIndex = groupIndex;
        view.groupCount = groups.Count;
        view.selectedQuality = selectedQuality;
        view.counts = new int[DishQualityUtil.Count];
        for (int q = 0; q < DishQualityUtil.Count; q++)
        {
            view.counts[q] = inventory.GetCount(selectedDish, (DishQuality)q);
        }
        view.customerName = Target.Order != null ? Target.Order.recipeName : "";
        ServeBarUI.ShowView(view);
    }

    // ไอคอนตัวแทนของกลุ่ม (แบบแรกตามชื่อ)
    private static ItemData FirstOf(Group group)
    {
        return group != null && group.variants.Count > 0 ? group.variants[0] : null;
    }

    // หาว่าคลิกโดนลิงก์ไหนในข้อความเหนือหัว ("prev" / "next" / "cur") คืนค่า null ถ้าไม่โดน
    private string FindClickedLink(Vector2 screenPosition)
    {
        TMP_Text bubble = Target != null ? Target.BubbleText : null;
        Camera cam = Camera.main;
        if (bubble == null || cam == null)
        {
            return null;
        }

        // ข้อความ TextMeshPro แบบ 3D ในฉาก ต้องส่งกล้องที่มองฉาก / แบบ UI บน Canvas Overlay ไม่ต้องส่งกล้อง
        Canvas canvas = bubble.canvas;
        Camera useCam = canvas != null && canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : cam;

        int linkIndex = TMP_TextUtilities.FindIntersectingLink(bubble, screenPosition, useCam);
        if (linkIndex < 0 || linkIndex >= bubble.textInfo.linkCount)
        {
            return null;
        }
        return bubble.textInfo.linkInfo[linkIndex].GetLinkID();
    }

    // ---------- ข้อความ ----------

    // บรรทัดตัวเลือก เช่น "< [Sushi (Salmon) · Perfect x2] Ordered >  1/3" + คำใบ้
    public string GetLine(Customer customer)
    {
        Group group = CurrentGroup;
        if (!IsOpenFor(customer) || inventory == null || group == null || selectedDish == null)
        {
            return "";
        }

        // [15 ธ.ค.] มีหน้าต่างแถบเสิร์ฟ = ในฟองแค่บอกว่ากำลังเลือก (รายละเอียดอยู่ในหน้าต่าง)
        if (ServeBarUI.IsShown)
        {
            return "<size=80%>(choosing a dish...)</size>";
        }

        bool moreLeft = groupIndex > 0;
        bool moreRight = groupIndex < groups.Count - 1;

        StringBuilder sb = new StringBuilder();
        sb.Append(moreLeft
            ? "<link=\"prev\"><b><noparse><</noparse></b></link> "
            : "<alpha=#40><noparse><</noparse><alpha=#FF> ");

        int count = inventory.GetCount(selectedDish, selectedQuality);
        string text = string.Format(optionFormat, selectedDish.itemName, DishQualityUtil.ColoredLabel(selectedQuality), count);
        sb.Append($"<link=\"cur\"><b>[{text}]</b></link>");

        if (group.recipe == customer.Order && !string.IsNullOrEmpty(orderedTag))
        {
            sb.Append(" ").Append(orderedTag);
        }

        sb.Append(moreRight
            ? " <link=\"next\"><b><noparse>></noparse></b></link>"
            : " <alpha=#40><noparse>></noparse><alpha=#FF>");

        if (groups.Count > 1 && !string.IsNullOrEmpty(positionFormat))
        {
            sb.Append($"  <size=70%>{string.Format(positionFormat, groupIndex + 1, groups.Count)}</size>");
        }

        if (group.variants.Count > 1 && !string.IsNullOrEmpty(variantCountFormat))
        {
            sb.Append("  ").Append(string.Format(variantCountFormat, group.variants.Count));
        }

        if (!string.IsNullOrEmpty(hintText))
        {
            sb.Append($"\n<size=70%>{hintText}</size>");
        }

        return sb.ToString();
    }
}
