using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

// สีของกระดาษใต้ข้อความในฉาก
public enum WorldPaperTone
{
    Normal, // กระดาษครีม กรอบไม้
    Asking, // พื้นเหลือง = ต้องเดินไปกด E
    Urgent  // พื้นชมพู กรอบแดง = ใกล้หมดความอดทน
}

// [22 ธ.ค. ผู้ใช้] กระดาษครีมใต้ข้อความที่ลอยในฉาก (เดิมเป็นตัวขาวลอยๆ อ่านไม่ออก)
// - ใช้กับ: ข้อความเหนือหัวลูกค้า / ป้าย [E] ทุกจุด / จานที่ผู้เล่นถือ
// - วิธีใช้: เรียก WorldTextPaper.Ensure(ข้อความ) ครั้งเดียว แล้วตั้ง text.text ตามเดิม กระดาษขยายตามข้อความเอง / ข้อความว่าง = ซ่อน
// - [E] [Q] ฯลฯ ในข้อความ = วาดเป็นภาพปุ่มคีย์บอร์ดให้เอง
// - Set(...) = เปลี่ยนสีกระดาษ + หลอดเวลา + ดาวเมนูนิยม (ลูกค้าใช้)
// - ข้อความต้องเป็น TextMeshPro แบบ 3D ที่จัดชิดล่าง (Bottom) / ภาพทั้งหมดสร้างด้วยโค้ดตอนเล่น ไม่แก้ฉากหรือ Prefab
[DefaultExecutionOrder(900)] // หลังทุกระบบตั้งข้อความของเฟรมนี้แล้ว
public class WorldTextPaper : MonoBehaviour, ITextPreprocessor
{
    // ขนาด (หน่วยในฉาก 1 = 1 ช่อง)
    private const float PadX = 0.2f;
    private const float PadTop = 0.05f;
    private const float PadBottom = 0.05f;
    private const float OutlineWidth = 0.025f;
    private const float Edge = 0.07f;          // ขอบนอก + กรอบไม้
    private const float TailWidth = 0.28f;
    private const float TailHeight = 0.15f;
    private const float BarHeight = 0.1f;
    private const float BarGap = 0.05f;
    private const float MinWidth = 0.45f;
    private const float MinWidthWithBar = 1.1f;
    private const float StarSize = 0.44f;

    // หลอดเวลา: จุดเปลี่ยนสีเดียวกับป้ายกลมขอบจอ
    private const float WarningBelow = 0.6f;
    public const float UrgentBelow = 0.3f;

    private static readonly Color CalmColor = new Color(0.427f, 0.604f, 0.227f, 1f);
    private static readonly Color WarningColor = new Color(0.878f, 0.663f, 0.18f, 1f);
    private static readonly Color UrgentColor = new Color(0.753f, 0.224f, 0.169f, 1f);
    private static readonly Color BarBackColor = new Color(0.851f, 0.765f, 0.612f, 1f);
    private static readonly Color AskingFill = new Color(0.984f, 0.882f, 0.604f, 1f);
    private static readonly Color UrgentFill = new Color(0.984f, 0.878f, 0.827f, 1f);
    private static readonly Color KeyFill = new Color(1f, 0.973f, 0.918f, 1f);
    private static readonly Color StarGold = new Color(1f, 0.812f, 0.247f, 1f);

    // ปุ่มที่วาดเป็นภาพคีย์บอร์ด
    private static readonly string[] Keys = { "E", "Q", "W", "A", "S", "D", "Esc", "Shift", "Space" };

    // ข้อความเก่าที่ฝังสีสว่าง (สำหรับพื้นมืด) ใน Prefab → สีเงินที่อ่านบนกระดาษได้
    private const string OldMoneyColor = "#FFD966";

    private class KeyCap
    {
        public SpriteRenderer outline;
        public SpriteRenderer fill;
    }

    private TextMeshPro text;
    private Transform partsRoot;
    private SpriteRenderer outline;
    private SpriteRenderer border;
    private SpriteRenderer fill;
    private SpriteRenderer tail;
    private SpriteRenderer barBack;
    private SpriteRenderer barFill;
    private GameObject star;
    private readonly List<KeyCap> keyCaps = new List<KeyCap>();

    private WorldPaperTone tone = WorldPaperTone.Normal;
    private float barRatio = -1f; // ติดลบ = ไม่มีหลอด
    private bool showStar;

    private bool layoutDirty = true;
    private string lastText;
    private TMP_FontAsset lastFont;
    private Rect barRect;

    private static Sprite panelSprite;
    private static Sprite smallSprite;

    // ---------- ใช้งาน ----------

