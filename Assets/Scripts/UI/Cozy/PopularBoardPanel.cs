using System.Collections.Generic;
using TMPro;
using UnityEngine;

// [22 ธ.ค. ผู้ใช้เลือกจากภาพ] ป้ายเมนูนิยมหน้าร้านแบบกระดาษกรอบไม้: หัวริบบิ้น + เมนูละแถว (ดาว + ชื่อ + คำใบ้สูตรที่ยังไม่รู้)
// - PopularBoard เรียก Show / Hide / สร้างด้วยโค้ดตอนเล่น ไม่แก้ Prefab
// - ขอบล่างของป้ายอยู่ที่ขอบล่างของข้อความเดิม (อยู่เหนือกระดานพอดี) ขยายขึ้นด้านบนและออกข้างตามเนื้อหา
public class PopularBoardPanel : MonoBehaviour
{
    // 1 แถว: ชื่อเมนู + คำใบ้ (ว่าง = ไม่มี) + รู้สูตรแล้วหรือยัง
    public struct Line
    {
        public string title;
        public string hint;
        public bool known;
    }

    // ขนาด (หน่วยในฉาก 1 = 1 ช่อง)
    private const float OutlineWidth = 0.04f;
    private const float Edge = 0.14f;
    private const float Padding = 0.2f;
    private const float TitleHeight = 0.52f;
    private const float TitleGap = 0.12f;
    private const float TitleHeightText = 0.46f;
    private const float NameHeight = 0.42f;
    private const float HintHeight = 0.3f;
    private const float RowPadding = 0.07f;
    private const float StarSize = 0.36f;
    private const float StarSpace = 0.5f;
    private const float MinInnerWidth = 3f;

    private const float TitleFont = 3.5f;
    private const float NameFont = 3.1f;
    private const float HintFont = 2.4f;

    private TMP_Text anchor;
    private int baseOrder;

