using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// [2.5] เตาทำอาหาร (กด E) ใช้ได้ทุกเวลา วางกี่เตาก็ได้
// - ตอนเปิดร้าน: [22 ธ.ค. ผู้ใช้] แถบเลือกจานกลางล่างจอ หน้าตาและปุ่มแบบเดียวกับแถบเสิร์ฟ (ServeBarUI โหมด cooking สีเหล็กเตา + ป้ายไฟ Cook)
//   - จาน = เมนูวันนี้ที่ยังทำได้ เรียงตามลำดับช่องที่เลือกไว้ใน Today's Menu / วัตถุดิบของจานหมวด เรียง A → Z เริ่มที่ตัวแรก
//   - A/D (ลูกศรซ้ายขวา กดค้างได้ / scroll) = จาน / Shift + W/S = วัตถุดิบ (W/S เฉยๆ ก็ได้ เพราะไม่มีคุณภาพ) / E = ทำ / Esc = ปิด / ไม่วนรอบ
//   - เมาส์: คลิกจานข้างๆ = เลื่อนไป / คลิกจานตรงกลาง = ทำ
//   - เหลือเมนูเดียวและไม่มีวัตถุดิบให้เลือก = เริ่มทำเลย / แถบเปิด = ตัวละครหยุดเดิน
//   - ถือจานอยู่ = ทำใหม่ไม่ได้ (ต้องเสิร์ฟหรือกด Q เก็บก่อน) / เริ่มทำแล้วจำวัตถุดิบเป็นตัวล่าสุดของสูตร (RecipeBook)
// - นอกเวลาร้าน: เปิดหน้าต่างรายการสูตร (CookingMenuUI) ทำเสร็จเข้ากระเป๋า
// ต้องมี Collider2D บนวัตถุเดียวกัน (แบบทึบ ลูกค้าจะเดินอ้อม / ผู้เล่นกด E ได้ในระยะ)
// สร้าง prefab ได้จาก Tools > Second Serving > Build Cooking System (Assets/Prefabs/Stove.prefab)
public class Stove : MonoBehaviour, IInteractable
{
    // เตาที่เปิดแถบเลือกอยู่ (เปิดได้ทีละเตา)
    public static Stove OpenPicker { get; private set; }

    [Header("References")]
    [Tooltip("ข้อความเหนือเตา (TextMeshPro แบบ 3D)")]
    [SerializeField] private TMP_Text bubbleText;

    [Header("Picker")]
    [Tooltip("เดินห่างจากเตาเกินระยะนี้ (หน่วย) = ปิดแถบเลือก")]
    [Min(0.5f)] [SerializeField] private float closeDistance = 2f;

    [Tooltip("ปกติ scroll ขึ้น = เลื่อนไปทางซ้าย ติ๊กเพื่อกลับทิศ")]
    [SerializeField] private bool invertScroll = false;

    [Tooltip("[22 ธ.ค.] กด A / D ค้างนานเท่านี้ (วินาที) ถึงเริ่มเลื่อนจานต่อเอง")]
    [Min(0.05f)] [SerializeField] private float repeatDelay = 0.35f;

    [Tooltip("[22 ธ.ค.] ตอนกดค้าง เลื่อน 1 จานทุกๆ กี่วินาที")]
    [Min(0.02f)] [SerializeField] private float repeatInterval = 0.08f;

    [Header("Prompt")]
    [Tooltip("แสดงข้อความชวนกด E เมื่อผู้เล่นอยู่ใกล้ (เว้นว่าง = ไม่แสดง)")]
    [SerializeField] private string promptText = "[E] Cook";

    [Tooltip("ระยะที่แสดงข้อความชวนกด E")]
    [Min(0.5f)] [SerializeField] private float promptDistance = 1.6f;

    [Header("Text")]
    [Tooltip("ถือจานอยู่ ({0} = ชื่อจาน)")]
    [SerializeField] private string handsFullFormat = "Hands full! Serve {0} or press Q to stash it.";

