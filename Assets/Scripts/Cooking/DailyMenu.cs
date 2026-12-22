using System;
using System.Collections.Generic;
using UnityEngine;

// เมนูประจำวันของร้าน (ข้อมูล) ช่องเมนูเริ่มต้น 4 ช่อง (19 ธ.ค. ผู้ใช้: เดิม 3) ร้านขึ้นเลเวลละ +1 ช่อง
// [19 ธ.ค. ผู้ใช้] เปิดร้านได้ต่อเมื่อมี Main / Dessert / Drink อย่างน้อยประเภทละ 1 จาน (ตั้งจำนวนไว้ ≥ 1) — ไม่มีเพดานจำนวนรวม
// แต่ละช่อง = สูตร 1 สูตร + จำนวนจานที่จะขาย
// - จำนวนจานนับจาก "จานที่ทำไว้แล้วในกระเป๋า" + "จานที่วัตถุดิบในกระเป๋าพอทำ" (หักวัตถุดิบที่ช่องอื่นจองไว้แล้ว)
// - ของยังอยู่ในกระเป๋า (จองไว้เฉยๆ) [2.5 รอบ 2] วัตถุดิบหักตอนทำที่เตา (CookingSession) จานในกระเป๋าหักตอนเสิร์ฟ
// - [2.5 รอบ 2] เสิร์ฟได้ 2 ทาง: จานในมือ (TryTakeServingFromHand) หรือจานที่ทำไว้ในกระเป๋า (TryTakeServing)
//   ไม่มีจานเลย = เสิร์ฟไม่ได้ ต้องไปทำที่เตาก่อน (เลิกทางลัดหักวัตถุดิบตอนเสิร์ฟแล้ว)
// - ที่เตาทำเพิ่มได้ไม่เกิน Remaining − จานนั้นในกระเป๋า − จานในมือ (GetCookRoom)
// - ปิดร้านแล้ว ของที่ขายไม่หมดก็อยู่ในกระเป๋าเหมือนเดิม และเมนูนี้จะเป็นค่าเริ่มต้นของวันถัดไป
// ช่วงที่ "ล็อก" ของที่จองไว้ = ตั้งแต่เปิดร้านจนปิดร้าน ซึ่งกระเป๋าและ Hotbar ใช้ไม่ได้อยู่แล้ว
// วางบน GameObject ระบบ (ควรมีตัวเดียวในฉาก)
public class DailyMenu : MonoBehaviour
{
    public static DailyMenu Instance { get; private set; }

    // ข้อมูลของช่องเมนู 1 ช่อง
    public class MenuEntry
    {
        // สูตรในช่องนี้ (null = ช่องว่าง)
        public RecipeData Recipe;

        // จำนวนจานที่ตั้งไว้ (ใช้เป็นค่าเริ่มต้นของวันถัดไปด้วย)
        public int Planned;

        // จานที่ยังเหลือขายระหว่างเปิดร้าน
        public int Remaining;

        // จานที่ขายไปแล้ววันนี้
        public int Sold;

        public bool IsEmpty => Recipe == null;
    }

    [Header("References")]
    [Tooltip("กระเป๋าของผู้เล่น (คอมโพเนนต์ Inventory บนตัว Player)")]
    [SerializeField] private Inventory inventory;

    [Tooltip("สมุดสูตรของผู้เล่น (คอมโพเนนต์ RecipeBook บนตัว Player)")]
    [SerializeField] private RecipeBook recipeBook;

    [Header("Slots")]
    [Tooltip("[19 ธ.ค.] จำนวนช่องเมนูของร้าน Lv 1 (ช่องที่ได้เพิ่มตามเลเวลตั้งใน ShopProgress) / เปลี่ยนชื่อจาก baseSlotCount ให้ค่าใหม่ 4 ใช้แทนค่าเดิม 3 ที่เก็บในฉาก")]
    [Min(1)] [SerializeField] private int startSlotCount = 4;

    [Header("Course Rule (19 Dec)")]
    [Tooltip("ต้องมีจานครบทุกประเภท (Main / Dessert / Drink) อย่างน้อยประเภทละ 1 จาน ถึงจะเปิดร้านได้")]
    [SerializeField] private bool requireEveryCourse = true;

    [Tooltip("ข้อความตอนกดเปิดร้านแต่ยังขาดประเภท ({0} = ประเภทที่ขาด เช่น \"a dessert\")")]
    [SerializeField] private string missingCourseFormat = "Today's menu still needs {0}.";

    [Tooltip("จำนวนจานสูงสุดต่อเมนู (กันตัวเลขยาวเกินไปใน UI)")]
    [Min(1)] [SerializeField] private int maxServingsPerDish = 99;

