using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// [16 ธ.ค. ผู้ใช้] ธีม UI แบบ cozy ของทั้งเกม (รอบแรก ขัดเกลาทีหลัง)
// - สีชุดเดียวกับหน้าสรุปวัน (CozySummaryStyle ที่ผู้ใช้ผ่านแล้ว): กระดาษครีม กรอบไม้ ริบบิ้นส้มอิฐ ตัวหนังสือน้ำตาล
// - ภาพมุมโค้ง/กรอบไม้ สร้างด้วยโค้ด (ยังไม่มีภาพจริง) ใช้แบบ Sliced ยืดได้ทุกขนาด / เปลี่ยนเป็นภาพจาก Aseprite ได้ในเฟส 4
// - ฟอนต์ Nunito SemiBold (OFL ใช้ขายเกมได้ ไฟล์ Assets/Resources/Fonts) สร้างเป็นฟอนต์ TMP แบบ Dynamic ตอนเล่น
//   ตัวอักษรที่ Nunito ไม่มี = ดึงจากฟอนต์เดิม (LiberationSans) อัตโนมัติ
// - ระบบอื่นเรียกใช้ผ่าน static ทั้งหมด ไม่ต้องวางในฉาก
public static class CozyTheme
{
    // ---------- สี ----------
    public static readonly Color Outline = new Color(0.353f, 0.227f, 0.141f, 1f);    // ขอบนอกสุด น้ำตาลเข้ม
    public static readonly Color Wood = new Color(0.545f, 0.369f, 0.235f, 1f);       // กรอบไม้
    public static readonly Color WoodDark = new Color(0.43f, 0.28f, 0.17f, 1f);      // แผ่นไม้ (Hotbar)
    public static readonly Color Paper = new Color(0.969f, 0.925f, 0.839f, 1f);      // กระดาษครีม
    public static readonly Color PaperDark = new Color(0.922f, 0.867f, 0.745f, 1f);  // กระดาษเข้ม (ช่อง ปุ่มรอง)
    public static readonly Color Ribbon = new Color(0.788f, 0.467f, 0.247f, 1f);     // ริบบิ้นหัว + ปุ่มหลัก
    public static readonly Color RibbonText = new Color(1f, 0.965f, 0.902f, 1f);
    public static readonly Color Text = new Color(0.29f, 0.196f, 0.133f, 1f);        // ตัวหนังสือหลัก
    public static readonly Color MutedText = new Color(0.541f, 0.416f, 0.314f, 1f);  // ตัวหนังสือรอง
    public static readonly Color MoneyText = new Color(0.643f, 0.384f, 0.122f, 1f);
    public static readonly Color GainText = new Color(0.373f, 0.541f, 0.184f, 1f);
    public static readonly Color LossText = new Color(0.72f, 0.27f, 0.2f, 1f);
    public static readonly Color Separator = new Color(0.788f, 0.655f, 0.486f, 1f);
    public static readonly Color BarBack = new Color(0.902f, 0.824f, 0.678f, 1f);
    public static readonly Color Highlight = new Color(0.949f, 0.757f, 0.306f, 1f);  // กรอบเลือก (ทองอุ่น)
    public static readonly Color Warning = new Color(0.75f, 0.5f, 0.05f, 1f);
    public static readonly Color Danger = new Color(0.75f, 0.2f, 0.15f, 1f);

    // ---------- ภาพ (ใช้ร่วมกันทั้งเกม) ----------
    // [16 ธ.ค.] เมนู Tools > Second Serving > Cozy Theme บันทึกภาพเหล่านี้เป็นไฟล์ที่ Assets/Resources/UI/Cozy (ใช้ในฉาก/Prefab ได้)
    // ตอนเล่น: มีไฟล์ = ใช้ไฟล์ / ไม่มีไฟล์ = สร้างด้วยโค้ดแบบเดียวกัน
    public const string SpriteFolder = "UI/Cozy";

    public class SpriteSpec
    {
        public string name;
        public int size;
        public float radius;
        public float outline;
        public float border;
        public Color fill;
        public Color borderColor;
        public Color outlineColor;
    }

    private static readonly Color InsetRim = new Color(0.82f, 0.75f, 0.66f, 1f);

