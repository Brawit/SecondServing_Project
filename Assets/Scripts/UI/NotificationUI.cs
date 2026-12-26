using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// การแจ้งเตือนของทั้งเกม เรียกจากที่ไหนก็ได้
// - NotificationUI.Post("ข้อความ")      = เรื่องทั่วไป: กล่องเล็กมุมซ้ายล่าง ข้อความละกล่อง ซ้อนขึ้นไปด้านบน แล้วจางหายเอง (แบบ Stardew)
// - NotificationUI.PostItem(ไอเทม, จำนวน) = ได้ของเข้ากระเป๋า: กล่องเดียวกัน มีรูปไอเทม ได้ชนิดเดิมซ้ำ = รวมจำนวนในกล่องเดิม (Inventory เรียกให้เอง)
// - NotificationUI.PostMajor("ข้อความ") = เรื่องใหญ่ (ได้สูตรใหม่ ร้านเลเวลอัป สร้างเสร็จ): ป้ายริบบิ้นกลางจอด้านบน มาหลายอัน = ต่อคิวทีละอัน
// [16 ธ.ค. ผู้ใช้] เดิมเป็นกล่องเดียวกลางจอ หลายข้อความมาพร้อมกัน (ตอนเช้า: จดหมาย + เมนูยอดฮิต) ต่อกันจนล้นกรอบ → แยกกล่องกัน
// - กล่องสร้างด้วยโค้ดตอนเล่น (สไตล์ cozy จาก CozyTheme) / กล่องเดิมในฉาก (Window Root) ไม่ใช้แล้ว ซ่อนไว้ตลอด
// - หมายเหตุ: ต้องวางสคริปต์นี้บนวัตถุที่เปิดอยู่ตลอด (ไม่ใช่ตัวกล่องที่ถูกซ่อน)
public class NotificationUI : MonoBehaviour
{
    public static NotificationUI Instance { get; private set; }

    [Header("References")]
    [Tooltip("กล่องข้อความแบบเดิมในฉาก (ไม่ใช้แล้ว จะถูกซ่อนตลอด)")]
    [SerializeField] private GameObject windowRoot;

    [Tooltip("ข้อความในกล่องเดิม (ไม่ใช้แล้ว)")]
    [SerializeField] private TMP_Text messageText;

    [Header("Settings")]
    [Tooltip("แสดงนานกี่วินาที ถ้าไม่ได้ระบุตอนเรียก")]
    [SerializeField] private float defaultDuration = 3f;

    [Tooltip("นับเวลาถอยหลังได้ไม่เกินเท่านี้ต่อเฟรม (วินาที) กันเฟรมโหลดยาวตอนเปิดเกม/กด Play ทำให้ข้อความหายก่อนจอแสดง")]
    [Min(0.01f)] [SerializeField] private float maxCountdownPerFrame = 0.1f;

    [Header("Toasts (Bottom Left)")]
    [Tooltip("ระยะจากมุมซ้ายล่างของจอ (หน่วยจอ 1920x1080)")]
    [SerializeField] private Vector2 toastMargin = new Vector2(24f, 24f);

    [Tooltip("ความกว้างสูงสุดของกล่อง ข้อความยาวกว่านี้ขึ้นบรรทัดใหม่ (ระวังชน Hotbar ที่เริ่มราว x 570)")]
    [Min(120f)] [SerializeField] private float toastMaxWidth = 500f;

    [Tooltip("ขนาดตัวอักษรในกล่อง")]
    [Min(8f)] [SerializeField] private float toastFontSize = 24f;

    [Tooltip("ขนาดรูปไอเทมในกล่องได้ของ")]
    [Min(16f)] [SerializeField] private float itemIconSize = 44f;

    [Tooltip("ระยะห่างระหว่างกล่อง")]
    [Min(0f)] [SerializeField] private float toastSpacing = 8f;

    [Tooltip("แสดงพร้อมกันได้สูงสุดกี่กล่อง เกินแล้วกล่องเก่าสุดหายก่อน")]
    [Min(1)] [SerializeField] private int maxToasts = 5;

    [Tooltip("เวลาค่อยๆ จางหายตอนท้าย (วินาที)")]
    [Min(0.01f)] [SerializeField] private float fadeTime = 0.4f;

    [Header("Major Banner (Top Center)")]
    [Tooltip("ระยะจากขอบบนของจอ")]
    [SerializeField] private float bannerTopMargin = 110f;

    [Tooltip("ขนาดตัวอักษรป้าย")]
    [Min(8f)] [SerializeField] private float bannerFontSize = 34f;

    [Tooltip("ป้ายแสดงนานกี่วินาที")]
    [Min(0.5f)] [SerializeField] private float bannerDuration = 3.5f;

