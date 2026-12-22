using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// [2.5] หน้าต่างทำอาหารนอกเวลาร้าน: เปิดเมื่อกด E ที่เตาตอนร้านไม่ได้เปิด
// - [22 ธ.ค. ผู้ใช้] แสดงทุกสูตรที่รู้: ทำได้อยู่บน / วัตถุดิบไม่พออยู่ล่าง สีจาง เลือกดูวัตถุดิบที่ขาดได้แต่กดทำไม่ได้
// - คลิกสูตรที่ทำได้ = ปิดหน้าต่างแล้วเริ่มมินิเกม (จานเข้ากระเป๋าพร้อมคุณภาพ)
// - Esc หรือปุ่ม Cancel = ปิด
// - [v2] สูตรที่มีช่องหมวด: เลือกวัตถุดิบในแถว / ค่าเริ่มต้น = ตัวที่ใช้ล่าสุด (RecipeBook) ถ้ายังพอ ไม่งั้นตัวแรก A → Z
//   กดทำแล้วจำตัวนั้นเป็น "ตัวล่าสุด" ของสูตร (เซฟด้วย) / เปลี่ยนเฉยๆ ไม่ปิดหน้าต่าง = จำไว้แค่ตอนหน้าต่างเปิดอยู่
// - [18 ธ.ค. ผู้ใช้] เล่นด้วยคีย์บอร์ดได้ (ไม่วนรอบ สุดแล้วหยุด):
//   W/S (หรือลูกศรขึ้นลง) = เลือกสูตร / A/D (หรือลูกศรซ้ายขวา) = เลือกวัตถุดิบของจานหมวด / E หรือ Space = ทำ
//   แถวที่เลือก = กรอบทอง / เมาส์ชี้แถวไหน = เลือกแถวนั้น (กด W/S ต่อจากแถวนั้น) / คลิกแถว = ทำ เหมือนเดิม
//   แถวคำใบ้ปุ่มใต้รายการ (ไม่บอก Space) / ซ่อนข้อความคำใบ้เดิมด้านบน แล้วยกรายการขึ้นแทน (ปรับตอนเล่น ไม่แก้ฉาก)
// - [19 ธ.ค. ผู้ใช้เลือกแบบ 4] หน้าต่างกว้างขึ้น (Window Width) รายการซ้าย + การ์ดสูตรขวา (CookingRecipeDetailPanel)
//   การ์ดเปลี่ยนทันทีตามแถวที่เลือก (W/S กดค้าง เมาส์) และวัตถุดิบที่เลือก (A/D)
// ระหว่างเปิดหน้าต่าง: เดินไม่ได้ เปิดกระเป๋าไม่ได้ ใช้ Hotbar ไม่ได้ / นาฬิกาเดินปกติ (ไม่หยุด)
// หมายเหตุ: วางสคริปต์นี้บนวัตถุที่เปิดอยู่ตลอด (ไม่ใช่ตัวหน้าต่างที่ถูกซ่อน)
// สร้างและผูกอัตโนมัติได้จาก Tools > Second Serving > Build Cooking System
public class CookingMenuUI : MonoBehaviour
{
    public static CookingMenuUI Instance { get; private set; }

    // มีหน้าต่างทำอาหารเปิดอยู่หรือไม่ (ระบบอื่นใช้เช็กเพื่อล็อกปุ่ม)
    public static bool IsAnyOpen => Instance != null && Instance.IsOpen;

    [Header("References")]
    [Tooltip("กระเป๋าของผู้เล่น")]
    [SerializeField] private Inventory inventory;

    [Tooltip("สมุดสูตรของผู้เล่น")]
    [SerializeField] private RecipeBook recipeBook;

    [Tooltip("ตัวควบคุมการเดินของผู้เล่น ใช้หยุดเดินตอนเปิดหน้าต่าง")]
    [SerializeField] private PlayerController playerController;

    [Header("Window")]
    [Tooltip("ตัวหน้าต่างที่จะซ่อน/แสดง")]
    [SerializeField] private GameObject windowRoot;

    [Tooltip("ที่วางรายการสูตร (Content ของ Scroll View)")]
    [SerializeField] private Transform listContainer;

    [Tooltip("แม่แบบรายการสูตร (ปิดไว้ จะถูกคัดลอกตามจำนวนสูตร)")]
    [SerializeField] private CookingRecipeItemUI itemTemplate;

    [Tooltip("ข้อความตอนยังไม่รู้สูตรอะไรเลย (เว้นว่างได้)")]
    [SerializeField] private TMP_Text emptyText;

    [SerializeField] private Button cancelButton;

    [Header("Text")]
    [SerializeField] private string noRecipesMessage = "You don't know any recipes yet.";

