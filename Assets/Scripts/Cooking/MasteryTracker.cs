using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

// [v2 งาน 3] Fine-dining แบบ Mastery: นับจานที่ลูกค้าในร้านได้ ต่อสูตร (รวมทุกแบบทุกคุณภาพ)
// - นับเฉพาะตอนลูกค้าได้จาน (CustomerManager.OnCustomerServed ส่งสูตรแม่มาให้ จานแบบ "Sushi (Salmon)" จึงนับเข้า Sushi)
//   ทำในบ้าน / กล่องขาย / ร้านของชำ ไม่นับ / นับต่อแม้ปลดแล้ว / นับทุกสูตร (เผื่อเฟส 3 Quick Cook)
// - [v2 งาน 4 ผู้ใช้] ตัวนับ 2 ตัว: servedCounts = จานที่เสิร์ฟทั้งหมดตั้งแต่ต้นเกม (เฟส 3) /
//   masteryCounts = นับเฉพาะตอนร้าน ≥ Lv เริ่มนับ (CookingSettings ค่าตั้งต้น Lv 3) ใช้ตัดสินเกณฑ์ คิว บรรทัดในกระเป๋า และหน้าค้นพบ
// - เมนูต้นทาง (Base Recipe ของสูตร Obtain = Mastery) ครบเกณฑ์ (ดาวของต้นทาง ★1 400 / ★2 200 / ★3 100 ใน CookingSettings)
//   → เข้าคิวตามลำดับที่ครบ (ระหว่างวันไม่มีข้อความบนจอ ให้เป็นเซอร์ไพรส์ตอนนอน)
// - คืนที่นอน (ทั้งนอนและสลบตอนตี 3) ก่อนหน้าสรุปวัน: ร้านถึงเลเวลเกณฑ์ → ปลดตัวแรกในคิว คืนละ 1 สูตร
//   ได้สูตรทันที (ก่อนเซฟคืนนั้น) แล้วขึ้นหน้าต่าง FineDiningInventionPopup ผ่าน DayEndScreens (ลำดับหลังความชำนาญ เฟส 3)
// - เซฟ v9: servedCountRecipeIds / servedCounts / pendingMasteryUnlocks / [งาน 4] masteryCountRecipeIds / masteryCounts
// ใส่คอมโพเนนต์นี้บนตัว Player (ข้าง RecipeBook)
[RequireComponent(typeof(RecipeBook))]
public class MasteryTracker : MonoBehaviour, IDayEndScreen
{
    public static MasteryTracker Instance { get; private set; }

    // ความคืบหน้าของเมนูต้นทาง 1 จาน (ให้ UI ใช้)
    public struct MasteryProgress
    {
        public RecipeData fineDining;
        public RecipeData baseRecipe;
        public int served;
        public int required;
        public bool countDone;
        public bool shopLevelDone;
        public int requiredShopLevel;
        public bool invented;
        public bool queued;
        // [v2 งาน 4] ร้านถึงเลเวลเริ่มนับแล้วหรือยัง (ยังไม่ถึง = UI ซ่อนบรรทัด)
        public bool countingStarted;
        public int countStartShopLevel;
    }

    [Header("Log")]
    [Tooltip("เขียน Console ทุกครั้งที่นับจานที่เสิร์ฟ")]
    [SerializeField] private bool verboseLog = true;

    [Header("Debug")]
    [Tooltip("สูตรที่ใช้กับเมนู Debug: Add Servings To Debug Recipe\n" +
             "พิมพ์ได้ทั้งรหัส (th_pad_kra_pao) ชื่ออังกฤษ (Pad Kra Pao) หรือบางส่วนของชื่อ เจอหลายตัว = Console บอกรายชื่อ")]
    [SerializeField] private string debugRecipeId = "th_pad_kra_pao";

    [Tooltip("จำนวนจานที่บวกเพิ่มด้วยเมนู Debug")]
    [Min(1)] [SerializeField] private int debugAmount = 10;

    private RecipeBook book;