    [Tooltip("ความกว้างสูงสุดของป้าย")]
    [Min(200f)] [SerializeField] private float bannerMaxWidth = 900f;

    // กล่องหนึ่งใบ
    private class Toast
    {
        public GameObject root;
        public CanvasGroup group;
        public TMP_Text text;
        public LayoutElement layout;
        public string message;
        public ItemData item; // กล่องได้ของ (null = ข้อความทั่วไป)
        public int count;
        public float timeLeft;
    }

    private readonly List<Toast> toasts = new List<Toast>();
    private readonly Queue<string> bannerQueue = new Queue<string>();

    private RectTransform toastStack;
    private RectTransform bannerRoot;
    private CanvasGroup bannerGroup;
    private TMP_Text bannerText;
    private LayoutElement bannerLayout;
    private float bannerTimeLeft;
    private static Sprite ribbonSprite;

    private void Awake()
    {
        // ป้องกันไม่ให้มีกล่องแจ้งเตือนซ้ำสองตัวในฉาก
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("NotificationUI: Duplicate instance found, destroying this one.");
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // ป้องกันการวางสคริปต์ผิดที่ (บนตัวกล่องเอง)
        if (windowRoot == gameObject)
        {
            Debug.LogWarning("NotificationUI: Do not put this script on the Window Root itself. Put it on its parent.", this);
        }
        else if (windowRoot != null)
        {
            windowRoot.SetActive(false);
        }

        if (messageText != null)
        {
            messageText.text = string.Empty;
        }

        BuildUI();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Update()
    {
        // [ผู้ใช้ 1 ธ.ค.] เฟรมแรกๆ ตอนเปิดเกมอาจยาวหลายวินาที (โหลดฉาก) → จำกัดต่อเฟรม ไม่งั้นแจ้งเตือนตอนเข้าเกมหายทันที
        float dt = Mathf.Min(Time.unscaledDeltaTime, maxCountdownPerFrame);

        for (int i = toasts.Count - 1; i >= 0; i--)
        {
            Toast toast = toasts[i];
            toast.timeLeft -= dt;
            if (toast.timeLeft <= 0f)
            {
                RemoveToast(i);
                continue;
            }
            toast.group.alpha = Mathf.Clamp01(toast.timeLeft / fadeTime);
        }

        UpdateBanner(dt);
    }

    // ---------- เรื่องทั่วไป: กล่องมุมซ้ายล่าง ----------

    // แสดงข้อความ (duration <= 0 คือใช้ค่าเริ่มต้น)
    public void Show(string message, float duration = -1f)
    {
        if (string.IsNullOrEmpty(message) || toastStack == null)
        {
            return;
        }

        float time = duration > 0f ? duration : defaultDuration;

        // ข้อความเดิมที่ยังแสดงอยู่ = ไม่เพิ่มกล่องซ้ำ นับเพิ่ม (x2, x3) แล้วต่อเวลา
        foreach (Toast existing in toasts)
        {
            if (existing.item == null && existing.message == message)
            {
                existing.count++;
                existing.text.text = $"{message} <color=#{ColorUtility.ToHtmlStringRGB(CozyTheme.MutedText)}>x{existing.count}</color>";
                existing.timeLeft = Mathf.Max(existing.timeLeft, time);
                existing.group.alpha = 1f;
                FitWidth(existing.text, existing.layout, toastMaxWidth, 28f);
                return;
            }
        }

        // เกินจำนวน = เอากล่องเก่าสุดออก
        while (toasts.Count >= maxToasts)
        {
            RemoveToast(0);
        }

        toasts.Add(CreateToast(message, time));
    }

    // ได้ของ: รูป + ชื่อ + จำนวน / กล่องของชนิดเดียวกันยังอยู่ = บวกจำนวนแล้วต่อเวลา
    public void ShowItem(ItemData item, int amount, string note)
    {
        if (item == null || amount <= 0 || toastStack == null) return;

        string message = string.IsNullOrEmpty(note) ? item.itemName : $"{item.itemName} ({note})";
        Toast toast = toasts.Find(t => t.item == item && t.message == message);
        if (toast == null)
        {
            while (toasts.Count >= maxToasts) RemoveToast(0);
            toast = CreateToast(message, defaultDuration, item.icon);
            toast.item = item;
            toast.count = 0;
            toasts.Add(toast);
        }

        toast.count += amount;
        toast.timeLeft = Mathf.Max(toast.timeLeft, defaultDuration);
        toast.group.alpha = 1f;
        toast.text.text = $"{message} <color=#{ColorUtility.ToHtmlStringRGB(CozyTheme.GainText)}><b>x{toast.count}</b></color>";
        FitWidth(toast.text, toast.layout, toastMaxWidth, 36f + (item.icon != null ? itemIconSize + 12f : 0f));
    }

    // ซ่อนทันทีทั้งหมด
    public void Hide()
    {
        for (int i = toasts.Count - 1; i >= 0; i--)
        {
            RemoveToast(i);
        }
        bannerQueue.Clear();
        bannerTimeLeft = 0f;
        if (bannerRoot != null) bannerRoot.gameObject.SetActive(false);
    }

    private Toast CreateToast(string message, float time, Sprite icon = null)
    {
        GameObject go = new GameObject("Toast", typeof(RectTransform));
        go.layer = gameObject.layer;
        go.transform.SetParent(toastStack, false);
        // กล่องใหม่อยู่ล่างสุด ดันกล่องเก่าขึ้นไปด้านบน
        go.transform.SetAsLastSibling();

        Image background = go.AddComponent<Image>();
        background.raycastTarget = false;
        CozyTheme.ApplySliced(background, CozyTheme.PanelSprite, Color.white);

        HorizontalLayoutGroup padding = go.AddComponent<HorizontalLayoutGroup>();
        padding.padding = new RectOffset(18, 18, 12, 12);
        padding.childAlignment = TextAnchor.MiddleLeft;
        padding.childControlWidth = true;
        padding.childControlHeight = true;
        padding.childForceExpandWidth = false;
        padding.spacing = 12f;
        padding.childForceExpandHeight = true;

        // ขนาดกล่อง: กองกล่อง (Vertical Layout) จัดให้ตามขนาดข้อความ

        CanvasGroup group = go.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        if (icon != null)
        {
            padding.padding = new RectOffset(14, 18, 8, 8);
            GameObject iconGo = new GameObject("Icon", typeof(RectTransform));
            iconGo.layer = gameObject.layer;
            iconGo.transform.SetParent(go.transform, false);
            Image image = iconGo.AddComponent<Image>();
            image.sprite = icon;
            image.preserveAspect = true;
            image.raycastTarget = false;
            LayoutElement iconLayout = iconGo.AddComponent<LayoutElement>();
            iconLayout.preferredWidth = itemIconSize;
            iconLayout.preferredHeight = itemIconSize;
        }

        TMP_Text text = CreateText(go.transform, "Text", toastFontSize, CozyTheme.Text, TextAlignmentOptions.MidlineLeft);
        text.text = message;
        LayoutElement layout = text.gameObject.AddComponent<LayoutElement>();
        FitWidth(text, layout, toastMaxWidth, 36f);

        return new Toast { root = go, group = group, text = text, layout = layout, message = message, count = 1, timeLeft = time };
    }

    private void RemoveToast(int index)
    {
        Toast toast = toasts[index];
        toasts.RemoveAt(index);
        if (toast.root != null)
        {
            Destroy(toast.root);
        }
    }

    // ---------- เรื่องใหญ่: ป้ายกลางจอด้านบน ----------

    public void ShowMajor(string message)
    {
        if (string.IsNullOrEmpty(message) || bannerRoot == null)
        {
            return;
        }

        bannerQueue.Enqueue(message);
        if (bannerTimeLeft <= 0f)
        {
            NextBanner();
        }
    }

    private void NextBanner()
    {
        if (bannerQueue.Count == 0)
        {
            bannerRoot.gameObject.SetActive(false);
            return;
        }

        bannerText.text = bannerQueue.Dequeue();
        FitWidth(bannerText, bannerLayout, bannerMaxWidth, 60f);
        bannerTimeLeft = bannerDuration;
        bannerGroup.alpha = 1f;
        bannerRoot.gameObject.SetActive(true);
    }

    private void UpdateBanner(float dt)
    {
        if (bannerTimeLeft <= 0f)
        {
            return;
        }

        bannerTimeLeft -= dt;
        if (bannerTimeLeft <= 0f)
        {
            NextBanner();
            return;
        }

        // ค่อยๆ ขึ้นตอนแรก ค่อยๆ จางตอนท้าย
        float shown = bannerDuration - bannerTimeLeft;
        bannerGroup.alpha = Mathf.Clamp01(Mathf.Min(shown / 0.2f, bannerTimeLeft / fadeTime));
    }

    // ---------- สร้าง UI ----------

    private void BuildUI()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            Debug.LogWarning("NotificationUI: No Canvas found above this object. Notifications will only appear in the Console.", this);
            return;
        }
        Transform parent = canvas.rootCanvas.transform;

