using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// [19 ธ.ค. ผู้ใช้เลือกแบบ 4] การ์ดสูตรด้านขวาของหน้าต่างทำอาหาร (CookingMenuUI)
// - แสดงสูตรที่กรอบทองเลือกอยู่: ชื่อ / ดาว · ประเทศ · ประเภท / วัตถุดิบแถวละ 1 อย่าง (ไอคอน ชื่อ xจำนวนในกระเป๋า) / Can cook · In bag
// - ช่องหมวด (Any Vegetable ฯลฯ) = แถวพื้นทอง แสดงตัวที่เลือกอยู่ (เปลี่ยนตาม A/D)
// - ของไม่พอ = ตัวเลขสีแดง / เครื่องปรุงในตู้ไม่จำกัดไม่ได้อยู่ในช่องสูตร จึงไม่แสดง (ผู้ใช้ตกลง)
// - CookingMenuUI สร้างการ์ดนี้ด้วยโค้ดตอนเปิดหน้าต่างครั้งแรก (Build) ไม่ต้องแก้ฉาก
public class CookingRecipeDetailPanel : MonoBehaviour
{
    [Header("Text")]
    [Tooltip("หัวข้อรายการวัตถุดิบ")]
    [SerializeField] private string ingredientsHeader = "Ingredients";

    [Tooltip("จำนวนในกระเป๋า ({0} = จำนวน)")]
    [SerializeField] private string countFormat = "x{0}";

    private const float RowHeight = 36f;
    private const float IconSize = 24f;

    private class Row
    {
        public GameObject root;
        public Image background;
        public Image icon;
        public TMP_Text nameText;
        public TMP_Text countText;
    }

    private TMP_Text titleText;
    private TMP_Text infoText;
    private TMP_Text headerText;
    private TMP_Text footerText;
    private RectTransform rowsRoot;
    private readonly List<Row> rows = new List<Row>();
    private readonly List<ItemData> fixedItems = new List<ItemData>();
    private bool built;

    // ---------- สร้าง ----------

    // สร้างเนื้อหาการ์ดบนวัตถุนี้ (ต้องเรียกตอนหน้าต่างแสดงอยู่ ตัวหนังสือ TMP ถึงพร้อม)
    public void Build()
    {
        if (built)
        {
            return;
        }
        built = true;

        Image bg = gameObject.GetComponent<Image>();
        if (bg == null) bg = gameObject.AddComponent<Image>();
        CozyTheme.ApplySliced(bg, CozyTheme.SlotSprite, CozyTheme.Paper);
        bg.raycastTarget = false;

        VerticalLayoutGroup v = gameObject.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(18, 18, 16, 16);
        v.spacing = 4f;
        v.childAlignment = TextAnchor.UpperLeft;
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;

        titleText = MakeText(transform, "Title", 24f, CozyTheme.Text, TextAlignmentOptions.TopLeft, true);
        infoText = MakeText(transform, "Info", 16f, CozyTheme.MutedText, TextAlignmentOptions.TopLeft, true);
        AddSpacer(transform, 10f);
        headerText = MakeText(transform, "Header", 16f, CozyTheme.MutedText, TextAlignmentOptions.TopLeft, false);
        headerText.text = ingredientsHeader;

        GameObject rowsGo = new GameObject("Rows", typeof(RectTransform));
        rowsGo.layer = gameObject.layer;
        rowsGo.transform.SetParent(transform, false);
        rowsRoot = (RectTransform)rowsGo.transform;
        VerticalLayoutGroup rv = rowsGo.AddComponent<VerticalLayoutGroup>();
        rv.spacing = 2f;
        rv.childAlignment = TextAnchor.UpperLeft;
        rv.childControlWidth = true;
        rv.childControlHeight = true;
        rv.childForceExpandWidth = true;
        rv.childForceExpandHeight = false;

        AddSpacer(transform, 10f);
        footerText = MakeText(transform, "Footer", 16f, CozyTheme.MutedText, TextAlignmentOptions.TopLeft, false);
    }

    // ---------- แสดง ----------

    // recipe = null → ซ่อนการ์ด / choice = วัตถุดิบที่เลือกใส่ช่องหมวด / cookable, inBag = ตัวเลขเดียวกับในแถว
    public void Show(RecipeData recipe, ItemData choice, Inventory inventory, int cookable, int inBag)
    {
        if (!built)
        {
            Build();
        }

        bool visible = recipe != null;
        if (gameObject.activeSelf != visible)
        {
            gameObject.SetActive(visible);
        }
        if (!visible)
        {
            return;
        }

        titleText.text = recipe.recipeName;
        infoText.text = $"{CookingRecipeItemUI.StarsOf(recipe)}  {recipe.cuisine} · {recipe.course}";

        int used = 0;

        // ช่องหมวดก่อน (สิ่งที่ผู้เล่นเลือกเปลี่ยนได้)
        if (recipe.HasCategorySlot)
        {
            string categoryName = $"Any {RecipeSlot.CategoryLabel(recipe.CategorySlot.category)}";
            Row row = GetRow(used++);
            if (choice != null)
            {
                int have = inventory != null ? inventory.GetCount(choice) : 0;
                string name = $"{choice.itemName} <color={CozyTheme.Hex(CozyTheme.MutedText)}><size=75%>({categoryName})</size></color>";
                SetRow(row, choice.icon, name, CountLabel(have, 1), true);
            }
            else
            {
                SetRow(row, null, categoryName, "-", true);
            }
        }

        // ช่องวัตถุดิบตายตัว (ช่องซ้ำ = แถวเดียว ใช้ need ชิ้น)
        fixedItems.Clear();
        foreach (RecipeSlot slot in recipe.Slots)
        {
            if (slot.IsEmpty || slot.anyOfCategory || slot.item == null || fixedItems.Contains(slot.item))
            {
                continue;
            }
            fixedItems.Add(slot.item);
        }

        foreach (ItemData item in fixedItems)
        {
            int need = 0;
            foreach (RecipeSlot slot in recipe.Slots)
            {
                if (!slot.anyOfCategory && slot.item == item) need++;
            }
            int have = inventory != null ? inventory.GetCount(item) : 0;
            SetRow(GetRow(used++), item.icon, item.itemName, CountLabel(have, need), false);
        }

        for (int i = 0; i < rows.Count; i++)
        {
            bool show = i < used;
            if (rows[i].root.activeSelf != show)
            {
                rows[i].root.SetActive(show);
            }
        }

        string bagNote = inBag > 0 ? $" · In bag {inBag}" : "";
        footerText.text = $"Can cook {cookable}{bagNote}";
    }

