using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// [A2] หน้าต่างถามยืนยัน Yes / No ใช้ซ้ำได้ทั้งเกม (ตอนนี้ใช้ถามก่อนกินจาก Hotbar)
// - ไม่ต้องวางในฉาก: เรียก ConfirmDialog.Show(...) แล้วสร้างตัวเองครั้งแรก (Canvas ของตัวเอง ไม่แตะ Canvas เดิม ไม่ต้องรัน Build ใดๆ)
// - E / Enter = Yes, Esc = No, คลิกปุ่มได้ / ระหว่างเปิด ตัวละครเดินไม่ได้
// - LastClosedFrame: เฟรมที่ปิด (PlayerInteractor ใช้กัน E ที่ตอบ Yes ไปกดใช้ของต่อ)
// - หน้าตาขัดเกลาเฟส 4
public class ConfirmDialog : MonoBehaviour
{
    private const int SortingOrder = 910;

    private static ConfirmDialog instance;

    [Header("Text")]
    [SerializeField] private string hintText = "[E] Yes    [Esc] No";

    [Header("Look")]
    [SerializeField] private Color backdropColor = new Color(0f, 0f, 0f, 0.45f);
    [SerializeField] private Color panelColor = new Color(0.12f, 0.1f, 0.08f, 0.97f);
    [SerializeField] private Color accentColor = new Color(1f, 0.835f, 0.29f, 1f);
    [SerializeField] private Color noButtonColor = new Color(0.35f, 0.32f, 0.28f, 1f);
    [SerializeField] private Vector2 panelSize = new Vector2(620f, 260f);

    [Header("Input")]
    [Tooltip("รับปุ่มหลังเปิดไปแล้วกี่วินาที (กันกดซ้ำโดยไม่ตั้งใจ)")]
    [Min(0f)] [SerializeField] private float inputDelay = 0.1f;

    private GameObject root;
    private TextMeshProUGUI messageLabel;
    private TextMeshProUGUI yesLabel;
    private TextMeshProUGUI noLabel;
    private TextMeshProUGUI hintLabel;

    private Action onYes;
    private Action onNo;
    private float openedFor;
    private bool isOpen;

    // ตัวละครที่เราปิดการเดินไว้ (คืนค่าตอนปิด)
    private PlayerController lockedPlayer;

    public static bool IsAnyOpen => instance != null && instance.isOpen;

    // เฟรมที่ปิดหน้าต่างล่าสุด (-1 = ยังไม่เคย)
    public static int LastClosedFrame { get; private set; } = -1;

    // เปิดหน้าต่างถาม (ถ้ามีค้างอยู่ = ตอบ No ให้อันเดิมก่อน)
    public static void Show(string message, Action yes, Action no = null, string yesText = "Yes", string noText = "No")
    {
        if (instance == null)
        {
            GameObject go = new GameObject("ConfirmDialog");
            instance = go.AddComponent<ConfirmDialog>();
        }

        instance.Open(message, yes, no, yesText, noText);
    }