    [Tooltip("ไม่มีอะไรให้ทำตอนเปิดร้าน")]
    [SerializeField] private string nothingToCookMessage = "Nothing to cook. Today's menu is cooked or sold out.";

    [Tooltip("นอกเวลาร้านแต่ไม่มีหน้าต่างรายการสูตรในฉาก")]
    [SerializeField] private string noWindowMessage = "No cooking window in the scene. Run Build Cooking System.";

    // จานที่ทำได้ตอนนี้ (ตามลำดับช่องเมนู) + วัตถุดิบของจานที่เลือกอยู่ (A → Z / จานไม่มีช่องหมวด = ว่าง)
    private readonly List<RecipeData> recipes = new List<RecipeData>();
    private readonly List<ItemData> choices = new List<ItemData>();
    private RecipeData selectedRecipe;
    private ItemData selectedChoice;
    private int heldDirection;
    private float repeatTimer;
    private Transform player;
    private bool pickerOpen;

    [Header("Keyboard (14 Dec)")]
    [Tooltip("[14 ธ.ค.] ระหว่างแถบเลือกเปิด ตัวละครหยุดเดิน (A/D ใช้เลื่อนตัวเลือกแทน)")]
    [SerializeField] private bool lockMovementWhileOpen = true;

    // [14 ธ.ค.] ตัวละครที่แถบนี้สั่งหยุดเดินไว้ / เฟรมที่เปิดแถบ (E ที่กดเปิดต้องไม่เลือกทันทีในเฟรมเดียวกัน)
    private PlayerController lockedController;
    private int openedFrame = -1;

    private void Awake()
    {
        if (GetComponent<Collider2D>() == null)
        {
            Debug.LogWarning($"Stove '{name}': Needs a Collider2D to be found by the player.", this);
        }
        if (bubbleText == null)
        {
            Debug.LogWarning($"Stove '{name}': Bubble Text is not assigned.", this);
        }
    }

    private void Start()
    {
        WorldTextPaper.Ensure(bubbleText); // [22 ธ.ค.] กระดาษใต้ข้อความ
        PlayerInteractor interactor = FindFirstObjectByType<PlayerInteractor>();
        if (interactor != null) player = interactor.transform;
        RefreshBubble();
    }

    private void OnDisable()
    {
        ClosePicker();
    }

    // ---------- IInteractable ----------

    public bool CanInteract(PlayerInteractor interactor)
    {
        return !CookingSession.IsBusy && !MenuSelectionUI.IsAnyOpen && !CookingMenuUI.IsAnyOpen;
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (interactor != null) player = interactor.transform;

        ShopManager shop = ShopManager.Instance;
        if (shop != null && shop.IsServing)
        {
            HandleShopInteract();
            return;
        }

        // นอกเวลาร้าน: หน้าต่างรายการสูตร
        if (CookingMenuUI.Instance != null)
        {
            CookingMenuUI.Instance.Open();
        }
        else
        {
            NotificationUI.Post(noWindowMessage);
        }
    }

    // ตอนเปิดร้าน: แถบเปิดอยู่ = เริ่มทำตัวที่เลือก / ไม่งั้นเปิดแถบ (มีตัวเดียว = เริ่มเลย)
    private void HandleShopInteract()
    {
        if (pickerOpen)
        {
            ConfirmPicker();
            return;
        }

        CarriedDish hand = CarriedDish.Instance;
        if (hand != null && hand.HasDish)
        {
            NotificationUI.Post(string.Format(handsFullFormat, hand.Item.itemName));
            return;
        }

        BuildRecipes();
        if (recipes.Count == 0)
        {
            NotificationUI.Post(nothingToCookMessage);
            return;
        }

        SelectRecipe(recipes[0]);

        // เหลือเมนูเดียวและไม่มีวัตถุดิบให้เลือก: เริ่มเลย
        if (recipes.Count == 1 && choices.Count <= 1)
        {
            StartCooking(selectedRecipe, selectedChoice);
            return;
        }

        OpenBar();
    }

    // ---------- แถบเลือกเมนู ----------

