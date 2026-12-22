using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// แถวช่องเมนู 1 ช่องในหน้าต่างเลือกเมนู: ชื่อเมนู, ที่มาของจาน, ปุ่ม − / + , จำนวน และปุ่มเอาออก
// MenuSelectionUI สร้างแถวนี้จากแม่แบบ (template) ตามจำนวนช่องเมนู
// [22 ธ.ค. ผู้ใช้] แถวเตี้ยลง (เห็นครบ 5 ช่องโดยไม่ต้องเลื่อน) / ช่องว่าง = พื้นเหลืองอ่อน กรอบเส้นประ (ปรับด้วยโค้ดตอนเล่น ไม่แก้ฉาก)
// [19 ธ.ค. ผู้ใช้] ป้ายประเภทสีหน้าชื่อ + เมนูนิยม = เครื่องหมายหน้าชื่อ + ป้ายทอง Popular (MenuRowDecor)
public class MenuSlotRowUI : MonoBehaviour
{
    [Header("References")]
    [Tooltip("ชื่อเมนู (ช่องว่างจะแสดงข้อความแนะนำ)")]
    [SerializeField] private TMP_Text nameText;

    [Tooltip("ข้อมูลเพิ่ม เช่น ทำไว้แล้วกี่จาน ทำได้สูงสุดกี่จาน")]
    [SerializeField] private TMP_Text infoText;

    [Tooltip("ตัวเลขจำนวนจานที่ตั้งไว้")]
    [SerializeField] private TMP_Text countText;

    [SerializeField] private Button minusButton;
    [SerializeField] private Button plusButton;

    [Tooltip("ปุ่มเอาเมนูออกจากช่อง")]
    [SerializeField] private Button removeButton;

    [Header("Text")]
    [Tooltip("ข้อความในช่องว่าง ({0} = เลขช่อง)")]
    [SerializeField] private string freeSlotFormat = "Slot {0} is free: pick a recipe on the right";

    // ความสูงแถว (MenuSelectionUI ใช้คิดตำแหน่งเลื่อนด้วย)
    public const float RowHeight = 82f;

    public static readonly Color FreeColor = new Color(0.984f, 0.933f, 0.769f, 1f);      // พื้นช่องว่าง
    public static readonly Color FreeFrameColor = new Color(0.851f, 0.604f, 0.122f, 1f); // เส้นประ
    public static readonly Color FreeTextColor = new Color(0.541f, 0.353f, 0.071f, 1f);

    private Image rowBackground;
    private Color baseBackgroundColor;
    private GameObject freeFrame;
    private TMP_Text freeText;

    private MenuRowDecor decor;

    // ช่องนี้คือช่องที่เท่าไร (0 = ช่องแรก)
    public int Index { get; private set; }

    // ส่งสัญญาณเมื่อกดปุ่ม (ส่งเลขช่อง)
    public event Action<int> OnMinus;
    public event Action<int> OnPlus;
    public event Action<int> OnRemove;

    private void Awake()
    {
        if (minusButton != null) minusButton.onClick.AddListener(() => OnMinus?.Invoke(Index));
        if (plusButton != null) plusButton.onClick.AddListener(() => OnPlus?.Invoke(Index));
        if (removeButton != null) removeButton.onClick.AddListener(() => OnRemove?.Invoke(Index));

        rowBackground = GetComponent<Image>();
        if (rowBackground != null) baseBackgroundColor = rowBackground.color;
        ApplyCompactHeight();
    }

    // แถวเตี้ยลง: ขยับชื่อและข้อมูลให้พอดีความสูงใหม่ (ต้องทำก่อน MenuRowDecor คิดตำแหน่งป้าย)
    private void ApplyCompactHeight()
    {
        if (TryGetComponent(out LayoutElement layout))
        {
            layout.minHeight = RowHeight;
            layout.preferredHeight = RowHeight;
        }
        if (nameText != null) SetTop(nameText.rectTransform, 5f, 38f);
        if (infoText != null) SetTop(infoText.rectTransform, 45f, 30f);
    }

    private static void SetTop(RectTransform rect, float top, float height)
    {
        rect.offsetMax = new Vector2(rect.offsetMax.x, -top);
        rect.offsetMin = new Vector2(rect.offsetMin.x, -(top + height));
    }

    // พื้นเหลือง + เส้นประ + ข้อความกลางช่อง (สร้างตอนใช้ครั้งแรก)
    private void ShowFree(bool free)
    {
        if (free && freeFrame == null)
        {
            freeFrame = CozyUIFactory.MakeDashedFrame(transform, FreeFrameColor, 3, 10, 6);
            freeText = CozyUIFactory.MakeText(transform, "FreeText", 22f, FreeTextColor, TextAlignmentOptions.Center, false);
            CozyUIFactory.Stretch(freeText.rectTransform, 12f, 12f, 0f, 0f);
        }

        if (rowBackground != null) rowBackground.color = free ? FreeColor : baseBackgroundColor;
        if (freeFrame != null) freeFrame.SetActive(free);
        if (freeText != null)
        {
            freeText.gameObject.SetActive(free);
            freeText.text = string.Format(freeSlotFormat, Index + 1);
        }
    }

    public void SetIndex(int index)
    {
        Index = index;
    }

    // แสดงข้อมูลช่อง: entry = ข้อมูลช่อง, max = ตั้งได้สูงสุด, dishesInBag = จานที่ทำไว้แล้ว
    // [19 ธ.ค.] popular = เมนูนิยมวันนี้ / marker = เครื่องหมายหน้าชื่อเมนูนิยม
    public void Show(DailyMenu.MenuEntry entry, int max, int dishesInBag, bool popular = false, string marker = "*")
    {
        bool empty = entry == null || entry.IsEmpty;
        ShowFree(empty);

        if (nameText != null)
        {
            string recipeName = empty ? "" : (popular ? $"{marker} {entry.Recipe.recipeName}" : entry.Recipe.recipeName);
            nameText.text = recipeName;

            if (decor == null) decor = new MenuRowDecor(nameText);
            decor.Apply(!empty, empty ? DishCourse.Main : entry.Recipe.course, !empty && popular);
        }

        if (infoText != null)
        {
            if (empty)
            {
                infoText.text = "";
            }
            else
            {
                int fromDishes = Mathf.Min(entry.Planned, dishesInBag);
                int toCook = entry.Planned - fromDishes;
                infoText.text = $"{entry.Recipe.cuisine} · ready {fromDishes} + cook {toCook}  (max {max})";
            }
        }

        if (countText != null)
        {
            countText.text = empty ? "" : entry.Planned.ToString();
        }

        if (minusButton != null)
        {
            minusButton.gameObject.SetActive(!empty);
            minusButton.interactable = !empty && entry.Planned > 0;
        }

        if (plusButton != null)
        {
            plusButton.gameObject.SetActive(!empty);
            plusButton.interactable = !empty && entry.Planned < max;
        }

        if (removeButton != null)
        {
            removeButton.gameObject.SetActive(!empty);
        }
    }
}
