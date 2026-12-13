using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// [2.7] สีและขนาดของหน้าสรุปวันแบบ cozy (ตั้งใน Inspector ของ DaySummaryUI / ขัดเกลาต่อเฟส 4)
[Serializable]
public class CozySummaryStyle
{
    [Header("Window")]
    public Color backdrop = new Color(0.1f, 0.06f, 0.03f, 0.55f);
    public Color outline = new Color(0.353f, 0.227f, 0.141f, 1f);   // ขอบนอกสุด น้ำตาลเข้ม
    public Color frame = new Color(0.545f, 0.369f, 0.235f, 1f);     // กรอบไม้
    public Color paper = new Color(0.969f, 0.925f, 0.839f, 1f);     // กระดาษครีม
    public Color ribbon = new Color(0.788f, 0.467f, 0.247f, 1f);    // ริบบิ้นหัว + ปุ่ม
    public Color ribbonText = new Color(1f, 0.965f, 0.902f, 1f);

    [Header("Text")]
    public Color text = new Color(0.29f, 0.196f, 0.133f, 1f);
    public Color mutedText = new Color(0.541f, 0.416f, 0.314f, 1f);
    public Color moneyText = new Color(0.643f, 0.384f, 0.122f, 1f); // ยอดรวม / ได้ตอนนี้ (Box)
    public Color gainText = new Color(0.373f, 0.541f, 0.184f, 1f);  // ชื่อเสียง +N
    public Color barFullText = new Color(0.788f, 0.467f, 0.247f, 1f);

    [Header("Rows")]
    public Color rowHover = new Color(0.937f, 0.863f, 0.722f, 1f);
    public Color rowStripe = new Color(0.941f, 0.886f, 0.776f, 1f); // แถวสลับสีในหน้ารายละเอียด
    public Color separator = new Color(0.788f, 0.655f, 0.486f, 1f);
    public Color barBack = new Color(0.902f, 0.824f, 0.678f, 1f);
    public Color barFill = new Color(0.878f, 0.663f, 0.29f, 1f);

    [Header("Reputation Bar Animation")]
    [Tooltip("รอกี่วินาทีหลังเปิดหน้าต่างก่อนหลอดเริ่มเติม")]
    [Min(0f)] public float barFillDelay = 0.35f;

    [Tooltip("หลอดเติมจากค่าหน้าสรุปครั้งก่อนถึงค่าตอนนี้ภายในกี่วินาที (0 = ไม่เล่น แสดงค่าตอนนี้เลย)")]
    [Min(0f)] public float barFillDuration = 1f;

    [Header("Category Dots (ตามลำดับ Dishes, Forage, Garden, Sea, Ranch, Hunt, Processed, Import, Other)")]
    public Color[] categoryColors =
    {
        new Color(0.851f, 0.451f, 0.29f, 1f),  // Dishes
        new Color(0.478f, 0.639f, 0.29f, 1f),  // Forage
        new Color(0.851f, 0.722f, 0.29f, 1f),  // Garden
        new Color(0.29f, 0.561f, 0.788f, 1f),  // Sea
        new Color(0.788f, 0.541f, 0.353f, 1f), // Ranch
        new Color(0.604f, 0.353f, 0.604f, 1f), // Hunt
        new Color(0.69f, 0.478f, 0.29f, 1f),   // Processed
        new Color(0.353f, 0.639f, 0.604f, 1f), // Import
        new Color(0.604f, 0.541f, 0.478f, 1f)  // Other
    };
    public Color tipsColor = new Color(0.788f, 0.604f, 0.29f, 1f);

    [Header("Size")]
    [Min(400f)] public float windowWidth = 720f;
    [Min(24f)] public float rowHeight = 42f;
    [Min(10f)] public float titleSize = 32f;
    [Min(10f)] public float rowTextSize = 24f;
    [Min(10f)] public float smallTextSize = 18f;

    [Header("Detail Page")]
    [Tooltip("ความสูงหน้าต่างตอนเปิดหน้ารายละเอียด (รายการยาวกว่านี้ = เลื่อนได้)")]
    [Min(400f)] public float detailHeight = 760f;
    [Min(20f)] public float detailRowHeight = 36f;
    [Min(10f)] public float detailTextSize = 21f;

    // สีจุดของหัวข้อ (ช่องไม่พอ = สีเทา)
    public Color CategoryColor(SaleCategory category)
    {
        int index = (int)category;
        if (categoryColors != null && index >= 0 && index < categoryColors.Length) return categoryColors[index];
        return new Color(0.6f, 0.55f, 0.5f, 1f);
    }
}