    private void OpenBar()
    {
        // ปิดแถบของเตาอื่น / แถบเลือกคุณภาพตอนเสิร์ฟ (ใช้ scroll เหมือนกัน)
        if (OpenPicker != null && OpenPicker != this) OpenPicker.ClosePicker();
        if (ServePicker.Instance != null && ServePicker.Instance.IsOpen) ServePicker.Instance.Close();

        pickerOpen = true;
        OpenPicker = this;
        openedFrame = Time.frameCount;

        // A / D ที่กดค้างมาจากการเดินเข้าเตา ไม่นับ จนกว่าจะปล่อยแล้วกดใหม่
        Keyboard keyboard = Keyboard.current;
        heldDirection = keyboard == null ? 0
            : (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? -1 : 0) + (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1 : 0);
        repeatTimer = float.MaxValue;

        // [14 ธ.ค.] หยุดเดินระหว่างเลือก (A/D ใช้เลื่อนตัวเลือก)
        if (lockMovementWhileOpen && lockedController == null && player != null)
        {
            PlayerController controller = player.GetComponent<PlayerController>();
            if (controller != null && controller.CanMove)
            {
                controller.SetCanMove(false);
                lockedController = controller;
            }
        }

        RefreshBubble();
        UpdateBar();
    }

    public void ClosePicker()
    {
        if (!pickerOpen)
        {
            return;
        }

        pickerOpen = false;
        if (OpenPicker == this) OpenPicker = null;
        ServeBarUI.HideCookIfShown();

        // [14 ธ.ค.] คืนการเดิน (ยกเว้นกำลังจบวัน) / เริ่มทำอาหารต่อ = CookingSession ล็อกการเดินเองอีกครั้ง
        if (lockedController != null)
        {
            bool dayEnding = DayEndManager.Instance != null && DayEndManager.Instance.IsDayEnding;
            if (!dayEnding)
            {
                lockedController.SetCanMove(true);
            }
            lockedController = null;
        }

        RefreshBubble();
    }

    // ปิดแถบของเตาที่เปิดอยู่ (Customer เรียกก่อนเปิดแถบเลือกคุณภาพ)
    public static void CloseAnyPicker()
    {
        if (OpenPicker != null) OpenPicker.ClosePicker();
    }

    private void ConfirmPicker()
    {
        RecipeData recipe = selectedRecipe;
        ItemData choice = selectedChoice;
        ClosePicker();
        StartCooking(recipe, choice);
    }

    private void StartCooking(RecipeData recipe, ItemData choice)
    {
        if (recipe == null)
        {
            return;
        }

        if (CookingSession.Instance == null)
        {
            Debug.LogWarning("Stove: No CookingSession in the scene. Run Tools > Second Serving > Build Cooking System.", this);
            return;
        }

        // แถบเลือกคุณภาพตอนเสิร์ฟเปิดค้างอยู่ (เช่น ลูกค้านั่งใกล้เตา) ปิดก่อนเริ่มทำ
        if (ServePicker.Instance != null && ServePicker.Instance.IsOpen) ServePicker.Instance.Close();

        // [v2] วัตถุดิบที่ผู้เล่นเลือกในแถบ (สูตรไม่มีช่องหมวด = null) เริ่มทำได้ = จำเป็นตัวล่าสุดของสูตร
        DailyMenu menu = DailyMenu.Instance;
        bool started = CookingSession.Instance.StartCooking(recipe, CookingSession.CookMode.InShop, choice);
        if (started && recipe.HasCategorySlot && menu != null && menu.RecipeBook != null && CookingSession.Instance.CurrentChoice != null)
        {
            menu.RecipeBook.SetLastChoice(recipe, CookingSession.Instance.CurrentChoice);
        }
    }

    // ---------- เลือก ----------

    // เมนูวันนี้ที่ยังทำได้ เรียงตามช่องในเมนู
    private void BuildRecipes()
    {
        recipes.Clear();
        DailyMenu menu = DailyMenu.Instance;
        if (menu == null || !menu.IsActive)
        {
            return;
        }

        foreach (DailyMenu.MenuEntry entry in menu.Entries)
        {
            if (!entry.IsEmpty && entry.Recipe.dishItem != null && menu.GetCookRoom(entry.Recipe) > 0)
            {
                recipes.Add(entry.Recipe);
            }
        }
    }