    [Header("Keyboard Hints (18 Dec)")]
    [Tooltip("ข้อความคำใบ้เดิมด้านบนหน้าต่าง (เว้นว่าง = หาลูกชื่อ HintText ใต้หน้าต่างเอง) จะถูกซ่อนตอนเริ่มเกม")]
    [SerializeField] private TMP_Text oldHintText;

    [Tooltip("ยกขอบบนของรายการขึ้นเท่านี้แทนที่ข้อความคำใบ้เดิม (px)")]
    [Min(0f)] [SerializeField] private float listTopRaise = 20f;

    [Tooltip("ความสูงแถวคำใบ้ปุ่มใต้รายการ (px)")]
    [Min(20f)] [SerializeField] private float hintRowHeight = 32f;

    [Tooltip("ระยะเว้นเหนือ/ใต้แถวคำใบ้ (px)")]
    [Min(0f)] [SerializeField] private float hintRowGap = 6f;

    [Tooltip("ระยะเว้นขอบบน/ล่างตอนเลื่อนรายการให้เห็นแถวที่เลือก (px)")]
    [Min(0f)] [SerializeField] private float scrollPadding = 6f;

    [Header("Key Repeat (19 Dec)")]
    [Tooltip("กดค้างนานเท่านี้ (วินาที) ถึงเริ่มเลื่อนต่อเอง")]
    [Min(0.05f)] [SerializeField] private float repeatDelay = 0.35f;

    [Tooltip("ตอนกดค้าง เลื่อน 1 ช่องทุกๆ กี่วินาที (0.08 = ประมาณ 12 ช่องต่อวินาที เร็วกว่ารัวปุ่มนิดหน่อย)")]
    [Min(0.02f)] [SerializeField] private float repeatInterval = 0.08f;

    [Header("Recipe Panel (19 Dec)")]
    [Tooltip("ความกว้างหน้าต่างตอนเล่น (px) เดิมในฉาก 720 / น้อยกว่าของเดิม = ไม่เปลี่ยน")]
    [Min(400f)] [SerializeField] private float windowWidth = 1040f;

    [Tooltip("ความกว้างการ์ดสูตรด้านขวา (px)")]
    [Min(200f)] [SerializeField] private float panelWidth = 380f;

    [Tooltip("ระยะห่างระหว่างรายการกับการ์ด (px)")]
    [Min(0f)] [SerializeField] private float panelGap = 14f;

    public bool IsOpen { get; private set; }

    private readonly List<CookingRecipeItemUI> items = new List<CookingRecipeItemUI>();
    private readonly List<RecipeData> buffer = new List<RecipeData>();
    private bool isDirty = true;

    // [v2] ตัวที่ผู้เล่นเลื่อนเลือกไว้ระหว่างหน้าต่างเปิดอยู่ (ล้างทุกครั้งที่เปิดใหม่)
    private readonly Dictionary<RecipeData, ItemData> pendingChoices = new Dictionary<RecipeData, ItemData>();

    // [18 ธ.ค.] แถวที่เลือกอยู่ (ลำดับในรายการที่แสดง) / -1 = ไม่มี
    private int selectedIndex = -1;
    private int openedFrame = -1;
    private ScrollRect scrollRect;
    private GameObject ingredientHintGroup;
    private bool layoutApplied;
    private CookingRecipeDetailPanel detailPanel;

    // [19 ธ.ค.] คีย์บอร์ดคุมกรอบอยู่ (กด W/S/A/D ล่าสุด และเมาส์ยังไม่ขยับ) → แถวที่เลื่อนมาอยู่ใต้เมาส์เองไม่นับว่าเมาส์ชี้
    private bool keyboardOwnsSelection;
    private Vector2 mouseAtKeyboardUse;

    // [19 ธ.ค.] สถานะกดค้าง: ทิศที่กดอยู่ (-1 / 0 / 1) + เวลาถึงการเลื่อนครั้งถัดไป
    private int heldVertical;
    private float verticalTimer;
    private int heldHorizontal;
    private float horizontalTimer;

    // [18 ธ.ค.] ขนาดปุ่มคำใบ้ (แบบเดียวกับแถบเสิร์ฟ)
    private const float KeySize = 28f;
    private const float WideKeyWidth = 46f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("CookingMenuUI: Duplicate instance found, destroying this one.");
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (inventory == null || recipeBook == null || playerController == null)
        {
            PlayerInteractor player = FindFirstObjectByType<PlayerInteractor>();
            if (player != null)
            {
                if (inventory == null) inventory = player.GetComponent<Inventory>();
                if (recipeBook == null) recipeBook = player.GetComponent<RecipeBook>();
                if (playerController == null) playerController = player.GetComponent<PlayerController>();
            }
        }