    public static readonly SpriteSpec[] SpriteSpecs =
    {
        // หน้าต่าง: กระดาษครีม กรอบไม้หนา ขอบนอกน้ำตาลเข้ม มุมโค้ง
        new SpriteSpec { name = "CozyPanel", size = 64, radius = 14f, outline = 2f, border = 5f, fill = Paper, borderColor = Wood, outlineColor = Outline },
        // [17 ธ.ค. ผู้ใช้] หน้าต่างบานนอกสุดแบบไม้ (กระเป๋า ฯลฯ) ให้ต่างจากช่องกระดาษข้างใน
        new SpriteSpec { name = "CozyWoodPanel", size = 64, radius = 14f, outline = 2f, border = 4f, fill = new Color(0.66f, 0.47f, 0.31f, 1f), borderColor = Wood, outlineColor = Outline },
        // ช่อง (Hotbar / กระเป๋า): กระดาษ ขอบสีแทนบางๆ
        new SpriteSpec { name = "CozySlot", size = 48, radius = 10f, outline = 0f, border = 2f, fill = Paper, borderColor = Separator, outlineColor = Separator },
        // กรอบเลือก: ขอบอย่างเดียว ข้างในโปร่ง (ย้อมสีด้วย Image.color)
        new SpriteSpec { name = "CozyFrame", size = 48, radius = 10f, outline = 0f, border = 4f, fill = new Color(1f, 1f, 1f, 0f), borderColor = Color.white, outlineColor = Color.white },
        // พื้นหลอดพลัง
        new SpriteSpec { name = "CozyBarBack", size = 24, radius = 8f, outline = 0f, border = 1.5f, fill = BarBack, borderColor = Separator, outlineColor = Separator },
        // มุมโค้งสีขาวล้วน (ย้อมด้วย Image.color) = ไส้หลอด ปุ่ม
        new SpriteSpec { name = "CozyRound", size = 32, radius = 10f, outline = 0f, border = 0f, fill = Color.white, borderColor = Color.white, outlineColor = Color.white },
        // มุมโค้งสีขาว + ขอบเข้มกว่านิด (ย้อมด้วย Image.color) = ช่องข้างในหน้าต่าง แท็บ แถวรายการ
        new SpriteSpec { name = "CozyInset", size = 32, radius = 10f, outline = 0f, border = 2f, fill = Color.white, borderColor = InsetRim, outlineColor = InsetRim },
        // แผ่นไม้ (ฐาน Hotbar)
        new SpriteSpec { name = "CozyWood", size = 48, radius = 14f, outline = 2f, border = 0f, fill = WoodDark, borderColor = WoodDark, outlineColor = Outline },
    };

    private static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

    public static Sprite GetSprite(string name)
    {
        if (sprites.TryGetValue(name, out Sprite cached) && cached != null) return cached;

        Sprite sprite = Resources.Load<Sprite>(SpriteFolder + "/" + name);
        if (sprite == null)
        {
            SpriteSpec spec = System.Array.Find(SpriteSpecs, x => x.name == name);
            if (spec == null)
            {
                Debug.LogWarning($"CozyTheme: Unknown sprite '{name}'.");
                return null;
            }
            sprite = MakeRounded(spec.size, spec.radius, spec.outline, spec.border, spec.fill, spec.borderColor, spec.outlineColor);
        }
        sprites[name] = sprite;
        return sprite;
    }

    public static Sprite PanelSprite => GetSprite("CozyPanel");
    public static Sprite WoodPanelSprite => GetSprite("CozyWoodPanel");
    public static Sprite SlotSprite => GetSprite("CozySlot");
    public static Sprite FrameSprite => GetSprite("CozyFrame");
    public static Sprite BarBackSprite => GetSprite("CozyBarBack");
    public static Sprite BarFillSprite => GetSprite("CozyRound");
    public static Sprite RoundSprite => GetSprite("CozyRound");
    public static Sprite InsetSprite => GetSprite("CozyInset");
    public static Sprite WoodSprite => GetSprite("CozyWood");