    // วัตถุดิบในหมวดที่มีพอทำ เรียงตามชื่อ A → Z (แบบเดียวกับแถบเสิร์ฟ)
    private void BuildChoices()
    {
        choices.Clear();
        DailyMenu menu = DailyMenu.Instance;
        if (selectedRecipe == null || !selectedRecipe.HasCategorySlot || menu == null || menu.Inventory == null)
        {
            return;
        }

        choices.AddRange(RecipeRequirements.GetCandidates(selectedRecipe, menu.Inventory));
        choices.Sort((a, b) =>
        {
            int byName = string.Compare(a.itemName, b.itemName, System.StringComparison.OrdinalIgnoreCase);
            return byName != 0 ? byName : string.CompareOrdinal(a.itemId, b.itemId);
        });
    }

    // เปลี่ยนจาน = เริ่มที่วัตถุดิบตัวแรก A → Z
    private void SelectRecipe(RecipeData recipe)
    {
        selectedRecipe = recipe;
        BuildChoices();
        selectedChoice = choices.Count > 0 ? choices[0] : null;
    }

    private void MoveRecipe(int direction)
    {
        int index = recipes.IndexOf(selectedRecipe);
        int next = Mathf.Clamp(index + direction, 0, recipes.Count - 1);
        if (next != index) SelectRecipe(recipes[next]);
    }

    private void MoveChoice(int direction)
    {
        if (choices.Count < 2) return;
        int index = choices.IndexOf(selectedChoice);
        selectedChoice = choices[Mathf.Clamp(index + direction, 0, choices.Count - 1)];
    }

