using TMPro;
using UnityEngine;
using UnityEngine.UI;

// [21 ธ.ค.] ตัวช่วยสร้างชิ้นส่วน UI ธีม cozy ด้วยโค้ด (ใช้ร่วมกันได้ทุกหน้าต่างที่สร้างตอนเล่น)
// - ข้อความ / ภาพ / ปุ่ม / คำใบ้ปุ่มคีย์บอร์ด หน้าตาเดียวกับหน้าต่าง Cook และแถบเสิร์ฟ
// - ต้องเรียกตอนที่ parent แสดงอยู่ (active) เท่านั้น: ขอบตัวหนังสือ (outline) ต้องมีวัสดุของ TMP ก่อน
public static class CozyUIFactory
{
    public static readonly Color ButtonGreen = new Color(0.42f, 0.62f, 0.27f, 1f); // ปุ่มหลัก (ชุดเดียวกับเมนู Cozy Theme)
    public static readonly Color ButtonTan = new Color(0.86f, 0.77f, 0.62f, 1f);   // ปุ่มรอง / ปุ่มที่กดไม่ได้

    private const float KeySize = 28f;
    private const float WideKeyWidth = 46f;

    // วัตถุ UI เปล่า 1 ชิ้น
    public static RectTransform MakeRect(Transform parent, string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    // ยืดเต็ม parent โดยเว้นขอบ
    public static void Stretch(RectTransform rect, float left, float right, float top, float bottom)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }

    // ภาพ 9-slice
    public static Image MakeImage(Transform parent, string name, Sprite sprite, Color color, bool blocksMouse)
    {
        Image image = MakeRect(parent, name).gameObject.AddComponent<Image>();
        CozyTheme.ApplySliced(image, sprite, color);
        image.raycastTarget = blocksMouse;
        return image;
    }

    // ตัวหนังสือตัวหนา 1 ชิ้น (wrap = ตัดบรรทัดเองเมื่อเกินความกว้าง)
    public static TMP_Text MakeText(Transform parent, string name, float size, Color color, TextAlignmentOptions align, bool wrap)
    {
        TextMeshProUGUI text = MakeRect(parent, name).gameObject.AddComponent<TextMeshProUGUI>();
        TMP_FontAsset font = CozyTheme.Font;
        if (font != null)
        {
            text.font = font;
            text.fontSharedMaterial = font.material; // ให้มีวัสดุก่อนตั้งขอบตัวหนังสือ
        }
        text.fontSize = size;
        text.fontStyle = FontStyles.Bold;
        text.color = color;
        text.alignment = align;
        text.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.raycastTarget = false;
        text.text = "";
        return text;
    }

    // ปุ่มมุมโค้ง + ข้อความกลางปุ่ม / ไม่รับการเลื่อนด้วยคีย์บอร์ดของ Unity (กัน Space / Enter ไปกดซ้ำเอง)
    public static Button MakeButton(Transform parent, string name, string label, Color color, Color textColor, float fontSize, out TMP_Text labelText)
    {
        Image image = MakeImage(parent, name, CozyTheme.RoundSprite, color, true);
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.navigation = new Navigation { mode = Navigation.Mode.None };

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.92f, 0.92f, 0.92f, 1f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        colors.selectedColor = Color.white;
        colors.disabledColor = Color.white; // สีตอนกดไม่ได้ ให้ผู้เรียกเปลี่ยนสีภาพเอง
        button.colors = colors;

        labelText = MakeText(image.transform, "Label", fontSize, textColor, TextAlignmentOptions.Center, false);
        Stretch(labelText.rectTransform, 0f, 0f, 0f, 0f);
        labelText.text = label;
        return button;
    }

    // แถวแนวนอนที่จัดขนาดลูกเอง
    public static HorizontalLayoutGroup MakeRow(Transform parent, string name, float spacing, TextAnchor align)
    {
        HorizontalLayoutGroup row = MakeRect(parent, name).gameObject.AddComponent<HorizontalLayoutGroup>();
        row.spacing = spacing;
        row.childAlignment = align;
        row.childControlWidth = true;
        row.childControlHeight = true;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;
        return row;
    }