    // จำนวนจานที่ลูกค้าได้ ต่อสูตร
    private readonly Dictionary<RecipeData, int> servedCounts = new Dictionary<RecipeData, int>();

    // [v2 งาน 4] จำนวนจานที่นับสำหรับ Fine-dining ต่อสูตร (นับเฉพาะตอนร้าน ≥ Lv เริ่มนับ)
    private readonly Dictionary<RecipeData, int> masteryCounts = new Dictionary<RecipeData, int>();

    // Fine-dining ที่ครบเกณฑ์แล้ว รอปลด ตามลำดับที่ครบ
    private readonly List<RecipeData> pending = new List<RecipeData>();

    // เมนูต้นทาง → Fine-dining
    private readonly Dictionary<RecipeData, RecipeData> fineDiningByBase = new Dictionary<RecipeData, RecipeData>();
    private readonly List<RecipeData> fineDiningRecipes = new List<RecipeData>();
    private bool mapBuilt = false;

    private CustomerManager subscribedManager;

    // สูตรที่ปลดคืนนี้ (รอแสดงหน้าต่าง)
    private RecipeData tonight;

    public RecipeBook Book
    {
        get
        {
            if (book == null) book = GetComponent<RecipeBook>();
            return book;
        }
    }

    public IReadOnlyList<RecipeData> Pending => pending;