    // จำนวนในกระเป๋า ไม่พอ = สีแดง
    private string CountLabel(int have, int need)
    {
        string text = string.Format(countFormat, have);
        return have >= need ? text : $"<color={CozyTheme.Hex(CozyTheme.LossText)}>{text}</color>";
    }

    private void SetRow(Row row, Sprite icon, string name, string count, bool category)
    {
        row.background.color = category ? CozyTheme.Highlight : new Color(1f, 1f, 1f, 0f);
        row.icon.sprite = icon;
        row.icon.enabled = icon != null;
        row.nameText.text = name;
        row.countText.text = count;
    }

    private Row GetRow(int index)
    {
        while (rows.Count <= index)
        {
            rows.Add(CreateRow(rows.Count));
        }
        return rows[index];
    }

    // แถววัตถุดิบ: [ไอคอน] ชื่อ ............ xจำนวน + เส้นคั่นบางๆ ด้านล่าง
    private Row CreateRow(int index)
    {
        Row row = new Row();

        GameObject go = new GameObject($"Ingredient_{index + 1}", typeof(RectTransform));
        go.layer = gameObject.layer;
        go.transform.SetParent(rowsRoot, false);
        row.root = go;

        row.background = go.AddComponent<Image>();
        CozyTheme.ApplySliced(row.background, CozyTheme.RoundSprite, new Color(1f, 1f, 1f, 0f));
        row.background.raycastTarget = false;

        LayoutElement le = go.AddComponent<LayoutElement>();
        le.minHeight = le.preferredHeight = RowHeight;

        HorizontalLayoutGroup h = go.AddComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(6, 8, 2, 2);
        h.spacing = 8f;
        h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = false;

        GameObject iconGo = new GameObject("Icon", typeof(RectTransform));
        iconGo.layer = gameObject.layer;
        iconGo.transform.SetParent(go.transform, false);
        row.icon = iconGo.AddComponent<Image>();
        row.icon.preserveAspect = true;
        row.icon.raycastTarget = false;
        LayoutElement ile = iconGo.AddComponent<LayoutElement>();
        ile.minWidth = ile.preferredWidth = IconSize;
        ile.minHeight = ile.preferredHeight = IconSize;

        row.nameText = MakeText(go.transform, "Name", 18f, CozyTheme.Text, TextAlignmentOptions.MidlineLeft, false);
        row.nameText.overflowMode = TextOverflowModes.Truncate;
        LayoutElement nle = row.nameText.gameObject.AddComponent<LayoutElement>();
        nle.flexibleWidth = 1f;
        nle.minWidth = 40f;

        row.countText = MakeText(go.transform, "Count", 18f, CozyTheme.Text, TextAlignmentOptions.MidlineRight, false);

        // เส้นคั่นด้านล่าง (ไม่อยู่ใน layout)
        GameObject lineGo = new GameObject("Line", typeof(RectTransform));
        lineGo.layer = gameObject.layer;
        lineGo.transform.SetParent(go.transform, false);
        lineGo.AddComponent<LayoutElement>().ignoreLayout = true;
        RectTransform lrt = (RectTransform)lineGo.transform;
        lrt.anchorMin = new Vector2(0f, 0f);
        lrt.anchorMax = new Vector2(1f, 0f);
        lrt.pivot = new Vector2(0.5f, 0f);
        lrt.offsetMin = new Vector2(4f, -2f);
        lrt.offsetMax = new Vector2(-4f, 0f);
        Image line = lineGo.AddComponent<Image>();
        line.color = CozyTheme.BarBack;
        line.raycastTarget = false;

        return row;
    }

    // ---------- ตัวช่วย ----------

    private void AddSpacer(Transform parent, float height)
    {
        GameObject go = new GameObject("Spacer", typeof(RectTransform));
        go.layer = gameObject.layer;
        go.transform.SetParent(parent, false);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.minHeight = le.preferredHeight = height;
    }

    private TMP_Text MakeText(Transform parent, string objectName, float size, Color color, TextAlignmentOptions align, bool wrap)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform));
        go.layer = gameObject.layer;
        go.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        TMP_FontAsset font = CozyTheme.Font;
        if (font != null)
        {
            tmp.font = font;
            tmp.fontSharedMaterial = font.material;
        }
        tmp.fontSize = size;
        tmp.fontStyle = FontStyles.Bold; // [17 ธ.ค.] รายการในหน้าต่าง = ตัวหนา
        tmp.color = color;
        tmp.alignment = align;
        tmp.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.richText = true;
        tmp.raycastTarget = false;
        return tmp;
    }
}