    // กลุ่มคำใบ้ 1 กลุ่ม: [ปุ่ม] / [ปุ่ม] คำอธิบาย (วางบนพื้นไม้)
    public static GameObject MakeKeyHint(Transform parent, string label, params string[] keys)
    {
        Transform group = MakeRow(parent, $"Hint_{label}", 4f, TextAnchor.MiddleCenter).transform;
        for (int i = 0; i < keys.Length; i++)
        {
            if (i > 0)
            {
                TMP_Text slash = MakeText(group, "Slash", 18f, CozyTheme.RibbonText, TextAlignmentOptions.Center, false);
                slash.text = "/";
                AddOutline(slash);
            }
            MakeKeyCap(group, keys[i]);
        }

        TMP_Text text = MakeText(group, "Label", 17f, CozyTheme.RibbonText, TextAlignmentOptions.MidlineLeft, false);
        text.text = label;
        AddOutline(text);
        return group.gameObject;
    }

    // [22 ธ.ค.] กรอบเส้นประ 4 ด้านรอบ parent (ช่องว่างที่รอให้เติม) / dash, gap = ความยาวขีดและช่องว่าง (px)
    public static GameObject MakeDashedFrame(Transform parent, Color color, int thickness, int dash, int gap)
    {
        RectTransform root = MakeRect(parent, "DashedFrame");
        Stretch(root, 0f, 0f, 0f, 0f);
        root.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

        Sprite horizontal = MakeDashSprite(dash, gap, thickness, true);
        Sprite vertical = MakeDashSprite(dash, gap, thickness, false);
        MakeDashedSide(root, "Top", horizontal, color, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, thickness));
        MakeDashedSide(root, "Bottom", horizontal, color, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, thickness));
        MakeDashedSide(root, "Left", vertical, color, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(thickness, 0f));
        MakeDashedSide(root, "Right", vertical, color, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(thickness, 0f));
        return root.gameObject;
    }

    private static void MakeDashedSide(Transform parent, string name, Sprite sprite, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 size)
    {
        RectTransform rect = MakeRect(parent, name);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.sizeDelta = size;
        rect.anchoredPosition = Vector2.zero;
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.type = Image.Type.Tiled;
        image.color = color;
        image.raycastTarget = false;
    }

    private static readonly System.Collections.Generic.Dictionary<string, Sprite> dashSprites = new System.Collections.Generic.Dictionary<string, Sprite>();

    // ลาย 1 ช่วง (ขีด + ช่องว่าง) ใช้ต่อกันแบบ Tiled
    private static Sprite MakeDashSprite(int dash, int gap, int thickness, bool horizontal)
    {
        string key = $"{dash}_{gap}_{thickness}_{horizontal}";
        if (dashSprites.TryGetValue(key, out Sprite cached) && cached != null) return cached;

        int length = dash + gap;
        int width = horizontal ? length : thickness;
        int height = horizontal ? thickness : length;
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Repeat;
        texture.hideFlags = HideFlags.DontSave;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                bool filled = (horizontal ? x : y) < dash;
                texture.SetPixel(x, y, filled ? Color.white : new Color(1f, 1f, 1f, 0f));
            }
        }
        texture.Apply();
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        sprite.hideFlags = HideFlags.DontSave;
        dashSprites[key] = sprite;
        return sprite;
    }

    // ขอบน้ำตาลเข้มรอบตัวหนังสือครีม (อ่านออกบนพื้นไม้)
    public static void AddOutline(TMP_Text text)
    {
        if (text == null) return;
        text.outlineWidth = 0.25f;
        text.outlineColor = CozyTheme.Outline;
    }

    // ภาพปุ่มคีย์บอร์ด: การ์ดครีม + กรอบน้ำตาล + ตัวอักษร
    private static void MakeKeyCap(Transform parent, string key)
    {
        bool wide = key.Length > 1;
        Image cap = MakeImage(parent, $"Key_{key}", CozyTheme.SlotSprite, CozyTheme.Paper, false);
        LayoutElement size = cap.gameObject.AddComponent<LayoutElement>();
        size.minWidth = size.preferredWidth = wide ? WideKeyWidth : KeySize;
        size.minHeight = size.preferredHeight = KeySize;

        Image frame = MakeImage(cap.transform, "Frame", CozyTheme.FrameSprite, CozyTheme.Outline, false);
        Stretch(frame.rectTransform, 0f, 0f, 0f, 0f);

        TMP_Text text = MakeText(cap.transform, "Text", wide ? 13f : 16f, CozyTheme.Text, TextAlignmentOptions.Center, false);
        Stretch(text.rectTransform, 0f, 0f, 0f, 0f);
        text.text = key;
    }
}