    // ---------- Unity ----------

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("MasteryTracker: Duplicate instance found, destroying this one.", this);
            Destroy(this);
            return;
        }
        Instance = this;
        book = GetComponent<RecipeBook>();
    }

    private void OnEnable()
    {
        if (Book != null) Book.OnChanged += HandleBookChanged;
        DayEndScreens.Register(this);
    }

    private void OnDisable()
    {
        if (book != null) book.OnChanged -= HandleBookChanged;
        DayEndScreens.Unregister(this);
    }

    private void Start()
    {
        EnsureMap();
        RebuildQueue();
        TrySubscribe();
    }

    private void Update()
    {
        // CustomerManager อาจยังไม่พร้อมตอน Start ลองใหม่จนกว่าจะเจอ
        if (subscribedManager == null) TrySubscribe();
    }

    private void OnDestroy()
    {
        if (subscribedManager != null)
        {
            subscribedManager.OnCustomerServed -= HandleCustomerServed;
            subscribedManager = null;
        }
        if (Instance == this) Instance = null;
    }

    private void TrySubscribe()
    {
        CustomerManager manager = CustomerManager.Instance;
        if (manager == null || manager == subscribedManager) return;
        if (subscribedManager != null) subscribedManager.OnCustomerServed -= HandleCustomerServed;
        manager.OnCustomerServed += HandleCustomerServed;
        subscribedManager = manager;
    }

    // ---------- ตารางเมนูต้นทาง ----------

    private void EnsureMap()
    {
        if (mapBuilt) return;
        RecipeDatabase database = Book != null && Book.Database != null ? Book.Database : RecipeDatabase.Active;
        if (database == null)
        {
            Debug.LogWarning("MasteryTracker: Recipe Database not found (RecipeBook has none). Fine dining cannot unlock.", this);
            return;
        }

        mapBuilt = true;
        fineDiningByBase.Clear();
        fineDiningRecipes.Clear();
        foreach (RecipeData recipe in database.Recipes)
        {
            if (recipe == null || recipe.obtainSource != RecipeSource.Mastery) continue;
            if (recipe.baseRecipe == null)
            {
                Debug.LogWarning($"MasteryTracker: Fine dining {recipe.recipeId} has no Base Recipe. Re-run Import Recipes & Ingredients.", recipe);
                continue;
            }
            if (fineDiningByBase.ContainsKey(recipe.baseRecipe))
            {
                Debug.LogWarning($"MasteryTracker: Base recipe {recipe.baseRecipe.recipeId} is used by more than one fine dining dish. Using {fineDiningByBase[recipe.baseRecipe].recipeId}, ignoring {recipe.recipeId}.", recipe);
                continue;
            }
            fineDiningByBase[recipe.baseRecipe] = recipe;
            fineDiningRecipes.Add(recipe);
        }
    }

    // ---------- อ่านค่า ----------

    public int GetServed(RecipeData recipe)
    {
        return recipe != null && servedCounts.TryGetValue(recipe, out int count) ? count : 0;
    }

    // [v2 งาน 4] จำนวนจานที่นับสำหรับ Fine-dining
    public int GetMasteryCount(RecipeData recipe)
    {
        return recipe != null && masteryCounts.TryGetValue(recipe, out int count) ? count : 0;
    }

    public static int CountStartShopLevel => CookingSettings.MasteryCountStartShopLevelActive;

    // [v2 งาน 4] ร้านถึงเลเวลที่เริ่มนับ Fine-dining แล้วหรือยัง
    public static bool CountingStarted
    {
        get
        {
            ShopProgress progress = ShopProgress.Instance;
            return progress != null && progress.Level >= CountStartShopLevel;
        }
    }

    public RecipeData GetFineDiningFor(RecipeData baseRecipe)
    {
        EnsureMap();
        return baseRecipe != null && fineDiningByBase.TryGetValue(baseRecipe, out RecipeData fd) ? fd : null;
    }

    // ต้องเสิร์ฟต้นทางกี่จาน (ตามดาวของต้นทาง)
    public int GetRequired(RecipeData fineDining)
    {
        if (fineDining == null || fineDining.baseRecipe == null) return 0;
        return CookingSettings.MasteryServingsForActive(fineDining.baseRecipe.Difficulty);
    }

    public static int RequiredShopLevel => CookingSettings.MasteryRequiredShopLevelActive;

    public static bool ShopLevelReached
    {
        get
        {
            ShopProgress progress = ShopProgress.Instance;
            return progress != null && progress.Level >= RequiredShopLevel;
        }
    }

    private bool IsKnown(RecipeData recipe)
    {
        return Book != null && Book.Knows(recipe);
    }

    // ความคืบหน้าของเมนูต้นทาง (ไม่ใช่ต้นทาง = false)
    public bool TryGetProgress(RecipeData baseRecipe, out MasteryProgress progress)
    {
        progress = default;
        RecipeData fd = GetFineDiningFor(baseRecipe);
        if (fd == null) return false;

        progress.fineDining = fd;
        progress.baseRecipe = baseRecipe;
        progress.served = GetMasteryCount(baseRecipe);
        progress.required = GetRequired(fd);
        progress.countDone = progress.served >= progress.required;
        progress.requiredShopLevel = RequiredShopLevel;
        progress.shopLevelDone = ShopLevelReached;
        progress.invented = IsKnown(fd);
        progress.queued = pending.Contains(fd);
        progress.countStartShopLevel = CountStartShopLevel;
        progress.countingStarted = CountingStarted;
        return true;
    }

    // ---------- นับ ----------

    private void HandleCustomerServed(Customer customer, RecipeData recipe)
    {
        // [v2 งาน 4] จานที่เสิร์ฟนับเสมอ / ตัวนับ Fine-dining นับเฉพาะเมื่อร้านถึงเลเวลเริ่มนับ
        AddServed(recipe, 1, "served", CountingStarted);
    }

    // บวกจำนวน แล้วเช็กว่าเพิ่งครบเกณฑ์ไหม (ทางเดียวกันทั้งของจริงและ Debug)
    private void AddServed(RecipeData recipe, int amount, string reason, bool countMastery)
    {
        if (recipe == null || amount <= 0) return;
        EnsureMap();

        int count = GetServed(recipe) + amount;
        servedCounts[recipe] = count;

        int mastery = GetMasteryCount(recipe);
        if (countMastery)
        {
            mastery += amount;
            masteryCounts[recipe] = mastery;
        }

        if (verboseLog)
        {
            string masteryText = countMastery ? $"mastery {mastery}" : $"mastery {mastery} (not counting before Shop Lv {CountStartShopLevel})";
            Debug.Log($"MasteryTracker: {recipe.recipeId} {reason} → served {count}, {masteryText}.");
        }

        TryQueue(GetFineDiningFor(recipe));
    }

    // ครบเกณฑ์ + ยังไม่รู้ + ยังไม่อยู่ในคิว = เข้าคิวท้าย
    private bool TryQueue(RecipeData fd)
    {
        if (fd == null || pending.Contains(fd) || IsKnown(fd)) return false;
        if (GetMasteryCount(fd.baseRecipe) < GetRequired(fd)) return false;

        pending.Add(fd);
        Debug.Log($"MasteryTracker: {fd.baseRecipe.recipeId} reached {GetRequired(fd)} servings. {fd.recipeId} queued (#{pending.Count}).");
        return true;
    }

    // ตัดตัวที่รู้แล้ว / ไม่ใช่ Fine-dining ออก แล้วเติมตัวที่ครบแต่ยังไม่อยู่ในคิว (ลำดับตาม database)
    private void RebuildQueue()
    {
        EnsureMap();
        // [v2 งาน 4] ตัวที่ตัวนับ Fine-dining ยังไม่ครบ (เช่น คิวจากเซฟก่อนงาน 4) ตัดออกด้วย
        pending.RemoveAll(fd => fd == null || fd.obtainSource != RecipeSource.Mastery || fd.baseRecipe == null || IsKnown(fd)
                                || GetMasteryCount(fd.baseRecipe) < GetRequired(fd));
        foreach (RecipeData fd in fineDiningRecipes)
        {
            TryQueue(fd);
        }
    }

    private void HandleBookChanged()
    {
        // รู้สูตรทางอื่นแล้ว (เช่น Debug: Learn All Recipes / โหลดเซฟ) ตัดออกจากคิว
        pending.RemoveAll(fd => fd == null || IsKnown(fd));
    }

    // [ขั้น 3B] คืนที่นอน: ร้านถึงเลเวลเกณฑ์ → เอาตัวแรกที่ยังไม่รู้ออกจากคิว (คืนละ 1 สูตร)
    public bool TryTakeTonightUnlock(out RecipeData fineDining)
    {
        fineDining = null;
        RebuildQueue();
        if (!ShopLevelReached || pending.Count == 0) return false;

        fineDining = pending[0];
        pending.RemoveAt(0);
        return true;
    }

    // ---------- [ขั้น 3B] หน้าจอก่อนหน้าสรุปวัน ----------

    public int Order => DayEndScreens.OrderFineDining;

    // คืนนี้มีสูตรปลดไหม: มี = เรียนสูตรทันที (เงียบ ไม่ขึ้นแจ้งเตือนซ้อน) ก่อนเซฟคืนนั้น
    public bool PrepareTonight(DayEndReason reason)
    {
        tonight = null;
        if (!TryTakeTonightUnlock(out RecipeData fd)) return false;

        tonight = fd;
        if (Book != null) Book.Learn(fd, false);
        Debug.Log($"MasteryTracker: Invented {fd.recipeId} tonight ({reason}). {pending.Count} left in queue.");
        return true;
    }

    public void Show(Action done)
    {
        RecipeData fd = tonight;
        tonight = null;
        if (fd == null)
        {
            done?.Invoke();
            return;
        }
        FineDiningInventionPopup.Show(fd, fd.baseRecipe, GetMasteryCount(fd.baseRecipe), done);
    }

    // ---------- เซฟ ----------

    public void CaptureState(SaveData data)
    {
        if (data == null) return;
        data.servedCountRecipeIds = new List<string>();
        data.servedCounts = new List<int>();
        foreach (KeyValuePair<RecipeData, int> pair in servedCounts)
        {
            if (pair.Key == null || pair.Value <= 0 || string.IsNullOrEmpty(pair.Key.recipeId)) continue;
            data.servedCountRecipeIds.Add(pair.Key.recipeId);
            data.servedCounts.Add(pair.Value);
        }

        data.masteryCountRecipeIds = new List<string>();
        data.masteryCounts = new List<int>();
        foreach (KeyValuePair<RecipeData, int> pair in masteryCounts)
        {
            if (pair.Key == null || pair.Value <= 0 || string.IsNullOrEmpty(pair.Key.recipeId)) continue;
            data.masteryCountRecipeIds.Add(pair.Key.recipeId);
            data.masteryCounts.Add(pair.Value);
        }

        data.pendingMasteryUnlocks = new List<string>();
        foreach (RecipeData fd in pending)
        {
            if (fd != null && !string.IsNullOrEmpty(fd.recipeId)) data.pendingMasteryUnlocks.Add(fd.recipeId);
        }
    }

    // เรียกหลังโหลดสูตรที่รู้แล้ว (คิวต้องรู้ว่าสูตรไหนรู้แล้ว)
    public void RestoreState(SaveData data)
    {
        servedCounts.Clear();
        masteryCounts.Clear();
        pending.Clear();
        if (data == null) return;

        EnsureMap();
        RecipeDatabase database = Book != null && Book.Database != null ? Book.Database : RecipeDatabase.Active;
        if (database == null) return;

        if (data.servedCountRecipeIds != null && data.servedCounts != null)
        {
            int n = Mathf.Min(data.servedCountRecipeIds.Count, data.servedCounts.Count);
            for (int i = 0; i < n; i++)
            {
                RecipeData recipe = database.GetById(data.servedCountRecipeIds[i]);
                if (recipe == null)
                {
                    Debug.LogWarning($"MasteryTracker: Unknown recipe id '{data.servedCountRecipeIds[i]}' in save (served count). Skipped.");
                    continue;
                }
                if (data.servedCounts[i] > 0) servedCounts[recipe] = data.servedCounts[i];
            }
        }

        // [v2 งาน 4] ตัวนับ Fine-dining (เซฟเก่าไม่มี = 0)
        if (data.masteryCountRecipeIds != null && data.masteryCounts != null)
        {
            int n = Mathf.Min(data.masteryCountRecipeIds.Count, data.masteryCounts.Count);
            for (int i = 0; i < n; i++)
            {
                RecipeData recipe = database.GetById(data.masteryCountRecipeIds[i]);
                if (recipe == null)
                {
                    Debug.LogWarning($"MasteryTracker: Unknown recipe id '{data.masteryCountRecipeIds[i]}' in save (mastery count). Skipped.");
                    continue;
                }
                if (data.masteryCounts[i] > 0) masteryCounts[recipe] = data.masteryCounts[i];
            }
        }

        if (data.pendingMasteryUnlocks != null)
        {
            foreach (string id in data.pendingMasteryUnlocks)
            {
                RecipeData fd = database.GetById(id);
                if (fd == null)
                {
                    Debug.LogWarning($"MasteryTracker: Unknown recipe id '{id}' in save (pending fine dining). Skipped.");
                    continue;
                }
                if (!pending.Contains(fd)) pending.Add(fd);
            }
        }

        RebuildQueue();
    }

    // ---------- Debug ----------

    // คลิกขวาระหว่าง Play: ตาราง Fine-dining ทั้งหมด
    [ContextMenu("Debug: Print Mastery Status")]
    private void DebugPrintStatus()
    {
        EnsureMap();
        ShopProgress progress = ShopProgress.Instance;
        string level = progress != null ? progress.Level.ToString() : "?";
        int[] table = CookingSettings.Active != null ? CookingSettings.Active.masteryServingsByStar : CookingSettings.DefaultMasteryServingsByStar;

        StringBuilder sb = new StringBuilder();
        sb.Append($"MasteryTracker: {fineDiningRecipes.Count} fine dining recipe(s). Thresholds by base stars: {string.Join(" / ", table)}, Shop Lv {RequiredShopLevel} (shop now Lv {level}). Queue: {pending.Count}.\n");
        sb.Append($"  Counting starts at Shop Lv {CountStartShopLevel} (now Lv {level}: {(CountingStarted ? "started" : "not yet")}).\n");
        foreach (RecipeData fd in fineDiningRecipes)
        {
            RecipeData baseRecipe = fd.baseRecipe;
            int queueIndex = pending.IndexOf(fd);
            sb.Append($"  {fd.recipeId} <- {baseRecipe.recipeId} (base {baseRecipe.Difficulty} star): mastery {GetMasteryCount(baseRecipe)}/{GetRequired(fd)} (served total {GetServed(baseRecipe)})");
            sb.Append($" | base known: {(IsKnown(baseRecipe) ? "yes" : "no")}");
            sb.Append($" | invented: {(IsKnown(fd) ? "yes" : "no")}");
            sb.Append(queueIndex >= 0 ? $" | queue #{queueIndex + 1}" : "");
            sb.Append('\n');
        }

        int others = 0;
        foreach (KeyValuePair<RecipeData, int> pair in servedCounts)
        {
            if (pair.Key != null && !fineDiningByBase.ContainsKey(pair.Key)) others++;
        }
        sb.Append($"  (+ {others} other recipe(s) with served counts)");
        Debug.Log(sb.ToString());
    }

    // คลิกขวาระหว่าง Play: บวกจำนวนให้สูตร Debug Recipe Id ทั้งสองตัวนับ ไม่สนเลเวลร้าน (เข้าคิวได้)
    [ContextMenu("Debug: Add Servings To Debug Recipe")]
    private void DebugAddServings()
    {
#if UNITY_EDITOR
        RecipeData recipe = DebugAssetLookup.FindRecipe(debugRecipeId, "MasteryTracker");
        if (recipe == null) return;
#else
        RecipeDatabase database = Book != null && Book.Database != null ? Book.Database : RecipeDatabase.Active;
        RecipeData recipe = database != null ? database.GetById(debugRecipeId != null ? debugRecipeId.Trim() : "") : null;
        if (recipe == null)
        {
            Debug.LogWarning($"MasteryTracker: Recipe '{debugRecipeId}' not found.", this);
            return;
        }
#endif
        AddServed(recipe, debugAmount, $"+{debugAmount} (debug)", true);
    }

    // คลิกขวาระหว่าง Play: ทุกเมนูต้นทางครบเกณฑ์ (เข้าคิวตามลำดับ database)
    [ContextMenu("Debug: Fill All Bases To Threshold")]
    private void DebugFillAll()
    {
        EnsureMap();
        foreach (RecipeData fd in fineDiningRecipes)
        {
            int missing = GetRequired(fd) - GetMasteryCount(fd.baseRecipe);
            if (missing > 0)
            {
                masteryCounts[fd.baseRecipe] = GetMasteryCount(fd.baseRecipe) + missing;
                servedCounts[fd.baseRecipe] = GetServed(fd.baseRecipe) + missing;
            }
            TryQueue(fd);
        }
        Debug.Log($"MasteryTracker: All base recipes filled to threshold. Queue: {pending.Count}.");
    }

    // คลิกขวาระหว่าง Play: ดูหน้าต่างค้นพบ (ตัวแรกในคิว หรือ Fine-dining ตัวแรก) ไม่เรียนสูตร
    [ContextMenu("Debug: Show Invention Popup (Preview)")]
    private void DebugPreviewPopup()
    {
        EnsureMap();
        RecipeData fd = pending.Count > 0 ? pending[0] : (fineDiningRecipes.Count > 0 ? fineDiningRecipes[0] : null);
        if (fd == null)
        {
            Debug.LogWarning("MasteryTracker: No fine dining recipe to preview.", this);
            return;
        }
        FineDiningInventionPopup.Show(fd, fd.baseRecipe, Mathf.Max(GetMasteryCount(fd.baseRecipe), GetRequired(fd)),
            () => Debug.Log("MasteryTracker: Preview closed (recipe not learned)."));
    }

    // คลิกขวาระหว่าง Play: ล้างจำนวนที่นับและคิว (สูตรที่รู้แล้วยังรู้อยู่)
    [ContextMenu("Debug: Clear Served Counts")]
    private void DebugClear()
    {
        servedCounts.Clear();
        masteryCounts.Clear();
        pending.Clear();
        Debug.Log("MasteryTracker: Served counts, mastery counts and queue cleared.");
    }
}
