using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// [v2 งาน 3] หน้าต่าง "Fine Dining Invention!" ขึ้นหลังเข้านอน ก่อนหน้าสรุปวัน (MasteryTracker เรียกผ่าน DayEndScreens)
// - ไม่ต้องวางในฉาก: เรียก FineDiningInventionPopup.Show(...) แล้วสร้างตัวเองครั้งแรก (Canvas ของตัวเอง ลำดับวาด 900 ใต้ ScreenFader)
// - ไม่แตะ Canvas เดิม ไม่ต้องรัน Build ใดๆ / หน้าตาละเอียด (ภาพ เอฟเฟกต์) ขัดเกลาเฟส 4
// - ปิดด้วย คลิกปุ่ม / E / Enter / Space / Esc หลังเปิดไปแล้ว inputDelay วินาที (กันปุ่ม E ที่ใช้กดเตียง)
// - ใช้เวลาจริง (unscaled)
public class FineDiningInventionPopup : MonoBehaviour
{
    private const int SortingOrder = 900;

    private static FineDiningInventionPopup instance;

    [Header("Text")]
    [SerializeField] private string titleText = "Fine Dining Invention!";
    [Tooltip("{0} = จำนวนจานที่เสิร์ฟ, {1} = ชื่อเมนูต้นทาง")]
    [SerializeField] private string inspiredFormat = "Inspired by {0} servings of {1}.";
    [SerializeField] private string buttonText = "Wonderful!";
    [SerializeField] private string hintText = "[E] Continue";

    [Header("Look")]
    [SerializeField] private Color goldColor = new Color(1f, 0.835f, 0.29f, 1f);
    [SerializeField] private Color backdropColor = new Color(0f, 0f, 0f, 0.85f);
    [SerializeField] private Color panelColor = new Color(0.12f, 0.1f, 0.08f, 0.97f);
    [SerializeField] private Vector2 panelSize = new Vector2(760f, 480f);
    [SerializeField] private float iconSize = 160f;

    [Header("Input")]
    [Tooltip("รับปุ่มหลังเปิดหน้าต่างไปแล้วกี่วินาที (กัน E ที่ใช้กดเตียงปิดหน้าต่างทันที)")]
    [Min(0f)] [SerializeField] private float inputDelay = 0.5f;

    private GameObject root;
    private TextMeshProUGUI titleLabel;
    private TextMeshProUGUI nameLabel;
    private TextMeshProUGUI starsLabel;
    private TextMeshProUGUI inspiredLabel;
    private TextMeshProUGUI hintLabel;
    private Image iconImage;
    private Button closeButton;

    private Action onClosed;
    private float openedFor;
    private bool isOpen;

    public static bool IsOpen => instance != null && instance.isOpen;

    // เปิดหน้าต่าง: จาน Fine-dining, เมนูต้นทาง, จำนวนที่เสิร์ฟ, เรียกเมื่อปิด
    public static void Show(RecipeData fineDining, RecipeData baseRecipe, int served, Action closed)
    {
        if (instance == null)
        {
            GameObject go = new GameObject("FineDiningInventionPopup");
            instance = go.AddComponent<FineDiningInventionPopup>();
        }
        instance.Open(fineDining, baseRecipe, served, closed);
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
        if (instance == this) instance = null;
    }

    private void Open(RecipeData fineDining, RecipeData baseRecipe, int served, Action closed)
    {
        if (root == null) Build();

        // เปิดซ้อน = ปิดของเดิมก่อน (เรียก callback เดิมให้ครบ)
        if (isOpen) Close();

        onClosed = closed;
        isOpen = true;
        openedFor = 0f;

        string dishName = fineDining != null ? fineDining.recipeName : "???";
        string baseName = baseRecipe != null ? baseRecipe.recipeName : "your dishes";
        int stars = fineDining != null ? fineDining.Difficulty : RecipeData.MaxDifficulty;

        titleLabel.text = titleText;
        nameLabel.text = dishName;
        starsLabel.text = CookingSettings.Active != null ? CookingSettings.Active.Stars(stars) : new string('*', stars);
        inspiredLabel.text = string.Format(inspiredFormat, served, baseName);
        hintLabel.text = hintText;

        Sprite icon = fineDining != null && fineDining.dishItem != null ? fineDining.dishItem.icon : null;
        iconImage.sprite = icon;
        iconImage.color = icon != null ? Color.white : goldColor;
        iconImage.preserveAspect = icon != null;

        root.SetActive(true);
        Debug.Log($"FineDiningInventionPopup: Showing {dishName} (from {baseName}, {served} served).");
    }

