using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// [v2] แถว 1 แถวในแผงรายละเอียดของกระเป๋า
// [12 ธ.ค. รอบ 4 ผู้ใช้] แถวจาน = จาน 1 แบบ (เช่น "Salmon") มีปุ่มคุณภาพ 3 ปุ่ม Perfect / Good / OK พร้อมจำนวน (เดิม 1 แถวต่อแบบ × คุณภาพ ยาวจนทับคำอธิบาย)
//   - แถวมี 2 บรรทัด: บรรทัดบน = ไอคอน + ชื่อแบบ + ปุ่ม Eat / บรรทัดล่าง = ปุ่มคุณภาพ 3 ปุ่ม
//   - คลิกปุ่มคุณภาพ = เลือกคุณภาพนั้น (ปุ่ม Eat / การลาก ใช้คุณภาพที่เลือก) / ตอนเริ่ม = คุณภาพต่ำสุดที่มี (กินต่ำก่อน)
//   - Shift + คลิกปุ่มคุณภาพ = เลือก + ใส่จานแบบนี้คุณภาพนี้ลง Hotbar
//   - ลากจากปุ่มคุณภาพ = ลากคุณภาพนั้น / ลากจากที่อื่นของแถว = ลากคุณภาพที่เลือก
//   - ปุ่มคุณภาพที่ไม่มีของ = จางและกดไม่ได้
//   - [13 ธ.ค. รอบ 5 ผู้ใช้] เมาส์ชี้ปุ่มคุณภาพที่กดได้ = ปุ่มสว่างขึ้น + กรอบบาง
// แถววัตถุดิบ (Set) = บรรทัดเดียวแบบเดิม ไม่มีปุ่มคุณภาพ
// - ปุ่ม Eat = กินจานแบบนี้ คุณภาพที่เลือก (InventoryUI เป็นคนเรียก PlayerStats.TryEat)
// - ลากแถวไปวางที่ Hotbar ได้ (HotbarSlotUI.OnDrop อ่าน Item / Quality จากแถวนี้)
// - ลากแถวที่ลากไม่ได้ = ส่งการลากต่อให้ Scroll View (เลื่อนรายการได้ตามเดิม)
// - เอาเมาส์วางบนแถว = ส่ง OnHoverEnter / OnHoverExit (InventoryUI ใช้แสดงกล่องค่าฟื้นพลัง ตามคุณภาพของปุ่มที่เมาส์ชี้ / ที่เลือก)
// สร้างด้วยโค้ดทั้งหมด (Create) ไม่ต้องมี prefab
public class DishVariantRowUI : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler,
    IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    // จานที่แถวนี้แสดง (จานแม่หรือจานแบบ)
    public ItemData Item { get; private set; }

    // คุณภาพที่เลือกอยู่ (ใช้กับปุ่ม Eat / ลาก / Shift + คลิก)
    public DishQuality Quality { get; private set; }

    // [12 ธ.ค. รอบ 4] คุณภาพสำหรับกล่องค่าฟื้นพลัง: เมาส์ชี้ปุ่มคุณภาพไหน = ปุ่มนั้น / ไม่ได้ชี้ = ที่เลือก
    public DishQuality TooltipQuality => hoveredChip >= 0 ? ChipQualities[hoveredChip] : Quality;

    // [12 ธ.ค. รอบ 4] ความสูงที่แถวนี้ใช้ (InventoryUI ใช้คิดความสูงของรายการ)
    public float RowHeight => rowLayout != null ? rowLayout.preferredHeight : 0f;

    // ส่งสัญญาณเมื่อกดปุ่ม Eat
    public event Action<DishVariantRowUI> OnEatClicked;

    // ส่งสัญญาณเมื่อเมาส์เข้า / ออกจากแถวนี้
    public event Action<DishVariantRowUI> OnHoverEnter;
    public event Action<DishVariantRowUI> OnHoverExit;

    // [12 ธ.ค.] ส่งสัญญาณเมื่อกด Shift ค้างแล้วคลิกซ้ายที่แถวหรือปุ่มคุณภาพ (InventoryUI ใส่ Item + Quality ลง Hotbar)
    public event Action<DishVariantRowUI> OnShiftClicked;

    // ลำดับปุ่มคุณภาพ ซ้ายไปขวา (ดีสุดก่อน เหมือนส่วนอื่นของเกม)
    private static readonly DishQuality[] ChipQualities = DishQualityUtil.BestFirst;

    private bool isHovered;
    private Image background;
    private Image iconImage;
    private TMP_Text labelText;
    private Button eatButton;
    private LayoutElement rowLayout;
    private GameObject chipRow;
    private Button[] chipButtons;
    private Image[] chipImages;
    private TMP_Text[] chipTexts;
    private HoverHighlight[] chipHovers;
    private readonly int[] chipCounts = new int[DishQualityUtil.Count];
    private int hoveredChip = -1;
    private float singleHeight;

    // กรอบไฮไลท์ตอนเมาส์วาง (ใส่ด้วยโค้ด)
    private HoverHighlight hover;

    // [16 ธ.ค.] สีธีม cozy (พื้นกระดาษครีม)
    private static readonly Color PlaceholderColor = new Color(0.6f, 0.6f, 0.6f, 1f);
    private static readonly Color RowColor = CozyTheme.Paper;
    private static readonly Color ButtonColor = new Color(0.48f, 0.66f, 0.3f, 1f);
    private static readonly Color ChipColor = new Color(0.545f, 0.369f, 0.235f, 0.1f);
    private static readonly Color ChipSelectedColor = new Color(0.949f, 0.757f, 0.306f, 0.85f);
    // [13 ธ.ค. รอบ 5 ผู้ใช้] เมาส์ชี้ปุ่มคุณภาพที่กดได้ = สว่างขึ้น + กรอบ (บอกว่ากดได้)
    private static readonly Color ChipHoverColor = new Color(0.545f, 0.369f, 0.235f, 0.22f);
    private static readonly Color ChipSelectedHoverColor = new Color(0.949f, 0.757f, 0.306f, 1f);
    private static readonly Color ChipFrameColor = new Color(0.545f, 0.369f, 0.235f, 1f);
    private static readonly Color ChipEmptyTextColor = new Color(0.541f, 0.416f, 0.314f, 0.55f);

    // ความสูงแถวจาน (2 บรรทัด) เทียบกับแถวบรรทัดเดียว
    private const float VariantHeightFactor = 1.75f;

    // การลากครั้งนี้เป็นการลากจาน (true) หรือส่งต่อให้ Scroll View (false)
    private bool isDraggingItem;
    private GameObject forwardedDragTarget;

    // แถวนี้ลากไปใส่ Hotbar ได้หรือไม่
    public bool CanDragToHotbar => Item != null && Hotbar.CanAssign(Item);

    // ---------- สร้าง ----------

    // สร้างแถวใหม่ใต้ parent (font null = ฟอนต์ตั้งต้นของ TMP) / height = ความสูงแถวบรรทัดเดียว
    public static DishVariantRowUI Create(Transform parent, TMP_FontAsset font, float height, float fontSize, string eatLabel)
    {
        GameObject go = new GameObject("DishVariantRow", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.layer = parent.gameObject.layer;

        // พื้นหลังของแถว (รับเมาส์ ใช้เริ่มลาก)
        Image bg = go.AddComponent<Image>();
        CozyTheme.ApplySliced(bg, CozyTheme.InsetSprite, RowColor);
        bg.raycastTarget = true;

        LayoutElement rowLayout = go.AddComponent<LayoutElement>();
        rowLayout.minHeight = height;
        rowLayout.preferredHeight = height;

        // แถว = บรรทัดบน (ไอคอน + ชื่อ + Eat) และบรรทัดล่าง (ปุ่มคุณภาพ) เรียงลง
        VerticalLayoutGroup v = go.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(6, 6, 4, 4);
        v.spacing = 4f;
        v.childAlignment = TextAnchor.UpperLeft;
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;

        float iconSize = Mathf.Max(16f, height - 10f);

        // ---- บรรทัดบน ----
        GameObject topGo = new GameObject("Top", typeof(RectTransform));
        topGo.transform.SetParent(go.transform, false);
        topGo.layer = go.layer;
        HorizontalLayoutGroup h = topGo.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 8f;
        h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = false;
        LayoutElement topLayout = topGo.AddComponent<LayoutElement>();
        topLayout.minHeight = iconSize;
        topLayout.preferredHeight = iconSize;

        // ไอคอนจาน
        GameObject iconGo = new GameObject("Icon", typeof(RectTransform));
        iconGo.transform.SetParent(topGo.transform, false);
        iconGo.layer = go.layer;
        Image icon = iconGo.AddComponent<Image>();
        icon.raycastTarget = false;
        LayoutElement iconLayout = iconGo.AddComponent<LayoutElement>();
        iconLayout.minWidth = iconSize;
        iconLayout.preferredWidth = iconSize;
        iconLayout.minHeight = iconSize;
        iconLayout.preferredHeight = iconSize;

        // ชื่อ เช่น "Salmon" (แถววัตถุดิบ = "Tomato x3")
        GameObject labelGo = new GameObject("Label", typeof(RectTransform));
        labelGo.transform.SetParent(topGo.transform, false);
        labelGo.layer = go.layer;
        TextMeshProUGUI label = labelGo.AddComponent<TextMeshProUGUI>();
        if (font != null) label.font = font;
        label.fontSize = fontSize;
        label.color = CozyTheme.Text;
        label.fontStyle = FontStyles.Bold; // [17 ธ.ค.] แถวรายการ = ตัวหนาทั้งหมด
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.richText = true;
        label.raycastTarget = false;
        LayoutElement labelLayout = labelGo.AddComponent<LayoutElement>();
        labelLayout.flexibleWidth = 1f;
        labelLayout.minHeight = iconSize;

        // ปุ่ม Eat
        GameObject buttonGo = new GameObject("EatButton", typeof(RectTransform));
        buttonGo.transform.SetParent(topGo.transform, false);
        buttonGo.layer = go.layer;
        Image buttonImage = buttonGo.AddComponent<Image>();
        CozyTheme.ApplySliced(buttonImage, CozyTheme.RoundSprite, ButtonColor);
        Button button = buttonGo.AddComponent<Button>();
        button.targetGraphic = buttonImage;
        LayoutElement buttonLayout = buttonGo.AddComponent<LayoutElement>();
        buttonLayout.minWidth = 72f;
        buttonLayout.preferredWidth = 72f;
        buttonLayout.minHeight = iconSize;
        buttonLayout.preferredHeight = iconSize;
        CreateFillText(buttonGo.transform, font, fontSize, eatLabel).color = CozyTheme.RibbonText;

        // ---- บรรทัดล่าง: ปุ่มคุณภาพ ----
        float chipHeight = Mathf.Max(16f, height * (VariantHeightFactor - 1f) - 4f);
        GameObject chipRowGo = new GameObject("Qualities", typeof(RectTransform));
        chipRowGo.transform.SetParent(go.transform, false);
        chipRowGo.layer = go.layer;
        HorizontalLayoutGroup ch = chipRowGo.AddComponent<HorizontalLayoutGroup>();
        ch.spacing = 6f;
        ch.childAlignment = TextAnchor.MiddleLeft;
        ch.childControlWidth = true;
        ch.childControlHeight = true;
        ch.childForceExpandWidth = true;
        ch.childForceExpandHeight = true;
        LayoutElement chipRowLayout = chipRowGo.AddComponent<LayoutElement>();
        chipRowLayout.minHeight = chipHeight;
        chipRowLayout.preferredHeight = chipHeight;

        DishVariantRowUI row = go.AddComponent<DishVariantRowUI>();
        row.chipButtons = new Button[ChipQualities.Length];
        row.chipImages = new Image[ChipQualities.Length];
        row.chipTexts = new TMP_Text[ChipQualities.Length];
        row.chipHovers = new HoverHighlight[ChipQualities.Length];

        for (int i = 0; i < ChipQualities.Length; i++)
        {
            GameObject chipGo = new GameObject($"Quality_{DishQualityUtil.Label(ChipQualities[i])}", typeof(RectTransform));
            chipGo.transform.SetParent(chipRowGo.transform, false);
            chipGo.layer = go.layer;
            Image chipImage = chipGo.AddComponent<Image>();
            CozyTheme.ApplySliced(chipImage, CozyTheme.RoundSprite, ChipColor);
            Button chipButton = chipGo.AddComponent<Button>();
            chipButton.targetGraphic = chipImage;
            chipButton.transition = Selectable.Transition.None;
            LayoutElement chipLayout = chipGo.AddComponent<LayoutElement>();
            chipLayout.flexibleWidth = 1f;
            chipLayout.minHeight = chipHeight;

            TMP_Text chipText = CreateFillText(chipGo.transform, font, fontSize * 0.8f, "");

            int index = i;
            chipButton.onClick.AddListener(() => row.HandleChipClicked(index));
            ChipHover chipHover = chipGo.AddComponent<ChipHover>();
            chipHover.Setup(row, index);

            row.chipButtons[i] = chipButton;
            row.chipImages[i] = chipImage;
            row.chipTexts[i] = chipText;

            // [13 ธ.ค. รอบ 5] กรอบตอนเมาส์ชี้ (เส้นบางกว่ากรอบของแถว)
            HoverHighlight chipFrame = HoverHighlight.Ensure(chipGo);
            chipFrame.SetLook(ChipFrameColor, 2f, 0f);
            row.chipHovers[i] = chipFrame;
        }

        row.background = bg;
        row.iconImage = icon;
        row.labelText = label;
        row.eatButton = button;
        row.rowLayout = rowLayout;
        row.chipRow = chipRowGo;
        row.singleHeight = height;
        button.onClick.AddListener(row.HandleEatClicked);
        row.hover = HoverHighlight.Ensure(go);
        row.hover.SetLook(CozyTheme.Wood, 3f, 0f); // [16 ธ.ค.] กรอบน้ำตาลไม้ เห็นบนพื้นกระดาษ
        return row;
    }

    // ข้อความเต็มพื้นที่ของปุ่ม
    private static TMP_Text CreateFillText(Transform parent, TMP_FontAsset font, float fontSize, string text)
    {
        GameObject textGo = new GameObject("Text", typeof(RectTransform));
        textGo.transform.SetParent(parent, false);
        textGo.layer = parent.gameObject.layer;
        TextMeshProUGUI tmp = textGo.AddComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.fontSize = fontSize;
        tmp.color = CozyTheme.Text;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Ellipsis;
        tmp.richText = true;
        tmp.raycastTarget = false;
        tmp.text = text;
        RectTransform rt = tmp.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return tmp;
    }

    // ---------- ตั้งค่าการแสดงผล ----------

    // แถวบรรทัดเดียว (วัตถุดิบ) ไม่มีปุ่มคุณภาพ
    public void Set(ItemData item, DishQuality quality, string text)
    {
        Item = item;
        Quality = quality;
        hoveredChip = -1;
        SetHeight(singleHeight);
        if (chipRow != null) chipRow.SetActive(false);

        ApplyCommon(item, text);
    }

    // [12 ธ.ค. รอบ 4] แถวจาน 1 แบบ: counts[q] = จำนวนของคุณภาพ q (ใช้เลขของ DishQuality เป็นตำแหน่ง)
    // จานเดิม + คุณภาพที่เลือกไว้ยังมีของ = เลือกเหมือนเดิม / ไม่งั้น = คุณภาพต่ำสุดที่มี
    public void SetVariant(ItemData item, string label, int[] counts)
    {
        bool keepSelection = item == Item && chipRow != null && chipRow.activeSelf &&
                             counts != null && counts[(int)Quality] > 0;

        Item = item;
        for (int q = 0; q < chipCounts.Length; q++)
        {
            chipCounts[q] = counts != null && q < counts.Length ? counts[q] : 0;
        }

        if (!keepSelection)
        {
            Quality = LowestOwnedQuality();
        }

        SetHeight(singleHeight * VariantHeightFactor);
        if (chipRow != null) chipRow.SetActive(true);
        RefreshChips();

        ApplyCommon(item, label);
    }

    private void ApplyCommon(ItemData item, string text)
    {
        if (iconImage != null)
        {
            Sprite icon = item != null ? item.icon : null;
            iconImage.sprite = icon;
            iconImage.preserveAspect = icon != null;
            iconImage.color = icon != null ? Color.white : PlaceholderColor;
        }

        if (labelText != null)
        {
            labelText.text = text;
        }

        // กินไม่ได้ (ค่าฟื้นเป็น 0 ทั้งหมด) = ปุ่มกดไม่ได้
        if (eatButton != null)
        {
            eatButton.interactable = item != null && item.IsEdible;
        }

        // กรอบไฮไลท์: แถวที่มีจาน = ขึ้น (ลากลง Hotbar / กดปุ่ม Eat ได้)
        if (hover == null)
        {
            hover = HoverHighlight.Ensure(gameObject);
            hover.SetLook(CozyTheme.Wood, 3f, 0f);
        }
        hover.Interactable = item != null;
    }

    private void SetHeight(float height)
    {
        if (rowLayout == null) return;
        rowLayout.minHeight = height;
        rowLayout.preferredHeight = height;
    }

    // คุณภาพต่ำสุดที่มีของ (ไม่มีเลย = Good)
    private DishQuality LowestOwnedQuality()
    {
        for (int q = 0; q < chipCounts.Length; q++)
        {
            if (chipCounts[q] > 0) return (DishQuality)q;
        }
        return DishQuality.Good;
    }

    // ข้อความ / สี / กดได้ ของปุ่มคุณภาพทุกปุ่ม
    private void RefreshChips()
    {
        if (chipButtons == null) return;

        for (int i = 0; i < chipButtons.Length; i++)
        {
            DishQuality q = ChipQualities[i];
            int n = chipCounts[(int)q];
            bool has = n > 0;

            chipButtons[i].interactable = has;
            bool hovered = has && i == hoveredChip;
            if (has && q == Quality)
            {
                chipImages[i].color = hovered ? ChipSelectedHoverColor : ChipSelectedColor;
            }
            else
            {
                chipImages[i].color = hovered ? ChipHoverColor : ChipColor;
            }
            if (chipHovers != null && chipHovers[i] != null)
            {
                chipHovers[i].Interactable = has;
            }
            chipTexts[i].text = has ? $"{DishQualityUtil.ColoredLabel(q, true)} x{n}" : $"{DishQualityUtil.Label(q)} x0";
            chipTexts[i].color = has ? CozyTheme.Text : ChipEmptyTextColor;
        }
    }

    // เลือกคุณภาพจากปุ่มที่ i (ไม่มีของ = ไม่ทำอะไร) คืน true ถ้าเลือกได้
    private bool SelectChip(int index)
    {
        if (chipButtons == null || index < 0 || index >= ChipQualities.Length)
        {
            return false;
        }

        DishQuality q = ChipQualities[index];
        if (chipCounts[(int)q] <= 0)
        {
            return false;
        }

        Quality = q;
        RefreshChips();
        return true;
    }

    private void HandleChipClicked(int index)
    {
        if (Item == null || !SelectChip(index))
        {
            return;
        }

        // Shift + คลิกปุ่มคุณภาพ = ใส่ Hotbar ด้วย
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.shiftKey.isPressed && CanDragToHotbar)
        {
            OnShiftClicked?.Invoke(this);
        }
    }

    private void HandleEatClicked()
    {
        if (Item != null)
        {
            OnEatClicked?.Invoke(this);
        }
    }

    // ---------- คลิกแถว ----------

    // Shift + คลิกซ้ายที่แถว (นอกปุ่ม) = ใส่คุณภาพที่เลือกอยู่ลง Hotbar
    public void OnPointerClick(PointerEventData eventData)
    {
        Keyboard keyboard = Keyboard.current;
        if (eventData.button == PointerEventData.InputButton.Left && keyboard != null && keyboard.shiftKey.isPressed && CanDragToHotbar)
        {
            OnShiftClicked?.Invoke(this);
        }
    }

    // ---------- เมาส์วาง ----------

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        OnHoverEnter?.Invoke(this);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!isHovered)
        {
            return;
        }

        isHovered = false;
        hoveredChip = -1;
        RefreshChips();
        OnHoverExit?.Invoke(this);
    }

    // ปุ่มคุณภาพบอกว่าเมาส์เข้า / ออก (-1 = ไม่ได้ชี้ปุ่มไหน)
    private void SetHoveredChip(int index, bool entered)
    {
        if (entered)
        {
            hoveredChip = index;
        }
        else if (hoveredChip == index)
        {
            hoveredChip = -1;
        }

        // [13 ธ.ค. รอบ 5] วาดสีปุ่มใหม่ (ไฮไลต์ปุ่มที่เมาส์ชี้)
        RefreshChips();
    }

    // ---------- ลากไป Hotbar ----------

    public void OnBeginDrag(PointerEventData eventData)
    {
        isDraggingItem = eventData.button == PointerEventData.InputButton.Left && CanDragToHotbar;

        if (isDraggingItem)
        {
            // เริ่มลากบนปุ่มคุณภาพ = ลากคุณภาพนั้น (ปุ่มที่ไม่มีของ = ใช้คุณภาพที่เลือกอยู่)
            int chip = ChipAt(eventData.pressPosition, eventData.pressEventCamera);
            if (chip >= 0)
            {
                SelectChip(chip);
            }

            DragIconUI.Begin(this, Item, eventData.position);
            return;
        }

        // ลากไม่ได้: ส่งต่อให้ตัวที่รับการลากซึ่งอยู่เหนือขึ้นไป (Scroll View ของรายการ)
        forwardedDragTarget = transform.parent != null
            ? ExecuteEvents.GetEventHandler<IBeginDragHandler>(transform.parent.gameObject)
            : null;

        if (forwardedDragTarget != null)
        {
            ExecuteEvents.Execute(forwardedDragTarget, eventData, ExecuteEvents.initializePotentialDrag);
            ExecuteEvents.Execute(forwardedDragTarget, eventData, ExecuteEvents.beginDragHandler);
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (isDraggingItem)
        {
            DragIconUI.Move(eventData.position);
            return;
        }

        if (forwardedDragTarget != null)
        {
            ExecuteEvents.Execute(forwardedDragTarget, eventData, ExecuteEvents.dragHandler);
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (isDraggingItem)
        {
            // การวางจริงจัดการที่ HotbarSlotUI.OnDrop (ถูกเรียกก่อนฟังก์ชันนี้)
            isDraggingItem = false;
            DragIconUI.End();
            return;
        }

        if (forwardedDragTarget != null)
        {
            ExecuteEvents.Execute(forwardedDragTarget, eventData, ExecuteEvents.endDragHandler);
            forwardedDragTarget = null;
        }
    }

    // ปุ่มคุณภาพที่อยู่ใต้จุดบนจอ (-1 = ไม่มี / แถวบรรทัดเดียว)
    private int ChipAt(Vector2 screenPoint, Camera eventCamera)
    {
        if (chipButtons == null || chipRow == null || !chipRow.activeSelf)
        {
            return -1;
        }

        for (int i = 0; i < chipButtons.Length; i++)
        {
            RectTransform rt = (RectTransform)chipButtons[i].transform;
            if (RectTransformUtility.RectangleContainsScreenPoint(rt, screenPoint, eventCamera))
            {
                return i;
            }
        }
        return -1;
    }

    // ถ้าแถวถูกซ่อนระหว่างลาก (เช่น กินจนหมด / ปิดกระเป๋า) ให้ซ่อนไอคอนที่ลอยอยู่
    private void OnDisable()
    {
        if (isDraggingItem)
        {
            isDraggingItem = false;
            DragIconUI.End();
        }

        hoveredChip = -1;

        // แถวถูกซ่อนตอนเมาส์ยังวางอยู่ (เช่น กินจนหมด / เปลี่ยนจาน) = ถือว่าเมาส์ออกแล้ว
        if (isHovered)
        {
            isHovered = false;
            OnHoverExit?.Invoke(this);
        }
    }

    // ---------- ตัวช่วย: ปุ่มคุณภาพบอกแถวว่าเมาส์ชี้อยู่ ----------

    private class ChipHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private DishVariantRowUI owner;
        private int index;

        public void Setup(DishVariantRowUI row, int chipIndex)
        {
            owner = row;
            index = chipIndex;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (owner != null) owner.SetHoveredChip(index, true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (owner != null) owner.SetHoveredChip(index, false);
        }
    }
}