// [2.7] ข้อความของหน้าสรุปวันแบบ cozy (ตั้งใน Inspector ของ DaySummaryUI)
[Serializable]
public class CozySummaryText
{
    public string tipsLabel = "Tips";
    public string totalLabel = "Total today";
    [Tooltip("{0} = เงินที่ได้ไปแล้วระหว่างวัน")]
    public string alreadyReceivedFormat = "Already received {0}";
    [Tooltip("{0} = เงินที่ได้ตอนนี้ (กล่องขาย)")]
    public string receivedNowFormat = "Received now {0}";
    public string noSalesLine = "No sales today.";
    public string customersLabel = "Customers";
    [Tooltip("{0} = ลูกค้าที่ได้กิน, {1} = ลูกค้าที่เดินออก")]
    public string customersFormat = "{0} served  ·  {1} left";
    public string reputationLabel = "Reputation";
    [Tooltip("{0} = เลเวลร้าน")]
    public string levelFormat = "Shop Lv {0}";
    [Tooltip("{0} = ชื่อเสียงในหลอด, {1} = ขนาดหลอด")]
    public string barFormat = "{0:N0} / {1:N0}";
    public string moneyLabel = "Money";
    public string continueLabel = "Continue";
    public string continueHint = "Space to continue";
    public string barFullLine = "Reputation bar is full! Visit the builder to upgrade your shop.";

    [Header("Detail Page")]
    public string itemHeader = "Item";
    public string priceHeader = "Price";
    public string qtyHeader = "Qty";
    public string rowTotalHeader = "Total";
    [Tooltip("{0} = จำนวน")]
    public string qtyFormat = "×{0}";
    public string tipsDetailLine = "From happy customers";
    public string backLabel = "Back";
    public string backHint = "Esc to go back";
}

// [2.7] หน้าต่างสรุปวันแบบ cozy สร้างด้วยโค้ดทั้งหมด (Canvas ของตัวเอง ไม่แตะ Canvas เดิม ไม่ต้องรัน Build ใดๆ)
// DaySummaryUI เป็นคนสร้าง / เปิด / ปิด และรับปุ่มคีย์บอร์ด
// 2 หน้าในหน้าต่างเดียว: หน้าหลัก (หัวข้อรายได้ ชื่อเสียง เงิน) / หน้ารายละเอียด (ทุกหัวข้อเรียงต่อกัน เลื่อนได้)
public class CozySummaryWindow : MonoBehaviour
{
    private const int SortingOrder = 900; // ใต้ ConfirmDialog (910)
    private const float BorderOutline = 4f;
    private const float BorderFrame = 8f;
    private const float SidePadding = 30f;
    private const float TopPadding = 52f;
    private const float BottomPadding = 22f;
    private const float FooterHeight = 58f + 28f; // ปุ่ม + บรรทัดบอกปุ่ม

    // ภาพมุมโค้ง/วงกลมที่สร้างด้วยโค้ด (ใช้ร่วมกันทั้งเกม สร้างครั้งเดียว)
    private static Sprite roundedSprite;
    private static Sprite circleSprite;

    // คลิกปุ่ม Continue
    public event Action OnContinueClicked;

    // คลิกแถวหัวข้อในหน้าหลัก (DaySummaryUI เปิดหน้ารายละเอียด)
    public event Action<SaleCategory> OnCategoryClicked;

    // คลิกปุ่ม Back ในหน้ารายละเอียด
    public event Action OnBackClicked;

    private CozySummaryStyle style;
    private CozySummaryText texts;
    private TMP_FontAsset font;

    private GameObject canvasRoot;
    private RectTransform windowRect;
    private RectTransform contentRect;
    private TextMeshProUGUI titleLabel;

    // 2 หน้า
    private RectTransform mainPage;
    private RectTransform detailPage;
    private float mainHeight;
    private DaySummaryData currentData;

    // ตอนสร้างเนื้อหา: แถวใหม่ไปอยู่ใต้ parent นี้ ที่ระยะ cursorY จากขอบบน เว้นซ้ายขวา sidePadding
    private RectTransform rowParent;
    private float cursorY;
    private float sidePadding = SidePadding;

    // หลอดชื่อเสียงที่ค่อยๆ เติม
    private RectTransform barFillRect;
    private Image barFillImage;
    private TextMeshProUGUI barNumber;
    private int barFrom;
    private int barTo;
    private int barSize;
    private float barElapsed;
    private bool barAnimating;

    // หน้ารายละเอียด: เลื่อน + ตำแหน่งหัวข้อ
    private ScrollRect detailScroll;
    private float detailViewportHeight;
    private float detailContentHeight;
    private readonly Dictionary<SaleCategory, float> sectionY = new Dictionary<SaleCategory, float>();

    public bool IsVisible => canvasRoot != null && canvasRoot.activeSelf;

    // ตอนนี้เปิดหน้ารายละเอียดอยู่ไหม (DaySummaryUI ใช้ตัดสินปุ่ม Esc / Space)
    public bool IsShowingDetails => IsVisible && detailPage != null && detailPage.gameObject.activeSelf;

    // ---------- สร้าง ----------

    public static CozySummaryWindow Create(CozySummaryStyle style, CozySummaryText texts, TMP_FontAsset font)
    {
        GameObject go = new GameObject("CozySummaryWindow");
        CozySummaryWindow window = go.AddComponent<CozySummaryWindow>();
        window.style = style ?? new CozySummaryStyle();
        window.texts = texts ?? new CozySummaryText();
        window.font = font != null ? font : TMP_Settings.defaultFontAsset;
        window.Build();
        window.Hide();
        return window;
    }

