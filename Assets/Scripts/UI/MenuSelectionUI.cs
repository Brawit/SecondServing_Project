using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// หน้าต่างเลือกเมนูประจำวัน: เปิดเมื่อกด E ที่เคาน์เตอร์ช่วงเปิดร้านได้ (17:00–19:00)
// - ฝั่งซ้าย: ช่องเมนู (− / + ตั้งจำนวนจาน, กด Shift ค้าง = ทีละ 5, ✕ เอาออก)
// - ฝั่งขวา: สูตรที่รู้ คลิกเพื่อใส่ลงช่องว่าง
// - ปุ่ม Open Shop กดได้เมื่อมีอย่างน้อย 1 จาน / Esc หรือ Cancel = ปิดโดยยังไม่เปิดร้าน
// - [19 ธ.ค. ผู้ใช้] ต้องมี Main / Dessert / Drink ครบ: แถว "Needs:" ใต้รายการ (ป้ายเขียว = มีแล้ว / ขอบแดง = ยังขาด)
//   ปุ่มเปิดร้านกดไม่ได้ + ข้อความบอกสิ่งที่ขาด (Add a dessert) / หัวรายการช่อง "Menu 3/4" / รายการช่องเลื่อนด้วยลูกล้อได้ (5–7 ช่อง)
//   ทั้งหมดสร้างด้วยโค้ดตอนเปิดหน้าต่างครั้งแรก (ไม่แก้ฉาก) / แถวมีป้ายประเภทสี + ป้ายทอง Popular (MenuRowDecor)
// - [2.4b] บรรทัดเมนูนิยมวันนี้ใต้หัวข้อ (สูตรที่ยังไม่รู้แสดงเป็นคำใบ้) และเมนูนิยมในรายการสูตรขึ้นก่อน
// ระหว่างเปิดหน้าต่าง: นาฬิกาหยุด เดินไม่ได้ เปิดกระเป๋าไม่ได้ ใช้ Hotbar ไม่ได้
// หมายเหตุ: วางสคริปต์นี้บนวัตถุที่เปิดอยู่ตลอด (ไม่ใช่ตัวหน้าต่างที่ถูกซ่อน)
// สร้างและผูกอัตโนมัติได้จากเมนู Tools > Second Serving > Build Daily Menu Window
public class MenuSelectionUI : MonoBehaviour
{
    public static MenuSelectionUI Instance { get; private set; }

    // มีหน้าต่างเลือกเมนูเปิดอยู่หรือไม่ (ระบบอื่นใช้เช็กเพื่อล็อกปุ่ม)
    public static bool IsAnyOpen => Instance != null && Instance.IsOpen;

    [Header("References")]
    [Tooltip("เมนูประจำวัน (คอมโพเนนต์ DailyMenu)")]
    [SerializeField] private DailyMenu dailyMenu;

    [Tooltip("ตัวควบคุมการเดินของผู้เล่น ใช้หยุดเดินตอนเปิดหน้าต่าง")]
    [SerializeField] private PlayerController playerController;

    [Header("Window")]
    [Tooltip("ตัวหน้าต่างที่จะซ่อน/แสดง")]
    [SerializeField] private GameObject windowRoot;

    [Tooltip("ที่วางแถวช่องเมนู (มี Vertical Layout Group)")]
    [SerializeField] private Transform slotContainer;

    [Tooltip("แม่แบบแถวช่องเมนู (ปิดไว้ จะถูกคัดลอกตามจำนวนช่อง)")]
    [SerializeField] private MenuSlotRowUI slotRowTemplate;

    [Tooltip("ที่วางรายการสูตร (Content ของ Scroll View)")]
    [SerializeField] private Transform recipeContainer;

    [Tooltip("แม่แบบรายการสูตร (ปิดไว้ จะถูกคัดลอกตามจำนวนสูตรที่รู้)")]
    [SerializeField] private MenuRecipeItemUI recipeItemTemplate;

    [Tooltip("ข้อความรวมจำนวนจาน (เว้นว่างได้)")]
    [SerializeField] private TMP_Text totalText;

