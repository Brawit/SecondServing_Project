using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// [21 ธ.ค. ผู้ใช้เลือกแบบ B] การ์ดงานก่อสร้าง 1 ใบในหน้าต่างช่าง (ConstructionUI สร้างและส่งข้อมูลให้)
// - ซ้าย = ไอคอน / กลาง = ชื่อ + เลเวล, หลอดชื่อเสียง (ถ้างานนั้นใช้), สิ่งที่จะได้แบบเป็นนัย, สถานะ / ขวา = ราคา + เวลา + ปุ่ม Hire
// - การ์ดที่เลือก = พื้นเหลืองอ่อน + กรอบทอง / เมาส์ชี้หรือคลิกการ์ด = เลือก (ยังไม่จ้าง) / คลิกปุ่ม Hire = ถามยืนยัน
public class ConstructionCardUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    // ข้อมูลที่จะแสดงบนการ์ด 1 ใบ
    public class Data
    {
        public ConstructionProject project; // งานที่จ้างได้ (null = อัปเกรดครบแล้ว)
        public Sprite icon;
        public string title;
        public string level;
        public string description;
        public bool showReputation;
        public int reputation;
        public int reputationMax;
        public string status;
        public bool canHire;
        public string cost;
        public string time;
        public string button;
    }

    private static readonly Color SelectedTint = new Color(1f, 0.93f, 0.74f, 1f);

    private const float IconBoxSize = 92f;
    private const float IconSize = 64f;
    private const float SideWidth = 160f;
    private const float BarHeight = 16f;
    private const float ButtonHeight = 46f;

    private Image background;
    private Image frame;
    private Image icon;
    private TMP_Text titleText;
    private GameObject reputationGroup;
    private TMP_Text reputationText;
    private RectTransform reputationFill;
    private TMP_Text descriptionText;
    private TMP_Text statusText;
    private TMP_Text costText;
    private TMP_Text timeText;
    private Button hireButton;
    private Image hireImage;
    private TMP_Text hireLabel;

    public Data Current { get; private set; }
    public bool IsPointerInside { get; private set; }

    public event Action<ConstructionCardUI> OnHovered;
    public event Action<ConstructionCardUI> OnClicked;
    public event Action<ConstructionCardUI> OnHireClicked;

    private void OnDisable()
    {
        IsPointerInside = false;
    }

    // ---------- สร้าง ----------

    public static ConstructionCardUI Create(Transform parent)
    {
        Image image = CozyUIFactory.MakeImage(parent, "ConstructionCard", CozyTheme.SlotSprite, Color.white, true);
        ConstructionCardUI card = image.gameObject.AddComponent<ConstructionCardUI>();
        card.background = image;
        card.Build();
        return card;
    }

    private void Build()
    {
        HorizontalLayoutGroup row = gameObject.AddComponent<HorizontalLayoutGroup>();
        row.padding = new RectOffset(16, 16, 14, 14);
        row.spacing = 16f;
        row.childAlignment = TextAnchor.UpperLeft;
        row.childControlWidth = true;
        row.childControlHeight = true;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;

        BuildIcon();
        BuildInfo();
        BuildSide();

        // กรอบทองตอนเลือก (ลอยทับ ไม่อยู่ใน layout)
        frame = CozyUIFactory.MakeImage(transform, "SelectedFrame", CozyTheme.FrameSprite, CozyTheme.Highlight, false);
        frame.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        CozyUIFactory.Stretch(frame.rectTransform, 0f, 0f, 0f, 0f);
        frame.enabled = false;
    }

    private void BuildIcon()
    {
        Image box = CozyUIFactory.MakeImage(transform, "IconBox", CozyTheme.InsetSprite, CozyTheme.PaperDark, false);
        LayoutElement size = box.gameObject.AddComponent<LayoutElement>();
        size.minWidth = size.preferredWidth = IconBoxSize;
        size.minHeight = size.preferredHeight = IconBoxSize;

        RectTransform iconRect = CozyUIFactory.MakeRect(box.transform, "Icon");
        iconRect.anchorMin = iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.sizeDelta = new Vector2(IconSize, IconSize);
        icon = iconRect.gameObject.AddComponent<Image>();
        icon.preserveAspect = true;
        icon.raycastTarget = false;
    }

    private void BuildInfo()
    {
        VerticalLayoutGroup info = MakeColumn("Info", 6f, TextAnchor.UpperLeft);
        info.childForceExpandWidth = true;
        LayoutElement size = info.gameObject.AddComponent<LayoutElement>();
        size.minWidth = 0f;
        size.preferredWidth = 0f; // กว้างเท่าที่เหลือ ข้อความยาว = ตัดบรรทัด ไม่ดันการ์ด
        size.flexibleWidth = 1f;

        titleText = CozyUIFactory.MakeText(info.transform, "Title", 26f, CozyTheme.Text, TextAlignmentOptions.TopLeft, true);

        // หลอดชื่อเสียง
        VerticalLayoutGroup rep = MakeColumn("Reputation", 3f, TextAnchor.UpperLeft);
        rep.transform.SetParent(info.transform, false);
        rep.childForceExpandWidth = true;
        reputationGroup = rep.gameObject;
        reputationText = CozyUIFactory.MakeText(rep.transform, "ReputationText", 18f, CozyTheme.Text, TextAlignmentOptions.TopLeft, false);
        Image bar = CozyUIFactory.MakeImage(rep.transform, "Bar", CozyTheme.BarBackSprite, Color.white, false);
        LayoutElement barSize = bar.gameObject.AddComponent<LayoutElement>();
        barSize.minHeight = barSize.preferredHeight = BarHeight;
        Image fill = CozyUIFactory.MakeImage(bar.transform, "Fill", CozyTheme.BarFillSprite, CozyTheme.Ribbon, false);
        fill.pixelsPerUnitMultiplier = 2f; // มุมโค้งเล็กลงให้พอดีหลอดเตี้ย
        reputationFill = fill.rectTransform;
        CozyUIFactory.Stretch(reputationFill, 2f, 0f, 2f, 2f);

        descriptionText = CozyUIFactory.MakeText(info.transform, "Description", 19f, CozyTheme.Text, TextAlignmentOptions.TopLeft, true);
        statusText = CozyUIFactory.MakeText(info.transform, "Status", 19f, CozyTheme.GainText, TextAlignmentOptions.TopLeft, true);
    }

    private void BuildSide()
    {
        VerticalLayoutGroup side = MakeColumn("Side", 6f, TextAnchor.UpperRight);
        side.childForceExpandWidth = true;
        LayoutElement size = side.gameObject.AddComponent<LayoutElement>();
        size.minWidth = size.preferredWidth = SideWidth;

        costText = CozyUIFactory.MakeText(side.transform, "Cost", 24f, CozyTheme.MoneyText, TextAlignmentOptions.TopRight, false);
        timeText = CozyUIFactory.MakeText(side.transform, "Time", 18f, CozyTheme.Text, TextAlignmentOptions.TopRight, false);

        hireButton = CozyUIFactory.MakeButton(side.transform, "HireButton", "", CozyUIFactory.ButtonGreen, CozyTheme.RibbonText, 22f, out hireLabel);
        hireImage = hireButton.GetComponent<Image>();
        LayoutElement buttonSize = hireButton.gameObject.AddComponent<LayoutElement>();
        buttonSize.minHeight = buttonSize.preferredHeight = ButtonHeight;
        hireButton.onClick.AddListener(() => OnHireClicked?.Invoke(this));
    }

    private VerticalLayoutGroup MakeColumn(string columnName, float spacing, TextAnchor align)
    {
        VerticalLayoutGroup column = CozyUIFactory.MakeRect(transform, columnName).gameObject.AddComponent<VerticalLayoutGroup>();
        column.spacing = spacing;
        column.childAlignment = align;
        column.childControlWidth = true;
        column.childControlHeight = true;
        column.childForceExpandWidth = false;
        column.childForceExpandHeight = false;
        return column;
    }

    // ---------- แสดงผล ----------

    public void Show(Data data)
    {
        Current = data;
        if (data == null) return;

        icon.sprite = data.icon;
        icon.enabled = data.icon != null;

        titleText.text = $"{data.title}  <size=75%><color={CozyTheme.Hex(CozyTheme.MutedText)}>{data.level}</color></size>";

        reputationGroup.SetActive(data.showReputation);
        if (data.showReputation)
        {
            int max = Mathf.Max(1, data.reputationMax);
            float ratio = Mathf.Clamp01((float)data.reputation / max);
            reputationText.text = $"Reputation  {data.reputation:N0} / {max:N0}";
            reputationFill.anchorMax = new Vector2(ratio, 1f);
            reputationFill.offsetMax = new Vector2(-2f, -2f);
            reputationFill.gameObject.SetActive(ratio > 0.02f); // หลอดเกือบว่าง = ไม่วาด กันภาพมุมโค้งบิด
        }

        SetOptional(descriptionText, data.description);
        SetOptional(statusText, data.status);
        statusText.color = data.canHire ? CozyTheme.GainText : CozyTheme.LossText;
        SetOptional(costText, data.cost);
        SetOptional(timeText, data.time);

        hireLabel.text = data.button;
        hireLabel.color = data.canHire ? CozyTheme.RibbonText : CozyTheme.MutedText;
        hireImage.color = data.canHire ? CozyUIFactory.ButtonGreen : CozyUIFactory.ButtonTan;
        hireButton.interactable = data.canHire;
    }

    public void SetSelected(bool selected)
    {
        frame.enabled = selected;
        background.color = selected ? SelectedTint : Color.white;
    }

    // ข้อความว่าง = ซ่อนทั้งบรรทัด (ไม่เหลือช่องว่าง)
    private static void SetOptional(TMP_Text text, string value)
    {
        bool show = !string.IsNullOrEmpty(value);
        text.gameObject.SetActive(show);
        if (show) text.text = value;
    }

    // ---------- เมาส์ ----------

    public void OnPointerEnter(PointerEventData eventData)
    {
        IsPointerInside = true;
        OnHovered?.Invoke(this);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        IsPointerInside = false;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left) OnClicked?.Invoke(this);
    }
}