    private void Build()
    {
        EnsureSprites();

        canvasRoot = new GameObject("Canvas", typeof(RectTransform));
        canvasRoot.transform.SetParent(transform, false);

        Canvas canvas = canvasRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = SortingOrder;

        CanvasScaler scaler = canvasRoot.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasRoot.AddComponent<GraphicRaycaster>();

        // พื้นมืดเต็มจอ (บังคลิกข้างใต้)
        Image backdrop = CreateImage("Backdrop", canvasRoot.transform, style.backdrop, null);
        backdrop.raycastTarget = true;
        Stretch(backdrop.rectTransform, 0f);

        // หน้าต่าง: ขอบนอก → กรอบไม้ → กระดาษ
        Image outline = CreateImage("Window", canvasRoot.transform, style.outline, roundedSprite);
        windowRect = outline.rectTransform;
        windowRect.anchorMin = windowRect.anchorMax = new Vector2(0.5f, 0.5f);
        windowRect.pivot = new Vector2(0.5f, 0.5f);

        Image frame = CreateImage("Frame", windowRect, style.frame, roundedSprite);
        Stretch(frame.rectTransform, BorderOutline);

        Image paper = CreateImage("Paper", windowRect, style.paper, roundedSprite);
        Stretch(paper.rectTransform, BorderFrame);

        contentRect = CreateRect("Content", paper.transform);
        Stretch(contentRect, 0f);

        // ริบบิ้นหัว (คร่อมขอบบน)
        Image ribbonOutline = CreateImage("Ribbon", windowRect, style.frame, roundedSprite);
        RectTransform ribbonRect = ribbonOutline.rectTransform;
        ribbonRect.anchorMin = ribbonRect.anchorMax = new Vector2(0.5f, 1f);
        ribbonRect.pivot = new Vector2(0.5f, 0.5f);
        ribbonRect.sizeDelta = new Vector2(380f, 64f);
        ribbonRect.anchoredPosition = new Vector2(0f, 6f);

        Image ribbonFill = CreateImage("Fill", ribbonRect, style.ribbon, roundedSprite);
        Stretch(ribbonFill.rectTransform, 4f);

        titleLabel = CreateText("Title", ribbonRect, style.titleSize, style.ribbonText, FontStyles.Bold, TextAlignmentOptions.Center);
        Stretch(titleLabel.rectTransform, 6f);
    }

    // ---------- เปิด / ปิด / สลับหน้า ----------

    // เปิดหน้าหลัก (สร้างเนื้อหาใหม่ทั้งหมด + หลอดชื่อเสียงเริ่มเติม) / หน้ารายละเอียดสร้างตอนคลิกครั้งแรก
    public void ShowMain(DaySummaryData data, string title, string subtitle)
    {
        if (data == null)
        {
            return;
        }

        ClearContent();
        currentData = data;
        titleLabel.text = title;

        mainPage = CreateRect("MainPage", contentRect);
        Stretch(mainPage, 0f);
        BeginRows(mainPage, TopPadding, SidePadding);
        BuildMainPage(data, subtitle);
        mainHeight = cursorY + BottomPadding + BorderFrame * 2f;

        SetWindowHeight(mainHeight);
        canvasRoot.SetActive(true);

        // หลอดเริ่มเติมหลังเปิดหน้าต่าง (ค่าเท่าเดิม หรือปิดแอนิเมชัน = แสดงค่าตอนนี้เลย)
        barElapsed = 0f;
        barAnimating = barFillRect != null && barFrom != barTo && style.barFillDuration > 0f;
        SetBar(barAnimating ? barFrom : barTo);
    }

    // เปิดหน้ารายละเอียด แล้วเลื่อนไปที่หัวข้อนี้
    public void ShowDetails(SaleCategory focus)
    {
        if (currentData == null || mainPage == null)
        {
            return;
        }

        if (detailPage == null)
        {
            detailPage = CreateRect("DetailPage", contentRect);
            Stretch(detailPage, 0f);
            BuildDetailPage(currentData);
        }

        mainPage.gameObject.SetActive(false);
        detailPage.gameObject.SetActive(true);
        SetWindowHeight(style.detailHeight);
        ScrollTo(focus);
    }

    // กลับหน้าหลัก (ไม่สร้างใหม่ หลอดไม่เล่นซ้ำ)
    public void ShowMainPage()
    {
        if (mainPage == null)
        {
            return;
        }

        if (detailPage != null) detailPage.gameObject.SetActive(false);
        mainPage.gameObject.SetActive(true);
        SetWindowHeight(mainHeight);
    }

    public void Hide()
    {
        if (canvasRoot != null)
        {
            canvasRoot.SetActive(false);
        }
    }

    // ---------- หน้าหลัก ----------

