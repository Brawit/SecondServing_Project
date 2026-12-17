using TMPro;
using UnityEngine;
using UnityEngine.UI;

// [15 ธ.ค. ผู้ใช้] หน้าต่างแถบเสิร์ฟ กลางล่างจอ (ที่เดียวกับ Hotbar ซึ่งซ่อนอยู่ระหว่างเปิดร้าน)
// ตามภาพที่ผู้ใช้วาด ตำแหน่งแต่ละส่วนตรงกับปุ่ม:
//   - บน = วัตถุดิบของจานหมวด (ไอคอนวัตถุดิบ + ชื่อ + ลำดับ) ปุ่ม W / จานธรรมดา = ซ่อนแถวนี้
//   - กลาง = จาน 3 ช่อง (ก่อนหน้า / ที่เลือก ใหญ่กว่า มีกรอบ / ถัดไป) ปุ่ม A D + ชื่อจาน จำนวน ป้าย Ordered
//   - ล่าง = คุณภาพครบ 3 ระดับเรียงลง (Perfect / Good / OK) ที่เลือก = กรอบสีของคุณภาพ / ไม่มีของ = จาง ปุ่ม S
// - ServePicker ส่งข้อมูลมาทุกเฟรมที่แถบเปิด (ShowView) และสั่งซ่อนตอนปิด (HideIfShown)
// - สร้างด้วยโค้ดบน Canvas เดียวกับ Hotbar ตอนใช้ครั้งแรก ไม่ต้องวางในฉาก ไม่ต้องรัน Build ใดๆ
// - ไอคอนใช้ภาพของไอเทม (ยังไม่มีภาพ = ตัวอักษรแรกของชื่อ) / เฟส 4 เปลี่ยนเป็นกรอบหรือสัญลักษณ์คุณภาพที่สวยกว่า
public class ServeBarUI : MonoBehaviour
{
    // ข้อมูลที่จะแสดง 1 ครั้ง
    public class View
    {
        public ItemData dish;
        public ItemData previousDish;
        public ItemData nextDish;
        public string dishName;
        public bool isOrdered;
        public ItemData ingredient;
        public int variantIndex;
        public int variantCount;
        public int groupIndex;
        public int groupCount;
        public DishQuality selectedQuality;
        public int[] counts;
        public string customerName;
    }

    private class Slot
    {
        public Image frame;
        public Image icon;
        public TMP_Text letter;
        public Outline outline;
        public GameObject root;
    }

    private class QualityBox
    {
        public Image bg;
        public Outline outline;
        public TMP_Text label;
    }

    private static ServeBarUI instance;

    // หน้าต่างแสดงอยู่ไหม (ServePicker ใช้ตัดสินว่าจะเขียนรายละเอียดในฟองลูกค้าด้วยไหม)
    public static bool IsShown => instance != null && instance.gameObject.activeSelf;

    private static readonly Color PanelColor = new Color(0.07f, 0.07f, 0.09f, 0.93f);
    private static readonly Color SlotColor = new Color(1f, 1f, 1f, 0.08f);
    private static readonly Color SelectedSlotColor = new Color(1f, 1f, 1f, 0.2f);
    private static readonly Color SelectedFrameColor = new Color(1f, 0.86f, 0.45f, 1f);
    private static readonly Color KeyColor = new Color(1f, 1f, 1f, 0.14f);
    private static readonly Color DimText = new Color(1f, 1f, 1f, 0.3f);
    private static readonly Color SoftText = new Color(1f, 1f, 1f, 0.7f);

    private const float SideSlotSize = 56f;
    private const float CenterSlotSize = 84f;
    private const float IngredientSlotSize = 40f;

    private TMP_Text orderText;
    private GameObject ingredientRow;
    private Slot ingredientSlot;
    private TMP_Text ingredientText;
    private Slot previousSlot;
    private Slot currentSlot;
    private Slot nextSlot;
    private TMP_Text dishNameText;
    private readonly QualityBox[] qualityBoxes = new QualityBox[DishQualityUtil.Count];

    // ลำดับคุณภาพจากบนลงล่าง (ดีสุดก่อน เหมือนส่วนอื่นของเกม)
    private static readonly DishQuality[] QualityOrder = DishQualityUtil.BestFirst;

    // ---------- ใช้งาน ----------

    public static void ShowView(View view)
    {
        if (view == null || view.dish == null)
        {
            HideIfShown();
            return;
        }

        if (instance == null && !Create())
        {
            return;
        }

        if (!instance.gameObject.activeSelf)
        {
            instance.gameObject.SetActive(true);
            instance.transform.SetAsLastSibling();
        }
        instance.Apply(view);
    }

    public static void HideIfShown()
    {
        if (instance != null && instance.gameObject.activeSelf)
        {
            instance.gameObject.SetActive(false);
        }
    }

    // ---------- สร้าง ----------