    // ใส่กระดาษให้ข้อความนี้ (มีแล้ว = คืนตัวเดิม) / maxTextWidth > 0 = ข้อความยาวกว่านี้ตัดขึ้นบรรทัดใหม่
    public static WorldTextPaper Ensure(TMP_Text target, float maxTextWidth = 0f)
    {
        if (target == null)
        {
            return null;
        }

        if (target.TryGetComponent(out WorldTextPaper existing))
        {
            return existing;
        }

        if (!(target is TextMeshPro worldText))
        {
            Debug.LogWarning($"WorldTextPaper: '{target.name}' is not a world-space TextMeshPro. Skipped.", target);
            return null;
        }

        WorldTextPaper paper = target.gameObject.AddComponent<WorldTextPaper>();
        paper.Setup(worldText, maxTextWidth);
        return paper;
    }

    // กระดาษธรรมดา ไม่มีหลอดเวลา ไม่มีดาว
    public void SetPlain()
    {
        Set(WorldPaperTone.Normal, -1f, false);
    }

    // ratio = เวลาที่เหลือ 0–1 (ติดลบ = ไม่มีหลอด)
    public void Set(WorldPaperTone newTone, float ratio, bool popularStar)
    {
        bool hadBar = barRatio >= 0f;
        bool hasBar = ratio >= 0f;
        if (hadBar != hasBar || showStar != popularStar || tone != newTone)
        {
            layoutDirty = true;
        }

        tone = newTone;
        barRatio = hasBar ? Mathf.Clamp01(ratio) : -1f;
        showStar = popularStar;
    }

    // ---------- ข้อความ ----------

    private void Setup(TextMeshPro target, float maxTextWidth)
    {
        text = target;
        text.color = CozyTheme.Text;
        text.fontStyle |= FontStyles.Bold;
        text.textPreprocessor = this;
        if (maxTextWidth > 0f)
        {
            text.textWrappingMode = TextWrappingModes.Normal;
            text.rectTransform.sizeDelta = new Vector2(maxTextWidth, text.rectTransform.sizeDelta.y);
        }

        // กระดาษ + ข้อความ = ชุดเดียวกัน (ป้าย 2 อันซ้อนกัน ข้อความไม่ปนกัน)
        // อ่านจาก Renderer ตรงๆ: ตอนนี้ TMP อาจยังไม่ Awake (text.sortingOrder จะได้ 0)
        Renderer textRenderer = GetComponent<Renderer>();
        SortingGroup group = gameObject.AddComponent<SortingGroup>();
        if (textRenderer != null)
        {
            group.sortingLayerID = textRenderer.sortingLayerID;
            group.sortingOrder = textRenderer.sortingOrder;
        }
    }

    // TMP เรียกก่อนแปลงข้อความ: ซ่อนวงเล็บของปุ่ม (ภาพปุ่มวาดแทน) + เปลี่ยนสีเก่าที่อ่านบนกระดาษไม่ออก
    public string PreprocessText(string source)
    {
        if (string.IsNullOrEmpty(source))
        {
            return source;
        }

        string result = source;
        if (result.IndexOf('[') >= 0)
        {
            foreach (string key in Keys)
            {
                result = result.Replace($"[{key}]", $"<alpha=#00>[<alpha=#FF>{key}<alpha=#00>]<alpha=#FF>");
            }
        }
        if (result.IndexOf(OldMoneyColor, System.StringComparison.Ordinal) >= 0)
        {
            result = result.Replace(OldMoneyColor, "#" + ColorUtility.ToHtmlStringRGB(CozyTheme.MoneyText));
        }
        return result;
    }

    private void LateUpdate()
    {
        if (text == null)
        {
            return;
        }

        string current = text.text;
        if (layoutDirty || current != lastText || text.font != lastFont)
        {
            layoutDirty = false;
            lastText = current;
            lastFont = text.font;
            Layout(current);
        }

        if (barRatio >= 0f && barFill != null)
        {
            UpdateBar();
        }
    }

    // ---------- จัดขนาด ----------