    private void BuildMainPage(DaySummaryData data, string subtitle)
    {
        AddCenteredLine(subtitle, style.smallTextSize, style.mutedText, 32f);
        AddSpace(6f);

        // ---- หัวข้อรายได้ ----
        bool anySales = false;
        foreach (SaleCategory category in DaySales.OrderedCategories)
        {
            int total = DaySales.TotalOf(data.Sales, category);
            if (total <= 0) continue;

            anySales = true;
            SaleCategory clicked = category;
            AddMoneyRow(DaySales.CategoryLabel(category), total, style.CategoryColor(category), () => OnCategoryClicked?.Invoke(clicked));
        }

        if (data.Tips > 0)
        {
            anySales = true;
            AddMoneyRow(texts.tipsLabel, data.Tips, style.tipsColor, null);
        }

        if (!anySales)
        {
            AddCenteredLine(texts.noSalesLine, style.rowTextSize, style.mutedText, style.rowHeight);
        }

        AddSeparator();

        // ---- ยอดรวม ----
        int already = DaySales.TotalReceived(data.Sales, true) + Mathf.Max(0, data.Tips);
        int now = DaySales.TotalReceived(data.Sales, false);
        AddTwoColumnRow(Bold(texts.totalLabel), Colored(Bold(PlayerWallet.Format(already + now)), style.moneyText), style.rowTextSize + 2f, style.rowHeight);

        if (already + now > 0)
        {
            string line = string.Format(texts.alreadyReceivedFormat, PlayerWallet.Format(already))
                + "  ·  " + Colored(string.Format(texts.receivedNowFormat, PlayerWallet.Format(now)), style.moneyText);
            AddLeftLine(line, style.smallTextSize, style.mutedText, 28f);
        }

        AddSeparator();

        // ---- ลูกค้า ----
        if (data.OpenedShop)
        {
            AddTwoColumnRow(texts.customersLabel, string.Format(texts.customersFormat, data.DishesSold, data.CustomersLeft), style.rowTextSize, style.rowHeight);
        }

        // ---- ชื่อเสียง ----
        if (data.BarSize > 0)
        {
            string left = texts.reputationLabel + (data.ReputationGained > 0 ? "  " + Colored("+" + data.ReputationGained.ToString("N0"), style.gainText) : string.Empty);
            AddTwoColumnRow(left, string.Format(texts.levelFormat, data.ShopLevel), style.rowTextSize, style.rowHeight);
            AddReputationBar(data.Reputation, data.BarSize, data.ReputationBefore);
        }

        if (data.BarFull && !string.IsNullOrEmpty(texts.barFullLine))
        {
            AddCenteredLine(texts.barFullLine, style.smallTextSize, style.barFullText, 30f);
        }

        // ---- เงินรวม ----
        AddTwoColumnRow(texts.moneyLabel, Bold(PlayerWallet.Format(data.Money)), style.rowTextSize, style.rowHeight);

        // ---- ปุ่ม ----
        AddSpace(12f);
        AddButton("ContinueButton", texts.continueLabel, () => OnContinueClicked?.Invoke());
        AddCenteredLine(texts.continueHint, style.smallTextSize, style.mutedText, 28f);
    }

    // ---------- หน้ารายละเอียด ----------

    // หัวคอลัมน์ (คงที่) + รายการทุกหัวข้อ (เลื่อนได้) + ปุ่ม Back (คงที่ด้านล่าง)
    private void BuildDetailPage(DaySummaryData data)
    {
        float paperHeight = style.detailHeight - BorderFrame * 2f;

        // ---- หัวคอลัมน์ ----
        BeginRows(detailPage, TopPadding, SidePadding);
        RectTransform header = NextRow(30f);
        AddColumns(header, texts.itemHeader, texts.priceHeader, texts.qtyHeader, texts.rowTotalHeader, style.smallTextSize, style.mutedText, FontStyles.Bold);
        AddSeparator();
        float listTop = cursorY;

        // ---- พื้นที่เลื่อน ----
        float listBottom = FooterHeight + BottomPadding + 8f;
        detailViewportHeight = Mathf.Max(60f, paperHeight - listTop - listBottom);

        RectTransform scrollArea = CreateRect("ScrollArea", detailPage);
        scrollArea.anchorMin = new Vector2(0f, 1f);
        scrollArea.anchorMax = new Vector2(1f, 1f);
        scrollArea.pivot = new Vector2(0.5f, 1f);
        scrollArea.offsetMin = new Vector2(SidePadding, -listTop - detailViewportHeight);
        scrollArea.offsetMax = new Vector2(-SidePadding, -listTop);

        // viewport: ตัดส่วนที่เลยออกไป + Image ใส ให้ล้อเมาส์โดน
        Image viewportImage = CreateImage("Viewport", scrollArea, new Color(1f, 1f, 1f, 0f), null);
        viewportImage.raycastTarget = true;
        RectTransform viewport = viewportImage.rectTransform;
        Stretch(viewport, 0f);
        viewport.offsetMax = new Vector2(-14f, 0f); // เว้นที่ให้แถบเลื่อน
        viewport.gameObject.AddComponent<RectMask2D>();

        RectTransform list = CreateRect("List", viewport);
        list.anchorMin = new Vector2(0f, 1f);
        list.anchorMax = new Vector2(1f, 1f);
        list.pivot = new Vector2(0.5f, 1f);
        list.anchoredPosition = Vector2.zero;

        BeginRows(list, 0f, 0f);
        BuildDetailSections(data);
        detailContentHeight = cursorY + 6f;
        list.sizeDelta = new Vector2(0f, detailContentHeight);

        Scrollbar scrollbar = CreateScrollbar(scrollArea);

        detailScroll = scrollArea.gameObject.AddComponent<ScrollRect>();
        detailScroll.viewport = viewport;
        detailScroll.content = list;
        detailScroll.horizontal = false;
        detailScroll.vertical = true;
        detailScroll.movementType = ScrollRect.MovementType.Clamped;
        detailScroll.scrollSensitivity = 30f;
        detailScroll.verticalScrollbar = scrollbar;
        detailScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

        // ---- ปุ่ม Back (ด้านล่าง) ----
        BeginRows(detailPage, paperHeight - FooterHeight - BottomPadding, SidePadding);
        AddButton("BackButton", texts.backLabel, () => OnBackClicked?.Invoke());
        AddCenteredLine(texts.backHint, style.smallTextSize, style.mutedText, 28f);
    }

