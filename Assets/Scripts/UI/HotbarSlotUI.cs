using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// ช่อง 1 ช่องของ Hotbar: ไอคอน จำนวน เลขปุ่ม และกรอบตอนถูกเลือก
// - คลิกซ้าย = เลือกช่องนี้
// - วางของจากกระเป๋าลงช่องนี้ = ใส่ทางลัด (ถ้าของนั้นอยู่ช่องอื่น จะย้ายมาช่องนี้)
// - ลากช่องนี้ไปวางอีกช่อง = สลับกัน
// - ลากช่องนี้ออกไปนอก Hotbar แล้วปล่อย = เอาทางลัดออก (ของในกระเป๋าไม่หาย)
// ลากไม่ได้ระหว่างเปิดร้าน
// [v2] วางแถวจาน (แบบ × คุณภาพ) จากแผงรายละเอียดของกระเป๋า = ช่องจำคุณภาพนั้น / ของหมด = ไอคอนสีเทา (ช่องยังอยู่)
// [v2] วางเมาส์บนช่อง = กล่องบอกชื่อ + ค่าที่ได้เมื่อกิน (วัตถุดิบ/จาน) ไม่แสดงตอนเปิดร้านและตอนลาก
// [13 ธ.ค. ดึก ผู้ใช้] ช่องจานหมวด (สลับวัตถุดิบ/คุณภาพด้วย Shift + ลูกล้อได้) = ป้ายลูกศรขึ้นลงเล็กๆ มุมขวาบน (HotbarUI เรียก SetSwitchable)
public class HotbarSlotUI : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler, IPointerEnterHandler, IPointerExitHandler
{
    [Header("References")]
    [Tooltip("รูปไอคอนของไอเทม")]
    [SerializeField] private Image iconImage;

    [Tooltip("ข้อความจำนวน (มุมขวาล่าง)")]
    [SerializeField] private TMP_Text countText;

    [Tooltip("ข้อความเลขปุ่ม (มุมซ้ายบน)")]
    [SerializeField] private TMP_Text keyText;

    [Tooltip("กรอบที่แสดงตอนช่องนี้ถูกเลือก")]
    [SerializeField] private GameObject selectionFrame;

    [Header("Colors")]
    [Tooltip("สีสี่เหลี่ยมแทนไอคอน เมื่อยังไม่มีรูป")]
    [SerializeField] private Color placeholderColor = new Color(0.6f, 0.6f, 0.6f, 1f);

    [Tooltip("ความโปร่งของไอคอน เมื่อของในกระเป๋าเหลือ 0")]
    [Range(0f, 1f)]
    [SerializeField] private float emptyAlpha = 0.6f;

    [Tooltip("[v2] สีเทาของไอคอน เมื่อของในกระเป๋าเหลือ 0 (ช่องไม่ถูกล้าง ทำ/เก็บของมาใหม่ = กลับมาเป็นสีปกติ)")]
    [Range(0f, 1f)]
    [SerializeField] private float emptyGray = 0.35f;

    [Tooltip("[v2] ระบายสีตัวเลขจำนวนตามคุณภาพ เมื่อช่องจำคุณภาพจานไว้")]
    [SerializeField] private bool tintCountByQuality = true;

    [Tooltip("ความโปร่งของไอคอนในช่องต้นทาง ระหว่างกำลังลาก")]
    [Range(0f, 1f)]
    [SerializeField] private float draggingAlpha = 0.3f;

    [Header("Tooltip (v2)")]
    [Tooltip("วางเมาส์บนช่อง = กล่องบอกชื่อ + ค่าที่ได้เมื่อกิน")]
    [SerializeField] private bool showTooltip = true;

    [Tooltip("ระยะห่างของกล่องจากเมาส์ (หน่วยตาม Canvas) ค่าบวก = ขึ้นไปด้านบนขวาของเมาส์")]
    [SerializeField] private Vector2 tooltipOffset = new Vector2(16f, 24f);

    [Tooltip("ขนาดตัวอักษรในกล่อง")]
    [Min(8f)] [SerializeField] private float tooltipFontSize = 22f;

    [Tooltip("[description] ความกว้างสูงสุดของข้อความในกล่อง (หน่วยตาม Canvas) ยาวกว่านี้ = ขึ้นบรรทัดใหม่ / 0 = ไม่จำกัด")]
    [Min(0f)] [SerializeField] private float tooltipMaxWidth = 420f;