    private void Layout(string current)
    {
        bool visible = !string.IsNullOrEmpty(current);
        if (partsRoot != null && partsRoot.gameObject.activeSelf != visible)
        {
            partsRoot.gameObject.SetActive(visible);
        }
        if (!visible)
        {
            return;
        }

        if (partsRoot == null)
        {
            BuildParts();
        }

        // เว้นที่ใต้ข้อความให้หางกระดาษ กรอบ และหลอดเวลา
        bool hasBar = barRatio >= 0f;
        float below = TailHeight + Edge + PadBottom + (hasBar ? BarHeight + BarGap : 0f);
        text.margin = new Vector4(0f, 0f, 0f, below);
        text.ForceMeshUpdate(true, true);

        // ขอบเขตของตัวอักษรจริง (พิกัดของข้อความเอง)
        TMP_TextInfo info = text.textInfo;
        float minX = float.MaxValue;
        float maxX = float.MinValue;
        float top = float.MinValue;
        for (int i = 0; i < info.characterCount; i++)
        {
            TMP_CharacterInfo c = info.characterInfo[i];
            if (!c.isVisible) continue;
            minX = Mathf.Min(minX, c.bottomLeft.x);
            maxX = Mathf.Max(maxX, c.topRight.x);
            top = Mathf.Max(top, c.ascender);
        }
        if (minX > maxX)
        {
            partsRoot.gameObject.SetActive(false);
            return;
        }

        float centerX = (minX + maxX) * 0.5f;
        float width = Mathf.Max(maxX - minX, hasBar ? MinWidthWithBar : MinWidth) + PadX * 2f;
        float bottom = text.rectTransform.rect.yMin + TailHeight;
        float height = top + PadTop + Edge - bottom;
        Vector2 center = new Vector2(centerX, bottom + height * 0.5f);

        Place(outline, center, new Vector2(width, height));
        Place(border, center, new Vector2(width - OutlineWidth * 2f, height - OutlineWidth * 2f));
        Place(fill, center, new Vector2(width - Edge * 2f, height - Edge * 2f));
        tail.transform.localPosition = new Vector3(centerX, bottom - TailHeight * 0.5f + 0.02f, 0f);

        border.color = tone == WorldPaperTone.Urgent ? UrgentColor : CozyTheme.Wood;
        fill.color = tone == WorldPaperTone.Urgent ? UrgentFill : (tone == WorldPaperTone.Asking ? AskingFill : CozyTheme.Paper);
        tail.color = tone == WorldPaperTone.Urgent ? UrgentColor : CozyTheme.Outline;

        barBack.enabled = hasBar;
        barFill.enabled = hasBar;
        if (hasBar)
        {
            float barWidth = width - PadX * 2f;
            barRect = new Rect(centerX - barWidth * 0.5f, bottom + Edge + PadBottom, barWidth, BarHeight);
            Place(barBack, barRect.center, barRect.size);
        }

        star.SetActive(showStar);
        star.transform.localPosition = new Vector3(centerX + width * 0.5f - 0.03f, bottom + height - 0.03f, 0f);

        LayoutKeyCaps(info);
    }

    private void UpdateBar()
    {
        // หลอดสั้นกว่าความสูงจะเสียรูป = ใช้ความกว้างขั้นต่ำเท่าความสูง
        float width = Mathf.Max(barRect.width * barRatio, barRect.height);
        barFill.enabled = barRatio > 0f;
        Place(barFill, new Vector2(barRect.xMin + width * 0.5f, barRect.center.y), new Vector2(width, barRect.height));
        barFill.color = barRatio < UrgentBelow ? UrgentColor : (barRatio < WarningBelow ? WarningColor : CalmColor);
    }

    // หา [E] ฯลฯ ในข้อความที่วาดแล้ว วางภาพปุ่มไว้หลังตัวอักษร
    private void LayoutKeyCaps(TMP_TextInfo info)
    {
        int used = 0;
        for (int i = 0; i < info.characterCount; i++)
        {
            if (info.characterInfo[i].character != '[') continue;
            int close = FindKeyEnd(info, i);
            if (close < 0) continue;

            TMP_CharacterInfo open = info.characterInfo[i];
            TMP_CharacterInfo end = info.characterInfo[close];
            TMP_CharacterInfo letter = info.characterInfo[i + 1];
            float size = letter.ascender - letter.descender;
            float left = open.bottomLeft.x;
            float right = end.topRight.x;
            float centerY = (letter.bottomLeft.y + letter.topRight.y) * 0.5f;
            float capHeight = size * 0.88f;
            float capWidth = Mathf.Max(right - left, capHeight);
            Vector2 center = new Vector2((left + right) * 0.5f, centerY);

            while (keyCaps.Count <= used) keyCaps.Add(MakeKeyCap());
            KeyCap cap = keyCaps[used++];
            cap.outline.enabled = true;
            cap.fill.enabled = true;
            Place(cap.outline, center, new Vector2(capWidth, capHeight));
            Place(cap.fill, center, new Vector2(capWidth - 0.05f, capHeight - 0.05f));
            i = close;
        }

        for (int i = used; i < keyCaps.Count; i++)
        {
            keyCaps[i].outline.enabled = false;
            keyCaps[i].fill.enabled = false;
        }
    }