    // ทุกหัวข้อที่มีรายได้ เรียงตามลำดับหัวข้อ / ในหัวข้อเรียงราคารวมมากไปน้อย
    private void BuildDetailSections(DaySummaryData data)
    {
        sectionY.Clear();
        List<SaleRecord> rows = new List<SaleRecord>();

        foreach (SaleCategory category in DaySales.OrderedCategories)
        {
            int total = DaySales.TotalOf(data.Sales, category);
            if (total <= 0) continue;

            sectionY[category] = cursorY;
            AddSectionHeader(DaySales.CategoryLabel(category), total, style.CategoryColor(category));

            rows.Clear();
            foreach (SaleRecord record in data.Sales)
            {
                if (record.Item != null && record.Amount > 0 && DaySales.CategoryOf(record.Item) == category) rows.Add(record);
            }
            rows.Sort((a, b) =>
            {
                int byTotal = b.Total.CompareTo(a.Total);
                return byTotal != 0 ? byTotal : string.Compare(a.Item.itemName, b.Item.itemName, StringComparison.Ordinal);
            });

            for (int i = 0; i < rows.Count; i++)
            {
                AddDetailRow(rows[i], i % 2 == 1);
            }

            AddSpace(8f);
        }

        // ทิป = หัวข้อเดียว ไม่มีรายการ
        if (data.Tips > 0)
        {
            AddSectionHeader(texts.tipsLabel, data.Tips, style.tipsColor);
            RectTransform row = NextRow(style.detailRowHeight);
            TextMeshProUGUI line = CreateText("TipsLine", row, style.detailTextSize, style.mutedText, FontStyles.Italic, TextAlignmentOptions.Left);
            SetHorizontal(line.rectTransform, 12f, 12f);
            line.text = texts.tipsDetailLine;
        }
    }

    // หัวข้อในหน้ารายละเอียด: จุดสี + ชื่อ + ยอดหัวข้อ
    private void AddSectionHeader(string label, int total, Color dotColor)
    {
        RectTransform row = NextRow(style.rowHeight);

        Image dot = CreateImage("Dot", row, dotColor, circleSprite);
        RectTransform dotRect = dot.rectTransform;
        dotRect.anchorMin = dotRect.anchorMax = new Vector2(0f, 0.5f);
        dotRect.pivot = new Vector2(0.5f, 0.5f);
        dotRect.sizeDelta = new Vector2(14f, 14f);
        dotRect.anchoredPosition = new Vector2(12f, 0f);

        TextMeshProUGUI left = CreateText("Label", row, style.rowTextSize, style.text, FontStyles.Bold, TextAlignmentOptions.Left);
        SetHorizontal(left.rectTransform, 30f, 200f);
        left.text = label;

        TextMeshProUGUI right = CreateText("Total", row, style.rowTextSize, style.text, FontStyles.Bold, TextAlignmentOptions.Right);
        SetHorizontal(right.rectTransform, 200f, 12f);
        right.text = PlayerWallet.Format(total);
    }

    // แถวของ 1 รายการ: ชื่อ (+ ป้ายที่ขาย) · ราคาต่อชิ้น · จำนวน · ราคารวม
    private void AddDetailRow(SaleRecord record, bool stripe)
    {
        RectTransform row = NextRow(style.detailRowHeight);

        if (stripe)
        {
            Image back = CreateImage("Stripe", row, style.rowStripe, roundedSprite);
            back.pixelsPerUnitMultiplier = 2.5f;
            Stretch(back.rectTransform, 0f);
        }

        // ป้ายที่ขาย: Restaurant / Store = สีจาง (ได้เงินไปแล้ว) / Box = สีทอง (ได้ตอนนี้)
        Color tagColor = record.IsAlreadyReceived ? style.mutedText : style.moneyText;
        string tag = $"<size=78%>{Colored(DaySales.ChannelLabel(record.Channel), tagColor)}</size>";
        string name = DaySales.DisplayName(record, true) + "   " + tag;

        AddColumns(row, name, record.UnitPrice.ToString("N0"), string.Format(texts.qtyFormat, record.Amount), record.Total.ToString("N0"), style.detailTextSize, style.text, FontStyles.Normal);
    }

