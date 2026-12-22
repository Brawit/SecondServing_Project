using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// [2.6] หน้าต่างช่าง (เปิดจาก BuilderCounter)
// [21 ธ.ค. ผู้ใช้เลือกแบบ B] เขียนใหม่เป็นการ์ดซ้อน: อัปเกรดร้าน + ขยายห้องนอน (งานละ 1 การ์ด เลื่อนได้ถ้ายาวเกิน)
// - สิ่งที่จะได้ = บอกเป็นนัย ไม่บอกตัวเลข (ผู้ใช้ขอ) ข้อความอยู่ในช่อง Description ของไฟล์งาน Assets/Construction/*.asset
// - คีย์บอร์ด: W/S (ลูกศรขึ้นลง) = เลือกการ์ด กดค้างได้ ไม่วนรอบ / E หรือ Space = จ้าง / Esc = ปิด
// - เมาส์: ชี้ = เลือก / คลิก Hire = จ้าง / คลิก Close = ปิด / ลูกล้อ = เลื่อนรายการ
// - ถามยืนยันด้วย ConfirmDialog กลางของเกม (E หรือ Enter = Yes, Esc = No, คลิกได้) → Yes = ConstructionManager.TryStart (ตรวจซ้ำก่อนหักเงิน)
// - ระหว่างเปิด: นาฬิกาหยุด เดินไม่ได้
// - หน้าตาสร้างด้วยโค้ดตอนเปิดครั้งแรก ไม่ต้องกดเมนู Build / Cozy Theme (BuilderWindow เดิมในฉากถูกซ่อน ลบได้)
// เพิ่มงานเฟส 3 (เล้าไก่ คอกสัตว์ ฯลฯ) = เพิ่มการ์ดใน CollectCards
// หมายเหตุ: วางสคริปต์นี้บนวัตถุ ConstructionUI ใต้ Canvas (เปิดอยู่ตลอด)
public class ConstructionUI : MonoBehaviour
{
    public static ConstructionUI Instance { get; private set; }
    public static bool IsAnyOpen => Instance != null && Instance.IsOpen;

    [Header("References")]
    [Tooltip("ตัวควบคุมการเดินของผู้เล่น (เว้นว่าง = หาเอง)")]
    [SerializeField] private PlayerController playerController;

    [Header("Behaviour")]
    [SerializeField] private bool pauseClockWhileOpen = true;

    [Header("Window")]
    [SerializeField] private Vector2 windowSize = new Vector2(920f, 600f);
    [SerializeField] private Vector2 windowOffset = new Vector2(0f, 30f);

    [Tooltip("ระยะเว้นขอบบน/ล่างตอนเลื่อนรายการให้เห็นการ์ดที่เลือก (px)")]
    [Min(0f)] [SerializeField] private float scrollPadding = 10f;

    [Header("Key Repeat")]
    [Tooltip("กดค้างนานเท่านี้ (วินาที) ถึงเริ่มเลื่อนต่อเอง")]
    [Min(0.05f)] [SerializeField] private float repeatDelay = 0.35f;

    [Tooltip("ตอนกดค้าง เลื่อน 1 การ์ดทุกๆ กี่วินาที")]
    [Min(0.02f)] [SerializeField] private float repeatInterval = 0.12f;

    [Header("Icons")]
    [Tooltip("ไอคอนการ์ดร้าน (เว้นว่าง = ภาพชั่วคราวที่วาดด้วยโค้ด)")]
    [SerializeField] private Sprite shopIcon;

    [Tooltip("ไอคอนการ์ดห้องนอน (เว้นว่าง = ภาพชั่วคราวที่วาดด้วยโค้ด)")]
    [SerializeField] private Sprite bedroomIcon;

    [Header("Text")]
    [SerializeField] private string windowTitle = "Builder";
    [SerializeField] private string shopTitle = "Shop Upgrade";
    [SerializeField] private string bedroomTitle = "Bedroom Expansion";

    [Tooltip("{0} = เลเวลตอนนี้, {1} = เลเวลถัดไป")]
    [SerializeField] private string nextLevelFormat = "Level {0} → {1}";

    [Tooltip("{0} = เลเวลตอนนี้ (อัปเกรดครบแล้ว)")]
    [SerializeField] private string maxLevelFormat = "Level {0}";