    public static PopularBoardPanel Create(TMP_Text anchorText)
    {
        GameObject go = new GameObject("PopularPanel");
        go.layer = anchorText.gameObject.layer;
        go.transform.SetParent(anchorText.transform, false);
        PopularBoardPanel panel = go.AddComponent<PopularBoardPanel>();
        panel.anchor = anchorText;
        TextMeshPro world = anchorText as TextMeshPro;
        panel.baseOrder = world != null ? world.sortingOrder : 30;
        go.SetActive(false);
        return panel;
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    // วาดใหม่ทั้งป้าย (เรียกเฉพาะตอนเปิดป้ายหรือเมนูนิยมเปลี่ยน) / lines ว่าง = แสดง emptyMessage แถวเดียว
    public void Show(string title, List<Line> lines, string emptyMessage)
    {
        gameObject.SetActive(true);
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            GameObject old = transform.GetChild(i).gameObject;
            old.SetActive(false); // Destroy มีผลท้ายเฟรม ซ่อนก่อนกันซ้อน
            Destroy(old);
        }

        // สร้างข้อความก่อนเพื่อวัดความกว้าง
        TMP_Text titleText = MakeText("Title", title, TitleFont, CozyTheme.RibbonText, TextAlignmentOptions.Center);
        float inner = Mathf.Max(MinInnerWidth, WidthOf(titleText) + 0.6f);

        List<TMP_Text> names = new List<TMP_Text>();
        List<TMP_Text> hints = new List<TMP_Text>();
        float rowsHeight = 0f;
        foreach (Line line in lines)
        {
            TMP_Text nameText = MakeText("Dish", line.title, NameFont, line.known ? CozyTheme.Text : CozyTheme.MutedText, TextAlignmentOptions.MidlineLeft);
            TMP_Text hintText = string.IsNullOrEmpty(line.hint) ? null : MakeText("Hint", line.hint, HintFont, CozyTheme.MutedText, TextAlignmentOptions.MidlineLeft);
            inner = Mathf.Max(inner, StarSpace + WidthOf(nameText));
            if (hintText != null) inner = Mathf.Max(inner, StarSpace + WidthOf(hintText));
            names.Add(nameText);
            hints.Add(hintText);
            rowsHeight += RowHeight(hintText != null);
        }

        TMP_Text emptyText = null;
        if (lines.Count == 0)
        {
            emptyText = MakeText("Empty", emptyMessage, NameFont, CozyTheme.MutedText, TextAlignmentOptions.Center);
            inner = Mathf.Max(inner, WidthOf(emptyText));
            rowsHeight = RowHeight(false);
        }

        float width = inner + (Padding + Edge) * 2f;
        float height = (Padding + Edge) * 2f + TitleHeight + TitleGap + rowsHeight;
        float bottom = anchor.rectTransform.rect.yMin;
        Vector2 center = new Vector2(0f, bottom + height * 0.5f);

        Panel("Outline", CozyTheme.Outline, center, new Vector2(width, height), baseOrder - 10);
        Panel("Border", CozyTheme.Wood, center, new Vector2(width - OutlineWidth * 2f, height - OutlineWidth * 2f), baseOrder - 9);
        Panel("Paper", CozyTheme.Paper, center, new Vector2(width - Edge * 2f, height - Edge * 2f), baseOrder - 8);

        // หัวริบบิ้น
        float y = bottom + height - Edge - Padding;
        Vector2 ribbonCenter = new Vector2(0f, y - TitleHeight * 0.5f);
        Panel("Ribbon", CozyTheme.Ribbon, ribbonCenter, new Vector2(inner, TitleHeight), baseOrder - 7);
        PlaceText(titleText, ribbonCenter, new Vector2(inner, TitleHeightText));
        y -= TitleHeight + TitleGap;

        if (emptyText != null)
        {
            PlaceText(emptyText, new Vector2(0f, y - RowHeight(false) * 0.5f), new Vector2(inner, NameHeight));
            return;
        }

        float left = -inner * 0.5f;
        float textWidth = inner - StarSpace;
        float textCenter = left + StarSpace + textWidth * 0.5f;
        for (int i = 0; i < names.Count; i++)
        {
            float rowHeight = RowHeight(hints[i] != null);
            if (i > 0)
            {
                Panel("Separator", CozyTheme.Separator, new Vector2(0f, y), new Vector2(inner, 0.03f), baseOrder - 6);
            }

            GameObject star = WorldTextPaper.MakeStar(transform, StarSize, baseOrder - 5);
            star.transform.localPosition = new Vector3(left + StarSize * 0.5f, y - rowHeight * 0.5f, 0f);

            PlaceText(names[i], new Vector2(textCenter, y - RowPadding - NameHeight * 0.5f), new Vector2(textWidth, NameHeight));
            if (hints[i] != null)
            {
                PlaceText(hints[i], new Vector2(textCenter, y - RowPadding - NameHeight - HintHeight * 0.5f), new Vector2(textWidth, HintHeight));
            }
            y -= rowHeight;
        }
    }

    private static float RowHeight(bool hasHint)
    {
        return NameHeight + (hasHint ? HintHeight : 0f) + RowPadding * 2f;
    }

    private static float WidthOf(TMP_Text text)
    {
        return text.GetPreferredValues(text.text, 1000f, 1000f).x;
    }

    private void Panel(string objectName, Color color, Vector2 center, Vector2 size, int order)
    {
        // เส้นคั่นบางมาก ใช้มุมเล็ก
        SpriteRenderer part = WorldTextPaper.MakePanel(transform, objectName, color, order, size.y < 0.25f);
        part.transform.localPosition = new Vector3(center.x, center.y, 0f);
        part.size = size;
    }

    private TMP_Text MakeText(string objectName, string content, float size, Color color, TextAlignmentOptions align)
    {
        GameObject go = new GameObject(objectName);
        go.layer = gameObject.layer;
        go.transform.SetParent(transform, false);
        TextMeshPro text = go.AddComponent<TextMeshPro>();
        TMP_FontAsset font = CozyTheme.Font;
        if (font != null)
        {
            text.font = font;
            text.fontSharedMaterial = font.material;
        }
        text.fontSize = size;
        text.fontStyle = FontStyles.Bold;
        text.color = color;
        text.alignment = align;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.sortingOrder = baseOrder;
        text.text = content;
        return text;
    }

    private static void PlaceText(TMP_Text text, Vector2 center, Vector2 size)
    {
        RectTransform rect = text.rectTransform;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.localPosition = new Vector3(center.x, center.y, 0f);
    }
}