    // หา Canvas ของ Hotbar (ไม่เจอ = Canvas แบบ Overlay ตัวแรก) แล้วสร้างหน้าต่าง คืนค่า false ถ้าไม่มี Canvas
    private static bool Create()
    {
        Canvas canvas = null;
        HotbarUI hotbar = FindFirstObjectByType<HotbarUI>(FindObjectsInactive.Include);
        if (hotbar != null)
        {
            Canvas c = hotbar.GetComponentInParent<Canvas>(true);
            if (c != null) canvas = c.rootCanvas;
        }
        if (canvas == null)
        {
            foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    canvas = c;
                    break;
                }
            }
        }
        if (canvas == null)
        {
            Debug.LogWarning("ServeBarUI: No UI Canvas found. The serve bar falls back to the customer's bubble text.");
            return false;
        }

        GameObject root = new GameObject("ServeBar", typeof(RectTransform));
        root.layer = canvas.gameObject.layer;
        RectTransform rect = root.GetComponent<RectTransform>();
        rect.SetParent(canvas.transform, false);
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 24f);

        Image bg = root.AddComponent<Image>();
        bg.color = PanelColor;
        bg.raycastTarget = false;

        VerticalLayoutGroup layout = root.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(18, 18, 10, 12);
        layout.spacing = 8f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter = root.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        instance = root.AddComponent<ServeBarUI>();
        instance.Build(root.transform);
        root.SetActive(false);
        return true;
    }

    private void Build(Transform root)
    {
        // หัว: จานที่ลูกค้าสั่ง
        orderText = MakeText(root, "", 18f, SoftText, TextAlignmentOptions.Center);

        // บน: วัตถุดิบ (W)
        ingredientRow = MakeRow(root, "Ingredient", 8f);
        MakeKey(ingredientRow.transform, "W");
        ingredientSlot = MakeSlot(ingredientRow.transform, IngredientSlotSize);
        ingredientText = MakeText(ingredientRow.transform, "", 20f, Color.white, TextAlignmentOptions.MidlineLeft);

        // กลาง: จาน 3 ช่อง (A D)
        GameObject dishRow = MakeRow(root, "Dishes", 10f);
        MakeKey(dishRow.transform, "A");
        previousSlot = MakeSlot(dishRow.transform, SideSlotSize);
        currentSlot = MakeSlot(dishRow.transform, CenterSlotSize);
        nextSlot = MakeSlot(dishRow.transform, SideSlotSize);
        MakeKey(dishRow.transform, "D");

        dishNameText = MakeText(root, "", 22f, Color.white, TextAlignmentOptions.Center);

        // ล่าง: คุณภาพ 3 ระดับเรียงลง (S)
        GameObject qualityRow = MakeRow(root, "Qualities", 10f);
        MakeKey(qualityRow.transform, "S");
        GameObject column = new GameObject("Column", typeof(RectTransform));
        column.layer = gameObject.layer;
        column.transform.SetParent(qualityRow.transform, false);
        VerticalLayoutGroup v = column.AddComponent<VerticalLayoutGroup>();
        v.spacing = 4f;
        v.childAlignment = TextAnchor.MiddleCenter;
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = false;
        v.childForceExpandHeight = false;
        for (int i = 0; i < QualityOrder.Length; i++)
        {
            qualityBoxes[i] = MakeQualityBox(column.transform);
        }

        MakeText(root, "E serve  ·  Esc close", 15f, DimText, TextAlignmentOptions.Center);
    }

    private GameObject MakeRow(Transform parent, string objectName, float spacing)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform));
        go.layer = gameObject.layer;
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
        go.layer = gameObject.layer;
        go.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = align;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.richText = true;
        tmp.raycastTarget = false;
        tmp.text = text;
        return tmp;
    }

    // ป้ายปุ่มเล็กๆ เช่น "W"
    private void MakeKey(Transform parent, string key)
    {
        GameObject go = new GameObject($"Key_{key}", typeof(RectTransform));
        go.layer = gameObject.layer;
        go.transform.SetParent(parent, false);
        Image img = go.AddComponent<Image>();
        img.color = KeyColor;
        img.raycastTarget = false;
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.minWidth = le.preferredWidth = 30f;
        le.minHeight = le.preferredHeight = 30f;

        TMP_Text text = MakeText(go.transform, key, 18f, Color.white, TextAlignmentOptions.Center);
        RectTransform rt = text.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private Slot MakeSlot(Transform parent, float size)
    {
        Slot slot = new Slot();
        GameObject go = new GameObject("Slot", typeof(RectTransform));
        go.layer = gameObject.layer;
        go.transform.SetParent(parent, false);
        slot.root = go;
        slot.frame = go.AddComponent<Image>();
        slot.frame.color = SlotColor;
        slot.frame.raycastTarget = false;
        slot.outline = go.AddComponent<Outline>();
        slot.outline.effectColor = SelectedFrameColor;
        slot.outline.effectDistance = new Vector2(3f, -3f);
        slot.outline.enabled = false;
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.minWidth = le.preferredWidth = size;
        le.minHeight = le.preferredHeight = size;

        GameObject iconGo = new GameObject("Icon", typeof(RectTransform));
        iconGo.layer = gameObject.layer;
        iconGo.transform.SetParent(go.transform, false);
        slot.icon = iconGo.AddComponent<Image>();
        slot.icon.preserveAspect = true;
        slot.icon.raycastTarget = false;
        RectTransform irt = slot.icon.rectTransform;
        irt.anchorMin = Vector2.zero;
        irt.anchorMax = Vector2.one;
        irt.offsetMin = new Vector2(6f, 6f);
        irt.offsetMax = new Vector2(-6f, -6f);

        slot.letter = MakeText(go.transform, "", size * 0.45f, SoftText, TextAlignmentOptions.Center);
        RectTransform lrt = slot.letter.rectTransform;
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = Vector2.zero;
        lrt.offsetMax = Vector2.zero;
        return slot;
    }

    private QualityBox MakeQualityBox(Transform parent)
    {
        QualityBox box = new QualityBox();
        GameObject go = new GameObject("Quality", typeof(RectTransform));
        go.layer = gameObject.layer;
        go.transform.SetParent(parent, false);
        box.bg = go.AddComponent<Image>();
        box.bg.color = SlotColor;
        box.bg.raycastTarget = false;
        box.outline = go.AddComponent<Outline>();
        box.outline.effectDistance = new Vector2(2f, -2f);
        box.outline.enabled = false;
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.minWidth = le.preferredWidth = 190f;
        le.minHeight = le.preferredHeight = 30f;

        box.label = MakeText(go.transform, "", 18f, Color.white, TextAlignmentOptions.Center);
        RectTransform rt = box.label.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return box;
    }

    // ---------- แสดง ----------

    private void Apply(View view)
    {
        orderText.text = string.IsNullOrEmpty(view.customerName) ? "" : $"Order: {view.customerName}";

        // วัตถุดิบ: แสดงเฉพาะจานหมวด (มีแบบให้เลือก หรือเป็นจานแบบ)
        bool showIngredient = view.ingredient != null || view.variantCount > 1;
        if (ingredientRow.activeSelf != showIngredient) ingredientRow.SetActive(showIngredient);
        if (showIngredient)
        {
            SetSlot(ingredientSlot, view.ingredient, false);
            string name = view.ingredient != null ? view.ingredient.itemName : "Basic";
            ingredientText.text = view.variantCount > 1
                ? $"{name}  <size=75%><color=#FFFFFFAA>{view.variantIndex + 1}/{view.variantCount}</color></size>"
                : name;
        }

        // จาน 3 ช่อง
        SetSlot(previousSlot, view.previousDish, false);
        SetSlot(currentSlot, view.dish, true);
        SetSlot(nextSlot, view.nextDish, false);

        int count = view.counts != null ? view.counts[(int)view.selectedQuality] : 0;
        string ordered = view.isOrdered ? "  <size=80%><color=#9BE89B>Ordered</color></size>" : "";
        string position = view.groupCount > 1 ? $"  <size=70%><color=#FFFFFF88>{view.groupIndex + 1}/{view.groupCount}</color></size>" : "";
        dishNameText.text = $"{view.dishName} x{count}{ordered}{position}";

        // คุณภาพครบ 3 ระดับ
        for (int i = 0; i < QualityOrder.Length; i++)
        {
            DishQuality q = QualityOrder[i];
            int n = view.counts != null ? view.counts[(int)q] : 0;
            bool selected = q == view.selectedQuality && n > 0;
            QualityBox box = qualityBoxes[i];
            Color qColor = DishQualityUtil.GetColor(q);

            box.label.text = $"{DishQualityUtil.Label(q)} x{n}";
            box.label.color = n > 0 ? (selected ? qColor : Color.white) : DimText;
            box.bg.color = selected ? SelectedSlotColor : SlotColor;
            box.outline.enabled = selected;
            box.outline.effectColor = qColor;
        }
    }

    // ช่องไอคอน: item null = ช่องว่างจางๆ / ไม่มีภาพ = ตัวอักษรแรก
    private void SetSlot(Slot slot, ItemData item, bool selected)
    {
        slot.frame.color = item == null ? new Color(1f, 1f, 1f, 0.03f) : (selected ? SelectedSlotColor : SlotColor);
        slot.outline.enabled = selected && item != null;

        Sprite sprite = item != null ? item.icon : null;
        slot.icon.enabled = sprite != null;
        slot.icon.sprite = sprite;
        slot.icon.color = selected || item == null ? Color.white : new Color(1f, 1f, 1f, 0.55f);

        slot.letter.text = item != null && sprite == null && !string.IsNullOrEmpty(item.itemName) ? item.itemName.Substring(0, 1) : "";
    }
}