    private void Update()
    {
        if (!isOpen) return;

        openedFor += Time.unscaledDeltaTime;
        // ช่วงหน่วงยังกดไม่ได้ แต่ไม่ทำปุ่มให้คล้ำ (ผู้ใช้) — ปุ่มเช็กเวลาเองใน HandleButton
        if (openedFor < inputDelay) return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;
        if (keyboard.eKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame ||
            keyboard.spaceKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)
        {
            Close();
        }
    }

    private void HandleButton()
    {
        if (isOpen && openedFor >= inputDelay) Close();
    }

    private void Close()
    {
        if (!isOpen) return;
        isOpen = false;
        if (root != null) root.SetActive(false);

        Action callback = onClosed;
        onClosed = null;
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
        Image backdrop = CreateImage("Backdrop", root.transform, backdropColor);
        Stretch(backdrop.rectTransform);

        // แผงกลาง
        Image panel = CreateImage("Panel", root.transform, panelColor);
        RectTransform panelRect = panel.rectTransform;
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = panelSize;
        Outline outline = panel.gameObject.AddComponent<Outline>();
        outline.effectColor = goldColor;
        outline.effectDistance = new Vector2(3f, -3f);

        float top = panelSize.y * 0.5f;
        titleLabel = CreateText("Title", panelRect, 44f, goldColor, FontStyles.Bold, new Vector2(0f, top - 50f), new Vector2(panelSize.x - 40f, 60f));

        iconImage = CreateImage("Icon", panelRect, goldColor);
        RectTransform iconRect = iconImage.rectTransform;
        iconRect.anchorMin = iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.sizeDelta = new Vector2(iconSize, iconSize);
        iconRect.anchoredPosition = new Vector2(0f, top - 100f - iconSize * 0.5f - 10f);

        float y = top - 100f - iconSize - 20f;
        nameLabel = CreateText("DishName", panelRect, 34f, Color.white, FontStyles.Bold, new Vector2(0f, y - 22f), new Vector2(panelSize.x - 40f, 48f));
        starsLabel = CreateText("Stars", panelRect, 28f, goldColor, FontStyles.Normal, new Vector2(0f, y - 62f), new Vector2(panelSize.x - 40f, 36f));
        inspiredLabel = CreateText("Inspired", panelRect, 24f, new Color(0.9f, 0.88f, 0.82f, 1f), FontStyles.Italic, new Vector2(0f, y - 98f), new Vector2(panelSize.x - 60f, 36f));

        // ปุ่ม
        Image buttonImage = CreateImage("Button", panelRect, goldColor);
        RectTransform buttonRect = buttonImage.rectTransform;
        buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
        buttonRect.pivot = new Vector2(0.5f, 0.5f);
        buttonRect.sizeDelta = new Vector2(240f, 56f);
        buttonRect.anchoredPosition = new Vector2(0f, -top + 62f);
        closeButton = buttonImage.gameObject.AddComponent<Button>();
        closeButton.targetGraphic = buttonImage;
        // สีปุ่มคงที่ทั้งตอนรอและตอนกดได้ (ไม่ใช้สี Disabled)
        ColorBlock colors = closeButton.colors;
        colors.disabledColor = colors.normalColor;
        closeButton.colors = colors;
        closeButton.onClick.AddListener(HandleButton);
        TextMeshProUGUI buttonLabel = CreateText("Label", buttonRect, 26f, new Color(0.15f, 0.1f, 0.05f, 1f), FontStyles.Bold, Vector2.zero, new Vector2(240f, 56f));
        buttonLabel.text = buttonText;

        hintLabel = CreateText("Hint", panelRect, 18f, new Color(1f, 1f, 1f, 0.55f), FontStyles.Normal, new Vector2(0f, -top + 20f), new Vector2(panelSize.x - 40f, 24f));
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
