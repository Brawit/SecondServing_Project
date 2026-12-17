using System.Collections.Generic;
using TMPro;
using UnityEngine;

// แถบ Hotbar ด้านล่างจอ: แสดงช่อง 10 ช่องตามข้อมูลใน Hotbar ของผู้เล่น
// - อัปเดตเมื่อช่องเปลี่ยน เลือกช่องใหม่ หรือจำนวนของในกระเป๋าเปลี่ยน
// - จางลงตอนเปิดร้าน (ล็อก ใช้ของไม่ได้)
// - แสดงชื่อไอเทมที่เลือกอยู่เหนือแถบ
// - [13 ธ.ค. ดึก ผู้ใช้] ช่องจานหมวดมีป้ายลูกศรขึ้นลง + เลือกช่องนั้นอยู่ = บรรทัดคำใบ้ปุ่มเหนือชื่อ (สร้างด้วยโค้ด ไม่แก้ฉาก)
// - ลาก/วางของ จัดการที่ HotbarSlotUI แต่ละช่อง
// สร้างให้อัตโนมัติได้จากเมนู Tools > Second Serving > Build Hotbar HUD
[RequireComponent(typeof(CanvasGroup))]
public class HotbarUI : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Hotbar ของผู้เล่น (เว้นว่างไว้ จะหาในฉากให้เอง)")]
    [SerializeField] private Hotbar hotbar;

    [Tooltip("ช่องทั้ง 10 ช่อง เรียงจากซ้ายไปขวา")]
    [SerializeField] private List<HotbarSlotUI> slots = new List<HotbarSlotUI>();

    [Tooltip("ข้อความชื่อไอเทมที่เลือก (เว้นว่างได้)")]
    [SerializeField] private TMP_Text selectedNameText;

    [Header("Lock")]
    [Tooltip("[2.5] ซ่อนแถบทั้งหมดตอนเปิดร้าน (ไม่ติ๊ก = แค่จางตาม Locked Alpha)")]
    [SerializeField] private bool hideWhileServing = true;

    [Tooltip("ความโปร่งของแถบตอนล็อก (เปิดร้าน) ใช้เมื่อไม่ได้ติ๊ก Hide While Serving")]
    [Range(0f, 1f)]
    [SerializeField] private float lockedAlpha = 0.45f;

    [Header("Switch Hint")]
    [Tooltip("[13 ธ.ค. ดึก] เลือกช่องจานหมวดอยู่ = แสดงคำใบ้ปุ่มสลับวัตถุดิบ/คุณภาพ เหนือชื่อไอเทม")]
    [SerializeField] private bool showSwitchHint = true;

    [Tooltip("ข้อความคำใบ้ (ฟอนต์ในเกมไม่มีตัวลูกศร ใช้คำแทน)")]
    [SerializeField] private string switchHintText = "Shift + Scroll:  up = ingredient  ·  down = quality";

    [Tooltip("ขนาดตัวอักษรคำใบ้")]
    [Min(8f)] [SerializeField] private float switchHintFontSize = 17f;

    [Tooltip("สีคำใบ้")]
    [SerializeField] private Color switchHintColor = new Color(1f, 0.86f, 0.45f, 0.9f);

    private TMP_Text switchHint;

    private CanvasGroup canvasGroup;
    private Inventory inventory;
    private bool wasLocked;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();

        if (hotbar == null)
        {
            hotbar = FindFirstObjectByType<Hotbar>();
        }

        if (hotbar == null)
        {
            Debug.LogWarning("HotbarUI: No Hotbar found in the scene.", this);
            return;
        }

        inventory = hotbar.GetComponent<Inventory>();
        CreateSwitchHint();

        if (slots.Count != Hotbar.SlotCount)
        {
            Debug.LogWarning($"HotbarUI: Expected {Hotbar.SlotCount} slots but has {slots.Count}.", this);
        }

        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i] == null) continue;
            slots[i].Setup(i, hotbar);
            slots[i].OnClicked += HandleSlotClicked;
        }
    }

    private void OnEnable()
    {
        if (hotbar != null)
        {
            hotbar.OnSlotsChanged += Refresh;
            hotbar.OnSelectionChanged += HandleSelectionChanged;
        }

        if (inventory != null)
        {
            inventory.OnChanged += Refresh;
        }

        Refresh();
        ApplyLock(IsLocked());
    }

    private void OnDisable()
    {
        if (hotbar != null)
        {
            hotbar.OnSlotsChanged -= Refresh;
            hotbar.OnSelectionChanged -= HandleSelectionChanged;
        }

        if (inventory != null)
        {
            inventory.OnChanged -= Refresh;
        }
    }

    private void OnDestroy()
    {
        foreach (HotbarSlotUI slot in slots)
        {
            if (slot != null)
            {
                slot.OnClicked -= HandleSlotClicked;
            }
        }
    }

    private void Update()
    {
        // เช็กสถานะร้านทุกเฟรม (เปลี่ยนสีเฉพาะตอนสถานะเปลี่ยน)
        bool locked = IsLocked();
        if (locked != wasLocked)
        {
            ApplyLock(locked);
        }
    }

    // วาดทุกช่องใหม่
    public void Refresh()
    {
        if (hotbar == null)
        {
            return;
        }

        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i] == null) continue;
            slots[i].SetItem(hotbar.GetSlot(i), hotbar.GetCount(i), hotbar.GetQuality(i));
            slots[i].SetSelected(i == hotbar.SelectedIndex);
            slots[i].SetSwitchable(hotbar.IsCategoryDishSlot(i));
        }

        UpdateSelectedName();
    }

    private void HandleSelectionChanged(int index)
    {
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i] != null)
            {
                slots[i].SetSelected(i == index);
            }
        }

        UpdateSelectedName();
    }

    private void HandleSlotClicked(HotbarSlotUI slot)
    {
        if (hotbar != null)
        {
            hotbar.Select(slot.Index);
        }
    }

    private void UpdateSelectedName()
    {
        // [13 ธ.ค. ดึก] คำใบ้ปุ่มสลับ: เฉพาะตอนเลือกช่องจานหมวด
        if (switchHint != null && hotbar != null)
        {
            bool show = showSwitchHint && hotbar.IsCategoryDishSlot(hotbar.SelectedIndex);
            if (switchHint.gameObject.activeSelf != show)
            {
                switchHint.gameObject.SetActive(show);
            }
        }

        if (selectedNameText == null || hotbar == null)
        {
            return;
        }

        ItemData item = hotbar.SelectedItem;
        DishQuality? quality = hotbar.SelectedQuality;

        // [v2] ช่องที่จำคุณภาพ = ต่อท้ายคุณภาพ เช่น "Sushi (Tilapia) · OK"
        if (item == null) selectedNameText.text = "";
        else if (quality.HasValue) selectedNameText.text = $"{item.itemName} · {DishQualityUtil.ColoredLabel(quality.Value)}";
        else selectedNameText.text = item.itemName;
    }

    // [13 ธ.ค. ดึก] บรรทัดคำใบ้ อยู่เหนือข้อความชื่อไอเทม (ไม่มีข้อความชื่อ = อยู่เหนือแถบ)
    private void CreateSwitchHint()
    {
        if (switchHint != null)
        {
            return;
        }

        GameObject go = new GameObject("SwitchHint", typeof(RectTransform));
        go.layer = gameObject.layer;
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(transform, false);
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 0f);

        float y = 4f;
        if (selectedNameText != null)
        {
            RectTransform nameRect = selectedNameText.rectTransform;
            if (nameRect.parent == transform)
            {
                y = nameRect.anchoredPosition.y + nameRect.sizeDelta.y;
            }
            else
            {
                y = 38f;
            }
        }
        rect.anchoredPosition = new Vector2(0f, y);
        rect.sizeDelta = new Vector2(0f, switchHintFontSize + 8f);

        TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
        if (selectedNameText != null)
        {
            text.font = selectedNameText.font;
        }
        text.fontSize = switchHintFontSize;
        text.color = switchHintColor;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        text.text = switchHintText;

        switchHint = text;
        go.SetActive(false);
    }

    private static bool IsLocked()
    {
        return ShopManager.Instance != null && ShopManager.Instance.IsServing;
    }

    private void ApplyLock(bool locked)
    {
        wasLocked = locked;

        if (canvasGroup != null)
        {
            canvasGroup.alpha = locked ? (hideWhileServing ? 0f : lockedAlpha) : 1f;

            // ซ่อนอยู่ = คลิก/ลากไม่ได้
            bool hidden = locked && hideWhileServing;
            canvasGroup.blocksRaycasts = !hidden;
            canvasGroup.interactable = !hidden;
        }
    }
}