    [Header("Messages")]
    [Tooltip("ข้อความตอนเมนูเต็ม")]
    [SerializeField] private string menuFullMessage = "The menu is full. Remove a dish first.";

    [Tooltip("ข้อความตอนสูตรนี้อยู่ในเมนูแล้ว ({0} = ชื่อสูตร)")]
    [SerializeField] private string alreadyOnMenuFormat = "{0} is already on the menu.";

    [Tooltip("ข้อความตอนของไม่พอทำสูตรนี้ ({0} = ชื่อสูตร)")]
    [SerializeField] private string notEnoughFormat = "Not enough ingredients for {0}.";

    [Tooltip("ข้อความตอนกดเปิดร้านแต่ยังไม่มีจานในเมนู")]
    [SerializeField] private string emptyMenuMessage = "Add at least one dish to the menu first.";

    // ช่องเมนู (จำนวนช่อง = startSlotCount + bonusSlots)
    private readonly List<MenuEntry> entries = new List<MenuEntry>();

    // ช่องที่ได้เพิ่มจากการอัปเกรด (ร้านค้า/ของสวมใส่ ขั้นถัดๆ ไป)
    private int bonusSlots;

    private bool isSubscribed;

    // ---------- Events ----------

    // ส่งสัญญาณเมื่อเมนูเปลี่ยน (ใส่/เอาออก/เปลี่ยนจำนวน/เริ่มขาย/ปิดร้าน)
    public event Action OnMenuChanged;

    // ส่งสัญญาณเมื่อเสิร์ฟไป 1 จาน (ส่งสูตร)
    public event Action<RecipeData> OnServingTaken;

    // ---------- ข้อมูลให้ระบบอื่นอ่าน ----------

    public Inventory Inventory => inventory;
    public RecipeBook RecipeBook => recipeBook;

    public int SlotCount => Mathf.Max(1, startSlotCount + bonusSlots);

    // [19 ธ.ค.] ประเภทที่ต้องมีก่อนเปิดร้าน (เรียงตามที่แสดงในหน้าต่าง)
    public static readonly DishCourse[] RequiredCourses = { DishCourse.Main, DishCourse.Dessert, DishCourse.Drink };

    public bool RequireEveryCourse => requireEveryCourse;

    // [19 ธ.ค.] เมนูตอนนี้มีจานประเภทนี้ (มีสูตรในช่อง + ตั้งจำนวน ≥ 1) ไหม
    public bool HasCourse(DishCourse course)
    {
        foreach (MenuEntry entry in entries)
        {
            if (!entry.IsEmpty && entry.Planned > 0 && entry.Recipe.course == course)
            {
                return true;
            }
        }
        return false;
    }

    // [19 ธ.ค.] ประเภทที่ยังขาด (ใส่ลง result) / ปิดกติกา = ไม่ขาดอะไร
    public void GetMissingCourses(List<DishCourse> result)
    {
        result.Clear();
        if (!requireEveryCourse)
        {
            return;
        }

        foreach (DishCourse course in RequiredCourses)
        {
            if (!HasCourse(course))
            {
                result.Add(course);
            }
        }
    }

    // [19 ธ.ค.] ชื่อประเภทในประโยค เช่น "a main dish", "a dessert", "a drink"
    public static string CourseNoun(DishCourse course)
    {
        switch (course)
        {
            case DishCourse.Main: return "a main dish";
            case DishCourse.Dessert: return "a dessert";
            case DishCourse.Drink: return "a drink";
            default: return course.ToString();
        }
    }

    // [19 ธ.ค.] รวมประเภทที่ขาดเป็นประโยค เช่น "a dessert and a drink"
    public static string JoinCourses(List<DishCourse> courses)
    {
        if (courses == null || courses.Count == 0) return "";
        if (courses.Count == 1) return CourseNoun(courses[0]);
        if (courses.Count == 2) return $"{CourseNoun(courses[0])} and {CourseNoun(courses[1])}";
        return $"{CourseNoun(courses[0])}, {CourseNoun(courses[1])} and {CourseNoun(courses[2])}";
    }

    private readonly List<DishCourse> missingBuffer = new List<DishCourse>();
    public int MaxServingsPerDish => maxServingsPerDish;
    public IReadOnlyList<MenuEntry> Entries => entries;

    // กำลังขายอยู่ (เปิดร้านด้วยเมนูนี้แล้ว) ระหว่างนี้แก้เมนูไม่ได้
    public bool IsActive { get; private set; }

    // จำนวนจานที่ตั้งไว้ทั้งหมด
    public int TotalPlanned
    {
        get
        {
            int total = 0;
            foreach (MenuEntry entry in entries)
            {
                if (!entry.IsEmpty) total += entry.Planned;
            }
            return total;
        }
    }