        // กองกล่องมุมซ้ายล่าง
        GameObject stackGo = new GameObject("NotificationToasts", typeof(RectTransform));
        stackGo.layer = gameObject.layer;
        toastStack = stackGo.GetComponent<RectTransform>();
        toastStack.SetParent(parent, false);
        toastStack.SetAsLastSibling();
        toastStack.anchorMin = Vector2.zero;
        toastStack.anchorMax = Vector2.zero;
        toastStack.pivot = Vector2.zero;
        toastStack.anchoredPosition = toastMargin;

        VerticalLayoutGroup stackLayout = stackGo.AddComponent<VerticalLayoutGroup>();
        stackLayout.childAlignment = TextAnchor.LowerLeft;
        stackLayout.spacing = toastSpacing;
        stackLayout.childControlWidth = true;
        stackLayout.childControlHeight = true;
        stackLayout.childForceExpandWidth = false;
        stackLayout.childForceExpandHeight = false;

        ContentSizeFitter stackFitter = stackGo.AddComponent<ContentSizeFitter>();
        stackFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        stackFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // ป้ายกลางจอด้านบน
        GameObject bannerGo = new GameObject("NotificationBanner", typeof(RectTransform));
        bannerGo.layer = gameObject.layer;
        bannerRoot = bannerGo.GetComponent<RectTransform>();
        bannerRoot.SetParent(parent, false);
        bannerRoot.SetAsLastSibling();
        bannerRoot.anchorMin = new Vector2(0.5f, 1f);
        bannerRoot.anchorMax = new Vector2(0.5f, 1f);
        bannerRoot.pivot = new Vector2(0.5f, 1f);
        bannerRoot.anchoredPosition = new Vector2(0f, -bannerTopMargin);