    [SerializeField] private string shopMaxText = "Your restaurant is as grand as it gets.";
    [SerializeField] private string bedroomMaxText = "Your bedroom is as roomy as it gets. Time to decorate!";
    [SerializeField] private string readyMessage = "Ready to build!";
    [SerializeField] private string hireLabel = "Hire";
    [SerializeField] private string completeLabel = "Complete";
    [SerializeField] private string closeLabel = "Close";

    [Tooltip("{0} = ชื่องาน, {1} = ราคา, {2} = เวลา")]
    [SerializeField] private string confirmMessageFormat = "{0} for {1}?\n<size=70%>The builder starts tomorrow and needs {2}.</size>";

    [Tooltip("{0} = เวลา")]
    [SerializeField] private string hiredFormat = "Deal! The builder will start tomorrow. It takes {0}.";

    public bool IsOpen { get; private set; }

    private const string OldWindowName = "BuilderWindow";

    private GameObject window;
    private TMP_Text moneyText;
    private ScrollRect scrollRect;
    private RectTransform listContent;

    private readonly List<ConstructionCardUI> cards = new List<ConstructionCardUI>();
    private readonly List<ConstructionCardUI.Data> buffer = new List<ConstructionCardUI.Data>();

    private int selectedIndex;
    private int openedFrame = -1;
    private int askedFrame = -1;
    private bool pausedClockByThis;

    // กดค้าง: ทิศที่กดอยู่ (-1 / 0 / 1) + เวลาถึงการเลื่อนครั้งถัดไป
    private int heldDirection;
    private float repeatTimer;

    // คีย์บอร์ดคุมกรอบอยู่ (เมาส์ยังไม่ขยับ) → การ์ดที่เลื่อนมาใต้เมาส์เองไม่นับว่าเมาส์ชี้
    private bool keyboardOwnsSelection;
    private Vector2 mouseAtKeyboardUse;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("ConstructionUI: Duplicate instance found, destroying this one.");
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (playerController == null)
        {
            PlayerInteractor player = FindFirstObjectByType<PlayerInteractor>(FindObjectsInactive.Include);
            if (player != null) playerController = player.GetComponent<PlayerController>();
        }

        // หน้าต่างแบบเดิมในฉาก (ไม่ใช้แล้ว)
        Transform oldWindow = transform.Find(OldWindowName);
        if (oldWindow != null) oldWindow.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (!IsOpen) return;