    // ปิดแบบตอบ No (ให้ระบบอื่นเรียกได้ เช่น ตอนจบวัน)
    public static void Cancel()
    {
        if (instance != null)
        {
            instance.Close(false);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        LastClosedFrame = -1;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        Build();
        root.SetActive(false);
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    private void Open(string message, Action yes, Action no, string yesText, string noText)
    {
        if (root == null) Build();

        if (isOpen) Close(false);

        onYes = yes;
        onNo = no;
        openedFor = 0f;
        isOpen = true;

        messageLabel.text = message;
        yesLabel.text = yesText;
        noLabel.text = noText;
        hintLabel.text = hintText;

        // ปิดการเดิน (ถ้าตอนนี้เดินได้อยู่) แล้วคืนตอนปิด
        lockedPlayer = null;
        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player != null && player.CanMove)
        {
            player.SetCanMove(false);
            lockedPlayer = player;
        }

        root.SetActive(true);
        Debug.Log($"ConfirmDialog: \"{message}\"");
    }

    private void Update()
    {
        if (!isOpen) return;

        // สลบ / จบวันระหว่างถาม = ตอบ No
        if (ExhaustionCollapse.IsCollapsed || (DayEndManager.Instance != null && DayEndManager.Instance.IsDayEnding))
        {
            Close(false);
            return;
        }

        openedFor += Time.unscaledDeltaTime;
        if (openedFor < inputDelay) return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            Close(false);
        }
        else if (keyboard.eKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
        {
            Close(true);
        }
    }

    private void HandleYesButton()
    {
        if (isOpen && openedFor >= inputDelay) Close(true);
    }

    private void HandleNoButton()
    {
        if (isOpen && openedFor >= inputDelay) Close(false);
    }

    private void Close(bool answeredYes)
    {
        if (!isOpen) return;

        isOpen = false;
        LastClosedFrame = Time.frameCount;
        if (root != null) root.SetActive(false);

        if (lockedPlayer != null)
        {
            lockedPlayer.SetCanMove(true);
            lockedPlayer = null;
        }

        Action callback = answeredYes ? onYes : onNo;
        onYes = null;
        onNo = null;

        Debug.Log($"ConfirmDialog: Answered {(answeredYes ? "Yes" : "No")}.");
        callback?.Invoke();
    }

    // ---------- สร้าง UI ด้วยโค้ด ----------

    private void Build()
    {
        root = new GameObject("Canvas", typeof(RectTransform));
        root.transform.SetParent(transform, false);

        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = SortingOrder;

        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        root.AddComponent<GraphicRaycaster>();

        // พื้นมืดเต็มจอ (บังคลิกข้างใต้)
        // [17 ธ.ค.] ธีม cozy (สีจาก CozyTheme ไม่ใช้ช่องสีเดิมด้านบนแล้ว)
        Image backdrop = CreateImage("Backdrop", root.transform, new Color(CozyTheme.Outline.r, CozyTheme.Outline.g, CozyTheme.Outline.b, 0.45f));
        Stretch(backdrop.rectTransform);

        // แผงกลาง
        Image panel = CreateImage("Panel", root.transform, Color.white);
        CozyTheme.ApplySliced(panel, CozyTheme.PanelSprite, Color.white);
        RectTransform panelRect = panel.rectTransform;
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = panelSize;

        float top = panelSize.y * 0.5f;
        messageLabel = CreateText("Message", panelRect, 32f, CozyTheme.Text, FontStyles.Bold, new Vector2(0f, top - 75f), new Vector2(panelSize.x - 40f, 90f));

        float buttonY = -top + 85f;
        yesLabel = CreateButton("YesButton", panelRect, CozyTheme.Ribbon, CozyTheme.RibbonText, new Vector2(-120f, buttonY), HandleYesButton);
        noLabel = CreateButton("NoButton", panelRect, new Color(0.86f, 0.77f, 0.62f, 1f), CozyTheme.Text, new Vector2(120f, buttonY), HandleNoButton);

        hintLabel = CreateText("Hint", panelRect, 18f, CozyTheme.MutedText, FontStyles.Normal, new Vector2(0f, -top + 25f), new Vector2(panelSize.x - 40f, 24f));
    }

    private TextMeshProUGUI CreateButton(string name, RectTransform parent, Color color, Color textColor, Vector2 position, UnityEngine.Events.UnityAction onClick)
    {
        Image image = CreateImage(name, parent, color);
        CozyTheme.ApplySliced(image, CozyTheme.RoundSprite, color);
        RectTransform rect = image.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(200f, 56f);
        rect.anchoredPosition = position;

        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(onClick);

        return CreateText("Label", rect, 26f, textColor, FontStyles.Bold, Vector2.zero, new Vector2(200f, 56f));
    }

    private static Image CreateImage(string name, Transform parent, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.color = color;
        return image;
    }

    private static TextMeshProUGUI CreateText(string name, RectTransform parent, float size, Color color, FontStyles style, Vector2 position, Vector2 box)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = size;
        text.color = color;
        text.fontStyle = style;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;

        RectTransform rect = text.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = box;
        rect.anchoredPosition = position;
        return text;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