        Image bannerImage = bannerGo.AddComponent<Image>();
        bannerImage.raycastTarget = false;
        if (ribbonSprite == null)
        {
            ribbonSprite = CozyTheme.MakeRounded(64, 14f, 2f, 4f, CozyTheme.Ribbon, CozyTheme.Wood, CozyTheme.Outline);
        }
        CozyTheme.ApplySliced(bannerImage, ribbonSprite, Color.white);

        HorizontalLayoutGroup bannerPadding = bannerGo.AddComponent<HorizontalLayoutGroup>();
        bannerPadding.padding = new RectOffset(40, 40, 16, 18);
        bannerPadding.childAlignment = TextAnchor.MiddleCenter;
        bannerPadding.childControlWidth = true;
        bannerPadding.childControlHeight = true;
        bannerPadding.childForceExpandWidth = true;
        bannerPadding.childForceExpandHeight = true;

        ContentSizeFitter bannerFitter = bannerGo.AddComponent<ContentSizeFitter>();
        bannerFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        bannerFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        bannerGroup = bannerGo.AddComponent<CanvasGroup>();
        bannerGroup.blocksRaycasts = false;
        bannerGroup.interactable = false;

        bannerText = CreateText(bannerGo.transform, "Text", bannerFontSize, CozyTheme.RibbonText, TextAlignmentOptions.Center);
        bannerText.fontStyle = FontStyles.Bold;
        bannerLayout = bannerText.gameObject.AddComponent<LayoutElement>();

        bannerGo.SetActive(false);
    }

    private TMP_Text CreateText(Transform parent, string name, float size, Color color, TextAlignmentOptions alignment)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = gameObject.layer;
        go.transform.SetParent(parent, false);

        TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
        if (CozyTheme.Font != null)
        {
            text.font = CozyTheme.Font;
        }
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        return text;
    }

    // ความกว้างตามข้อความ แต่ไม่เกิน maxWidth (ยาวกว่านั้นขึ้นบรรทัดใหม่)
    private static void FitWidth(TMP_Text text, LayoutElement layout, float maxWidth, float padding)
    {
        float wanted = text.GetPreferredValues(text.text, Mathf.Infinity, Mathf.Infinity).x + 2f;
        layout.preferredWidth = Mathf.Min(wanted, maxWidth - padding);
    }

    // ---------- ทางลัดให้ระบบอื่นเรียก ----------

    // เรื่องทั่วไป: พิมพ์ลง Console ด้วยเสมอ (ถ้าไม่มีกล่องในฉาก ก็ยังเห็นใน Console)
    public static void Post(string message, float duration = -1f)
    {
        Debug.Log($"Notification: {message}");
        if (Instance != null)
        {
            Instance.Show(message, duration);
        }
    }

    // ได้ของเข้ากระเป๋า (note = เช่น คุณภาพจาน)
    public static void PostItem(ItemData item, int amount, string note = "")
    {
        if (Instance != null)
        {
            Instance.ShowItem(item, amount, note);
        }
    }

    // เรื่องใหญ่: ป้ายกลางจอด้านบน
    public static void PostMajor(string message)
    {
        Debug.Log($"Notification (major): {message}");
        if (Instance != null)
        {
            Instance.ShowMajor(message);
        }
    }
}