    [Tooltip("ข้อความในกล่อง เมื่อวัตถุดิบนี้กินดิบไม่ได้")]
    [SerializeField] private string notEdibleRawText = "Can't be eaten raw.";

    [Tooltip("ข้อความในกล่อง เมื่อจานนี้ไม่ฟื้นอะไรเลย")]
    [SerializeField] private string noRestoreText = "Restores nothing.";

    [Tooltip("ข้อความในกล่อง เมื่อของในช่องนี้หมดแล้ว")]
    [SerializeField] private string noneLeftText = "None left.";

    [Header("Messages")]
    [Tooltip("ข้อความตอนลากของที่ใส่ Hotbar ไม่ได้มาวาง ({0} = ชื่อ)")]
    [SerializeField] private string cannotAssignFormat = "{0} can't go in the hotbar.";

    [Tooltip("[v2] ข้อความตอนลากช่องรวมของจานหลายแบบมาวาง (ต้องลากแถวในแผงรายละเอียดแทน)")]
    [SerializeField] private string pickRowMessage = "Click the dish, then drag a row from the details panel.";

    // ช่องนี้คือช่องที่เท่าไร (0–9) ตั้งโดย HotbarUI
    public int Index { get; private set; }

    public ItemData CurrentItem { get; private set; }

    // [v2] คุณภาพที่ช่องนี้จำไว้ (null = ไม่ระบุ)
    public DishQuality? CurrentQuality { get; private set; }

    // ส่งสัญญาณเมื่อคลิกช่องนี้
    public event Action<HotbarSlotUI> OnClicked;

    private Hotbar hotbar;
    private bool isDragging;

    // [v2] กรอบไฮไลท์ตอนเมาส์วาง (ใส่ด้วยโค้ดตอนวาดครั้งแรก)
    private HoverHighlight hover;
    private HoverHighlight Hover => hover != null ? hover : (hover = HoverHighlight.Ensure(gameObject));

    // [v2] สีเดิมของตัวเลขจำนวน (จำไว้ตอนวาดครั้งแรก ใช้คืนค่าเมื่อช่องไม่ได้จำคุณภาพ)
    private Color baseCountColor = Color.white;
    private bool countColorCached;

    // [v2] กล่องตอนวางเมาส์
    private bool isHovered;
    private int currentCount;
    private string lastTooltipText;

    // การลากล่าสุดถูกวางลงช่อง Hotbar สำเร็จหรือไม่ (OnDrop ของปลายทางถูกเรียกก่อน OnEndDrag ของต้นทาง)
    private static bool lastDropHandled;

    // ตั้งเลขช่อง ข้อความปุ่ม และ Hotbar ที่ช่องนี้แสดง (ช่อง 10 ใช้ปุ่ม 0)
    public void Setup(int index, Hotbar owner)
    {
        Index = index;
        hotbar = owner;

        if (keyText != null)
        {
            keyText.text = index == 9 ? "0" : (index + 1).ToString();
        }
    }

    // แสดงไอเทมพร้อมจำนวนในกระเป๋า (item = null คือช่องว่าง)
    public void SetItem(ItemData item, int count)
    {
        SetItem(item, count, null);
    }

    // [v2] แสดงไอเทมพร้อมจำนวน + คุณภาพที่ช่องจำไว้ (null = ไม่ระบุ)
    public void SetItem(ItemData item, int count, DishQuality? quality)
    {
        CurrentItem = item;
        CurrentQuality = item != null ? quality : null;
        currentCount = item != null ? count : 0;

        if (iconImage != null)
        {
            if (item == null)
            {
                iconImage.enabled = false;
                iconImage.sprite = null;
            }
            else
            {
                iconImage.enabled = true;
                iconImage.sprite = item.icon;
                iconImage.preserveAspect = item.icon != null;

                Color color = item.icon != null ? Color.white : placeholderColor;
                if (count <= 0)
                {
                    // [v2] หมดแล้ว = สีเทา (ช่องยังอยู่)
                    color = new Color(color.r * emptyGray, color.g * emptyGray, color.b * emptyGray, emptyAlpha);
                }
                if (isDragging)
                {
                    color.a = Mathf.Min(color.a, draggingAlpha);
                }
                iconImage.color = color;
            }
        }

        if (countText != null)
        {
            // แสดงตัวเลขเมื่อมีมากกว่า 1 ชิ้น หรือเหลือ 0 (บอกว่าหมดแล้ว)
            bool show = item != null && count != 1;
            countText.text = show ? count.ToString() : "";

            // [v2] สีตัวเลขบอกคุณภาพที่ช่องจำไว้
            if (!countColorCached)
            {
                baseCountColor = countText.color;
                countColorCached = true;
            }
            countText.color = tintCountByQuality && CurrentQuality.HasValue ? CozyTheme.QualityOnPaper(CurrentQuality.Value) : baseCountColor; // [16 ธ.ค.] สีเข้มสำหรับช่องพื้นครีม
        }

        // [v2] กรอบไฮไลท์: ช่องที่มีทางลัด = ขึ้น (รวมช่องสีเทาที่ของหมด เพราะยังเลือก/ลากได้) / ช่องว่าง = ไม่ขึ้น
        Hover.Interactable = item != null;
    }