        // กล่องยืนยันเปิดอยู่ หรือเพิ่งปิดในเฟรมนี้ = ปุ่มเป็นของกล่องยืนยัน
        if (ConfirmDialog.IsAnyOpen || ConfirmDialog.LastClosedFrame == Time.frameCount) return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            Close();
            return;
        }

        CheckMouseTakeover();
        if (keyboard != null) HandleKeyboard(keyboard);
    }

    // ---------- เปิด / ปิด ----------

    public bool Open()
    {
        if (IsOpen) return false;

        if (window == null) BuildWindow();
        window.SetActive(true);
        IsOpen = true;
        openedFrame = Time.frameCount;

        // W/S ที่กดค้างมาจากการเดิน ไม่นับจนกว่าจะปล่อยแล้วกดใหม่
        Keyboard keyboard = Keyboard.current;
        heldDirection = keyboard != null ? ReadDirection(keyboard) : 0;
        repeatTimer = float.MaxValue;
        keyboardOwnsSelection = false;

        Refresh();
        Select(FirstHireableIndex(), false);
        scrollRect.StopMovement();
        listContent.anchoredPosition = Vector2.zero;

        if (pauseClockWhileOpen && GameClock.Instance != null && !GameClock.Instance.IsPaused)
        {
            GameClock.Instance.Pause();
            pausedClockByThis = true;
        }
        if (playerController != null) playerController.SetCanMove(false);

        Debug.Log($"ConstructionUI: Opened with {buffer.Count} card(s).");
        return true;
    }

    public void Close()
    {
        if (!IsOpen) return;

        IsOpen = false;
        window.SetActive(false);

        if (pausedClockByThis && GameClock.Instance != null) GameClock.Instance.Resume();
        pausedClockByThis = false;

        bool dayEnding = DayEndManager.Instance != null && DayEndManager.Instance.IsDayEnding;
        if (playerController != null && !dayEnding) playerController.SetCanMove(true);

        Debug.Log("ConstructionUI: Closed.");
    }

    // ---------- ข้อมูลการ์ด ----------

    private void Refresh()
    {
        PlayerWallet wallet = PlayerWallet.Instance;
        moneyText.text = PlayerWallet.Format(wallet != null ? wallet.Money : 0);

        buffer.Clear();
        CollectCards(buffer);

        while (cards.Count < buffer.Count)
        {
            ConstructionCardUI card = ConstructionCardUI.Create(listContent);
            card.OnHovered += HandleCardHovered;
            card.OnClicked += HandleCardClicked;
            card.OnHireClicked += HandleHireClicked;
            cards.Add(card);
        }
        for (int i = 0; i < cards.Count; i++)
        {
            bool used = i < buffer.Count;
            cards[i].gameObject.SetActive(used);
            if (used) cards[i].Show(buffer[i]);
        }
    }

    // การ์ดทั้งหมดตามลำดับบนลงล่าง (งานใหม่เฟส 3 เพิ่มต่อท้ายที่นี่)
    private void CollectCards(List<ConstructionCardUI.Data> list)
    {
        ConstructionManager manager = ConstructionManager.Instance;
        if (manager == null)
        {
            Debug.LogWarning("ConstructionUI: No ConstructionManager in the scene.", this);
            return;
        }

        if (shopIcon == null) shopIcon = MakePixelIcon(ShopPixels);
        if (bedroomIcon == null) bedroomIcon = MakePixelIcon(BedPixels);

        int shopLevel = ShopProgress.Instance != null ? ShopProgress.Instance.Level : 1;
        list.Add(MakeUpgradeCard(manager, manager.NextShopUpgrade(), shopIcon, shopTitle, shopLevel, shopMaxText));

        // ไม่มีระบบขยายห้องในฉาก = ไม่มีการ์ดห้องนอน
        if (ShopExpansion.Instance != null)
        {
            list.Add(MakeUpgradeCard(manager, manager.NextHouseUpgrade(), bedroomIcon, bedroomTitle, ShopExpansion.Instance.HouseLevel, bedroomMaxText));
        }
    }

    // การ์ดงานแบบมีเลเวล / project = null = ครบทุกขั้นแล้ว
    private ConstructionCardUI.Data MakeUpgradeCard(ConstructionManager manager, ConstructionProject project, Sprite icon, string title, int level, string maxText)
    {
        ConstructionCardUI.Data data = new ConstructionCardUI.Data
        {
            project = project,
            icon = icon,
            title = title
        };

        if (project == null)
        {
            data.level = string.Format(maxLevelFormat, level);
            data.description = maxText;
            data.button = completeLabel;
            return data;
        }

        data.level = string.Format(nextLevelFormat, level, level + 1);
        data.description = project.description;
        data.cost = PlayerWallet.Format(project.money);
        data.time = FormatDays(project.days);
        data.button = hireLabel;
        data.canHire = manager.CanStart(project, out string reason);
        data.status = data.canHire ? readyMessage : reason;

        ShopProgress progress = ShopProgress.Instance;
        if (project.requiresFullReputation && progress != null)
        {
            data.showReputation = true;
            data.reputation = progress.Reputation;
            data.reputationMax = progress.BarSize;
        }
        return data;
    }

    private static string FormatDays(int days)
    {
        return days == 1 ? "1 day" : $"{days} days";
    }

    // ---------- เลือกการ์ด ----------

    // การ์ดแรกที่จ้างได้ตอนนี้ (ไม่มี = ใบบนสุด)
    private int FirstHireableIndex()
    {
        int index = buffer.FindIndex(x => x.canHire);
        return Mathf.Max(0, index);
    }

    private void Select(int index, bool scroll)
    {
        selectedIndex = buffer.Count > 0 ? Mathf.Clamp(index, 0, buffer.Count - 1) : -1;
        for (int i = 0; i < cards.Count; i++)
        {
            cards[i].SetSelected(i == selectedIndex);
        }
        if (scroll && selectedIndex >= 0) ScrollIntoView((RectTransform)cards[selectedIndex].transform);
    }

    private void HandleKeyboard(Keyboard keyboard)
    {
        if (buffer.Count == 0) return;

        int direction = ReadDirection(keyboard);
        bool pressed = keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame
                    || keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame;
        if (RepeatStep(direction, pressed))
        {
            keyboardOwnsSelection = true;
            mouseAtKeyboardUse = MousePosition();
            Select(selectedIndex + direction, true);
            return;
        }

        // กันเฟรมที่เพิ่งเปิด (E ที่กดเปิดที่เคาน์เตอร์เป็นเฟรมเดียวกัน)
        if (Time.frameCount != openedFrame && (keyboard.eKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
        {
            AskHire(selectedIndex);
        }
    }

    // ขึ้น = -1 / ลง = 1 / ไม่กดหรือกดทั้งคู่ = 0
    private static int ReadDirection(Keyboard keyboard)
    {
        bool up = keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed;
        bool down = keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed;
        return (up ? -1 : 0) + (down ? 1 : 0);
    }

    // กดครั้งแรก = เลื่อนทันที / กดค้างเกิน repeatDelay = เลื่อนทุก repeatInterval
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
        if (repeatTimer > 0f) return false;
        repeatTimer = repeatInterval;
        return true;
    }

    // เมาส์ขยับจริงหลังใช้คีย์บอร์ด = เมาส์คุมกรอบคืน
    private void CheckMouseTakeover()
    {
        if (!keyboardOwnsSelection || !MouseMovedSinceKeyboard()) return;

        keyboardOwnsSelection = false;
        int hovered = cards.FindIndex(x => x.IsPointerInside);
        if (hovered >= 0 && hovered < buffer.Count && hovered != selectedIndex) Select(hovered, false);
    }

    private bool MouseMovedSinceKeyboard()
    {
        return (MousePosition() - mouseAtKeyboardUse).sqrMagnitude >= 1f;
    }

    private static Vector2 MousePosition()
    {
        return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
    }

    private void HandleCardHovered(ConstructionCardUI card)
    {
        if (!IsOpen || ConfirmDialog.IsAnyOpen) return;
        if (keyboardOwnsSelection && !MouseMovedSinceKeyboard()) return;
        keyboardOwnsSelection = false;
        Select(cards.IndexOf(card), false);
    }

    private void HandleCardClicked(ConstructionCardUI card)
    {
        if (!IsOpen || ConfirmDialog.IsAnyOpen) return;
        Select(cards.IndexOf(card), false);
    }

    private void HandleHireClicked(ConstructionCardUI card)
    {
        if (!IsOpen || ConfirmDialog.IsAnyOpen) return;
        int index = cards.IndexOf(card);
        Select(index, false);
        AskHire(index);
    }

    // เลื่อนรายการให้เห็นการ์ดนี้ทั้งใบ
    private void ScrollIntoView(RectTransform target)
    {
        LayoutRebuilder.ForceRebuildLayoutImmediate(listContent);

        RectTransform viewport = scrollRect.viewport;
        Vector3[] corners = new Vector3[4];
        target.GetWorldCorners(corners); // 0 = ล่างซ้าย, 1 = บนซ้าย
        float top = viewport.InverseTransformPoint(corners[1]).y;
        float bottom = viewport.InverseTransformPoint(corners[0]).y;
        Rect view = viewport.rect;

        float delta = 0f;
        if (top > view.yMax - scrollPadding) delta = view.yMax - scrollPadding - top;
        else if (bottom < view.yMin + scrollPadding) delta = view.yMin + scrollPadding - bottom;
        if (Mathf.Approximately(delta, 0f)) return;

        scrollRect.StopMovement();
        Vector2 position = listContent.anchoredPosition;
        float maxY = Mathf.Max(0f, listContent.rect.height - view.height);
        position.y = Mathf.Clamp(position.y + delta, 0f, maxY);
        listContent.anchoredPosition = position;
    }

    // ---------- จ้าง ----------

    private void AskHire(int index)
    {
        if (index < 0 || index >= buffer.Count || ConstructionManager.Instance == null) return;

        ConstructionProject project = buffer[index].project;
        if (project == null) return; // อัปเกรดครบแล้ว
        if (!ConstructionManager.Instance.CanStart(project, out string reason))
        {
            Debug.Log($"ConstructionUI: Can't hire for {project.displayName}: {reason}");
            return; // เหตุผลเขียนอยู่บนการ์ดแล้ว
        }

        askedFrame = Time.frameCount;
        string message = string.Format(confirmMessageFormat, buffer[index].title, PlayerWallet.Format(project.money), FormatDays(project.days));
        ConfirmDialog.Show(message, () => Hire(project));
    }

    private void Hire(ConstructionProject project)
    {
        // E ครั้งเดียวกับที่เปิดกล่องถาม ห้ามนับเป็น Yes (กันเสียเงินโดยไม่ตั้งใจ)
        if (!IsOpen || Time.frameCount == askedFrame) return;

        if (ConstructionManager.Instance != null && ConstructionManager.Instance.TryStart(project))
        {
            NotificationUI.Post(string.Format(hiredFormat, FormatDays(project.days)));
            Close(); // ช่างติดงานแล้ว ใช้หน้าต่างไม่ได้จนกว่าจะเสร็จ
            return;
        }

        Refresh();
        Select(selectedIndex, false);
    }

    // ---------- สร้างหน้าต่าง (ครั้งแรกที่เปิด) ----------

    private void BuildWindow()
    {
        const float side = 24f;
        const float headerHeight = 72f;
        const float footerHeight = 76f;

        // แผ่นไม้ (หน้าต่างบานนอก)
        Image wood = CozyUIFactory.MakeImage(transform, "BuilderCardWindow", CozyTheme.WoodPanelSprite, Color.white, true);
        window = wood.gameObject;
        RectTransform rect = wood.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = windowOffset;
        rect.sizeDelta = windowSize;

        // หัว: ชื่อหน้าต่าง + เงินที่มี
        TMP_Text title = CozyUIFactory.MakeText(rect, "Title", 36f, CozyTheme.RibbonText, TextAlignmentOptions.MidlineLeft, false);
        PlaceTop(title.rectTransform, side, side, headerHeight);
        title.text = windowTitle;

        Image moneyBox = CozyUIFactory.MakeImage(rect, "Money", CozyTheme.SlotSprite, Color.white, false);
        RectTransform moneyRect = moneyBox.rectTransform;
        moneyRect.anchorMin = moneyRect.anchorMax = new Vector2(1f, 1f);
        moneyRect.pivot = new Vector2(1f, 0.5f);
        moneyRect.anchoredPosition = new Vector2(-side, -headerHeight * 0.5f);
        moneyRect.sizeDelta = new Vector2(210f, 42f);
        moneyText = CozyUIFactory.MakeText(moneyRect, "MoneyText", 24f, CozyTheme.MoneyText, TextAlignmentOptions.Center, false);
        CozyUIFactory.Stretch(moneyText.rectTransform, 8f, 8f, 0f, 0f);

        BuildList(rect, side, headerHeight, footerHeight);
        BuildFooter(rect, side, footerHeight);
    }

    // รายการการ์ด: พื้นกระดาษ + เลื่อนแนวตั้ง + แถบเลื่อน cozy
    private void BuildList(RectTransform parent, float side, float headerHeight, float footerHeight)
    {
        Image paper = CozyUIFactory.MakeImage(parent, "CardList", CozyTheme.BarBackSprite, Color.white, true);
        CozyUIFactory.Stretch(paper.rectTransform, side, side, headerHeight, footerHeight);

        RectTransform scrollRoot = CozyUIFactory.MakeRect(paper.transform, "Scroll");
        CozyUIFactory.Stretch(scrollRoot, 10f, 10f, 10f, 10f);
        scrollRect = scrollRoot.gameObject.AddComponent<ScrollRect>();

        RectTransform viewport = CozyUIFactory.MakeRect(scrollRoot, "Viewport");
        CozyUIFactory.Stretch(viewport, 0f, 0f, 0f, 0f);
        viewport.pivot = new Vector2(0f, 1f);
        viewport.gameObject.AddComponent<RectMask2D>();

        listContent = CozyUIFactory.MakeRect(viewport, "Content");
        listContent.anchorMin = new Vector2(0f, 1f);
        listContent.anchorMax = new Vector2(1f, 1f);
        listContent.pivot = new Vector2(0f, 1f);
        listContent.sizeDelta = Vector2.zero;
        listContent.anchoredPosition = Vector2.zero;

        VerticalLayoutGroup column = listContent.gameObject.AddComponent<VerticalLayoutGroup>();
        column.spacing = 10f;
        column.childAlignment = TextAnchor.UpperCenter;
        column.childControlWidth = true;
        column.childControlHeight = true;
        column.childForceExpandWidth = true;
        column.childForceExpandHeight = false;
        ContentSizeFitter fitter = listContent.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scrollRect.viewport = viewport;
        scrollRect.content = listContent;
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.scrollSensitivity = 40f;
        CozyScrollbar.Attach(scrollRect);
    }

    // ล่าง: คำใบ้ปุ่ม + ปุ่ม Close
    private void BuildFooter(RectTransform parent, float side, float footerHeight)
    {
        HorizontalLayoutGroup hints = CozyUIFactory.MakeRow(parent, "KeyHints", 22f, TextAnchor.MiddleLeft);
        RectTransform hintsRect = (RectTransform)hints.transform;
        hintsRect.anchorMin = new Vector2(0f, 0f);
        hintsRect.anchorMax = new Vector2(1f, 0f);
        hintsRect.pivot = new Vector2(0f, 0f);
        hintsRect.offsetMin = new Vector2(side, 0f);
        hintsRect.offsetMax = new Vector2(-side - 180f, footerHeight);
        CozyUIFactory.MakeKeyHint(hints.transform, "Choose", "W", "S");
        CozyUIFactory.MakeKeyHint(hints.transform, "Hire", "E");
        CozyUIFactory.MakeKeyHint(hints.transform, "Close", "Esc");

        Button close = CozyUIFactory.MakeButton(parent, "CloseButton", closeLabel, CozyTheme.Ribbon, CozyTheme.RibbonText, 24f, out _);
        RectTransform closeRect = (RectTransform)close.transform;
        closeRect.anchorMin = closeRect.anchorMax = new Vector2(1f, 0f);
        closeRect.pivot = new Vector2(1f, 0.5f);
        closeRect.anchoredPosition = new Vector2(-side, footerHeight * 0.5f);
        closeRect.sizeDelta = new Vector2(160f, 48f);
        close.onClick.AddListener(HandleCloseClicked);
    }

    private void HandleCloseClicked()
    {
        if (!ConfirmDialog.IsAnyOpen) Close();
    }

    private static void PlaceTop(RectTransform rect, float left, float right, float height)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(left, -height);
        rect.offsetMax = new Vector2(-right, 0f);
    }

    // ---------- ไอคอนชั่วคราว 16 x 16 (เฟส 4 ใส่ภาพจริงในช่อง Icons) ----------
    // . = โปร่ง / o = ขอบ / r = ส้มอิฐ / w = ไม้ / c = ครีม / y = ทอง

    private static readonly string[] ShopPixels =
    {
        "................",
        "......oooo......",
        "....oorrrroo....",
        "..oorrrrrrrroo..",
        ".orrrrrrrrrrrro.",
        "orrrrrrrrrrrrrro",
        "oooooooooooooooo",
        ".occcccccccccco.",
        ".ocoooocccooooo.",
        ".ocoyyocccowwoo.",
        ".ocoyyocccowwoo.",
        ".ocoooocccowwoo.",
        ".occccccccowyoo.",
        ".occccccccowwoo.",
        ".occccccccowwoo.",
        ".oooooooooooooo."
    };

    private static readonly string[] BedPixels =
    {
        "................",
        "................",
        ".oo.............",
        ".owo............",
        ".owo............",
        ".owooooo........",
        ".owoccccooooooo.",
        ".owoccccorrrrrro",
        ".owoccccorrrrrro",
        ".owooooorrrrrrro",
        ".oworrrrrrrrrrro",
        ".owwwwwwwwwwwwwo",
        ".owwwwwwwwwwwwwo",
        ".owooooooooooowo",
        ".owo.........owo",
        ".ooo.........ooo"
    };

    private static Sprite MakePixelIcon(string[] rows)
    {
        const int size = 16;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.DontSave
        };
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                texture.SetPixel(x, size - 1 - y, PixelColor(rows[y][x]));
            }
        }
        texture.Apply();

        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 16f);
        sprite.hideFlags = HideFlags.DontSave;
        return sprite;
    }

    private static Color PixelColor(char code)
    {
        switch (code)
        {
            case 'o': return CozyTheme.Outline;
            case 'r': return CozyTheme.Ribbon;
            case 'w': return CozyTheme.Wood;
            case 'c': return CozyTheme.Paper;
            case 'y': return CozyTheme.Highlight;
            default: return Color.clear;
        }
    }
}