    // จำนวนจานที่ยังเหลือขาย (ระหว่างเปิดร้าน)
    public int TotalRemaining
    {
        get
        {
            int total = 0;
            foreach (MenuEntry entry in entries)
            {
                if (!entry.IsEmpty) total += entry.Remaining;
            }
            return total;
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("DailyMenu: Duplicate instance found, destroying this one.");
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (inventory == null) Debug.LogWarning("DailyMenu: Inventory is not assigned.", this);
        if (recipeBook == null) Debug.LogWarning("DailyMenu: Recipe Book is not assigned.", this);

        EnsureSlotCount();
    }

    private void Start()
    {
        Subscribe();
    }

    private void OnEnable()
    {
        if (Instance == this && ShopManager.Instance != null)
        {
            Subscribe();
        }
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Subscribe()
    {
        if (isSubscribed || ShopManager.Instance == null)
        {
            return;
        }

        ShopManager.Instance.OnShopClosed += HandleShopClosed;
        isSubscribed = true;
    }

    private void Unsubscribe()
    {
        if (!isSubscribed)
        {
            return;
        }

        if (ShopManager.Instance != null)
        {
            ShopManager.Instance.OnShopClosed -= HandleShopClosed;
        }
        isSubscribed = false;
    }

    // ---------- ช่องเมนู ----------

    // ปรับจำนวนช่องให้ตรงกับ SlotCount (ช่องที่เกินจะถูกตัดทิ้ง)
    private void EnsureSlotCount()
    {
        while (entries.Count < SlotCount)
        {
            entries.Add(new MenuEntry());
        }
        while (entries.Count > SlotCount)
        {
            entries.RemoveAt(entries.Count - 1);
        }
    }

    // เพิ่มช่องเมนูจากการอัปเกรด
    public void SetBonusSlots(int bonus)
    {
        bonusSlots = Mathf.Max(0, bonus);
        EnsureSlotCount();
        OnMenuChanged?.Invoke();
    }

    public MenuEntry GetEntry(int index)
    {
        return index >= 0 && index < entries.Count ? entries[index] : null;
    }

    // สูตรนี้อยู่ช่องไหน (-1 = ไม่อยู่ในเมนู)
    public int IndexOf(RecipeData recipe)
    {
        if (recipe == null)
        {
            return -1;
        }

        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].Recipe == recipe)
            {
                return i;
            }
        }
        return -1;
    }

    // ใส่สูตรลงช่องว่างช่องแรก ตั้งจำนวนเริ่มต้น 1 จาน คืนค่า true ถ้าสำเร็จ
    public bool TryAddRecipe(RecipeData recipe)
    {
        if (recipe == null || IsActive)
        {
            return false;
        }

        if (IndexOf(recipe) >= 0)
        {
            NotificationUI.Post(string.Format(alreadyOnMenuFormat, recipe.recipeName));
            return false;
        }

        int emptyIndex = -1;
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].IsEmpty)
            {
                emptyIndex = i;
                break;
            }
        }

        if (emptyIndex < 0)
        {
            NotificationUI.Post(menuFullMessage);
            return false;
        }

        MenuEntry entry = entries[emptyIndex];
        entry.Recipe = recipe;
        entry.Planned = 0;
        entry.Remaining = 0;
        entry.Sold = 0;

        if (GetMaxServings(emptyIndex) <= 0)
        {
            // ยังไม่มีของพอ: ไม่ใส่
            entry.Recipe = null;
            NotificationUI.Post(string.Format(notEnoughFormat, recipe.recipeName));
            return false;
        }

        entry.Planned = 1;
        Debug.Log($"DailyMenu: Added {recipe.recipeName} to slot {emptyIndex + 1}.");
        OnMenuChanged?.Invoke();
        return true;
    }

    // เอาสูตรออกจากช่องนี้
    public void ClearEntry(int index)
    {
        MenuEntry entry = GetEntry(index);
        if (entry == null || entry.IsEmpty || IsActive)
        {
            return;
        }

        Debug.Log($"DailyMenu: Removed {entry.Recipe.recipeName} from slot {index + 1}.");
        entry.Recipe = null;
        entry.Planned = 0;
        entry.Remaining = 0;
        entry.Sold = 0;
        CompactEntries();
        OnMenuChanged?.Invoke();
    }

    // [22 ธ.ค. ผู้ใช้] เลื่อนเมนูขึ้นมาแทนช่องว่าง ช่องว่างอยู่ท้ายเสมอ (ลำดับเดิม จำนวนจานย้ายตามไปด้วย)
    private void CompactEntries()
    {
        int next = 0;
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].IsEmpty) continue;
            if (i != next)
            {
                MenuEntry empty = entries[next];
                entries[next] = entries[i];
                entries[i] = empty;
            }
            next++;
        }
    }

    // ตั้งจำนวนจาน (ถูกจำกัดไม่เกินที่ทำได้) คืนค่าจำนวนที่ตั้งได้จริง
    public int SetPlanned(int index, int servings)
    {
        MenuEntry entry = GetEntry(index);
        if (entry == null || entry.IsEmpty || IsActive)
        {
            return 0;
        }

        int clamped = Mathf.Clamp(servings, 0, GetMaxServings(index));
        if (clamped != entry.Planned)
        {
            entry.Planned = clamped;
            OnMenuChanged?.Invoke();
        }
        return clamped;
    }

    // เพิ่ม/ลดจำนวนจาน
    public int ChangePlanned(int index, int delta)
    {
        MenuEntry entry = GetEntry(index);
        if (entry == null || entry.IsEmpty)
        {
            return 0;
        }
        return SetPlanned(index, entry.Planned + delta);
    }

    // ---------- คำนวณจำนวนจาน ----------

    // จำนวนจานของสูตรนี้ที่ทำไว้แล้วในกระเป๋า ([v2] รวมจานแม่ + จานแบบทุกตัว ทุกคุณภาพ)
    public int GetDishesInBag(RecipeData recipe)
    {
        if (recipe == null || inventory == null)
        {
            return 0;
        }

        int total = 0;
        foreach (ItemData dish in DishVariantRegistry.DishItemsIn(recipe, inventory))
        {
            total += inventory.GetCount(dish);
        }
        return total;
    }

    // ช่องนี้ตั้งได้สูงสุดกี่จาน (จานในกระเป๋า + ทำเพิ่มจากวัตถุดิบที่ช่องอื่นยังไม่ได้จอง)
    public int GetMaxServings(int index)
    {
        MenuEntry entry = GetEntry(index);
        if (entry == null || entry.IsEmpty || inventory == null)
        {
            return 0;
        }

        Dictionary<ItemData, int> reservedByOthers = new Dictionary<ItemData, int>();
        for (int i = 0; i < entries.Count; i++)
        {
            if (i != index)
            {
                AddReservedIngredients(entries[i], UsesRemaining(), reservedByOthers);
            }
        }

        return Mathf.Min(maxServingsPerDish, GetDishesInBag(entry.Recipe) + GetCookable(entry.Recipe, reservedByOthers));
    }

    // สูตรนี้ (ยังไม่อยู่ในเมนู) ใส่แล้วจะทำได้กี่จาน โดยหักของที่เมนูตอนนี้จองไว้ (ใช้แสดงในรายการสูตร)
    public int GetAvailableServings(RecipeData recipe)
    {
        if (recipe == null || inventory == null)
        {
            return 0;
        }

        int index = IndexOf(recipe);
        if (index >= 0)
        {
            return GetMaxServings(index);
        }

        Dictionary<ItemData, int> reserved = new Dictionary<ItemData, int>();
        foreach (MenuEntry entry in entries)
        {
            AddReservedIngredients(entry, UsesRemaining(), reserved);
        }

        return Mathf.Min(maxServingsPerDish, GetDishesInBag(recipe) + GetCookable(recipe, reserved));
    }

    // จำนวนวัตถุดิบนี้ที่เมนูจองไว้ตอนนี้ (ก่อนเปิดร้าน = ตามที่ตั้งไว้, ระหว่างเปิดร้าน = ตามที่เหลือขาย)
    public int GetReservedCount(ItemData item)
    {
        if (item == null)
        {
            return 0;
        }

        Dictionary<ItemData, int> reserved = new Dictionary<ItemData, int>();
        foreach (MenuEntry entry in entries)
        {
            AddReservedIngredients(entry, UsesRemaining(), reserved);
        }

        reserved.TryGetValue(item, out int count);

        // จานที่ทำไว้แล้วก็นับเป็นของที่จองด้วย
        // [v2] จานแบบ: จองรวมทั้งสูตร จึงนับได้ไม่เกินจำนวนจานแบบนั้นที่มีจริง
        RecipeData dishRecipe = DishVariantRegistry.RecipeOf(item);
        foreach (MenuEntry entry in entries)
        {
            if (!entry.IsEmpty && dishRecipe != null && entry.Recipe == dishRecipe)
            {
                int dishReserved = Mathf.Min(UsesRemaining() ? entry.Remaining : entry.Planned, GetDishesInBag(entry.Recipe));
                count += Mathf.Min(dishReserved, inventory != null ? inventory.GetCount(item) : 0);
            }
        }

        return count;
    }

    // ระหว่างเปิดร้านใช้จำนวนที่เหลือขาย ก่อนเปิดใช้จำนวนที่ตั้งไว้
    private bool UsesRemaining()
    {
        return IsActive;
    }

    // ทำสูตรนี้เพิ่มจากวัตถุดิบได้กี่จาน โดยหักของที่จองไว้แล้ว
    // [v2] ช่องหมวดนับรวมทุกตัวในหมวด (ใช้สำเนา ไม่แก้ของที่จองไว้)
    private int GetCookable(RecipeData recipe, Dictionary<ItemData, int> reserved)
    {
        Dictionary<ItemData, int> copy = reserved != null ? new Dictionary<ItemData, int>(reserved) : new Dictionary<ItemData, int>();
        return RecipeRequirements.CountServings(recipe, inventory, copy);
    }

    // บวกวัตถุดิบที่ช่องนี้ต้องใช้ลงใน result (เฉพาะจานที่ต้องทำใหม่ ไม่นับจานที่ทำไว้แล้ว)
    private void AddReservedIngredients(MenuEntry entry, bool useRemaining, Dictionary<ItemData, int> result)
    {
        if (entry == null || entry.IsEmpty)
        {
            return;
        }

        int servings = useRemaining ? entry.Remaining : entry.Planned;

        // [2.5 รอบ 2] จานในมือทำเสร็จแล้ว (วัตถุดิบหักไปแล้ว) ไม่ต้องจองวัตถุดิบเพิ่ม
        int held = useRemaining ? HeldCount(entry.Recipe) : 0;
        int toCook = Mathf.Max(0, servings - GetDishesInBag(entry.Recipe) - held);
        if (toCook <= 0)
        {
            return;
        }

        // [v2] จองวัตถุดิบ (ช่องหมวด = จองจากตัวที่มีมากสุดก่อน) สองสูตรที่ใช้หมวดเดียวกันจะไม่นับของชิ้นเดียวกันซ้ำ
        int reservedServings = RecipeRequirements.CountServings(entry.Recipe, inventory, result, toCook);
        if (reservedServings < toCook)
        {
            // ของไม่พอทำครบ: จองช่องตายตัวส่วนที่ขาดไว้ด้วย ให้สูตรอื่นเห็นว่าของถูกใช้แล้ว (เหมือนเดิม)
            foreach (KeyValuePair<ItemData, int> pair in RecipeRequirements.Resolve(entry.Recipe, null))
            {
                result.TryGetValue(pair.Key, out int current);
                result[pair.Key] = current + pair.Value * (toCook - reservedServings);
            }
        }
    }

    // ตรวจทุกช่องใหม่ตามของในกระเป๋าตอนนี้ (เรียกตอนเปิดหน้าต่างเมนู)
    // ช่องที่สูตรไม่รู้แล้วจะถูกล้าง / จำนวนที่เกินของที่มีจะถูกลดลง ไล่จากช่องบนลงล่าง
    public void Revalidate()
    {
        if (IsActive)
        {
            return;
        }

        EnsureSlotCount();

        // [22 ธ.ค.] ล้างสูตรที่ไม่รู้แล้ว และเลื่อนช่องให้ชิดกันก่อน (เซฟเก่าอาจมีช่องว่างคั่นกลาง)
        foreach (MenuEntry entry in entries)
        {
            if (!entry.IsEmpty && recipeBook != null && !recipeBook.Knows(entry.Recipe))
            {
                entry.Recipe = null;
                entry.Planned = 0;
            }
        }
        CompactEntries();

        // ล้างทุกช่องก่อน แล้วค่อยใส่กลับทีละช่อง เพื่อให้ช่องบนได้ของก่อน
        List<int> wanted = new List<int>(entries.Count);
        foreach (MenuEntry entry in entries)
        {
            wanted.Add(entry.Planned);
            entry.Planned = 0;
            entry.Remaining = 0;
            entry.Sold = 0;
        }

        for (int i = 0; i < entries.Count; i++)
        {
            if (!entries[i].IsEmpty)
            {
                entries[i].Planned = Mathf.Clamp(wanted[i], 0, GetMaxServings(i));
            }
        }

        OnMenuChanged?.Invoke();
    }

    // ---------- เปิดร้าน / เสิร์ฟ / ปิดร้าน ----------

    // ยืนยันเมนูแล้วเปิดร้าน คืนค่า true ถ้าเปิดสำเร็จ (หน้าต่างเมนูเรียก หลังปิดตัวเองแล้ว)
    public bool TryConfirmAndOpenShop()
    {
        if (IsActive)
        {
            return false;
        }

        Revalidate();

        if (TotalPlanned <= 0)
        {
            NotificationUI.Post(emptyMenuMessage);
            return false;
        }

        // [19 ธ.ค. ผู้ใช้] ต้องมีครบทุกประเภท
        GetMissingCourses(missingBuffer);
        if (missingBuffer.Count > 0)
        {
            NotificationUI.Post(string.Format(missingCourseFormat, JoinCourses(missingBuffer)));
            Debug.Log($"DailyMenu: Can't open yet. Missing {JoinCourses(missingBuffer)}.");
            return false;
        }

        if (ShopManager.Instance == null || !ShopManager.Instance.TryOpenShop())
        {
            return false;
        }

        foreach (MenuEntry entry in entries)
        {
            entry.Remaining = entry.IsEmpty ? 0 : entry.Planned;
            entry.Sold = 0;
        }

        IsActive = true;
        Debug.Log($"DailyMenu: Shop opened with {TotalPlanned} servings. {DescribeMenu()}");
        OnMenuChanged?.Invoke();
        return true;
    }

    // สูตรนี้ยังมีให้เสิร์ฟไหม (ระบบลูกค้าใช้เลือกว่าจะสั่งอะไร)
    public bool CanServe(RecipeData recipe)
    {
        MenuEntry entry = GetEntry(IndexOf(recipe));
        return IsActive && entry != null && entry.Remaining > 0;
    }

    // เสิร์ฟ 1 จาน: ใช้จานที่ทำไว้แล้วในกระเป๋าก่อน (คุณภาพดีที่สุด) ถ้าไม่มีหักวัตถุดิบ คืนค่า true ถ้าสำเร็จ
    public bool TryTakeServing(RecipeData recipe)
    {
        return TryTakeServing(recipe, null, out _);
    }

    // [2.5] เสิร์ฟ 1 จานจากกระเป๋าโดยเลือกคุณภาพ (null = ดีที่สุดที่มี) served = คุณภาพที่เสิร์ฟจริง
    public bool TryTakeServing(RecipeData recipe, DishQuality? quality, out DishQuality served)
    {
        return TryTakeServing(recipe, null, quality, out _, out served);
    }

    // [v2] เสิร์ฟ 1 จานจากกระเป๋า เลือกได้ทั้งแบบและคุณภาพ
    // dish null = แบบใดก็ได้ / quality null = ดีที่สุด / ตัวที่เลือกหมดแล้ว = ใช้ตัวที่ดีที่สุดที่เหลือ
    // ดีที่สุด = คุณภาพสูงสุดก่อน แล้วราคาขายสูงสุด / servedItem, served = จานและคุณภาพที่เสิร์ฟจริง
    // [2.5 รอบ 2] ไม่มีจานในกระเป๋า = เสิร์ฟไม่ได้ (ต้องทำที่เตาก่อน)
    public bool TryTakeServing(RecipeData recipe, ItemData dish, DishQuality? quality, out ItemData servedItem, out DishQuality served)
    {
        servedItem = null;
        served = DishQuality.Good;

        if (!CanServe(recipe) || inventory == null)
        {
            return false;
        }

        if (!PickDish(recipe, dish, quality, out ItemData pickItem, out DishQuality pick))
        {
            Debug.Log($"DailyMenu: No {recipe.recipeName} in the bag. Cook it at the stove first.");
            return false;
        }

        if (!inventory.RemoveItem(pickItem, 1, pick))
        {
            Debug.LogWarning($"DailyMenu: Could not remove {pickItem.itemName} ({DishQualityUtil.Label(pick)}) from the bag.");
            return false;
        }

        servedItem = pickItem;
        served = pick;
        CountServing(recipe, pick, $"bag, {pickItem.itemId}");
        return true;
    }

    // [v2] เลือกจาน (แบบ × คุณภาพ) ของสูตรนี้จากกระเป๋า คืนค่า false ถ้าไม่มีเลย
    private bool PickDish(RecipeData recipe, ItemData dish, DishQuality? quality, out ItemData pickItem, out DishQuality pick)
    {
        pickItem = null;
        pick = DishQuality.Good;

        // ตรงตามที่เลือกทั้งแบบและคุณภาพ
        if (dish != null && quality.HasValue && DishVariantRegistry.RecipeOf(dish) == recipe && inventory.GetCount(dish, quality.Value) > 0)
        {
            pickItem = dish;
            pick = quality.Value;
            return true;
        }

        // แบบที่เลือก คุณภาพดีที่สุดที่เหลือ
        if (dish != null && DishVariantRegistry.RecipeOf(dish) == recipe && inventory.TryGetBestQuality(dish, out DishQuality bestOfDish))
        {
            pickItem = dish;
            pick = bestOfDish;
            return true;
        }

        List<ItemData> dishes = DishVariantRegistry.DishItemsIn(recipe, inventory);

        // คุณภาพที่เลือก แบบไหนก็ได้ (ราคาสูงสุด)
        if (quality.HasValue && TryPickHighestPrice(dishes, quality.Value, out pickItem))
        {
            pick = quality.Value;
            return true;
        }

        // ดีที่สุด: คุณภาพสูงสุดก่อน แล้วราคาสูงสุด
        foreach (DishQuality q in DishQualityUtil.BestFirst)
        {
            if (TryPickHighestPrice(dishes, q, out pickItem))
            {
                pick = q;
                return true;
            }
        }

        pickItem = null;
        return false;
    }

    private bool TryPickHighestPrice(List<ItemData> dishes, DishQuality quality, out ItemData best)
    {
        best = null;
        int bestPrice = -1;
        foreach (ItemData candidate in dishes)
        {
            if (inventory.GetCount(candidate, quality) <= 0) continue;
            int price = DishPricing.SalePrice(candidate, quality);
            if (price > bestPrice)
            {
                best = candidate;
                bestPrice = price;
            }
        }
        return best != null;
    }

    // [2.5 รอบ 2] เสิร์ฟจานที่ถืออยู่ในมือ (จานไม่ได้อยู่ในกระเป๋า แค่นับยอด) Customer เรียกแล้วค่อยเคลียร์มือ
    public bool TryTakeServingFromHand(RecipeData recipe, DishQuality quality)
    {
        if (!CanServe(recipe))
        {
            return false;
        }

        CountServing(recipe, quality, "hand");
        return true;
    }

    // [15 ธ.ค. เสิร์ฟจานอื่น] หยิบจานที่ลูกค้าไม่ได้สั่ง (จานแทน / ระหว่างรอ) จากกระเป๋าหรือมือ
    // - fromHand = จานในมือ (ไม่ต้องหักกระเป๋า ผู้เรียกเคลียร์มือเอง)
    // - จานนั้นอยู่ในเมนูวันนี้และยังเหลือ = นับว่าขายไป 1 จาน (ยอดเมนูลด) / ไม่อยู่ในเมนู = แค่หักของ
    public bool TryTakeOtherDish(ItemData dish, DishQuality quality, bool fromHand)
    {
        if (dish == null)
        {
            return false;
        }

        if (!fromHand)
        {
            if (inventory == null || inventory.GetCount(dish, quality) <= 0 || !inventory.RemoveItem(dish, 1, quality))
            {
                Debug.Log($"DailyMenu: No {dish.itemName} ({DishQualityUtil.Label(quality)}) in the bag.");
                return false;
            }
        }

        RecipeData recipe = DishVariantRegistry.RecipeOf(dish);
        if (recipe != null && CanServe(recipe))
        {
            CountServing(recipe, quality, fromHand ? "hand, other dish" : $"bag, other dish {dish.itemId}");
        }
        else
        {
            Debug.Log($"DailyMenu: Served {dish.itemName} ({DishQualityUtil.Label(quality)}) as another dish (not on today's menu).");
        }
        return true;
    }

    // นับว่าขายไป 1 จาน
    private void CountServing(RecipeData recipe, DishQuality quality, string source)
    {
        MenuEntry entry = entries[IndexOf(recipe)];
        entry.Remaining--;
        entry.Sold++;
        Debug.Log($"DailyMenu: Served {recipe.recipeName} ({DishQualityUtil.Label(quality)}, from {source}, {entry.Remaining} left).");
        OnServingTaken?.Invoke(recipe);
        OnMenuChanged?.Invoke();
    }

    // ---------- [2.5 รอบ 2] ทำที่เตาระหว่างเปิดร้าน ----------

    // จานนี้อยู่ในมือผู้เล่นไหม (นับเป็น 1 จานที่ทำแล้ว)
    private int HeldCount(RecipeData recipe)
    {
        return CarriedDish.Instance != null && CarriedDish.Instance.IsHolding(recipe) ? 1 : 0;
    }

    // [15 ธ.ค. S4] ตอนนี้ร้านเสิร์ฟจานนี้ได้อีกกี่จาน = จานในกระเป๋า + จานในมือ + ทำที่เตาเพิ่มได้ (ไม่เกินยอดเหลือของเมนู)
    public int GetServableCount(RecipeData recipe)
    {
        MenuEntry entry = GetEntry(IndexOf(recipe));
        if (!IsActive || entry == null || entry.IsEmpty)
        {
            return 0;
        }

        int have = GetDishesInBag(recipe) + HeldCount(recipe) + GetCookRoom(recipe);
        return Mathf.Min(entry.Remaining, have);
    }

    // ระหว่างเปิดร้าน สูตรนี้ทำที่เตาได้อีกกี่จาน
    // = Remaining − จานนั้นในกระเป๋า − จานในมือ และวัตถุดิบต้องพอ (หักวัตถุดิบที่เมนูอื่นยังจองไว้)
    public int GetCookRoom(RecipeData recipe)
    {
        int index = IndexOf(recipe);
        MenuEntry entry = GetEntry(index);
        if (!IsActive || entry == null || entry.IsEmpty || inventory == null)
        {
            return 0;
        }

        int need = entry.Remaining - GetDishesInBag(recipe) - HeldCount(recipe);
        if (need <= 0)
        {
            return 0;
        }

        Dictionary<ItemData, int> reservedByOthers = new Dictionary<ItemData, int>();
        for (int i = 0; i < entries.Count; i++)
        {
            if (i != index)
            {
                AddReservedIngredients(entries[i], true, reservedByOthers);
            }
        }

        return Mathf.Min(need, GetCookable(recipe, reservedByOthers));
    }

    // ปิดร้าน: เลิกจอง ของที่เหลืออยู่ในกระเป๋าตามเดิม เมนูที่ตั้งไว้จำไว้ใช้วันถัดไป
    private void HandleShopClosed()
    {
        if (!IsActive)
        {
            return;
        }

        int sold = 0;
        int left = 0;
        foreach (MenuEntry entry in entries)
        {
            if (entry.IsEmpty) continue;
            sold += entry.Sold;
            left += entry.Remaining;
            entry.Remaining = 0;
        }

        IsActive = false;
        Debug.Log($"DailyMenu: Shop closed. Sold {sold}, unsold {left} (stays in the bag).");
        OnMenuChanged?.Invoke();
    }

    // จำนวนที่ขายได้วันนี้ (ใช้ในหน้าสรุปวันขั้น 2.7)
    public int GetTotalSold()
    {
        int sold = 0;
        foreach (MenuEntry entry in entries)
        {
            if (!entry.IsEmpty) sold += entry.Sold;
        }
        return sold;
    }

    // ---------- เซฟ / โหลด ----------

    // รหัสสูตรและจำนวนที่ตั้งไว้ของทุกช่อง (ช่องว่าง = "" และ 0)
    public void CaptureMenu(List<string> recipeIds, List<int> servings)
    {
        recipeIds.Clear();
        servings.Clear();

        foreach (MenuEntry entry in entries)
        {
            recipeIds.Add(entry.IsEmpty ? "" : entry.Recipe.recipeId);
            servings.Add(entry.IsEmpty ? 0 : entry.Planned);
        }
    }

    // ตั้งเมนูจากเซฟ (ยังไม่ตรวจของในกระเป๋า จะตรวจตอนเปิดหน้าต่างเมนู)
    public void RestoreMenu(IList<RecipeData> recipes, IList<int> servings)
    {
        EnsureSlotCount();

        for (int i = 0; i < entries.Count; i++)
        {
            RecipeData recipe = recipes != null && i < recipes.Count ? recipes[i] : null;

            // กันสูตรซ้ำ
            if (recipe != null && IndexOf(recipe) >= 0 && IndexOf(recipe) < i)
            {
                recipe = null;
            }

            entries[i].Recipe = recipe;
            entries[i].Planned = recipe != null && servings != null && i < servings.Count ? Mathf.Max(0, servings[i]) : 0;
            entries[i].Remaining = 0;
            entries[i].Sold = 0;
        }

        OnMenuChanged?.Invoke();
    }

    // ---------- Debug ----------

    private string DescribeMenu()
    {
        List<string> parts = new List<string>();
        foreach (MenuEntry entry in entries)
        {
            if (!entry.IsEmpty)
            {
                parts.Add($"{entry.Recipe.recipeName} x{(IsActive ? entry.Remaining : entry.Planned)}");
            }
        }
        return parts.Count > 0 ? string.Join(", ", parts) : "(empty)";
    }

    [ContextMenu("Debug: Print Menu")]
    private void DebugPrint()
    {
        Debug.Log($"DailyMenu: {(IsActive ? "Serving" : "Planned")} — {DescribeMenu()}");
    }

    // จำลองลูกค้า: เสิร์ฟเมนูละ 1 จาน (ใช้ระหว่างเปิดร้าน ก่อนมีระบบลูกค้า)
    [ContextMenu("Debug: Serve One Of Each")]
    private void DebugServeOneOfEach()
    {
        if (!IsActive)
        {
            Debug.LogWarning("DailyMenu: Open the shop first.");
            return;
        }

        foreach (MenuEntry entry in entries.ToArray())
        {
            if (!entry.IsEmpty && entry.Remaining > 0)
            {
                TryTakeServing(entry.Recipe);
            }
        }
    }

    [ContextMenu("Debug: Add Menu Slot")]
    private void DebugAddSlot()
    {
        SetBonusSlots(bonusSlots + 1);
        Debug.Log($"DailyMenu: Menu slots = {SlotCount}.");
    }
}