    public void SetSelected(bool selected)
    {
        if (selectionFrame != null)
        {
            selectionFrame.SetActive(selected);
        }
    }

    // ---------- [13 ธ.ค. ดึก] ป้ายช่องจานหมวด ----------

    // ป้ายลูกศรขึ้น/ลง (สร้างด้วยโค้ดครั้งแรกที่ต้องใช้ ไม่แก้ prefab/ฉาก)
    private GameObject switchBadge;

    private static Sprite badgeUpSprite;
    private static Sprite badgeDownSprite;

    private static readonly Color BadgeColor = new Color(1f, 0.86f, 0.45f, 1f);

    // ช่องนี้สลับวัตถุดิบ/คุณภาพได้ (จานหมวด) = แสดงป้าย
    public void SetSwitchable(bool switchable)
    {
        if (!switchable)
        {
            if (switchBadge != null && switchBadge.activeSelf)
            {
                switchBadge.SetActive(false);
            }
            return;
        }

        if (switchBadge == null)
        {
            CreateSwitchBadge();
        }

        if (!switchBadge.activeSelf)
        {
            switchBadge.SetActive(true);
        }
        switchBadge.transform.SetAsLastSibling();
    }

    private void CreateSwitchBadge()
    {
        if (badgeUpSprite == null) badgeUpSprite = MakeTriangleSprite(true);
        if (badgeDownSprite == null) badgeDownSprite = MakeTriangleSprite(false);

        switchBadge = new GameObject("SwitchBadge", typeof(RectTransform));
        switchBadge.layer = gameObject.layer;
        RectTransform badge = switchBadge.GetComponent<RectTransform>();
        badge.SetParent(transform, false);
        badge.anchorMin = new Vector2(1f, 1f);
        badge.anchorMax = new Vector2(1f, 1f);
        badge.pivot = new Vector2(1f, 1f);
        badge.anchoredPosition = new Vector2(-4f, -4f);
        badge.sizeDelta = new Vector2(14f, 18f);

        // ไม่ให้ Layout Group ของช่อง (ถ้ามี) มาจัดตำแหน่ง
        LayoutElement layout = switchBadge.AddComponent<LayoutElement>();
        layout.ignoreLayout = true;

        AddTriangle(badge, "Up", badgeUpSprite, new Vector2(0.5f, 1f));
        AddTriangle(badge, "Down", badgeDownSprite, new Vector2(0.5f, 0f));
    }

    private static void AddTriangle(RectTransform parent, string objectName, Sprite sprite, Vector2 anchor)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(14f, 8f);

        Image image = go.AddComponent<Image>();
        image.sprite = sprite;
        image.color = BadgeColor;
        image.raycastTarget = false;