    [Tooltip("[2.4b] ข้อความเมนูนิยมวันนี้ (เว้นว่างได้)")]
    [SerializeField] private TMP_Text popularText;

    [Tooltip("[2.4b] ข้อความนำหน้าเมนูนิยม")]
    [SerializeField] private string popularLabel = "Popular today:";

    [SerializeField] private Button openShopButton;
    [SerializeField] private Button cancelButton;

    [Header("Settings")]
    [Tooltip("กด Shift ค้างแล้วกด − / + จะเปลี่ยนทีละเท่านี้")]
    [Min(1)] [SerializeField] private int shiftStep = 5;

    [Tooltip("หยุดนาฬิการะหว่างเปิดหน้าต่าง")]
    [SerializeField] private bool pauseClockWhileOpen = true;

    [Header("Course Rule (19 Dec)")]
    [SerializeField] private string needsLabel = "Needs:";

    [Tooltip("ข้อความปุ่มเปิดร้านตอนขาด 1 ประเภท ({0} = เช่น \"a dessert\")")]
    [SerializeField] private string addOneFormat = "Add {0}";

    [Tooltip("ข้อความปุ่มเปิดร้านตอนขาดหลายประเภท ({0} = จำนวนประเภทที่ขาด)")]
    [SerializeField] private string addManyFormat = "Add {0} more types";

    [Tooltip("ข้อความปุ่มเปิดร้านตอนยังไม่มีจานเลย")]
    [SerializeField] private string addDishesLabel = "Add dishes";

    [Tooltip("หัวรายการช่องเมนู ({0} = ช่องที่ใช้, {1} = ช่องทั้งหมด)")]
    [SerializeField] private string slotHeaderFormat = "Menu {0}/{1}";

    [Tooltip("ความสูงแถว Needs (px)")]
    [Min(20f)] [SerializeField] private float needsRowHeight = 30f;

    public bool IsOpen { get; private set; }

    private readonly List<MenuSlotRowUI> rows = new List<MenuSlotRowUI>();
    private readonly List<MenuRecipeItemUI> recipeItems = new List<MenuRecipeItemUI>();
    private readonly List<RecipeData> recipeBuffer = new List<RecipeData>();

    private bool isDirty = true;
    private bool pausedClockByThis;

    // [19 ธ.ค.] ส่วนที่สร้างด้วยโค้ด
    private class NeedPill
    {
        public Image background;
        public Image frame;
        public Image icon;
        public TMP_Text label;
    }

    private bool layoutBuilt;
    private readonly Dictionary<DishCourse, NeedPill> needPills = new Dictionary<DishCourse, NeedPill>();
    private readonly List<DishCourse> missingCourses = new List<DishCourse>();
    private TMP_Text openButtonLabel;
    private string openButtonText;
    private TMP_Text slotHeaderText;
    private static Sprite checkSprite;
    private static Sprite crossSprite;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("MenuSelectionUI: Duplicate instance found, destroying this one.");
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (dailyMenu == null) dailyMenu = FindFirstObjectByType<DailyMenu>(FindObjectsInactive.Include);
        if (dailyMenu == null) Debug.LogWarning("MenuSelectionUI: Daily Menu is not assigned.", this);
        if (playerController == null) Debug.LogWarning("MenuSelectionUI: Player Controller is not assigned.", this);
        if (windowRoot == null) Debug.LogWarning("MenuSelectionUI: Window Root is not assigned.", this);
        if (windowRoot == gameObject) Debug.LogWarning("MenuSelectionUI: Do not put this script on the Window Root itself. Put it on its parent.", this);
        if (slotRowTemplate == null) Debug.LogWarning("MenuSelectionUI: Slot Row Template is not assigned.", this);
        if (recipeItemTemplate == null) Debug.LogWarning("MenuSelectionUI: Recipe Item Template is not assigned.", this);

        // แม่แบบไม่ใช่แถวจริง ซ่อนไว้
        if (slotRowTemplate != null) slotRowTemplate.gameObject.SetActive(false);
        if (recipeItemTemplate != null) recipeItemTemplate.gameObject.SetActive(false);