    // กดครั้งแรก = เลื่อนทันที / กดค้างเกิน repeatDelay = เลื่อนทุก repeatInterval / ปล่อย = หยุด (เวลาจริง แบบเดียวกับแถบเสิร์ฟ)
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
            repeatTimer = Mathf.Max(repeatTimer + repeatInterval, 0f);
            return true;
        }
        return false;
    }

    // ส่งข้อมูลที่เลือกอยู่ให้แถบกลางล่างจอ (ทุกเฟรมที่เปิด ของและลูกค้าเปลี่ยนได้)
    private void UpdateBar()
    {
        DailyMenu menu = DailyMenu.Instance;
        if (menu == null || selectedRecipe == null)
        {
            return;
        }

        Inventory bag = menu.Inventory;
        int index = recipes.IndexOf(selectedRecipe);
        ServeBarUI.View view = new ServeBarUI.View();
        view.cooking = true;
        view.dish = selectedRecipe.dishItem;
        view.previousDish = index > 0 ? recipes[index - 1].dishItem : null;
        view.nextDish = index < recipes.Count - 1 ? recipes[index + 1].dishItem : null;
        view.dishName = selectedRecipe.recipeName;
        view.groupIndex = index;
        view.groupCount = recipes.Count;

        int choiceIndex = selectedChoice != null ? choices.IndexOf(selectedChoice) : -1;
        view.ingredient = selectedChoice;
        view.variantIndex = choiceIndex;
        view.variantCount = choices.Count;
        view.previousIngredient = choiceIndex > 0 ? choices[choiceIndex - 1] : null;
        view.nextIngredient = choiceIndex >= 0 && choiceIndex < choices.Count - 1 ? choices[choiceIndex + 1] : null;
        if (bag != null)
        {
            view.variantTotal = bag.GetCount(selectedChoice);
            view.previousVariantTotal = bag.GetCount(view.previousIngredient);
            view.nextVariantTotal = bag.GetCount(view.nextIngredient);
        }

        view.waitingCount = CountWaiting(selectedRecipe);
        view.leftToCook = menu.GetCookRoom(selectedRecipe);
        ServeBarUI.ShowView(view);
    }

    // ลูกค้าที่นั่งรอจานนี้อยู่
    private static int CountWaiting(RecipeData recipe)
    {
        CustomerManager manager = CustomerManager.Instance;
        if (manager == null || recipe == null)
        {
            return 0;
        }

        int count = 0;
        foreach (Customer customer in manager.Customers)
        {
            if (customer != null && customer.State == CustomerState.WaitingForFood && customer.Order == recipe)
            {
                count++;
            }
        }
        return count;
    }

    // ---------- อัปเดต ----------

    private void Update()
    {
        if (!pickerOpen)
        {
            UpdatePrompt();
            return;
        }

        ShopManager shop = ShopManager.Instance;
        bool farAway = player != null && Vector2.Distance(player.position, transform.position) > closeDistance;
        if (shop == null || !shop.IsServing || CookingSession.IsBusy || farAway)
        {
            ClosePicker();
            return;
        }

        // ตัวเลือกเปลี่ยนได้ระหว่างเปิด (ลูกค้ามา/ไป ทำครบแล้ว) จำตัวที่เลือกไว้
        BuildRecipes();
        if (recipes.Count == 0)
        {
            ClosePicker();
            return;
        }
        if (!recipes.Contains(selectedRecipe))
        {
            SelectRecipe(recipes[0]);
        }
        else
        {
            BuildChoices();
            if (!choices.Contains(selectedChoice)) selectedChoice = choices.Count > 0 ? choices[0] : null;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                ClosePicker();
                return;
            }

            // [14 ธ.ค. ผู้ใช้] E = ทำ (รับเองที่นี่ เพราะตอนหยุดเดิน ระบบปุ่ม E ของตัวละครไม่ทำงาน) / ไม่นับ E ที่กดเปิดแถบในเฟรมเดียวกัน
            if (keyboard.eKey.wasPressedThisFrame && Time.frameCount != openedFrame)
            {
                ConfirmPicker();
                return;
            }

            int horizontal = (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? -1 : 0)
                           + (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1 : 0);
            bool horizontalPressed = keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame
                                  || keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame;
            if (RepeatStep(horizontal, horizontalPressed)) MoveRecipe(horizontal);
            // ขึ้น = ตัวถัดไป (อยู่บนในวงล้อ) / ลง = ตัวก่อนหน้า / กด Shift หรือไม่ก็ได้
            else if (keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame) MoveChoice(1);
            else if (keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame) MoveChoice(-1);
        }

        Mouse mouse = Mouse.current;
        if (mouse != null)
        {
            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                int direction = scroll > 0f ? -1 : 1;
                MoveRecipe(invertScroll ? -direction : direction);
            }

            if (mouse.leftButton.wasPressedThisFrame)
            {
                int? clicked = ServeBarUI.FindClickedCookSlot(mouse.position.ReadValue());
                if (clicked == 0)
                {
                    ConfirmPicker();
                    return;
                }
                if (clicked.HasValue) MoveRecipe(clicked.Value);
            }
        }

        UpdateBar();
    }

    // ข้อความชวนกด E ตอนผู้เล่นอยู่ใกล้ (ไม่แสดงระหว่างทำอาหาร)
    private bool promptShown;

    private void UpdatePrompt()
    {
        bool show = !string.IsNullOrEmpty(promptText) && player != null && !CookingSession.IsBusy &&
                    PlayerInteractor.ShouldShowPrompt(this, player.position, transform.position, promptDistance) /* [17 ธ.ค.] ขึ้นเฉพาะตอนกด E ได้จริง */;
        if (show != promptShown)
        {
            promptShown = show;
            RefreshBubble();
        }
    }

    // ---------- ข้อความ ----------

    private void RefreshBubble()
    {
        if (bubbleText == null)
        {
            return;
        }

        // แถบเปิดอยู่ = ไม่มีข้อความเหนือเตา (ข้อมูลอยู่ในแถบกลางล่างจอ)
        bubbleText.text = !pickerOpen && promptShown ? promptText : "";
    }
}