    // ขอบ 9-slice ของภาพ (พิกเซล) ใช้ร่วมกับเมนู Editor
    public static float SliceBorder(SpriteSpec spec)
    {
        float edge = Mathf.Ceil(spec.radius + spec.outline + spec.border);
        return Mathf.Min(edge, spec.size * 0.5f - 1f);
    }

    // ภาพสี่เหลี่ยมมุมโค้งแบบ 9-slice: ขอบนอก (outlineWidth) → กรอบ (borderWidth) → พื้น (fill) / ขอบเนียน (anti-alias)
    public static Sprite MakeRounded(int size, float radius, float outlineWidth, float borderWidth, Color fill, Color border, Color outline)
    {
        Texture2D texture = MakeRoundedTexture(size, radius, outlineWidth, borderWidth, fill, border, outline);
        texture.hideFlags = HideFlags.DontSave;
        float edge = Mathf.Min(Mathf.Ceil(radius + outlineWidth + borderWidth), size * 0.5f - 1f);
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
            new Vector4(edge, edge, edge, edge));
        sprite.hideFlags = HideFlags.DontSave;
        return sprite;
    }

    public static Texture2D MakeRoundedTexture(int size, float radius, float outlineWidth, float borderWidth, Color fill, Color border, Color outline)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;

        float half = size * 0.5f;
        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // ระยะจากขอบรูปสี่เหลี่ยมมุมโค้ง (ติดลบ = อยู่ข้างใน)
                float px = Mathf.Abs(x + 0.5f - half) - (half - radius);
                float py = Mathf.Abs(y + 0.5f - half) - (half - radius);
                float outside = new Vector2(Mathf.Max(px, 0f), Mathf.Max(py, 0f)).magnitude + Mathf.Min(Mathf.Max(px, py), 0f) - radius;
                float depth = -outside;

                Color c;
                if (depth < outlineWidth) c = outline;
                else if (depth < outlineWidth + borderWidth) c = border;
                else c = fill;

                c.a *= Mathf.Clamp01(depth + 0.5f);
                pixels[y * size + x] = c;
            }
        }
        texture.SetPixels(pixels);
        texture.Apply();
        return texture;
    }

    // ใส่ภาพแบบ Sliced ให้ Image (color = สีย้อม ปกติขาว = สีตามภาพ)
    public static void ApplySliced(Image image, Sprite sprite, Color color)
    {
        if (image == null || sprite == null)
        {
            return;
        }

        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 1f;
        image.color = color;
    }

    // ---------- ฟอนต์ ----------
    private const string FontResourcePath = "Fonts/Nunito-SemiBold";
    private const string BoldFontResourcePath = "Fonts/Nunito-ExtraBold";
    private static TMP_FontAsset font;
    private static bool fontTried;
    private static TMP_FontAsset originalDefault;

    // ฟอนต์เดิมของโปรเจกต์ (ใช้แยกว่าตัวหนังสือไหนยังไม่ถูกเปลี่ยน)
    public static TMP_FontAsset OriginalFont
    {
        get
        {
            if (originalDefault == null) originalDefault = TMP_Settings.defaultFontAsset;
            return originalDefault;
        }
    }

    // ฟอนต์ cozy (null = โหลดไม่ได้ ใช้ฟอนต์เดิม)
    public static TMP_FontAsset Font
    {
        get
        {
            if (font != null || fontTried)
            {
                return font;
            }

            fontTried = true;
            UnityEngine.Font source = Resources.Load<UnityEngine.Font>(FontResourcePath);
            if (source == null)
            {
                Debug.LogWarning($"CozyTheme: Font 'Resources/{FontResourcePath}' not found. Keeping the default font.");
                return null;
            }

            font = TMP_FontAsset.CreateFontAsset(source);
            if (font == null)
            {
                Debug.LogWarning("CozyTheme: Could not create a TMP font asset from Nunito. Keeping the default font.");
                return null;
            }

            font.name = "Nunito SemiBold (Dynamic)";
            font.hideFlags = HideFlags.DontSave;
            TightenLineHeight(font);
            UseRealBold(font);
            if (OriginalFont != null)
            {
                font.fallbackFontAssetTable = new List<TMP_FontAsset> { OriginalFont };
            }
            Debug.Log("CozyTheme: Nunito font ready.");
            return font;
        }
    }

    // [17 ธ.ค. ผู้ใช้] ตัวหนา = ใช้ไฟล์ Nunito ExtraBold จริง (เดิม TMP ทำตัวหนาปลอมจากตัวปกติ ดูบางและไม่เท่ากัน)
    private static void UseRealBold(TMP_FontAsset regular)
    {
        UnityEngine.Font source = Resources.Load<UnityEngine.Font>(BoldFontResourcePath);
        if (source == null)
        {
            Debug.LogWarning($"CozyTheme: Bold font 'Resources/{BoldFontResourcePath}' not found. Using fake bold.");
            return;
        }

        TMP_FontAsset bold = TMP_FontAsset.CreateFontAsset(source);
        if (bold == null) return;
        bold.name = "Nunito ExtraBold (Dynamic)";
        bold.hideFlags = HideFlags.DontSave;
        TightenLineHeight(bold);
        if (OriginalFont != null)
        {
            bold.fallbackFontAssetTable = new List<TMP_FontAsset> { OriginalFont };
        }

        TMP_FontWeightPair[] table = regular.fontWeightTable;
        if (table == null || table.Length < 8)
        {
            Debug.LogWarning("CozyTheme: Font weight table not available. Using fake bold.");
            return;
        }
        // ช่อง 7 = น้ำหนัก 700 (Bold) ที่ TMP ใช้ตอนตั้ง Font Style = Bold หรือ <b>
        table[7].regularTypeface = bold;
        table[7].italicTypeface = bold;
    }

    // [17 ธ.ค.] Nunito บรรทัดสูงกว่าฟอนต์เดิมราว 22% → ช่องตัวหนังสือที่ตั้งพอดีกับฟอนต์เดิม (เช่น ชื่อสูตรสูง 30 ขนาด 24)
    // ใส่ไม่พอ บรรทัดถูกตัดทิ้งทั้งบรรทัด (ชื่อเมนูหายไป) → ลดความสูงบรรทัดให้ใกล้ฟอนต์เดิม (ตัวอักษรขนาดเท่าเดิม)
    private static void TightenLineHeight(TMP_FontAsset asset)
    {
        UnityEngine.TextCore.FaceInfo info = asset.faceInfo;
        float size = info.pointSize;
        info.ascentLine = size * 0.93f;
        info.descentLine = -size * 0.25f;
        info.lineHeight = size * 1.18f;

        // เขียนกลับผ่าน reflection (บางเวอร์ชันของ TMP ตั้งค่า faceInfo จากภายนอกไม่ได้)
        System.Reflection.PropertyInfo property = typeof(TMP_FontAsset).GetProperty("faceInfo",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
        System.Reflection.MethodInfo setter = property != null ? property.GetSetMethod(true) : null;
        if (setter != null)
        {
            setter.Invoke(asset, new object[] { info });
            return;
        }
        System.Reflection.FieldInfo field = typeof(TMP_FontAsset).GetField("m_FaceInfo",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        if (field != null)
        {
            field.SetValue(asset, info);
            return;
        }
        Debug.LogWarning("CozyTheme: Could not tighten the Nunito line height. Some texts may be cut off.");
    }

    // ตัวหนังสือนี้ยังใช้ฟอนต์เดิมอยู่ไหม (ไม่แตะตัวที่ตั้งฟอนต์อื่นไว้เอง)
    public static bool UsesOriginalFont(TMP_Text text)
    {
        if (text == null) return false;
        if (text.font == null) return true;
        if (text.font == font) return false;
        return text.font == OriginalFont || text.font.name.StartsWith("LiberationSans");
    }

    // ---------- สีคุณภาพจานบนพื้นกระดาษ (สีเดิมสว่างเกินสำหรับพื้นครีม) ----------
    public static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGBA(c);

    public static Color QualityOnPaper(DishQuality quality)
    {
        switch (quality)
        {
            case DishQuality.Perfect: return new Color(0.78f, 0.52f, 0.05f, 1f);
            case DishQuality.Good: return new Color(0.27f, 0.55f, 0.2f, 1f);
            default: return new Color(0.48f, 0.42f, 0.36f, 1f);
        }
    }
}