    // ตำแหน่ง ']' ของปุ่มที่เริ่มตรงนี้ (-1 = ไม่ใช่ปุ่ม เช่น [Elote])
    private static int FindKeyEnd(TMP_TextInfo info, int open)
    {
        foreach (string key in Keys)
        {
            int close = open + key.Length + 1;
            if (close >= info.characterCount || info.characterInfo[close].character != ']') continue;

            bool match = true;
            for (int k = 0; k < key.Length; k++)
            {
                if (info.characterInfo[open + 1 + k].character != key[k])
                {
                    match = false;
                    break;
                }
            }
            if (match) return close;
        }
        return -1;
    }

    // ---------- สร้างชิ้นส่วน ----------

    private void BuildParts()
    {
        GameObject root = new GameObject("Paper");
        root.layer = gameObject.layer;
        partsRoot = root.transform;
        partsRoot.SetParent(transform, false);

        // ลำดับภายในชุด: ต่ำกว่าข้อความทั้งหมด ยกเว้นดาว
        int front = text.sortingOrder;
        tail = MakeShape(partsRoot, "Tail", CustomerArrowUI.TriangleSprite, CozyTheme.Outline, new Vector2(TailWidth, -TailHeight), front - 10);
        outline = MakePanel(partsRoot, "Outline", CozyTheme.Outline, front - 9);
        border = MakePanel(partsRoot, "Border", CozyTheme.Wood, front - 8);
        fill = MakePanel(partsRoot, "Fill", CozyTheme.Paper, front - 7);
        barBack = MakePanel(partsRoot, "BarBack", BarBackColor, front - 6, true);
        barFill = MakePanel(partsRoot, "BarFill", CalmColor, front - 5, true);
        star = MakeStar(partsRoot, StarSize, front + 1);
    }

    private KeyCap MakeKeyCap()
    {
        int front = text.sortingOrder;
        KeyCap cap = new KeyCap();
        cap.outline = MakePanel(partsRoot, "KeyOutline", CozyTheme.Outline, front - 4, true);
        cap.fill = MakePanel(partsRoot, "KeyFill", KeyFill, front - 3, true);
        return cap;
    }

    private static void Place(SpriteRenderer part, Vector2 center, Vector2 size)
    {
        part.transform.localPosition = new Vector3(center.x, center.y, 0f);
        part.size = size;
    }

    // แผ่นมุมโค้งยืดได้ (ตั้งขนาดด้วย SpriteRenderer.size) small = มุมเล็ก สำหรับหลอดและปุ่ม
    public static SpriteRenderer MakePanel(Transform parent, string objectName, Color color, int order, bool small = false)
    {
        if (panelSprite == null) panelSprite = CozyTheme.MakeRounded(32, 12f, 0f, 0f, Color.white, Color.white, Color.white);
        if (smallSprite == null) smallSprite = CozyTheme.MakeRounded(10, 5f, 0f, 0f, Color.white, Color.white, Color.white);

        SpriteRenderer part = MakeRenderer(parent, objectName, small ? smallSprite : panelSprite, color, order);
        part.drawMode = SpriteDrawMode.Sliced;
        return part;
    }

    // รูปทรงขนาดคงที่ (ขนาดติดลบ = กลับด้าน)
    private static SpriteRenderer MakeShape(Transform parent, string objectName, Sprite sprite, Color color, Vector2 size, int order)
    {
        SpriteRenderer part = MakeRenderer(parent, objectName, sprite, color, order);
        Vector2 spriteSize = sprite.bounds.size;
        part.transform.localScale = new Vector3(size.x / spriteSize.x, size.y / spriteSize.y, 1f);
        return part;
    }

    // ดาวเมนูนิยม (ขอบเข้ม + ไส้ทอง)
    public static GameObject MakeStar(Transform parent, float size, int order)
    {
        GameObject root = new GameObject("PopularStar");
        root.layer = parent.gameObject.layer;
        root.transform.SetParent(parent, false);
        MakeShape(root.transform, "Outline", CustomerArrowUI.StarSprite, CozyTheme.Outline, new Vector2(size, size), order);
        MakeShape(root.transform, "Fill", CustomerArrowUI.StarSprite, StarGold, new Vector2(size * 0.65f, size * 0.65f), order + 1);
        return root;
    }

    private static SpriteRenderer MakeRenderer(Transform parent, string objectName, Sprite sprite, Color color, int order)
    {
        GameObject go = new GameObject(objectName);
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        SpriteRenderer part = go.AddComponent<SpriteRenderer>();
        part.sprite = sprite;
        part.color = color;
        part.sortingOrder = order;
        return part;
    }
}