        if (inventory == null) Debug.LogWarning("CookingMenuUI: Inventory is not assigned.", this);
        if (recipeBook == null) Debug.LogWarning("CookingMenuUI: Recipe Book is not assigned.", this);
        if (windowRoot == null) Debug.LogWarning("CookingMenuUI: Window Root is not assigned.", this);
        if (windowRoot == gameObject) Debug.LogWarning("CookingMenuUI: Do not put this script on the Window Root itself. Put it on its parent.", this);
        if (itemTemplate == null) Debug.LogWarning("CookingMenuUI: Item Template is not assigned.", this);

        if (itemTemplate != null) itemTemplate.gameObject.SetActive(false);
        if (cancelButton != null) cancelButton.onClick.AddListener(Close);
        if (listContainer != null) scrollRect = listContainer.GetComponentInParent<ScrollRect>(true);

        // [19 ธ.ค. แก้] แถวคำใบ้สร้างตอนเปิดหน้าต่างครั้งแรก (ดู Open) ไม่ใช่ที่นี่:
        // หน้าต่างยังถูกซ่อนตอน Awake → ตัวหนังสือ TMP ที่สร้างใหม่ยังไม่พร้อม ตั้งขอบตัวหนังสือแล้ว error
        // และ error ใน Awake ทำให้ Update ไม่ทำงาน (ปุ่มคีย์บอร์ดทั้งหมดใช้ไม่ได้)
    }

    private void OnEnable()
    {
        if (inventory != null) inventory.OnChanged += MarkDirty;
        if (recipeBook != null) recipeBook.OnChanged += MarkDirty;
    }

    private void OnDisable()
    {
        if (inventory != null) inventory.OnChanged -= MarkDirty;
        if (recipeBook != null) recipeBook.OnChanged -= MarkDirty;
    }

    private void OnDestroy()
    {
        if (DayEndManager.Instance != null) DayEndManager.Instance.OnDayEndStarted -= HandleDayEndStarted;
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        SetWindowVisible(false);
        IsOpen = false;

        // สลบระหว่างเปิดหน้าต่าง (ถึง 03:00) = ปิดหน้าต่าง โดยไม่ปล่อยการเดิน (DayEndManager ล็อกผู้เล่นไว้)
        if (DayEndManager.Instance != null) DayEndManager.Instance.OnDayEndStarted += HandleDayEndStarted;
    }

    private void HandleDayEndStarted(DayEndReason reason)
    {
        if (!IsOpen)
        {
            return;
        }

        IsOpen = false;
        SetWindowVisible(false);
        Debug.Log("CookingMenuUI: Closed by day end.");
    }

    private void Update()
    {
        if (!IsOpen)
        {
            return;
        }

        // ร้านเปิดระหว่างนี้ไม่ได้อยู่แล้ว (เปิดร้านต้องกดที่เคาน์เตอร์) แต่กันไว้
        if (ShopManager.Instance != null && ShopManager.Instance.IsServing)
        {
            Close();
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            Close();
            return;
        }

        if (isDirty)
        {
            Refresh();
        }

        HandleKeyboard(keyboard);
        CheckMouseTakeover();
    }

    // [19 ธ.ค.] ใช้คีย์บอร์ดเลื่อน = คีย์บอร์ดคุมกรอบ (จำตำแหน่งเมาส์ตอนนั้น)
    private void MarkKeyboardUse()
    {
        keyboardOwnsSelection = true;
        mouseAtKeyboardUse = CurrentMousePosition();
    }

    // เมาส์ขยับจริงหลังใช้คีย์บอร์ด = เมาส์คุมกรอบคืน: เลือกแถวที่อยู่ใต้เมาส์ทันที (แม้ขยับอยู่ในแถวเดิม)
    private void CheckMouseTakeover()
    {
        if (!keyboardOwnsSelection || !MouseMovedSinceKeyboard())
        {
            return;
        }

        keyboardOwnsSelection = false;
        for (int i = 0; i < items.Count && i < buffer.Count; i++)
        {
            if (items[i].IsPointerInside)
            {
                if (i != selectedIndex)
                {
                    Select(i, false);
                }
                break;
            }
        }
    }

    private bool MouseMovedSinceKeyboard()
    {
        return (CurrentMousePosition() - mouseAtKeyboardUse).sqrMagnitude >= 1f;
    }

    private static Vector2 CurrentMousePosition()
    {
        Mouse mouse = Mouse.current;
        return mouse != null ? mouse.position.ReadValue() : Vector2.zero;
    }

    // [18 ธ.ค.] ปุ่มคีย์บอร์ด (ทุกแบบไม่วนรอบ)
    private void HandleKeyboard(Keyboard keyboard)
    {
        if (keyboard == null || buffer.Count == 0)
        {
            return;
        }

        // เลือกสูตร (กดค้าง = เลื่อนต่อเอง)
        int vertical = AxisHeld(keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed,
                                keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed);
        bool verticalPressed = keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame
                            || keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame;
        if (RepeatStep(vertical, verticalPressed, ref heldVertical, ref verticalTimer))
        {
            MarkKeyboardUse();
            Select(selectedIndex + vertical, true);
            return;
        }

        CookingRecipeItemUI selected = SelectedItem;
        if (selected == null)
        {
            return;
        }

        // เลือกวัตถุดิบ (เฉพาะจานหมวด / กดค้าง = เลื่อนต่อเอง)
        int horizontal = AxisHeld(keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed,
                                  keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed);
        bool horizontalPressed = keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame
                              || keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame;
        if (RepeatStep(horizontal, horizontalPressed, ref heldHorizontal, ref horizontalTimer))
        {
            MarkKeyboardUse();
            selected.StepChoice(horizontal);
            return;
        }

        // ทำ: E หรือ Space / กันเฟรมที่เพิ่งเปิดหน้าต่าง (E ที่กดเปิดที่เตาเป็นเฟรมเดียวกัน)
        if (Time.frameCount != openedFrame && (keyboard.eKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
        {
            if (!selected.TryCook())
            {
                Debug.Log($"CookingMenuUI: Can't cook {selected.Recipe?.recipeName} right now (not enough ingredients).");
            }
        }
    }

    // ทิศที่กดค้างอยู่: ลบ = -1 / บวก = 1 / ไม่กดหรือกดทั้งคู่ = 0
    private static int AxisHeld(bool negative, bool positive)
    {
        return (negative ? -1 : 0) + (positive ? 1 : 0);
    }

    // [19 ธ.ค.] กดครั้งแรก = เลื่อนทันที / กดค้างเกิน repeatDelay = เลื่อนทุก repeatInterval / ปล่อย = หยุด
    // ใช้เวลาจริง (unscaled) ไม่ขึ้นกับความเร็วเกม
    private bool RepeatStep(int direction, bool justPressed, ref int held, ref float timer)
    {
        if (direction == 0)
        {
            held = 0;
            return false;
        }

        if (justPressed || direction != held)
        {
            held = direction;
            timer = repeatDelay;
            return true;
        }

        timer -= Time.unscaledDeltaTime;
        if (timer <= 0f)
        {
            timer += repeatInterval;
            if (timer < 0f) timer = repeatInterval; // เฟรมกระตุกนาน ไม่ให้เลื่อนรัวชดเชย
            return true;
        }
        return false;
    }

    private void MarkDirty()
    {
        isDirty = true;
    }

    // ---------- เปิด / ปิด ----------

    public bool Open()
    {
        if (IsOpen)
        {
            return true;
        }

        if (windowRoot == null || CookingSession.IsBusy)
        {
            return false;
        }

        IsOpen = true;
        openedFrame = Time.frameCount;
        // [19 ธ.ค.] W/A/S/D ที่กดค้างมาจากการเดิน (เดินเข้าเตาแล้วกด E) ไม่นับ จนกว่าจะปล่อยแล้วกดใหม่
        Keyboard openKeyboard = Keyboard.current;
        heldVertical = openKeyboard == null ? 0 : AxisHeld(openKeyboard.wKey.isPressed || openKeyboard.upArrowKey.isPressed,
                                                           openKeyboard.sKey.isPressed || openKeyboard.downArrowKey.isPressed);
        heldHorizontal = openKeyboard == null ? 0 : AxisHeld(openKeyboard.aKey.isPressed || openKeyboard.leftArrowKey.isPressed,
                                                             openKeyboard.dKey.isPressed || openKeyboard.rightArrowKey.isPressed);
        verticalTimer = float.MaxValue;
        horizontalTimer = float.MaxValue;
        keyboardOwnsSelection = false;
        pendingChoices.Clear();
        selectedIndex = 0;
        SetWindowVisible(true);

        // [19 ธ.ค.] สร้างแถวคำใบ้ครั้งแรกตอนหน้าต่างแสดงแล้ว / พังก็ไม่ให้ลากปุ่มคีย์บอร์ดพังไปด้วย
        try
        {
            ApplyKeyboardLayout();
        }
        catch (System.Exception e)
        {
            Debug.LogException(e, this);
        }

        Refresh();

        // เปิดใหม่ = เริ่มที่สูตรแรก บนสุดของรายการ
        if (scrollRect != null)
        {
            scrollRect.StopMovement();
            scrollRect.verticalNormalizedPosition = 1f;
        }

        if (playerController != null)
        {
            playerController.SetCanMove(false);
        }

        Debug.Log("CookingMenuUI: Opened.");
        return true;
    }

    public void Close()
    {
        if (!IsOpen)
        {
            return;
        }

        IsOpen = false;
        SetWindowVisible(false);

        if (playerController != null)
        {
            playerController.SetCanMove(true);
        }

        Debug.Log("CookingMenuUI: Closed.");
    }

    private void SetWindowVisible(bool visible)
    {
        if (windowRoot != null)
        {
            windowRoot.SetActive(visible);
        }
    }

    // ---------- รายการ ----------

    // [22 ธ.ค.] จำนวนจานที่ทำได้ของแต่ละสูตร คิดครั้งเดียวต่อการวาดรายการ
    private readonly Dictionary<RecipeData, int> servings = new Dictionary<RecipeData, int>();

    private void Refresh()
    {
        isDirty = false;

        // จำสูตรที่เลือกอยู่ (ของในกระเป๋าเปลี่ยน รายการอาจเลื่อน)
        RecipeData selectedRecipe = selectedIndex >= 0 && selectedIndex < buffer.Count ? buffer[selectedIndex] : null;

        buffer.Clear();
        servings.Clear();
        if (recipeBook != null)
        {
            foreach (RecipeData recipe in recipeBook.KnownRecipes)
            {
                if (recipe != null && recipe.dishItem != null)
                {
                    buffer.Add(recipe);
                    servings[recipe] = RecipeDatabase.GetMaxServings(recipe, inventory);
                }
            }
        }

        // [22 ธ.ค.] ทำได้ก่อน แล้วเรียงตามประเภท แล้วตามชื่อ
        buffer.Sort((a, b) =>
        {
            int byReady = (servings[b] > 0).CompareTo(servings[a] > 0);
            if (byReady != 0) return byReady;
            int byCourse = a.course.CompareTo(b.course);
            return byCourse != 0 ? byCourse : string.Compare(a.recipeName, b.recipeName, System.StringComparison.Ordinal);
        });

        EnsureItemCount(buffer.Count);
        for (int i = 0; i < items.Count; i++)
        {
            bool used = i < buffer.Count;
            items[i].gameObject.SetActive(used);
            if (used)
            {
                RecipeData recipe = buffer[i];
                items[i].Show(recipe, servings[recipe], CountDishesInBag(recipe), inventory, ChoiceFor(recipe));
            }
        }

        if (emptyText != null)
        {
            emptyText.gameObject.SetActive(buffer.Count == 0);
            emptyText.text = noRecipesMessage;
        }

        // แถวที่เลือก: สูตรเดิมถ้ายังอยู่ ไม่งั้นลำดับเดิม (ไม่เกินตัวสุดท้าย)
        int keep = selectedRecipe != null ? buffer.IndexOf(selectedRecipe) : -1;
        if (keep < 0) keep = selectedIndex;
        selectedIndex = -1;
        Select(keep, false);
    }

    // [18 ธ.ค.] แถวที่เลือกอยู่ตอนนี้ (null = ไม่มีรายการ)
    private CookingRecipeItemUI SelectedItem =>
        selectedIndex >= 0 && selectedIndex < buffer.Count && selectedIndex < items.Count ? items[selectedIndex] : null;

    // [18 ธ.ค.] เลือกแถว (ไม่วนรอบ) / scroll = เลื่อนรายการให้เห็นแถวนั้น (ใช้กับคีย์บอร์ด ไม่ใช้กับเมาส์)
    private void Select(int index, bool scroll)
    {
        if (buffer.Count == 0)
        {
            selectedIndex = -1;
        }
        else
        {
            selectedIndex = Mathf.Clamp(index, 0, buffer.Count - 1);
        }

        for (int i = 0; i < items.Count; i++)
        {
            items[i].SetSelected(i == selectedIndex && i < buffer.Count);
        }

        CookingRecipeItemUI selected = SelectedItem;
        if (ingredientHintGroup != null)
        {
            bool show = selected != null && selected.HasChoice;
            if (ingredientHintGroup.activeSelf != show)
            {
                ingredientHintGroup.SetActive(show);
            }
        }

        if (scroll && selected != null)
        {
            ScrollIntoView((RectTransform)selected.transform);
        }

        UpdateDetailPanel();
    }

    // [19 ธ.ค.] การ์ดสูตรด้านขวา = สูตรของแถวที่เลือก (ไม่มีรายการ = ซ่อน)
    private void UpdateDetailPanel()
    {
        if (detailPanel == null)
        {
            return;
        }

        CookingRecipeItemUI selected = SelectedItem;
        if (selected == null || selected.Recipe == null)
        {
            detailPanel.Show(null, null, inventory, 0, 0);
            return;
        }

        RecipeData recipe = selected.Recipe;
        detailPanel.Show(recipe, selected.Choice, inventory, RecipeDatabase.GetMaxServings(recipe, inventory), CountDishesInBag(recipe));
    }

    // เมาส์เข้ามาในแถว = เลือกแถวนั้น (ไม่เลื่อนรายการ)
    private void HandleItemHovered(CookingRecipeItemUI item)
    {
        if (!IsOpen)
        {
            return;
        }

        // แถวเลื่อนมาอยู่ใต้เมาส์เองเพราะคีย์บอร์ดเลื่อนรายการ (เมาส์ไม่ได้ขยับ) = ไม่เปลี่ยนแถว
        if (keyboardOwnsSelection && !MouseMovedSinceKeyboard())
        {
            return;
        }
        keyboardOwnsSelection = false;

        int index = items.IndexOf(item);
        if (index >= 0 && index < buffer.Count && index != selectedIndex)
        {
            Select(index, false);
        }
    }

    // เลื่อนรายการให้แถวนี้อยู่ในกรอบที่มองเห็นทั้งแถว
    private void ScrollIntoView(RectTransform target)
    {
        if (scrollRect == null || scrollRect.content == null || target == null)
        {
            return;
        }

        RectTransform content = scrollRect.content;
        RectTransform viewport = scrollRect.viewport != null ? scrollRect.viewport : (RectTransform)scrollRect.transform;
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);

        Vector3[] corners = new Vector3[4];
        target.GetWorldCorners(corners); // 0 = ล่างซ้าย, 1 = บนซ้าย
        float top = viewport.InverseTransformPoint(corners[1]).y;
        float bottom = viewport.InverseTransformPoint(corners[0]).y;
        Rect view = viewport.rect;

        float delta = 0f;
        if (top > view.yMax - scrollPadding)
        {
            delta = (view.yMax - scrollPadding) - top;       // แถวอยู่สูงเกิน = เลื่อนรายการลง
        }
        else if (bottom < view.yMin + scrollPadding)
        {
            delta = (view.yMin + scrollPadding) - bottom;    // แถวอยู่ต่ำเกิน = เลื่อนรายการขึ้น
        }

        if (Mathf.Approximately(delta, 0f))
        {
            return;
        }

        scrollRect.StopMovement();
        Vector2 position = content.anchoredPosition;
        float maxY = Mathf.Max(0f, content.rect.height - view.height);
        position.y = Mathf.Clamp(position.y + delta, 0f, maxY);
        content.anchoredPosition = position;
    }

    // [v2] จานของสูตรนี้ที่ทำไว้แล้วในกระเป๋า (จานแม่ + จานแบบทุกตัว)
    private int CountDishesInBag(RecipeData recipe)
    {
        if (inventory == null)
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

    // [v2] วัตถุดิบที่จะเลือกไว้ในแถว: ตัวที่เลื่อนไว้ตอนนี้ → ตัวล่าสุดของสูตร → null (แถวเลือกตัวแรก A → Z เอง)
    private ItemData ChoiceFor(RecipeData recipe)
    {
        if (recipe == null || !recipe.HasCategorySlot || inventory == null)
        {
            return null;
        }

        if (pendingChoices.TryGetValue(recipe, out ItemData pending) && RecipeRequirements.HasAll(recipe, inventory, pending))
        {
            return pending;
        }

        ItemData last = recipeBook != null ? recipeBook.GetLastChoice(recipe) : null;
        if (last != null && RecipeRequirements.HasAll(recipe, inventory, last))
        {
            return last;
        }
        return null;
    }

    private void HandleChoiceChanged(RecipeData recipe, ItemData choice)
    {
        if (recipe != null && choice != null)
        {
            pendingChoices[recipe] = choice;
        }

        // เปลี่ยนวัตถุดิบ (A/D หรือคลิกสามเหลี่ยม) = การ์ดเปลี่ยนตาม
        UpdateDetailPanel();
    }

    private void EnsureItemCount(int count)
    {
        if (itemTemplate == null || listContainer == null)
        {
            return;
        }

        while (items.Count < count)
        {
            CookingRecipeItemUI item = Instantiate(itemTemplate, listContainer);
            item.name = $"CookItem_{items.Count + 1}";
            item.gameObject.SetActive(true);
            item.OnCookClicked += HandleItemClicked;
            item.OnChoiceChanged += HandleChoiceChanged;
            item.OnHovered += HandleItemHovered;
            items.Add(item);
        }
    }

    // คลิกสูตร: ปิดหน้าต่าง (ปล่อยการเดิน) แล้วเริ่มมินิเกม (CookingSession ล็อกการเดินเอง)
    // [v2] choice = วัตถุดิบที่เลือกในแถว (สูตรไม่มีช่องหมวด = null) เริ่มทำได้ = จำเป็นตัวล่าสุดของสูตร
    private void HandleItemClicked(RecipeData recipe, ItemData choice)
    {
        if (recipe == null)
        {
            return;
        }

        Close();

        if (CookingSession.Instance == null)
        {
            Debug.LogWarning("CookingMenuUI: No CookingSession in the scene. Run Tools > Second Serving > Build Cooking System.", this);
            return;
        }

        bool started = CookingSession.Instance.StartCooking(recipe, CookingSession.CookMode.Free, choice);
        if (started && recipeBook != null && recipe.HasCategorySlot && CookingSession.Instance.CurrentChoice != null)
        {
            recipeBook.SetLastChoice(recipe, CookingSession.Instance.CurrentChoice);
        }
    }

    // ---------- [18 ธ.ค.] แถวคำใบ้ปุ่ม (สร้างตอนเล่น ไม่แก้ฉาก) ----------

    // ซ่อนคำใบ้เดิมด้านบน + ยกรายการขึ้น / ย่อขอบล่างของรายการ แล้ววางแถวคำใบ้ปุ่มแทนที่ / [19 ธ.ค.] + การ์ดสูตรด้านขวา
    private void ApplyKeyboardLayout()
    {
        if (layoutApplied || windowRoot == null)
        {
            return;
        }
        layoutApplied = true;

        if (oldHintText == null)
        {
            Transform found = windowRoot.transform.Find("HintText");
            if (found != null) oldHintText = found.GetComponent<TMP_Text>();
        }
        if (oldHintText != null)
        {
            oldHintText.gameObject.SetActive(false);
        }

        RectTransform listRt = scrollRect != null ? (RectTransform)scrollRect.transform : null;
        float hintBottom = 84f; // ค่าเผื่อถ้าหา Scroll View ไม่เจอ (เหนือปุ่ม Cancel)
        if (listRt != null)
        {
            // แถวคำใบ้วางที่ขอบล่างเดิมของรายการ แล้วดันขอบล่างของรายการขึ้นเท่าความสูงแถว
            hintBottom = listRt.offsetMin.y - hintRowGap;
            listRt.offsetMin = new Vector2(listRt.offsetMin.x, listRt.offsetMin.y + hintRowHeight);
            if (oldHintText != null)
            {
                listRt.offsetMax = new Vector2(listRt.offsetMax.x, listRt.offsetMax.y + listTopRaise);
            }
        }
        else
        {
            Debug.LogWarning("CookingMenuUI: Scroll View not found. Key hints placed at a default height.", this);
        }

        BuildHintRow(hintBottom);
        BuildDetailPanel(listRt);
    }

    // [19 ธ.ค.] ขยายหน้าต่าง แล้วแบ่งที่: รายการซ้าย / การ์ดสูตรขวา (ความสูงเท่ารายการ)
    private void BuildDetailPanel(RectTransform listRt)
    {
        if (listRt == null)
        {
            Debug.LogWarning("CookingMenuUI: Scroll View not found. Recipe panel not created.", this);
            return;
        }

        RectTransform windowRt = windowRoot.transform as RectTransform;
        if (windowRt != null && windowRt.sizeDelta.x < windowWidth)
        {
            windowRt.sizeDelta = new Vector2(windowWidth, windowRt.sizeDelta.y);
        }

        float right = listRt.offsetMax.x; // ขอบขวาเดิมของรายการ (−24 = เว้นจากขอบหน้าต่าง)

        GameObject go = new GameObject("RecipeDetailPanel", typeof(RectTransform));
        go.layer = windowRoot.layer;
        go.transform.SetParent(windowRoot.transform, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(1f, 0f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 0.5f);
        rt.offsetMin = new Vector2(right - panelWidth, listRt.offsetMin.y);
        rt.offsetMax = new Vector2(right, listRt.offsetMax.y);

        // รายการหดทางขวาให้การ์ด
        listRt.offsetMax = new Vector2(right - panelWidth - panelGap, listRt.offsetMax.y);

        detailPanel = go.AddComponent<CookingRecipeDetailPanel>();
        detailPanel.Build();
    }

    // bottom = ขอบล่างของแถวคำใบ้ (นับจากขอบล่างหน้าต่าง)
    // แถวคำใบ้: [W]/[S] Recipe · [A]/[D] Ingredient (เฉพาะจานหมวด) · [E] Cook · [Esc] Close
    private void BuildHintRow(float bottom)
    {
        GameObject row = new GameObject("KeyHints", typeof(RectTransform));
        row.layer = windowRoot.layer;
        row.transform.SetParent(windowRoot.transform, false);
        RectTransform rt = (RectTransform)row.transform;
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.offsetMin = new Vector2(24f, bottom);
        rt.offsetMax = new Vector2(-24f, bottom + hintRowHeight);

        HorizontalLayoutGroup h = row.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 22f;
        h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = false;

        MakeHintGroup(row.transform, "Recipe", "W", "S");
        ingredientHintGroup = MakeHintGroup(row.transform, "Ingredient", "A", "D");
        MakeHintGroup(row.transform, "Cook", "E");
        MakeHintGroup(row.transform, "Close", "Esc");
        ingredientHintGroup.SetActive(false);
    }

    // กลุ่มคำใบ้ 1 กลุ่ม: [ปุ่ม] / [ปุ่ม] คำอธิบาย
    private GameObject MakeHintGroup(Transform parent, string label, params string[] keys)
    {
        GameObject group = MakeLayoutRow(parent, $"Hint_{label}", 4f);
        for (int i = 0; i < keys.Length; i++)
        {
            if (i > 0)
            {
                AddTextOutline(MakeText(group.transform, "/", 18f, CozyTheme.RibbonText, TextAlignmentOptions.Center));
            }
            MakeKeyCap(group.transform, keys[i], keys[i].Length > 1 ? WideKeyWidth : KeySize);
        }

        TMP_Text text = MakeText(group.transform, label, 17f, CozyTheme.RibbonText, TextAlignmentOptions.MidlineLeft);
        AddTextOutline(text);
        return group;
    }

    // ปุ่มคีย์บอร์ด: การ์ดครีม + กรอบน้ำตาล + ตัวอักษร (แบบเดียวกับแถบเสิร์ฟ)
    private void MakeKeyCap(Transform parent, string key, float width)
    {
        GameObject go = new GameObject($"Key_{key}", typeof(RectTransform));
        go.layer = windowRoot.layer;
        go.transform.SetParent(parent, false);
        Image img = go.AddComponent<Image>();
        img.raycastTarget = false;
        CozyTheme.ApplySliced(img, CozyTheme.SlotSprite, CozyTheme.Paper);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.minWidth = le.preferredWidth = width;
        le.minHeight = le.preferredHeight = KeySize;

        GameObject frameGo = new GameObject("Frame", typeof(RectTransform));
        frameGo.layer = windowRoot.layer;
        frameGo.transform.SetParent(go.transform, false);
        frameGo.AddComponent<LayoutElement>().ignoreLayout = true;
        RectTransform frt = (RectTransform)frameGo.transform;
        frt.anchorMin = Vector2.zero;
        frt.anchorMax = Vector2.one;
        frt.offsetMin = Vector2.zero;
        frt.offsetMax = Vector2.zero;
        Image frame = frameGo.AddComponent<Image>();
        frame.raycastTarget = false;
        CozyTheme.ApplySliced(frame, CozyTheme.FrameSprite, CozyTheme.Outline);

        TMP_Text text = MakeText(go.transform, key, key.Length > 1 ? 13f : 16f, CozyTheme.Text, TextAlignmentOptions.Center);
        text.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        RectTransform trt = text.rectTransform;
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;
    }

    private GameObject MakeLayoutRow(Transform parent, string objectName, float spacing)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform));
        go.layer = windowRoot.layer;
        go.transform.SetParent(parent, false);
        HorizontalLayoutGroup h = go.AddComponent<HorizontalLayoutGroup>();
        h.spacing = spacing;
        h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = false;
        return go;
    }

    private TMP_Text MakeText(Transform parent, string text, float size, Color color, TextAlignmentOptions align)
    {
        GameObject go = new GameObject("Text", typeof(RectTransform));
        go.layer = windowRoot.layer;
        go.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        TMP_FontAsset font = CozyTheme.Font;
        if (font != null)
        {
            tmp.font = font;
            tmp.fontSharedMaterial = font.material; // ให้มีวัสดุก่อนตั้งขอบตัวหนังสือ
        }
        tmp.fontSize = size;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = color;
        tmp.alignment = align;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.richText = false;
        tmp.raycastTarget = false;
        tmp.text = text;
        return tmp;
    }

    // ขอบน้ำตาลเข้มรอบตัวหนังสือครีม (อ่านออกบนแผ่นไม้)
    private static void AddTextOutline(TMP_Text text)
    {
        if (text == null) return;
        text.outlineWidth = 0.25f;
        text.outlineColor = CozyTheme.Outline;
    }
}