        // เงาดำ ให้เห็นชัดบนไอคอนทุกสี
        Shadow shadow = go.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
        shadow.effectDistance = new Vector2(1f, -1f);
    }

    // สามเหลี่ยมแบบพิกเซล 7 × 4 (ฟอนต์ในเกมไม่มีตัว ▲ ▼)
    private static Sprite MakeTriangleSprite(bool up)
    {
        const int width = 7;
        const int height = 4;
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.hideFlags = HideFlags.DontSave;

        for (int y = 0; y < height; y++)
        {
            // แถวล่าง (y = 0) ของสามเหลี่ยมชี้ขึ้น = กว้างสุด
            int half = up ? (height - 1 - y) : y;
            for (int x = 0; x < width; x++)
            {
                bool filled = Mathf.Abs(x - width / 2) <= half;
                texture.SetPixel(x, y, filled ? Color.white : new Color(1f, 1f, 1f, 0f));
            }
        }
        texture.Apply();

        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 16f);
        sprite.hideFlags = HideFlags.DontSave;
        return sprite;
    }

    // ---------- [v2] กล่องตอนวางเมาส์ ----------

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        UpdateTooltip();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        HideTooltip();
    }

    private void Update()
    {
        // อัปเดตทุกเฟรมเฉพาะช่องที่เมาส์วางอยู่ (จำนวน/คุณภาพเปลี่ยน, เปิดร้าน, เริ่มลาก)
        if (isHovered)
        {
            UpdateTooltip();
        }
    }

    private void UpdateTooltip()
    {
        if (!showTooltip || CurrentItem == null || isDragging || IsLocked() || DragIconUI.IsDragging)
        {
            HideTooltip();
            return;
        }

        string content = BuildTooltipText();
        if (content == lastTooltipText && FloatingTooltip.IsShowing)
        {
            return;
        }

        lastTooltipText = content;
        FloatingTooltip.Show(this, content, this, new Vector2(0f, 0f), tooltipOffset, tooltipFontSize, tooltipMaxWidth);
    }

    private void HideTooltip()
    {
        lastTooltipText = null;
        FloatingTooltip.Hide(this);
    }

    // ชื่อ (+ คุณภาพที่จะกิน) / ค่าที่ได้เมื่อกิน 1 ชิ้น (ตัวเลขเดียวกับตอนกินจริง) / ของอื่นๆ = ชื่อ + ชนิด
    private string BuildTooltipText()
    {
        ItemData item = CurrentItem;
        StringBuilder sb = new StringBuilder();
        bool isFood = item.itemType == ItemType.Ingredient || item.itemType == ItemType.Dish;

        Inventory inventory = hotbar != null ? hotbar.Inventory : null;
        DishQuality? eatQuality = RestoreText.QualityToEat(item, inventory, CurrentQuality);

        sb.Append($"<b>{item.itemName}</b>");
        if (eatQuality.HasValue)
        {
            sb.Append($" · {DishQualityUtil.ColoredLabel(eatQuality.Value, true)}"); // [16 ธ.ค.] กล่องรายละเอียดพื้นกระดาษ
        }

        if (!isFood)
        {
            sb.Append($"\n<size=85%>{item.itemType}</size>");
            // [เฟส 2 ข้อ 6] เครื่องมือ/วัสดุ: บอกด้วยว่าใช้ทำอะไร
            if ((item.itemType == ItemType.Tool || item.itemType == ItemType.Material) && !string.IsNullOrWhiteSpace(item.description))
            {
                sb.Append($"\n<size=85%>{item.description}</size>");
            }
            return sb.ToString();
        }

        if (!string.IsNullOrWhiteSpace(item.description))
        {
            sb.Append($"\n<size=85%>{item.description}</size>");
        }

        if (!RestoreText.AppendLines(sb, item, eatQuality))
        {
            RestoreText.AppendDim(sb, item.itemType == ItemType.Ingredient ? notEdibleRawText : noRestoreText);
        }

        if (currentCount <= 0)
        {
            RestoreText.AppendDim(sb, noneLeftText);
        }

        return sb.ToString();
    }

    // ---------- คลิก ----------

    // [12 ธ.ค.] กระเป๋าที่เปิดอยู่ (หาครั้งเดียว)
    private static InventoryUI cachedInventoryUI;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        // [12 ธ.ค.] เปิดกระเป๋าอยู่ + Shift + คลิกซ้าย = เอาของออกจากช่องนี้ (คู่กับ Shift + คลิกในกระเป๋า = ใส่)
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.shiftKey.isPressed && CurrentItem != null && hotbar != null && !IsLocked() && IsBagOpen())
        {
            Debug.Log($"Hotbar: Shift-click removed {CurrentItem.itemName} from slot {Index + 1}.");
            hotbar.ClearSlot(Index);
            return;
        }

        OnClicked?.Invoke(this);
    }

    private static bool IsBagOpen()
    {
        if (cachedInventoryUI == null)
        {
            cachedInventoryUI = FindFirstObjectByType<InventoryUI>(FindObjectsInactive.Include);
        }
        return cachedInventoryUI != null && cachedInventoryUI.IsOpen;
    }

    // ---------- ลากออกจากช่องนี้ ----------

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left || CurrentItem == null || hotbar == null || IsLocked())
        {
            return;
        }

        isDragging = true;
        lastDropHandled = false;
        DragIconUI.Begin(this, CurrentItem, eventData.position);
        SetIconAlpha(draggingAlpha);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (isDragging)
        {
            DragIconUI.Move(eventData.position);
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!isDragging)
        {
            return;
        }

        isDragging = false;
        DragIconUI.End();

        // ไม่ได้วางลงช่อง Hotbar ไหนเลย = ลากออก เอาทางลัดออก
        if (!lastDropHandled && hotbar != null)
        {
            Debug.Log($"Hotbar: Removed {CurrentItem?.itemName} from slot {Index + 1}.");
            hotbar.ClearSlot(Index);
        }

        lastDropHandled = false;

        // วาดช่องนี้ใหม่ (คืนความทึบของไอคอน)
        if (hotbar != null)
        {
            SetItem(hotbar.GetSlot(Index), hotbar.GetCount(Index), hotbar.GetQuality(Index));
        }
    }

    // ---------- รับของที่ลากมาวาง ----------

    public void OnDrop(PointerEventData eventData)
    {
        if (hotbar == null || eventData.pointerDrag == null || IsLocked())
        {
            return;
        }

        // มาจากช่องอื่นใน Hotbar = สลับ
        HotbarSlotUI fromHotbar = eventData.pointerDrag.GetComponent<HotbarSlotUI>();
        if (fromHotbar != null)
        {
            if (!fromHotbar.isDragging)
            {
                return;
            }

            lastDropHandled = true;
            if (fromHotbar != this)
            {
                hotbar.SwapSlots(fromHotbar.Index, Index);
                hotbar.Select(Index);
            }
            return;
        }

        // มาจากกระเป๋า = ใส่ทางลัด
        InventorySlotUI fromBag = eventData.pointerDrag.GetComponent<InventorySlotUI>();
        if (fromBag != null && fromBag.CurrentItem != null)
        {
            // [v2] ช่องรวมของจานหลายแบบ (Sushi ทุกแบบ) ใส่ Hotbar ไม่ได้ ต้องเลือกแบบ × คุณภาพ จากแถว
            if (!fromBag.AllowHotbarDrag)
            {
                NotificationUI.Post(pickRowMessage);
                return;
            }

            if (!Hotbar.CanAssign(fromBag.CurrentItem))
            {
                NotificationUI.Post(string.Format(cannotAssignFormat, fromBag.CurrentItem.itemName));
                return;
            }

            hotbar.SetSlot(Index, fromBag.CurrentItem);
            hotbar.Select(Index);
            Debug.Log($"Hotbar: Put {fromBag.CurrentItem.itemName} in slot {Index + 1}.");
            return;
        }

        // [v2] มาจากแถวจานในแผงรายละเอียดของกระเป๋า (แบบ × คุณภาพ)
        DishVariantRowUI fromRow = eventData.pointerDrag.GetComponent<DishVariantRowUI>();
        if (fromRow != null && fromRow.Item != null)
        {
            if (!Hotbar.CanAssign(fromRow.Item))
            {
                NotificationUI.Post(string.Format(cannotAssignFormat, fromRow.Item.itemName));
                return;
            }

            hotbar.SetSlot(Index, fromRow.Item, fromRow.Quality);
            hotbar.Select(Index);
            Debug.Log($"Hotbar: Put {fromRow.Item.itemName} ({DishQualityUtil.Label(fromRow.Quality)}) in slot {Index + 1}.");
        }
    }

    // ---------- ภายใน ----------

    private void SetIconAlpha(float alpha)
    {
        if (iconImage == null || !iconImage.enabled)
        {
            return;
        }

        Color color = iconImage.color;
        color.a = Mathf.Min(color.a, alpha);
        iconImage.color = color;
    }

    private static bool IsLocked()
    {
        return ShopManager.Instance != null && ShopManager.Instance.IsServing;
    }

    // ถ้าช่องถูกปิดระหว่างลาก ให้ซ่อนไอคอน / [v2] ปิดกล่องตอนวางเมาส์ด้วย
    private void OnDisable()
    {
        if (isDragging)
        {
            isDragging = false;
            DragIconUI.End();
        }

        isHovered = false;
        HideTooltip();
    }
}
