using TMPro;
using UnityEngine;
using UnityEngine.UI;

// [19 ธ.ค. ผู้ใช้] ป้ายเล็กบนแถวในหน้าต่างเลือกเมนู (MenuSlotRowUI / MenuRecipeItemUI ใช้ร่วมกัน)
// - ป้ายประเภทสี (Main = น้ำตาลไม้ / Dessert = ส้มอิฐ / Drink = เขียว) หน้าชื่อจาน: เลื่อนชื่อไปทางขวาให้พอดีป้าย
// - ป้ายทอง "Popular" ต่อท้ายชื่อจาน (เมนูนิยมวันนี้)
// สร้างด้วยโค้ดตอนใช้ครั้งแรก (ไม่ต้องแก้ฉาก/แม่แบบ) / แถวที่คัดลอกจากแม่แบบที่เคยสร้างแล้ว = ลบของเก่าก่อนสร้างใหม่
public class MenuRowDecor
{
    private const float TagWidth = 70f;
    private const float TagHeight = 22f;
    private const float Gap = 8f;
    private const float PillWidth = 66f;

    // สีป้ายประเภท
    public static readonly Color MainColor = new Color(0.545f, 0.369f, 0.235f, 1f);
    public static readonly Color DessertColor = new Color(0.788f, 0.467f, 0.247f, 1f);
    public static readonly Color DrinkColor = new Color(0.369f, 0.541f, 0.227f, 1f);

    private readonly TMP_Text nameText;
    private RectTransform tagRoot;
    private Image tagBackground;
    private TMP_Text tagLabel;
    private RectTransform pillRoot;
    private float baseLeft;
    private bool built;

    public MenuRowDecor(TMP_Text name)
    {
        nameText = name;
    }

    public static Color CourseColor(DishCourse course)
    {
        switch (course)
        {
            case DishCourse.Dessert: return DessertColor;
            case DishCourse.Drink: return DrinkColor;
            default: return MainColor;
        }
    }

    // showTag = แสดงป้ายประเภท (ช่องว่าง = ไม่แสดง) / popular = ป้ายทองท้ายชื่อ
    public void Apply(bool showTag, DishCourse course, bool popular)
    {
        if (nameText == null)
        {
            return;
        }

        Build();

        RectTransform nameRt = nameText.rectTransform;
        nameRt.offsetMin = new Vector2(showTag ? baseLeft + TagWidth + Gap : baseLeft, nameRt.offsetMin.y);

        tagRoot.gameObject.SetActive(showTag);
        if (showTag)
        {
            tagBackground.color = CourseColor(course);
            tagLabel.text = course.ToString();
        }

        pillRoot.gameObject.SetActive(popular);
        if (popular)
        {
            // วางต่อท้ายตัวหนังสือชื่อ (ไม่เกินขอบขวาของช่องชื่อ)
            float textWidth = nameText.GetPreferredValues(nameText.text).x;
            float maxX = nameRt.rect.width - PillWidth;
            float x = nameRt.offsetMin.x + Mathf.Min(textWidth + Gap, Mathf.Max(0f, maxX));
            pillRoot.anchoredPosition = new Vector2(x, CenterY(nameRt));
        }
    }

    private void Build()
    {
        if (built)
        {
            return;
        }
        built = true;

        RectTransform nameRt = nameText.rectTransform;
        Transform parent = nameRt.parent;
        baseLeft = nameRt.offsetMin.x;

        // ของเก่าจากแม่แบบที่ถูกคัดลอกมา
        Transform oldTag = parent.Find("CourseTag");
        if (oldTag != null) Object.Destroy(oldTag.gameObject);
        Transform oldPill = parent.Find("PopularPill");
        if (oldPill != null) Object.Destroy(oldPill.gameObject);

        tagRoot = CreateBadge(parent, "CourseTag", TagWidth, Color.white, CozyTheme.RibbonText, "", out tagBackground, out tagLabel);
        tagRoot.anchoredPosition = new Vector2(baseLeft, CenterY(nameRt));

        pillRoot = CreateBadge(parent, "PopularPill", PillWidth, CozyTheme.Highlight, CozyTheme.Outline, "Popular", out _, out _);
    }

    // ป้ายมุมโค้ง + ตัวหนังสือกลาง (ยึดมุมซ้ายบนของแถว จุดหมุนซ้ายกลาง)
    private RectTransform CreateBadge(Transform parent, string objectName, float width, Color background, Color textColor, string text,
                                      out Image image, out TMP_Text label)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform));
        go.layer = nameText.gameObject.layer;
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.sizeDelta = new Vector2(width, TagHeight);

        image = go.AddComponent<Image>();
        CozyTheme.ApplySliced(image, CozyTheme.RoundSprite, background);
        image.raycastTarget = false;

        GameObject textGo = new GameObject("Label", typeof(RectTransform));
        textGo.layer = go.layer;
        RectTransform trt = (RectTransform)textGo.transform;
        trt.SetParent(rt, false);
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = textGo.AddComponent<TextMeshProUGUI>();
        TMP_FontAsset font = CozyTheme.Font != null ? CozyTheme.Font : nameText.font;
        if (font != null)
        {
            tmp.font = font;
            tmp.fontSharedMaterial = font.material;
        }
        tmp.fontSize = 14f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = textColor;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.richText = false;
        tmp.raycastTarget = false;
        tmp.text = text;
        label = tmp;
        return rt;
    }

    // กลางแนวตั้งของช่องชื่อ (ช่องชื่อยึดขอบบนของแถว)
    private static float CenterY(RectTransform nameRt)
    {
        return (nameRt.offsetMin.y + nameRt.offsetMax.y) * 0.5f;
    }
}