    // 4 คอลัมน์: ชื่อ (ชิดซ้าย) · ราคา · จำนวน · รวม (ชิดขวา)
    private void AddColumns(RectTransform row, string name, string price, string qty, string total, float size, Color color, FontStyles fontStyle)
    {
        TextMeshProUGUI nameText = CreateText("Name", row, size, color, fontStyle, TextAlignmentOptions.Left);
        SetHorizontal(nameText.rectTransform, 12f, 290f);
        nameText.text = name;

        TextMeshProUGUI priceText = CreateText("Price", row, size, color, fontStyle, TextAlignmentOptions.Right);
        SetWidthFromRight(priceText.rectTransform, 196f, 90f);
        priceText.text = price;

        TextMeshProUGUI qtyText = CreateText("Qty", row, size, color, fontStyle, TextAlignmentOptions.Right);
        SetWidthFromRight(qtyText.rectTransform, 112f, 70f);
        qtyText.text = qty;

        TextMeshProUGUI totalText = CreateText("Total", row, size, color, fontStyle == FontStyles.Normal ? FontStyles.Bold : fontStyle, TextAlignmentOptions.Right);
        SetWidthFromRight(totalText.rectTransform, 12f, 96f);
        totalText.text = total;
    }

    // เลื่อนให้หัวข้อนี้อยู่บนสุด (เลื่อนเกินท้ายรายการไม่ได้)
    private void ScrollTo(SaleCategory focus)
    {
        if (detailScroll == null || detailScroll.content == null)
        {
            return;
        }

        float y = sectionY.TryGetValue(focus, out float found) ? found : 0f;
        float max = Mathf.Max(0f, detailContentHeight - detailViewportHeight);
        detailScroll.StopMovement();
        detailScroll.content.anchoredPosition = new Vector2(0f, Mathf.Clamp(y, 0f, max));
    }

    // แถบเลื่อนเล็กๆ ทางขวา (ซ่อนเองเมื่อรายการสั้น)
    private Scrollbar CreateScrollbar(RectTransform parent)
    {
        Image track = CreateImage("Scrollbar", parent, style.rowStripe, roundedSprite);
        track.pixelsPerUnitMultiplier = 3f;
        track.raycastTarget = true;
        RectTransform trackRect = track.rectTransform;
        trackRect.anchorMin = new Vector2(1f, 0f);
        trackRect.anchorMax = new Vector2(1f, 1f);
        trackRect.pivot = new Vector2(1f, 0.5f);
        trackRect.sizeDelta = new Vector2(8f, 0f);
        trackRect.anchoredPosition = Vector2.zero;

        Image handle = CreateImage("Handle", trackRect, style.separator, roundedSprite);
        handle.pixelsPerUnitMultiplier = 3f;
        handle.raycastTarget = true;
        Stretch(handle.rectTransform, 0f);

        Scrollbar scrollbar = track.gameObject.AddComponent<Scrollbar>();
        scrollbar.handleRect = handle.rectTransform;
        scrollbar.targetGraphic = handle;
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.navigation = new Navigation { mode = Navigation.Mode.None };
        return scrollbar;
    }

    // ---------- แอนิเมชันหลอด ----------

    private void Update()
    {
        if (!barAnimating || !IsVisible)
        {
            return;
        }

        // เวลาจริง (นาฬิกาเกมหยุดอยู่ระหว่างหน้าสรุป)
        barElapsed += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01((barElapsed - style.barFillDelay) / Mathf.Max(0.01f, style.barFillDuration));

        // เร็วตอนแรกแล้วช้าลงตอนใกล้ถึง
        float eased = 1f - Mathf.Pow(1f - t, 3f);
        SetBar(Mathf.Lerp(barFrom, barTo, eased));

        if (t >= 1f)
        {
            barAnimating = false;
        }
    }

    // ตั้งความยาวหลอด + ตัวเลขใต้หลอด
    private void SetBar(float value)
    {
        if (barFillRect == null)
        {
            return;
        }

        float fraction = barSize > 0 ? Mathf.Clamp01(value / barSize) : 0f;
        barFillRect.anchorMax = new Vector2(fraction, 1f);
        barFillImage.enabled = fraction > 0.001f;

        if (barNumber != null)
        {
            barNumber.text = string.Format(texts.barFormat, Mathf.RoundToInt(value), barSize);
        }
    }

    // ---------- ส่วนประกอบของหน้าหลัก ----------

    // แถวหัวข้อ: จุดสี + ชื่อ + ยอด (+ > ถ้าคลิกได้)
    private void AddMoneyRow(string label, int amount, Color dotColor, Action onClick)
    {
        RectTransform row = NextRow(style.rowHeight);

        if (onClick != null)
        {
            Image hover = CreateImage("Hover", row, style.rowHover, roundedSprite);
            hover.pixelsPerUnitMultiplier = 2f;
            Stretch(hover.rectTransform, 0f);
            hover.raycastTarget = true;

            Button button = hover.gameObject.AddComponent<Button>();
            button.targetGraphic = hover;
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(1f, 1f, 1f, 0f);
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.92f, 0.92f, 0.92f, 1f);
            colors.selectedColor = new Color(1f, 1f, 1f, 0f);
            colors.disabledColor = new Color(1f, 1f, 1f, 0f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => onClick());
        }