        if (openShopButton != null) openShopButton.onClick.AddListener(ConfirmAndOpenShop);
        if (cancelButton != null) cancelButton.onClick.AddListener(Close);
    }

    private void OnEnable()
    {
        if (dailyMenu != null)
        {
            dailyMenu.OnMenuChanged += MarkDirty;
            if (dailyMenu.Inventory != null) dailyMenu.Inventory.OnChanged += MarkDirty;
        }
    }

    private void OnDisable()
    {
        if (dailyMenu != null)
        {
            dailyMenu.OnMenuChanged -= MarkDirty;
            if (dailyMenu.Inventory != null) dailyMenu.Inventory.OnChanged -= MarkDirty;
        }
    }

    private void OnDestroy()
    {
        if (PopularDishes.Instance != null)
        {
            PopularDishes.Instance.OnPopularChanged -= MarkDirty;
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Start()
    {
        SetWindowVisible(false);
        IsOpen = false;

        if (PopularDishes.Instance != null)
        {
            PopularDishes.Instance.OnPopularChanged += MarkDirty;
        }
    }

    private void Update()
    {
        if (!IsOpen)
        {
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
    }

    // ---------- เปิด / ปิด ----------

    // เปิดหน้าต่าง คืนค่า false ถ้าเปิดไม่ได้ (ShopCounter เรียก)
    public bool Open()
    {
        if (IsOpen)
        {
            return true;
        }

        if (dailyMenu == null || windowRoot == null)
        {
            return false;
        }

        if (dailyMenu.IsActive)
        {
            return false;
        }

        // ตรวจเมนูเมื่อวานกับของในกระเป๋าตอนนี้ (ลดจำนวนที่เกิน ล้างสูตรที่ไม่รู้)
        dailyMenu.Revalidate();

        IsOpen = true;
        SetWindowVisible(true);

        // [19 ธ.ค.] สร้างส่วนใหม่ตอนหน้าต่างแสดงแล้ว (ตัวหนังสือ TMP ต้องอยู่บนวัตถุที่เปิดอยู่) / พังก็ไม่ให้หน้าต่างใช้ไม่ได้
        try
        {
            BuildRuntimeLayout();
        }
        catch (System.Exception e)
        {
            Debug.LogException(e, this);
        }

        Refresh();

        if (pauseClockWhileOpen && GameClock.Instance != null && !GameClock.Instance.IsPaused)
        {
            GameClock.Instance.Pause();
            pausedClockByThis = true;
        }

        if (playerController != null)
        {
            playerController.SetCanMove(false);
        }

        Debug.Log("MenuSelectionUI: Opened.");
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

        if (pausedClockByThis && GameClock.Instance != null)
        {
            GameClock.Instance.Resume();
        }
        pausedClockByThis = false;

        if (playerController != null)
        {
            playerController.SetCanMove(true);
        }

        Debug.Log("MenuSelectionUI: Closed.");
    }

    // ปุ่ม Open Shop: ปิดหน้าต่างก่อน (ให้นาฬิกาเดินต่อ) แล้วค่อยเปิดร้าน
    // ต้องปิดก่อน เพราะร้านจะหยุดนาฬิกาเอง ถ้าหน้าต่างยังหยุดค้างไว้ ร้านจะไม่ได้เป็นคนหยุด และปล่อยนาฬิกาไม่ได้ตอนปิดร้าน
    private void ConfirmAndOpenShop()
    {
        if (dailyMenu == null)
        {
            return;
        }

        dailyMenu.GetMissingCourses(missingCourses);
        if (dailyMenu.TotalPlanned <= 0 || missingCourses.Count > 0)
        {
            // ปุ่มควรกดไม่ได้อยู่แล้ว แต่กันไว้ (DailyMenu แจ้งเตือนสิ่งที่ขาดเอง ไม่ปิดหน้าต่าง)
            dailyMenu.TryConfirmAndOpenShop();
            return;
        }

        Close();
        dailyMenu.TryConfirmAndOpenShop();
    }

    private void SetWindowVisible(bool visible)
    {
        if (windowRoot != null)
        {
            windowRoot.SetActive(visible);
        }
    }

    // ---------- การวาด ----------

    private void MarkDirty()
    {
        isDirty = true;
    }

    public void Refresh()
    {
        isDirty = false;

        if (!IsOpen || dailyMenu == null)
        {
            isDirty = true;
            return;
        }

        DrawSlots();
        DrawRecipes();
        DrawPopular();

        int total = dailyMenu.TotalPlanned;
        if (totalText != null)
        {
            totalText.text = $"Total: {total} serving{(total == 1 ? "" : "s")}";
        }

        // [19 ธ.ค.] ประเภทที่ขาด → ป้าย Needs + ปุ่มเปิดร้าน
        dailyMenu.GetMissingCourses(missingCourses);
        bool ready = total > 0 && missingCourses.Count == 0;
        UpdateNeedPills();
        UpdateSlotHeader();

        if (openShopButton != null)
        {
            openShopButton.interactable = ready;
        }

        if (openButtonLabel != null)
        {
            if (total <= 0) openButtonLabel.text = addDishesLabel;
            else if (missingCourses.Count == 1) openButtonLabel.text = string.Format(addOneFormat, DailyMenu.CourseNoun(missingCourses[0]));
            else if (missingCourses.Count > 1) openButtonLabel.text = string.Format(addManyFormat, missingCourses.Count);
            else openButtonLabel.text = openButtonText;
        }
    }

    // ---------- [19 ธ.ค.] ส่วนที่สร้างด้วยโค้ด ----------

    private void UpdateNeedPills()
    {
        bool rule = dailyMenu.RequireEveryCourse;
        foreach (KeyValuePair<DishCourse, NeedPill> pair in needPills)
        {
            NeedPill pill = pair.Value;
            if (pill.background.transform.parent != null)
            {
                pill.background.transform.parent.gameObject.SetActive(rule);
            }

            bool has = dailyMenu.HasCourse(pair.Key);
            pill.background.color = has ? MenuRowDecor.DrinkColor : CozyTheme.Paper;
            pill.frame.enabled = !has;
            pill.icon.sprite = has ? checkSprite : crossSprite;
            pill.icon.color = has ? CozyTheme.RibbonText : CozyTheme.LossText;
            pill.label.color = has ? CozyTheme.RibbonText : CozyTheme.LossText;
        }
    }

    private void UpdateSlotHeader()
    {
        if (slotHeaderText == null)
        {
            return;
        }

        int used = 0;
        for (int i = 0; i < dailyMenu.SlotCount; i++)
        {
            DailyMenu.MenuEntry entry = dailyMenu.GetEntry(i);
            if (entry != null && !entry.IsEmpty) used++;
        }
        slotHeaderText.text = string.Format(slotHeaderFormat, used, dailyMenu.SlotCount);
    }

    // ครั้งแรกที่เปิดหน้าต่าง: รายการช่องเลื่อนได้ / หัวรายการช่อง / แถว Needs / จำข้อความปุ่มเปิดร้าน
    private void BuildRuntimeLayout()
    {
        if (layoutBuilt || windowRoot == null)
        {
            return;
        }
        layoutBuilt = true;

        if (checkSprite == null) checkSprite = MakeIconSprite(CheckPattern);
        if (crossSprite == null) crossSprite = MakeIconSprite(CrossPattern);

        if (openShopButton != null)
        {
            openButtonLabel = openShopButton.GetComponentInChildren<TMP_Text>(true);
            openButtonText = openButtonLabel != null ? openButtonLabel.text : "Open Shop";
        }

        RectTransform slotsRt = slotContainer as RectTransform;
        RectTransform recipeScroll = windowRoot.transform.Find("RecipeScrollView") as RectTransform;
        float listBottom = slotsRt != null ? slotsRt.offsetMin.y : 120f;
        float shift = needsRowHeight + 4f;

        // หัวรายการช่อง (คัดลอกหัวรายการสูตร "RecipeLabel" ให้หน้าตาเหมือนกัน)
        Transform recipeLabel = windowRoot.transform.Find("RecipeLabel");
        if (recipeLabel != null && slotsRt != null)
        {
            GameObject header = Instantiate(recipeLabel.gameObject, windowRoot.transform);
            header.name = "SlotHeader";
            RectTransform hrt = (RectTransform)header.transform;
            hrt.anchoredPosition = new Vector2(slotsRt.anchoredPosition.x, ((RectTransform)recipeLabel).anchoredPosition.y);
            hrt.sizeDelta = new Vector2(slotsRt.sizeDelta.x, hrt.sizeDelta.y);
            slotHeaderText = header.GetComponentInChildren<TMP_Text>(true);
        }

        // รายการช่อง → เลื่อนได้ (ห่อด้วย ScrollRect ขนาดเท่าเดิม แล้วยกขอบล่างให้แถว Needs)
        if (slotsRt != null)
        {
            WrapSlotsInScroll(slotsRt, shift);
        }

        if (recipeScroll != null)
        {
            recipeScroll.offsetMin = new Vector2(recipeScroll.offsetMin.x, recipeScroll.offsetMin.y + shift);
        }

        BuildNeedsRow(listBottom);
    }

    private void WrapSlotsInScroll(RectTransform slotsRt, float bottomShift)
    {
        GameObject scrollGo = new GameObject("SlotScroll", typeof(RectTransform));
        scrollGo.layer = windowRoot.layer;
        RectTransform scrollRt = (RectTransform)scrollGo.transform;
        scrollRt.SetParent(slotsRt.parent, false);
        scrollRt.SetSiblingIndex(slotsRt.GetSiblingIndex());
        scrollRt.anchorMin = slotsRt.anchorMin;
        scrollRt.anchorMax = slotsRt.anchorMax;
        scrollRt.pivot = slotsRt.pivot;
        scrollRt.anchoredPosition = slotsRt.anchoredPosition;
        scrollRt.sizeDelta = slotsRt.sizeDelta;
        scrollRt.offsetMin = new Vector2(scrollRt.offsetMin.x, scrollRt.offsetMin.y + bottomShift);

        // พื้นใสรับลูกล้อตรงช่องว่างระหว่างแถว + ตัดแถวที่ล้นกรอบ
        Image hit = scrollGo.AddComponent<Image>();
        hit.color = new Color(1f, 1f, 1f, 0f);
        scrollGo.AddComponent<RectMask2D>();

        ScrollRect scroll = scrollGo.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 30f;
        scroll.viewport = scrollRt;

        slotsRt.SetParent(scrollRt, false);
        slotsRt.anchorMin = new Vector2(0f, 1f);
        slotsRt.anchorMax = new Vector2(1f, 1f);
        slotsRt.pivot = new Vector2(0.5f, 1f);
        slotsRt.anchoredPosition = Vector2.zero;
        slotsRt.sizeDelta = Vector2.zero;

        ContentSizeFitter fitter = slotsRt.GetComponent<ContentSizeFitter>();
        if (fitter == null) fitter = slotsRt.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll.content = slotsRt;
        CozyScrollbar.Attach(scroll); // [20 ธ.ค.] แถบเลื่อนแบบ cozy
    }

    // แถว "Needs: [Main ✓] [Dessert ✗] [Drink ✓]" กลางหน้าต่าง เหนือปุ่ม
    private void BuildNeedsRow(float bottom)
    {
        GameObject row = new GameObject("CourseNeeds", typeof(RectTransform));
        row.layer = windowRoot.layer;
        RectTransform rt = (RectTransform)row.transform;
        rt.SetParent(windowRoot.transform, false);
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.offsetMin = new Vector2(40f, bottom);
        rt.offsetMax = new Vector2(-40f, bottom + needsRowHeight);

        HorizontalLayoutGroup h = row.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 10f;
        h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = false;

        TMP_Text label = MakeText(row.transform, needsLabel, 18f, CozyTheme.RibbonText);
        label.outlineWidth = 0.25f;
        label.outlineColor = CozyTheme.Outline;

        foreach (DishCourse course in DailyMenu.RequiredCourses)
        {
            needPills[course] = MakeNeedPill(row.transform, course);
        }
    }

    private NeedPill MakeNeedPill(Transform parent, DishCourse course)
    {
        NeedPill pill = new NeedPill();

        GameObject go = new GameObject($"Need_{course}", typeof(RectTransform));
        go.layer = windowRoot.layer;
        go.transform.SetParent(parent, false);
        pill.background = go.AddComponent<Image>();
        CozyTheme.ApplySliced(pill.background, CozyTheme.RoundSprite, CozyTheme.Paper);
        pill.background.raycastTarget = false;

        HorizontalLayoutGroup h = go.AddComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(12, 12, 2, 2);
        h.spacing = 6f;
        h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = false;
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.minHeight = le.preferredHeight = needsRowHeight - 2f;

        pill.label = MakeText(go.transform, course.ToString(), 16f, CozyTheme.LossText);

        GameObject iconGo = new GameObject("Icon", typeof(RectTransform));
        iconGo.layer = windowRoot.layer;
        iconGo.transform.SetParent(go.transform, false);
        pill.icon = iconGo.AddComponent<Image>();
        pill.icon.raycastTarget = false;
        LayoutElement ile = iconGo.AddComponent<LayoutElement>();
        ile.minWidth = ile.preferredWidth = 14f;
        ile.minHeight = ile.preferredHeight = 14f;

        // ขอบแดงตอนยังขาด (ไม่อยู่ใน layout)
        GameObject frameGo = new GameObject("Frame", typeof(RectTransform));
        frameGo.layer = windowRoot.layer;
        frameGo.transform.SetParent(go.transform, false);
        frameGo.AddComponent<LayoutElement>().ignoreLayout = true;
        RectTransform frt = (RectTransform)frameGo.transform;
        frt.anchorMin = Vector2.zero;
        frt.anchorMax = Vector2.one;
        frt.offsetMin = Vector2.zero;
        frt.offsetMax = Vector2.zero;
        pill.frame = frameGo.AddComponent<Image>();
        CozyTheme.ApplySliced(pill.frame, CozyTheme.FrameSprite, CozyTheme.LossText);
        pill.frame.raycastTarget = false;

        return pill;
    }

    private TMP_Text MakeText(Transform parent, string text, float size, Color color)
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
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.richText = false;
        tmp.raycastTarget = false;
        tmp.text = text;
        return tmp;
    }

    // ไอคอนพิกเซล 7 × 7 (ฟอนต์ในเกมไม่มีตัว ✓ ✗) แถวบนสุดของรูปแบบ = แถวบนของภาพ
    private static readonly string[] CheckPattern =
    {
        "......#",
        ".....##",
        "#...##.",
        "##.##..",
        ".###...",
        "..#....",
        ".......",
    };

    private static readonly string[] CrossPattern =
    {
        "#.....#",
        "##...##",
        ".##.##.",
        "..###..",
        ".##.##.",
        "##...##",
        "#.....#",
    };

    private static Sprite MakeIconSprite(string[] pattern)
    {
        int size = pattern.Length;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.hideFlags = HideFlags.DontSave;
        for (int row = 0; row < size; row++)
        {
            for (int x = 0; x < size; x++)
            {
                bool filled = pattern[row][x] == '#';
                texture.SetPixel(x, size - 1 - row, filled ? Color.white : new Color(1f, 1f, 1f, 0f));
            }
        }
        texture.Apply();
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 16f);
        sprite.hideFlags = HideFlags.DontSave;
        return sprite;
    }

    private void DrawSlots()
    {
        if (slotContainer == null || slotRowTemplate == null)
        {
            return;
        }

        int count = dailyMenu.SlotCount;

        while (rows.Count < count)
        {
            MenuSlotRowUI row = Instantiate(slotRowTemplate, slotContainer);
            row.name = $"MenuSlot_{rows.Count + 1}";
            row.OnMinus += HandleMinus;
            row.OnPlus += HandlePlus;
            row.OnRemove += HandleRemove;
            rows.Add(row);
        }

        for (int i = 0; i < rows.Count; i++)
        {
            bool used = i < count;
            rows[i].gameObject.SetActive(used);
            if (!used)
            {
                continue;
            }

            DailyMenu.MenuEntry entry = dailyMenu.GetEntry(i);
            int max = dailyMenu.GetMaxServings(i);
            int dishes = entry != null && !entry.IsEmpty ? dailyMenu.GetDishesInBag(entry.Recipe) : 0;

            // [19 ธ.ค.] เมนูนิยม = เครื่องหมาย + ป้ายทองในช่องด้วย
            PopularDishes popularToday = PopularDishes.Instance;
            bool isPopular = popularToday != null && entry != null && !entry.IsEmpty && popularToday.IsPopular(entry.Recipe);
            string popularMarker = popularToday != null ? popularToday.Marker : "*";

            rows[i].SetIndex(i);
            rows[i].Show(entry, max, dishes, isPopular, popularMarker);
        }
    }

    private void DrawRecipes()
    {
        if (recipeContainer == null || recipeItemTemplate == null)
        {
            return;
        }

        recipeBuffer.Clear();
        RecipeBook book = dailyMenu.RecipeBook;
        if (book != null)
        {
            foreach (RecipeData recipe in book.KnownRecipes)
            {
                if (recipe != null)
                {
                    recipeBuffer.Add(recipe);
                }
            }
        }

        // คำนวณจำนวนที่ทำได้ครั้งเดียว แล้วเรียง: ทำได้ก่อน แล้วเมนูนิยม แล้วตามประเทศ ประเภท ชื่อ
        PopularDishes popular = PopularDishes.Instance;
        Dictionary<RecipeData, int> available = new Dictionary<RecipeData, int>();
        HashSet<RecipeData> popularSet = new HashSet<RecipeData>();
        foreach (RecipeData recipe in recipeBuffer)
        {
            available[recipe] = dailyMenu.GetAvailableServings(recipe);
            if (popular != null && popular.IsPopular(recipe)) popularSet.Add(recipe);
        }

        recipeBuffer.Sort((a, b) =>
        {
            bool aOk = available[a] > 0;
            bool bOk = available[b] > 0;
            if (aOk != bOk) return aOk ? -1 : 1;
            bool aPop = popularSet.Contains(a);
            bool bPop = popularSet.Contains(b);
            if (aPop != bPop) return aPop ? -1 : 1;
            int c = a.cuisine.CompareTo(b.cuisine);
            if (c != 0) return c;
            c = a.course.CompareTo(b.course);
            if (c != 0) return c;
            return string.CompareOrdinal(a.recipeName, b.recipeName);
        });

        while (recipeItems.Count < recipeBuffer.Count)
        {
            MenuRecipeItemUI item = Instantiate(recipeItemTemplate, recipeContainer);
            item.name = $"Recipe_{recipeItems.Count}";
            item.OnClicked += HandleRecipeClicked;
            recipeItems.Add(item);
        }

        for (int i = 0; i < recipeItems.Count; i++)
        {
            bool used = i < recipeBuffer.Count;
            recipeItems[i].gameObject.SetActive(used);
            if (!used)
            {
                continue;
            }

            RecipeData recipe = recipeBuffer[i];
            string marker = popular != null ? popular.Marker : "*";
            recipeItems[i].Show(recipe, available[recipe], dailyMenu.IndexOf(recipe) >= 0, popularSet.Contains(recipe), marker);
        }
    }

    // [2.4b] บรรทัดเมนูนิยมวันนี้
    private void DrawPopular()
    {
        if (popularText == null)
        {
            return;
        }

        PopularDishes popular = PopularDishes.Instance;
        string summary = popular != null ? popular.GetSummaryText() : "";
        popularText.text = string.IsNullOrEmpty(summary) ? "" : $"{popularLabel}  {summary}";
    }

    // ---------- ปุ่ม ----------

    private int CurrentStep()
    {
        Keyboard keyboard = Keyboard.current;
        bool shift = keyboard != null && (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);
        return shift ? shiftStep : 1;
    }

    private void HandleMinus(int index)
    {
        dailyMenu.ChangePlanned(index, -CurrentStep());
    }

    private void HandlePlus(int index)
    {
        dailyMenu.ChangePlanned(index, CurrentStep());
    }

    private void HandleRemove(int index)
    {
        dailyMenu.ClearEntry(index);
    }

    private void HandleRecipeClicked(RecipeData recipe)
    {
        dailyMenu.TryAddRecipe(recipe);
    }
}