        Image dot = CreateImage("Dot", row, dotColor, circleSprite);
        RectTransform dotRect = dot.rectTransform;
        dotRect.anchorMin = dotRect.anchorMax = new Vector2(0f, 0.5f);
        dotRect.pivot = new Vector2(0.5f, 0.5f);
        dotRect.sizeDelta = new Vector2(16f, 16f);
        dotRect.anchoredPosition = new Vector2(20f, 0f);

        TextMeshProUGUI left = CreateText("Label", row, style.rowTextSize, style.text, FontStyles.Normal, TextAlignmentOptions.Left);
        SetHorizontal(left.rectTransform, 40f, 220f);
        left.text = label;

        TextMeshProUGUI right = CreateText("Amount", row, style.rowTextSize, style.text, FontStyles.Bold, TextAlignmentOptions.Right);
        SetHorizontal(right.rectTransform, 260f, 40f);
        right.text = PlayerWallet.Format(amount);

        if (onClick != null)
        {
            TextMeshProUGUI chevron = CreateText("Chevron", row, style.rowTextSize + 4f, style.mutedText, FontStyles.Bold, TextAlignmentOptions.Right);
            SetWidthFromRight(chevron.rectTransform, 12f, 24f);
            chevron.text = ">"; // ใช้ > แทน › (ฟอนต์ตอนนี้อาจไม่มีตัว ›)
        }
    }

    // ซ้าย = ข้อความ / ขวา = ค่า
    private void AddTwoColumnRow(string left, string right, float size, float height)
    {
        RectTransform row = NextRow(height);

        TextMeshProUGUI leftText = CreateText("Label", row, size, style.text, FontStyles.Normal, TextAlignmentOptions.Left);
        SetHorizontal(leftText.rectTransform, 40f, 260f);
        leftText.text = left;

        TextMeshProUGUI rightText = CreateText("Value", row, size, style.text, FontStyles.Normal, TextAlignmentOptions.Right);
        SetHorizontal(rightText.rectTransform, 260f, 40f);
        rightText.text = right;
    }

    // หลอดชื่อเสียง + ตัวเลขใต้หลอด (เติมจาก before ถึง value)
    private void AddReputationBar(int value, int size, int before)
    {
        barSize = Mathf.Max(0, size);
        barTo = Mathf.Clamp(value, 0, barSize);
        barFrom = Mathf.Clamp(before, 0, barTo);

        RectTransform row = NextRow(22f);

        Image border = CreateImage("BarBorder", row, style.frame, roundedSprite);
        border.pixelsPerUnitMultiplier = 2f;
        SetHorizontal(border.rectTransform, 40f, 40f);

        Image back = CreateImage("BarBack", border.rectTransform, style.barBack, roundedSprite);
        back.pixelsPerUnitMultiplier = 2.5f;
        Stretch(back.rectTransform, 3f);

        // ความยาวตั้งใน SetBar (ค่อยๆ เติมตอนเปิดหน้าต่าง)
        barFillImage = CreateImage("BarFill", back.rectTransform, style.barFill, roundedSprite);
        barFillImage.pixelsPerUnitMultiplier = 2.5f;
        barFillRect = barFillImage.rectTransform;
        barFillRect.anchorMin = Vector2.zero;
        barFillRect.anchorMax = new Vector2(0f, 1f);
        barFillRect.offsetMin = Vector2.zero;
        barFillRect.offsetMax = Vector2.zero;

        RectTransform numberRow = NextRow(26f);
        barNumber = CreateText("BarValue", numberRow, style.smallTextSize, style.mutedText, FontStyles.Normal, TextAlignmentOptions.Right);
        SetHorizontal(barNumber.rectTransform, 40f, 40f);
    }

    // ปุ่มกลางหน้าต่าง (Continue / Back)
    private void AddButton(string name, string label, Action onClick)
    {
        RectTransform row = NextRow(58f);

        Image border = CreateImage(name, row, style.frame, roundedSprite);
        border.raycastTarget = true; // ให้คลิกโดน
        RectTransform rect = border.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(220f, 54f);

        Image fill = CreateImage("Fill", rect, style.ribbon, roundedSprite);
        Stretch(fill.rectTransform, 4f);

        Button button = border.gameObject.AddComponent<Button>();
        button.targetGraphic = fill;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(() => onClick());

        TextMeshProUGUI text = CreateText("Label", rect, style.rowTextSize, style.ribbonText, FontStyles.Bold, TextAlignmentOptions.Center);
        Stretch(text.rectTransform, 4f);
        text.text = label;
    }

    private void AddCenteredLine(string text, float size, Color color, float height)
    {
        RectTransform row = NextRow(height);
        TextMeshProUGUI label = CreateText("Line", row, size, color, FontStyles.Normal, TextAlignmentOptions.Center);
        SetHorizontal(label.rectTransform, 20f, 20f);
        label.text = text;
    }

    private void AddLeftLine(string text, float size, Color color, float height)
    {
        RectTransform row = NextRow(height);
        TextMeshProUGUI label = CreateText("Line", row, size, color, FontStyles.Normal, TextAlignmentOptions.Left);
        SetHorizontal(label.rectTransform, 40f, 40f);
        label.text = text;
    }

    // เส้นคั่น
    private void AddSeparator()
    {
        RectTransform row = NextRow(18f);
        Image line = CreateImage("Separator", row, style.separator, null);
        RectTransform rect = line.rectTransform;
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(12f, -1f);
        rect.offsetMax = new Vector2(-12f, 1f);
    }

    private void AddSpace(float height)
    {
        cursorY += height;
    }

    // ---------- จัดวาง ----------

    // เริ่มวางแถวใต้ parent ที่ระยะ startY จากขอบบน
    private void BeginRows(RectTransform parent, float startY, float side)
    {
        rowParent = parent;
        cursorY = startY;
        sidePadding = side;
    }

    // แถวใหม่ใต้แถวก่อนหน้า (เต็มความกว้าง หักขอบซ้ายขวา)
    private RectTransform NextRow(float height)
    {
        RectTransform rect = CreateRect("Row", rowParent);
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(sidePadding, -cursorY - height);
        rect.offsetMax = new Vector2(-sidePadding, -cursorY);
        cursorY += height;
        return rect;
    }

    // ขนาดหน้าต่าง (ไม่เกินจอ)
    private void SetWindowHeight(float height)
    {
        windowRect.sizeDelta = new Vector2(style.windowWidth, Mathf.Min(height, 1040f));
        windowRect.anchoredPosition = new Vector2(0f, -10f);
    }

    private void ClearContent()
    {
        barAnimating = false;
        barFillRect = null;
        barFillImage = null;
        barNumber = null;
        detailScroll = null;
        sectionY.Clear();
        mainPage = null;
        detailPage = null;
        currentData = null;

        for (int i = contentRect.childCount - 1; i >= 0; i--)
        {
            Destroy(contentRect.GetChild(i).gameObject);
        }
    }

    // ---------- ตัวช่วยข้อความ ----------

    private static string Bold(string text)
    {
        return $"<b>{text}</b>";
    }

    private static string Colored(string text, Color color)
    {
        return $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{text}</color>";
    }

    // ---------- ตัวช่วยสร้าง UI ----------

    private static RectTransform CreateRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    private Image CreateImage(string name, Transform parent, Color color, Sprite sprite)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        if (sprite != null)
        {
            image.sprite = sprite;
            image.type = sprite == roundedSprite ? Image.Type.Sliced : Image.Type.Simple;
        }
        return image;
    }

    private TextMeshProUGUI CreateText(string name, Transform parent, float size, Color color, FontStyles fontStyle, TextAlignmentOptions alignment)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.fontSize = size;
        text.color = color;
        text.fontStyle = fontStyle;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Truncate; // ฟอนต์ตอนนี้ไม่มีตัว … (Ellipsis) / เฟส 4 เปลี่ยนฟอนต์แล้วใช้ Ellipsis ได้
        text.richText = true;
        text.raycastTarget = false;
        Stretch(text.rectTransform, 0f);
        return text;
    }

    // เต็มพ่อ เว้นขอบเท่ากันทุกด้าน
    private static void Stretch(RectTransform rect, float inset)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }

    // เต็มความสูงแถว เว้นซ้าย/ขวาตามค่า
    private static void SetHorizontal(RectTransform rect, float left, float right)
    {
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(left, 0f);
        rect.offsetMax = new Vector2(-right, 0f);
    }

    // เต็มความสูงแถว กว้าง width โดยขอบขวาห่างขอบขวาของแถว right
    private static void SetWidthFromRight(RectTransform rect, float right, float width)
    {
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 0.5f);
        rect.offsetMin = new Vector2(-right - width, 0f);
        rect.offsetMax = new Vector2(-right, 0f);
    }

    // ---------- ภาพมุมโค้ง / วงกลม ----------

    private static void EnsureSprites()
    {
        if (roundedSprite == null) roundedSprite = CreateRoundedSprite(48, 16, "CozyRounded");
        if (circleSprite == null) circleSprite = CreateRoundedSprite(32, 16, "CozyCircle");
    }

    // สี่เหลี่ยมมุมโค้งสีขาว (ขอบนุ่ม) ใช้แบบ Sliced ได้ / radius = ครึ่งขนาด = วงกลม
    private static Sprite CreateRoundedSprite(int size, int radius, string name)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = name;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;

        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = x + 0.5f;
                float py = y + 0.5f;
                float cx = Mathf.Clamp(px, radius, size - radius);
                float cy = Mathf.Clamp(py, radius, size - radius);
                float distance = Vector2.Distance(new Vector2(px, py), new Vector2(cx, cy));
                float alpha = Mathf.Clamp01(radius - distance + 0.5f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply();

        bool isCircle = radius * 2 >= size;
        Vector4 border = isCircle ? Vector4.zero : new Vector4(radius, radius, radius, radius);
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        sprite.name = name;
        return sprite;
    }
}
