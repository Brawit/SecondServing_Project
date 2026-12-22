using TMPro;
using UnityEngine;
using UnityEngine.UI;

// [15 ธ.ค. ผู้ใช้] หน้าต่างแถบเสิร์ฟ กลางล่างจอ (ที่เดียวกับ Hotbar ซึ่งซ่อนอยู่ระหว่างเปิดร้าน)
// [17 ธ.ค. ผู้ใช้] หน้าตาใหม่ ธีม cozy (แผ่นไม้ + กระดาษ + การ์ดครีม ตัวที่เลือก = ทอง) ตามภาพร่างที่ผู้ใช้เลือก:
//   - บน = วงล้อวัตถุดิบแนวตั้ง (จานหมวดเท่านั้น จานธรรมดาซ่อน) ตัวที่เลือกอยู่กลาง
//     [17 ธ.ค. ผู้ใช้] เรียง A → Z จากล่างขึ้นบน: ล่าง = ตัวก่อนหน้า (จาง) / บน = ตัวถัดไป (จาง)
//     กด Shift + W = ตัวถัดไปเลื่อนลงมาอยู่กลาง (ตัวที่เลือก "ขึ้นไปข้างบน" ตรงกับทิศปุ่ม) / Shift + S = กลับทิศ / ภาพเลื่อนสั้นๆ แบบเกม NieR
//     ไม่วนรอบ สุดรายการ = ช่องว่าง / แสดงเฉพาะแบบที่มีของ
//   - กลาง = จาน 3 ช่อง (ก่อนหน้า / ที่เลือก ใหญ่กว่า กรอบทอง / ถัดไป) + ชื่อจาน + ป้าย Ordered + ลำดับ
//   - ล่าง = คุณภาพครบ 3 ระดับเรียงบนลงล่าง OK > Good > Perfect (W ขึ้น / S ลง) / ที่เลือก = การ์ดทอง / ไม่มีของ = จาง
//   - ไม่มีป้ายปุ่มข้างแถว (ผู้ใช้เคยงงว่าเป็นส่วนของจาน)
//   - [18 ธ.ค. ผู้ใช้] คำใบ้ปุ่ม = กลุ่มปุ่มแยก ยึดขอบขวาของจอ (ไม่ติดแถบ) ปุ่มหน้าตาเหมือนคีย์บอร์ด
//     ขอบบนของกลุ่มตรึงไว้ที่ความสูงคงที่ (ไม่ขยับตามความสูงแถบ ผู้ใช้เห็นว่าเด้งตอนสลับจานหมวด) / แถว Shift เพิ่ม = แถวล่างเลื่อนลง 1 บรรทัด:
//     [A] / [D] Dish · [W] / [S] Quality · [Shift] + [W] / [S] Ingredient (เฉพาะจานหมวด) · [E] Serve · [Esc] Close
//     [18 ธ.ค. ผู้ใช้] ไม่มีแผ่นไม้ด้านหลัง (กลัวบังฉาก) เหลือแค่ปุ่ม / ตัวหนังสือมีขอบน้ำตาลเข้มให้อ่านออกบนพื้นทุกแบบ
// - ServePicker ส่งข้อมูลมาทุกเฟรมที่แถบเปิด (ShowView) และสั่งซ่อนตอนปิด (HideIfShown)
// - สร้างด้วยโค้ดบน Canvas เดียวกับ Hotbar ตอนใช้ครั้งแรก ไม่ต้องวางในฉาก ไม่ต้องรัน Build หรือเมนู Cozy Theme ใดๆ
// - [22 ธ.ค. ผู้ใช้] ใช้เป็นแถบเลือกจานที่เตาตอนเปิดร้านด้วย (View.cooking = true / Stove ส่งข้อมูลมา) ปุ่มและวงล้อวัตถุดิบเหมือนกัน
//   กันสับสนกับแถบเสิร์ฟ: แผ่นสีเหล็กเตา + ป้ายไฟ Cook / ไม่มีคุณภาพ เปลี่ยนเป็น "waiting for this" กับ "left to cook" / คำใบ้ E = Cook
//   เป็นคนละวัตถุกับแถบเสิร์ฟ (cookInstance) เปิดได้ทีละอัน
// - ไอคอนใช้ภาพของไอเทม (ยังไม่มีภาพ = ตัวอักษรแรกของชื่อ)
public class ServeBarUI : MonoBehaviour
{
    // ข้อมูลที่จะแสดง 1 ครั้ง
    public class View
    {
        public ItemData dish;
        public ItemData previousDish;
        public ItemData nextDish;
        public string dishName;
        public bool isOrdered;
        public ItemData ingredient;
        public int variantIndex;
        public int variantCount;
        // [17 ธ.ค.] วงล้อวัตถุดิบ: จานแบบก่อนหน้า / ถัดไป (null = สุดรายการ) + จำนวนรวมทุกคุณภาพ
        public ItemData previousVariant;
        public ItemData nextVariant;
        public int variantTotal;
        public int previousVariantTotal;
        public int nextVariantTotal;
        public int groupIndex;
        public int groupCount;
        public DishQuality selectedQuality;
        public int[] counts;
        public string customerName;

        // [22 ธ.ค.] แถบที่เตา: วัตถุดิบในวงล้อ (จานยังไม่ถูกทำ จึงส่งวัตถุดิบมาตรงๆ) + ตัวเลข 2 ช่องล่าง
        public bool cooking;
        public ItemData previousIngredient;
        public ItemData nextIngredient;
        public int waitingCount;
        public int leftToCook;
    }

    // ช่องจาน (สี่เหลี่ยม)
    private class Slot
    {
        public GameObject root;
        public Image bg;
        public Image frame;
        public Image icon;
        public TMP_Text letter;
    }

    // แถวในวงล้อวัตถุดิบ
    private class ReelRow
    {
        public RectTransform rect;
        public Image bg;
        public Image frame;
        public Image icon;
        public TMP_Text label;
        public CanvasGroup group;
    }

    // แถวคุณภาพ
    private class QualityBox
    {
        public Image bg;
        public Image frame;
        public TMP_Text label;
    }

    private static ServeBarUI instance;
    private static ServeBarUI cookInstance;
    private bool cooking;               // แถบนี้เป็นแถบที่เตา (ตั้งก่อน Build ไม่เปลี่ยนอีก)
    private TMP_Text waitingText;
    private TMP_Text leftToCookText;

    // สีแถบที่เตา (เหล็กเตา)
    private static readonly Color SteelFill = new Color(0.349f, 0.376f, 0.42f, 1f);
    private static readonly Color SteelBorder = new Color(0.235f, 0.259f, 0.298f, 1f);
    private static readonly Color SteelOutline = new Color(0.137f, 0.153f, 0.18f, 1f);
    private static readonly Color CookBadgeColor = new Color(0.851f, 0.384f, 0.169f, 1f);
    private static Sprite steelSprite;
    private static Sprite flameSprite;

    // หน้าต่างแสดงอยู่ไหม (ServePicker ใช้ตัดสินว่าจะเขียนรายละเอียดในฟองลูกค้าด้วยไหม)
    public static bool IsShown => instance != null && instance.gameObject.activeSelf;

    // สีบนแผ่นไม้ / บนกระดาษ (ดึงจาก CozyTheme ให้เข้าชุดกับหน้าต่างอื่น)
    private static Color CreamText => CozyTheme.RibbonText;
    private static Color CreamDim => new Color(CozyTheme.RibbonText.r, CozyTheme.RibbonText.g, CozyTheme.RibbonText.b, 0.6f);
    private static Color CreamFaint => new Color(CozyTheme.RibbonText.r, CozyTheme.RibbonText.g, CozyTheme.RibbonText.b, 0.25f);
    private static Color MutedFaint => new Color(CozyTheme.MutedText.r, CozyTheme.MutedText.g, CozyTheme.MutedText.b, 0.55f);
    private static readonly Color CardColor = Color.white;                       // การ์ดครีม (ภาพ CozySlot สีตามภาพ)
    private static readonly Color CardDimColor = new Color(1f, 1f, 1f, 0.45f);   // การ์ดที่ไม่มีของ
    private static readonly Color SideCardColor = new Color(0.95f, 0.91f, 0.84f, 1f);
    private static readonly Color EmptySlotColor = new Color(1f, 1f, 1f, 0.18f);

    // ขนาด
    private const float SideSlotSize = 54f;
    private const float CenterSlotSize = 82f;
    private const float BoxWidth = 300f;
    private const float ReelHeight = 78f;
    private const float ReelSpacing = 30f;        // ระยะห่างระหว่างแถวในวงล้อ (= ระยะที่เลื่อนต่อการกด 1 ครั้ง)
    private const float ReelCenterWidth = 220f;
    private const float ReelCenterHeight = 34f;
    private const float ReelSideWidth = 180f;
    private const float ReelSideHeight = 24f;
    private const float QualityWidth = 210f;
    private const float QualityHeight = 30f;

    [Header("Reel Animation")]
    [Tooltip("เวลาที่วงล้อวัตถุดิบเลื่อนต่อการกด W 1 ครั้ง (วินาที) 0 = เปลี่ยนทันที")]
    [Min(0f)] [SerializeField] private float reelSlideDuration = 0.12f;

    private TMP_Text orderText;
    private GameObject shiftHintRow;
    private RectTransform hintsRoot;       // [18 ธ.ค.] กลุ่มปุ่มคำใบ้ (ลูกของ Canvas ไม่ใช่ลูกของแถบ)
    private GameObject ingredientBox;
    private RectTransform reelContent;
    private ReelRow reelPrevious;
    private ReelRow reelCurrent;
    private ReelRow reelNext;
    private TMP_Text leftArrow;
    private TMP_Text rightArrow;
    private Slot previousSlot;
    private Slot currentSlot;
    private Slot nextSlot;
    private TMP_Text dishNameText;
    private GameObject orderedPill;
    private TMP_Text positionText;
    private readonly QualityBox[] qualityBoxes = new QualityBox[DishQualityUtil.Count];

    // [18 ธ.ค.] ขนาดกลุ่มปุ่มคำใบ้
    private const float KeySize = 30f;
    private const float ShiftKeyWidth = 54f;
    private const float KeyGroupWidth = 160f;   // ความกว้างช่องปุ่ม (ให้คำอธิบายเรียงตรงกันทุกแถว)
    private const float HintsRightMargin = 48f;  // ระยะห่างจากขอบขวาของจอ
    private const float HintsTopFromBottom = 540f; // ขอบบนของกลุ่มปุ่มสูงจากขอบล่างของจอเท่านี้ (ประมาณขอบบนของแถบตอนเป็นจานหมวด + 160)

    // ลำดับคุณภาพจากบนลงล่าง [17 ธ.ค. ผู้ใช้] OK > Good > Perfect (ตรงกับทิศกด S)
    private static readonly DishQuality[] QualityOrder = { DishQuality.Ok, DishQuality.Good, DishQuality.Perfect };

    // ภาพเลื่อนวงล้อ
    private ItemData lastDish;
    private int lastGroupIndex = -1;
    private int lastVariantIndex = -1;
    private float reelStartOffset;
    private float reelTimer;

    // ---------- ใช้งาน ----------

    public static void ShowView(View view)
    {
        if (view == null || view.dish == null)
        {
            HideIfShown();
            return;
        }

        ServeBarUI bar = view.cooking ? cookInstance : instance;
        if (bar == null)
        {
            bar = Create(view.cooking);
            if (bar == null) return;
        }

        if (!bar.gameObject.activeSelf)
        {
            bar.gameObject.SetActive(true);
            bar.transform.SetAsLastSibling();
            bar.ResetReelAnimation();
        }
        bar.Apply(view);
    }

    // [22 ธ.ค.] ซ่อนแถบที่เตา
    public static void HideCookIfShown()
    {
        if (cookInstance != null && cookInstance.gameObject.activeSelf)
        {
            cookInstance.gameObject.SetActive(false);
        }
    }

    // [22 ธ.ค.] คลิกโดนช่องจานไหนในแถบที่เตา: -1 = จานก่อนหน้า / 0 = จานที่เลือก / 1 = จานถัดไป / null = ไม่โดน
    public static int? FindClickedCookSlot(Vector2 screenPosition)
    {
        if (cookInstance == null || !cookInstance.gameObject.activeSelf) return null;
        if (Contains(cookInstance.previousSlot.root.transform, screenPosition) || Contains(cookInstance.leftArrow.transform, screenPosition)) return -1;
        if (Contains(cookInstance.currentSlot.root.transform, screenPosition)) return 0;
        if (Contains(cookInstance.nextSlot.root.transform, screenPosition) || Contains(cookInstance.rightArrow.transform, screenPosition)) return 1;
        return null;
    }

    private static bool Contains(Transform target, Vector2 screenPosition)
    {
        return RectTransformUtility.RectangleContainsScreenPoint((RectTransform)target, screenPosition, null);
    }

    public static void HideIfShown()
    {
        if (instance != null && instance.gameObject.activeSelf)
        {
            instance.gameObject.SetActive(false);
        }
    }

    // ---------- สร้าง ----------

    // หา Canvas ของ Hotbar (ไม่เจอ = Canvas แบบ Overlay ตัวแรก) แล้วสร้างหน้าต่าง คืนค่า null ถ้าไม่มี Canvas
    private static ServeBarUI Create(bool forCooking)
    {
        Canvas canvas = null;
        HotbarUI hotbar = FindFirstObjectByType<HotbarUI>(FindObjectsInactive.Include);
        if (hotbar != null)
        {
            Canvas c = hotbar.GetComponentInParent<Canvas>(true);
            if (c != null) canvas = c.rootCanvas;
        }
        if (canvas == null)
        {
            foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    canvas = c;
                    break;
                }
            }
        }
        if (canvas == null)
        {
            Debug.LogWarning("ServeBarUI: No UI Canvas found. The serve bar falls back to the customer's bubble text.");
            return null;
        }

        GameObject root = new GameObject(forCooking ? "CookBar" : "ServeBar", typeof(RectTransform));
        root.layer = canvas.gameObject.layer;
        RectTransform rect = root.GetComponent<RectTransform>();
        rect.SetParent(canvas.transform, false);
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 24f);

        // แผ่นไม้ (หน้าต่างบานนอก)
        Image bg = root.AddComponent<Image>();
        bg.raycastTarget = false;
        if (forCooking && steelSprite == null) steelSprite = CozyTheme.MakeRounded(64, 14f, 2f, 4f, SteelFill, SteelBorder, SteelOutline);
        CozyTheme.ApplySliced(bg, forCooking ? steelSprite : CozyTheme.WoodPanelSprite, Color.white);

        VerticalLayoutGroup layout = root.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(20, 20, forCooking ? 26 : 12, forCooking ? 14 : 10); // แถบที่เตาเว้นที่ให้ป้ายไฟด้านบน
        layout.spacing = 8f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter = root.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ServeBarUI bar = root.AddComponent<ServeBarUI>();
        bar.cooking = forCooking;
        bar.Build(root.transform);
        root.SetActive(false);
        if (forCooking) cookInstance = bar;
        else instance = bar;
        return bar;
    }

    private void Build(Transform root)
    {
        // หัว: จานที่ลูกค้าสั่ง
        orderText = MakeText(root, "", 17f, CreamText, TextAlignmentOptions.Center, true);
        orderText.gameObject.SetActive(!cooking);
        if (cooking) BuildCookBadge(root);

        // บน: วงล้อวัตถุดิบ (W)
        BuildReel(root);

        // กลาง: จาน 3 ช่อง (A D)
        GameObject dishRow = MakeRow(root, "Dishes", 12f);
        leftArrow = MakeText(dishRow.transform, "<", 24f, CreamText, TextAlignmentOptions.Center, true);
        previousSlot = MakeSlot(dishRow.transform, SideSlotSize);
        currentSlot = MakeSlot(dishRow.transform, CenterSlotSize);
        nextSlot = MakeSlot(dishRow.transform, SideSlotSize);
        rightArrow = MakeText(dishRow.transform, ">", 24f, CreamText, TextAlignmentOptions.Center, true);

        // ชื่อจาน + ป้าย Ordered + ลำดับ
        GameObject nameRow = MakeRow(root, "DishName", 8f);
        dishNameText = MakeText(nameRow.transform, "", 20f, CreamText, TextAlignmentOptions.Center, true);
        orderedPill = MakeOrderedPill(nameRow.transform);
        positionText = MakeText(nameRow.transform, "", 13f, CreamDim, TextAlignmentOptions.Center, true);

        // แถบที่เตา: ไม่มีคุณภาพ = 2 ช่องตัวเลขแทน
        if (cooking)
        {
            BuildCookInfo(root);
            BuildKeyHints(root.parent);
            return;
        }

        // ล่าง: คุณภาพ 3 ระดับเรียงลง (S)
        GameObject qualityBox = MakePaperBox(root, "Qualities");
        VerticalLayoutGroup v = qualityBox.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(6, 6, 6, 6);
        v.spacing = 4f;
        v.childAlignment = TextAnchor.MiddleCenter;
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = false;
        v.childForceExpandHeight = false;
        for (int i = 0; i < QualityOrder.Length; i++)
        {
            qualityBoxes[i] = MakeQualityBox(qualityBox.transform);
        }


        // [18 ธ.ค.] กลุ่มปุ่มคำใบ้ ยึดขอบขวาของจอ (สร้างบน Canvas เดียวกับแถบ)
        BuildKeyHints(root.parent);
    }

    // [22 ธ.ค.] ป้ายไฟ "Cook" คร่อมขอบบนของแถบที่เตา
    private void BuildCookBadge(Transform root)
    {
        GameObject go = MakeRow(root, "CookBadge", 8f);
        go.AddComponent<LayoutElement>().ignoreLayout = true;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, -2f);

        Image bg = go.AddComponent<Image>();
        bg.raycastTarget = false;
        CozyTheme.ApplySliced(bg, CozyTheme.RoundSprite, CookBadgeColor);
        go.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(14, 18, 4, 5);
        ContentSizeFitter fitter = go.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        GameObject flameGo = new GameObject("Flame", typeof(RectTransform));
        flameGo.layer = gameObject.layer;
        flameGo.transform.SetParent(go.transform, false);
        Image flame = flameGo.AddComponent<Image>();
        flame.sprite = FlameSprite;
        flame.preserveAspect = true;
        flame.raycastTarget = false;
        LayoutElement size = flameGo.AddComponent<LayoutElement>();
        size.minWidth = size.preferredWidth = 24f;
        size.minHeight = size.preferredHeight = 26f;

        MakeText(go.transform, "Cook", 22f, CreamText, TextAlignmentOptions.Center, true);
        MakeFrameOverlay(go.transform, SteelOutline);
    }

    // [22 ธ.ค.] 2 ช่องล่างของแถบที่เตา: กี่คนรอจานนี้ / ทำได้อีกกี่จาน
    private void BuildCookInfo(Transform root)
    {
        GameObject row = MakeRow(root, "CookInfo", 8f);
        waitingText = MakeInfoCard(row.transform, "waiting for this");
        leftToCookText = MakeInfoCard(row.transform, "left to cook");
    }

    private TMP_Text MakeInfoCard(Transform parent, string caption)
    {
        GameObject go = new GameObject("InfoCard", typeof(RectTransform));
        go.layer = gameObject.layer;
        go.transform.SetParent(parent, false);
        Image bg = go.AddComponent<Image>();
        bg.raycastTarget = false;
        CozyTheme.ApplySliced(bg, CozyTheme.SlotSprite, CardColor);
        LayoutElement size = go.AddComponent<LayoutElement>();
        size.minWidth = size.preferredWidth = (BoxWidth - 8f) * 0.5f;

        VerticalLayoutGroup v = go.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(4, 4, 4, 6);
        v.spacing = 0f;
        v.childAlignment = TextAnchor.MiddleCenter;
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = false;
        v.childForceExpandHeight = false;

        TMP_Text number = MakeText(go.transform, "0", 22f, CozyTheme.Text, TextAlignmentOptions.Center, true);
        MakeText(go.transform, caption, 14f, CozyTheme.Text, TextAlignmentOptions.Center, true);
        return number;
    }

    // เปลวไฟพิกเซล 12 x 13 (o = ส้มเหลือง / y = ใจกลางสว่าง) แถวบนสุดของรูปแบบ = แถวบนของภาพ
    private static readonly string[] FlamePattern =
    {
        ".....oo.....",
        ".....oo.....",
        ".....ooo....",
        "...o.ooo....",
        "...oooooo...",
        "..ooooooo...",
        "..oooyyooo..",
        ".ooooyyoooo.",
        ".oooyyyyooo.",
        ".oooyyyyooo.",
        "..ooyyyyoo..",
        "..oooyyooo..",
        "...oooooo...",
    };

    private static Sprite FlameSprite
    {
        get
        {
            if (flameSprite != null) return flameSprite;

            int height = FlamePattern.Length;
            int width = FlamePattern[0].Length;
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.hideFlags = HideFlags.DontSave;
            Color outer = new Color(1f, 0.69f, 0.18f, 1f);
            Color inner = new Color(1f, 0.95f, 0.7f, 1f);
            for (int row = 0; row < height; row++)
            {
                for (int x = 0; x < width; x++)
                {
                    char c = FlamePattern[row][x];
                    texture.SetPixel(x, height - 1 - row, c == 'o' ? outer : (c == 'y' ? inner : new Color(1f, 1f, 1f, 0f)));
                }
            }
            texture.Apply();
            flameSprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 16f);
            flameSprite.hideFlags = HideFlags.DontSave;
            return flameSprite;
        }
    }

    // วงล้อวัตถุดิบ: กล่องกระดาษ + ช่องมองที่ตัดขอบ (RectMask2D) + แถว 3 แถว (ก่อนหน้า / ที่เลือก / ถัดไป)
    private void BuildReel(Transform root)
    {
        ingredientBox = MakePaperBox(root, "IngredientReel");
        LayoutElement le = ingredientBox.GetComponent<LayoutElement>();
        le.minHeight = le.preferredHeight = ReelHeight;

        GameObject viewport = new GameObject("Viewport", typeof(RectTransform));
        viewport.layer = gameObject.layer;
        viewport.transform.SetParent(ingredientBox.transform, false);
        RectTransform vrt = viewport.GetComponent<RectTransform>();
        vrt.anchorMin = Vector2.zero;
        vrt.anchorMax = Vector2.one;
        vrt.offsetMin = new Vector2(4f, 3f);
        vrt.offsetMax = new Vector2(-4f, -3f);
        viewport.AddComponent<RectMask2D>();

        GameObject content = new GameObject("Content", typeof(RectTransform));
        content.layer = gameObject.layer;
        content.transform.SetParent(viewport.transform, false);
        reelContent = content.GetComponent<RectTransform>();
        reelContent.anchorMin = new Vector2(0.5f, 0.5f);
        reelContent.anchorMax = new Vector2(0.5f, 0.5f);
        reelContent.pivot = new Vector2(0.5f, 0.5f);
        reelContent.sizeDelta = Vector2.zero;
        reelContent.anchoredPosition = Vector2.zero;

        // [17 ธ.ค. ผู้ใช้] ตัวก่อนหน้าอยู่ล่าง ตัวถัดไปอยู่บน (A → Z จากล่างขึ้นบน)
        reelPrevious = MakeReelRow(reelContent, ReelSideWidth, ReelSideHeight, -ReelSpacing, 14f, false);
        reelCurrent = MakeReelRow(reelContent, ReelCenterWidth, ReelCenterHeight, 0f, 17f, true);
        reelNext = MakeReelRow(reelContent, ReelSideWidth, ReelSideHeight, ReelSpacing, 14f, false);
    }

    private ReelRow MakeReelRow(Transform parent, float width, float height, float y, float fontSize, bool center)
    {
        ReelRow row = new ReelRow();
        GameObject go = new GameObject(center ? "Current" : "Side", typeof(RectTransform));
        go.layer = gameObject.layer;
        go.transform.SetParent(parent, false);
        row.rect = go.GetComponent<RectTransform>();
        row.rect.anchorMin = new Vector2(0.5f, 0.5f);
        row.rect.anchorMax = new Vector2(0.5f, 0.5f);
        row.rect.pivot = new Vector2(0.5f, 0.5f);
        row.rect.sizeDelta = new Vector2(width, height);
        row.rect.anchoredPosition = new Vector2(0f, y);
        row.group = go.AddComponent<CanvasGroup>();
        row.group.blocksRaycasts = false;
        row.group.interactable = false;

        // พื้นการ์ด (แถวข้าง = ไม่มีพื้น)
        row.bg = go.AddComponent<Image>();
        row.bg.raycastTarget = false;
        CozyTheme.ApplySliced(row.bg, CozyTheme.SlotSprite, center ? CozyTheme.Highlight : new Color(1f, 1f, 1f, 0f));

        HorizontalLayoutGroup h = go.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 6f;
        h.padding = new RectOffset(8, 8, 0, 0);
        h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = false;

        // ไอคอนวัตถุดิบ
        GameObject iconGo = new GameObject("Icon", typeof(RectTransform));
        iconGo.layer = gameObject.layer;
        iconGo.transform.SetParent(go.transform, false);
        row.icon = iconGo.AddComponent<Image>();
        row.icon.preserveAspect = true;
        row.icon.raycastTarget = false;
        LayoutElement ile = iconGo.AddComponent<LayoutElement>();
        float iconSize = center ? 24f : 18f;
        ile.minWidth = ile.preferredWidth = iconSize;
        ile.minHeight = ile.preferredHeight = iconSize;

        row.label = MakeText(go.transform, "", fontSize, center ? CozyTheme.Text : CozyTheme.MutedText, TextAlignmentOptions.MidlineLeft, true);

        // กรอบน้ำตาลไม้รอบตัวที่เลือก (ลอยทับ ไม่อยู่ใน layout)
        if (center)
        {
            row.frame = MakeFrameOverlay(go.transform, CozyTheme.Wood);
        }
        return row;
    }

    // [18 ธ.ค. ผู้ใช้] กลุ่มปุ่มคำใบ้: ยึดขอบขวาของจอ ไม่มีพื้นหลัง / ขอบบนตรึงที่ HintsTopFromBottom (เพิ่มแถว = ยืดลงล่าง)
    // เปิด / ปิดพร้อมแถบ (OnEnable / OnDisable)
    private void BuildKeyHints(Transform canvasTransform)
    {
        GameObject panel = new GameObject(cooking ? "CookBarKeyHints" : "ServeBarKeyHints", typeof(RectTransform));
        panel.layer = gameObject.layer;
        panel.transform.SetParent(canvasTransform, false);
        RectTransform rt = panel.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-HintsRightMargin, HintsTopFromBottom);
        hintsRoot = rt;

        VerticalLayoutGroup v = panel.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(0, 0, 0, 0);
        v.spacing = 6f;
        v.childAlignment = TextAnchor.MiddleLeft;
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = false;
        v.childForceExpandHeight = false;

        ContentSizeFitter fitter = panel.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        MakeHintRow(panel.transform, "Dish", false, "A", "D");
        if (!cooking) MakeHintRow(panel.transform, "Quality", false, "W", "S");
        shiftHintRow = MakeHintRow(panel.transform, "Ingredient", true, "W", "S");
        MakeHintRow(panel.transform, cooking ? "Cook" : "Serve", false, "E");
        MakeHintRow(panel.transform, "Close", false, "Esc");
    }

    // แถวคำใบ้ 1 แถว: [ปุ่ม] / [ปุ่ม]  คำอธิบาย / withShift = มี [Shift] + นำหน้า
    private GameObject MakeHintRow(Transform parent, string label, bool withShift, params string[] keys)
    {
        GameObject row = MakeRow(parent, $"Hint_{label}", 10f);
        row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;

        // ช่องปุ่ม กว้างเท่ากันทุกแถว
        GameObject keyGroup = MakeRow(row.transform, "Keys", 4f);
        keyGroup.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
        LayoutElement kle = keyGroup.AddComponent<LayoutElement>();
        kle.minWidth = kle.preferredWidth = KeyGroupWidth;

        if (withShift)
        {
            MakeKeyCap(keyGroup.transform, "Shift", ShiftKeyWidth);
            AddTextOutline(MakeText(keyGroup.transform, "+", 18f, CreamText, TextAlignmentOptions.Center, true));
        }
        for (int i = 0; i < keys.Length; i++)
        {
            if (i > 0)
            {
                AddTextOutline(MakeText(keyGroup.transform, "/", 20f, CreamText, TextAlignmentOptions.Center, true));
            }
            MakeKeyCap(keyGroup.transform, keys[i], keys[i].Length > 1 ? ShiftKeyWidth - 8f : KeySize);
        }

        AddTextOutline(MakeText(row.transform, label, 17f, CreamText, TextAlignmentOptions.MidlineLeft, true));
        return row;
    }

    // [18 ธ.ค.] ขอบน้ำตาลเข้มรอบตัวหนังสือ (ไม่มีแผ่นไม้ด้านหลัง ต้องอ่านออกบนพื้นฉากทุกสี)
    private static void AddTextOutline(TMP_Text text)
    {
        if (text == null) return;
        text.outlineWidth = 0.25f;
        text.outlineColor = CozyTheme.Outline;
    }

    // ปุ่มคีย์บอร์ด: การ์ดครีมขอบน้ำตาล + ตัวอักษร
    private void MakeKeyCap(Transform parent, string key, float width)
    {
        GameObject go = new GameObject($"Key_{key}", typeof(RectTransform));
        go.layer = gameObject.layer;
        go.transform.SetParent(parent, false);
        Image img = go.AddComponent<Image>();
        img.raycastTarget = false;
        CozyTheme.ApplySliced(img, CozyTheme.SlotSprite, CardColor);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.minWidth = le.preferredWidth = width;
        le.minHeight = le.preferredHeight = KeySize;

        Image frame = MakeFrameOverlay(go.transform, CozyTheme.Wood);
        frame.enabled = true;

        TMP_Text text = MakeText(go.transform, key, key.Length > 1 ? 13f : 16f, CozyTheme.Text, TextAlignmentOptions.Center, true);
        LayoutElement tle = text.gameObject.AddComponent<LayoutElement>();
        tle.ignoreLayout = true;
        RectTransform rt = text.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private GameObject MakeRow(Transform parent, string objectName, float spacing)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform));
        go.layer = gameObject.layer;
        go.transform.SetParent(parent, false);
        HorizontalLayoutGroup h = go.AddComponent<HorizontalLayoutGroup>();
        h.spacing = spacing;
        h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = false;
        return go;
    }

    // กล่องกระดาษสีแทน (พื้นรายการ) กว้างเท่ากันทุกกล่อง
    private GameObject MakePaperBox(Transform parent, string objectName)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform));
        go.layer = gameObject.layer;
        go.transform.SetParent(parent, false);
        Image img = go.AddComponent<Image>();
        img.raycastTarget = false;
        CozyTheme.ApplySliced(img, CozyTheme.BarBackSprite, Color.white);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.minWidth = le.preferredWidth = BoxWidth;
        return go;
    }

    private TMP_Text MakeText(Transform parent, string text, float size, Color color, TextAlignmentOptions align, bool bold)
    {
        GameObject go = new GameObject("Text", typeof(RectTransform));
        go.layer = gameObject.layer;
        go.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        TMP_FontAsset font = CozyTheme.Font;
        if (font != null) tmp.font = font;
        tmp.fontSize = size;
        tmp.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        tmp.color = color;
        tmp.alignment = align;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.richText = true;
        tmp.raycastTarget = false;
        tmp.text = text;
        return tmp;
    }

    // กรอบลอยทับเต็มพื้นที่ของแม่ (ภาพ CozyFrame ย้อมสี) ไม่เข้า layout
    private Image MakeFrameOverlay(Transform parent, Color color)
    {
        GameObject go = new GameObject("Frame", typeof(RectTransform));
        go.layer = gameObject.layer;
        go.transform.SetParent(parent, false);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.ignoreLayout = true;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        Image img = go.AddComponent<Image>();
        img.raycastTarget = false;
        CozyTheme.ApplySliced(img, CozyTheme.FrameSprite, color);
        return img;
    }

    // ป้ายเขียว "Ordered" ข้างชื่อจาน
    private GameObject MakeOrderedPill(Transform parent)
    {
        GameObject go = new GameObject("OrderedPill", typeof(RectTransform));
        go.layer = gameObject.layer;
        go.transform.SetParent(parent, false);
        Image img = go.AddComponent<Image>();
        img.raycastTarget = false;
        CozyTheme.ApplySliced(img, CozyTheme.RoundSprite, CozyTheme.GainText);
        HorizontalLayoutGroup h = go.AddComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(7, 7, 1, 2);
        h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = false;
        MakeText(go.transform, "Ordered", 14f, CreamText, TextAlignmentOptions.Center, true);
        return go;
    }

    private Slot MakeSlot(Transform parent, float size)
    {
        Slot slot = new Slot();
        GameObject go = new GameObject("Slot", typeof(RectTransform));
        go.layer = gameObject.layer;
        go.transform.SetParent(parent, false);
        slot.root = go;
        slot.bg = go.AddComponent<Image>();
        slot.bg.raycastTarget = false;
        CozyTheme.ApplySliced(slot.bg, CozyTheme.SlotSprite, CardColor);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.minWidth = le.preferredWidth = size;
        le.minHeight = le.preferredHeight = size;

        GameObject iconGo = new GameObject("Icon", typeof(RectTransform));
        iconGo.layer = gameObject.layer;
        iconGo.transform.SetParent(go.transform, false);
        slot.icon = iconGo.AddComponent<Image>();
        slot.icon.preserveAspect = true;
        slot.icon.raycastTarget = false;
        RectTransform irt = slot.icon.rectTransform;
        irt.anchorMin = Vector2.zero;
        irt.anchorMax = Vector2.one;
        irt.offsetMin = new Vector2(8f, 8f);
        irt.offsetMax = new Vector2(-8f, -8f);

        slot.letter = MakeText(go.transform, "", size * 0.42f, CozyTheme.MutedText, TextAlignmentOptions.Center, true);
        RectTransform lrt = slot.letter.rectTransform;
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = Vector2.zero;
        lrt.offsetMax = Vector2.zero;

        // กรอบทองของจานที่เลือก
        slot.frame = MakeFrameOverlay(go.transform, CozyTheme.Highlight);
        slot.frame.enabled = false;
        return slot;
    }

    private QualityBox MakeQualityBox(Transform parent)
    {
        QualityBox box = new QualityBox();
        GameObject go = new GameObject("Quality", typeof(RectTransform));
        go.layer = gameObject.layer;
        go.transform.SetParent(parent, false);
        box.bg = go.AddComponent<Image>();
        box.bg.raycastTarget = false;
        CozyTheme.ApplySliced(box.bg, CozyTheme.SlotSprite, CardColor);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.minWidth = le.preferredWidth = QualityWidth;
        le.minHeight = le.preferredHeight = QualityHeight;

        box.label = MakeText(go.transform, "", 17f, CozyTheme.Text, TextAlignmentOptions.Center, true);
        RectTransform rt = box.label.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        box.frame = MakeFrameOverlay(go.transform, CozyTheme.Wood);
        box.frame.enabled = false;
        return box;
    }

    // ---------- แสดง ----------

    private void Apply(View view)
    {
        orderText.text = string.IsNullOrEmpty(view.customerName) ? "" : $"Order: {view.customerName}";

        // วงล้อวัตถุดิบ: แสดงเฉพาะจานหมวด (มีแบบให้เลือก หรือเป็นจานแบบ)
        bool showIngredient = view.ingredient != null || view.variantCount > 1;
        if (ingredientBox.activeSelf != showIngredient) ingredientBox.SetActive(showIngredient);
        if (shiftHintRow.activeSelf != showIngredient) shiftHintRow.SetActive(showIngredient);
        if (showIngredient)
        {
            if (cooking)
            {
                SetIngredientRow(reelPrevious, view.previousIngredient != null, view.previousIngredient, view.previousVariantTotal, false);
                SetIngredientRow(reelCurrent, view.ingredient != null, view.ingredient, view.variantTotal, true);
                SetIngredientRow(reelNext, view.nextIngredient != null, view.nextIngredient, view.nextVariantTotal, false);
            }
            else
            {
                SetReelRow(reelPrevious, view.previousVariant, view.previousVariantTotal, false);
                SetReelRow(reelCurrent, view.dish, view.variantTotal, true);
                SetReelRow(reelNext, view.nextVariant, view.nextVariantTotal, false);
            }
            StartReelAnimationIfMoved(view);
        }
        lastDish = view.dish;
        lastGroupIndex = view.groupIndex;
        lastVariantIndex = view.variantIndex;

        // จาน 3 ช่อง + ลูกศร (สุดแล้ว = จาง)
        SetSlot(previousSlot, view.previousDish, false);
        SetSlot(currentSlot, view.dish, true);
        SetSlot(nextSlot, view.nextDish, false);
        leftArrow.color = view.previousDish != null ? CreamText : CreamFaint;
        rightArrow.color = view.nextDish != null ? CreamText : CreamFaint;

        dishNameText.text = view.dishName;
        if (orderedPill.activeSelf != view.isOrdered) orderedPill.SetActive(view.isOrdered);
        positionText.text = view.groupCount > 1 ? $"{view.groupIndex + 1}/{view.groupCount}" : "";

        if (cooking)
        {
            waitingText.text = view.waitingCount.ToString();
            waitingText.color = view.waitingCount > 0 ? CozyTheme.LossText : CozyTheme.MutedText;
            leftToCookText.text = view.leftToCook.ToString();
            return;
        }

        // คุณภาพครบ 3 ระดับ (OK บนสุด)
        for (int i = 0; i < QualityOrder.Length; i++)
        {
            DishQuality q = QualityOrder[i];
            int n = view.counts != null ? view.counts[(int)q] : 0;
            bool selected = q == view.selectedQuality && n > 0;
            QualityBox box = qualityBoxes[i];

            box.label.text = $"{DishQualityUtil.Label(q)} x{n}";
            box.label.color = n > 0 ? CozyTheme.QualityOnPaper(q) : MutedFaint;
            box.bg.color = selected ? CozyTheme.Highlight : (n > 0 ? CardColor : CardDimColor);
            box.frame.enabled = selected;
        }
    }

    // แถววงล้อ: dish null = ช่องว่าง (สุดรายการ) / ชื่อ = วัตถุดิบของจานแบบ (จานแม่ไม่มีวัตถุดิบ = "Basic")
    private void SetReelRow(ReelRow row, ItemData dish, int total, bool center)
    {
        SetIngredientRow(row, dish != null, dish != null ? dish.variantIngredient : null, total, center);
    }

    // present = false → ช่องว่าง (สุดรายการ)
    private void SetIngredientRow(ReelRow row, bool present, ItemData ingredient, int total, bool center)
    {
        if (!present)
        {
            row.group.alpha = 0f;
            return;
        }

        row.group.alpha = center ? 1f : 0.7f;
        Sprite sprite = ingredient != null ? ingredient.icon : null;
        row.icon.sprite = sprite;
        row.icon.enabled = sprite != null;
        row.icon.gameObject.SetActive(sprite != null);
        string name = ingredient != null ? ingredient.itemName : "Basic";
        row.label.text = $"{name} x{total}";
    }

    // ---------- ภาพเลื่อนวงล้อ ----------

    // จานเดิม แต่เปลี่ยนแบบ (กด W / Shift + W) = เริ่มเลื่อน / เปลี่ยนชนิดจาน = ไม่เลื่อน
    private void StartReelAnimationIfMoved(View view)
    {
        if (lastDish == null || (!cooking && view.dish == lastDish) || view.groupIndex != lastGroupIndex || lastVariantIndex < 0 || view.variantIndex == lastVariantIndex)
        {
            return;
        }

        // [17 ธ.ค. ผู้ใช้] ไปตัวถัดไป (Shift + W): ตัวเดิมลงไปอยู่แถวล่าง → เริ่มจากดันขึ้นไว้ 1 ช่อง แล้วค่อยๆ ลงมาที่ 0 (ทุกแถวเลื่อนลง ตัวใหม่ลงมาจากบน)
        // ย้อนกลับ (Shift + S): กลับทิศ (ทุกแถวเลื่อนขึ้น)
        float direction = view.variantIndex > lastVariantIndex ? 1f : -1f;
        reelStartOffset = ReelSpacing * direction;
        reelTimer = 0f;
        if (reelSlideDuration <= 0f)
        {
            reelStartOffset = 0f;
        }
        SetReelOffset(reelStartOffset);
    }

    private void ResetReelAnimation()
    {
        lastDish = null;
        lastGroupIndex = -1;
        lastVariantIndex = -1;
        reelStartOffset = 0f;
        reelTimer = 0f;
        SetReelOffset(0f);
    }

    private void SetReelOffset(float y)
    {
        if (reelContent != null)
        {
            reelContent.anchoredPosition = new Vector2(0f, y);
        }
    }

    // ---------- กลุ่มปุ่มคำใบ้ ----------

    private void OnEnable()
    {
        if (hintsRoot != null)
        {
            hintsRoot.gameObject.SetActive(true);
            hintsRoot.SetAsLastSibling();
        }
    }

    private void OnDisable()
    {
        if (hintsRoot != null)
        {
            hintsRoot.gameObject.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        if (hintsRoot != null)
        {
            Destroy(hintsRoot.gameObject);
        }
        if (instance == this) instance = null;
        if (cookInstance == this) cookInstance = null;
    }

    private void Update()
    {
        if (reelStartOffset == 0f)
        {
            return;
        }

        // ใช้เวลาจริง (ไม่ขึ้นกับ Time.timeScale)
        reelTimer += Time.unscaledDeltaTime;
        float t = reelSlideDuration > 0f ? Mathf.Clamp01(reelTimer / reelSlideDuration) : 1f;
        float eased = 1f - (1f - t) * (1f - t);
        SetReelOffset(reelStartOffset * (1f - eased));
        if (t >= 1f)
        {
            reelStartOffset = 0f;
            SetReelOffset(0f);
        }
    }

    // ---------- ช่องจาน ----------

    // ช่องไอคอน: item null = ช่องว่างจางๆ / ไม่มีภาพ = ตัวอักษรแรก
    private void SetSlot(Slot slot, ItemData item, bool selected)
    {
        slot.bg.color = item == null ? EmptySlotColor : (selected ? CardColor : SideCardColor);
        slot.frame.enabled = selected && item != null;

        Sprite sprite = item != null ? item.icon : null;
        slot.icon.enabled = sprite != null;
        slot.icon.sprite = sprite;
        slot.icon.color = selected ? Color.white : new Color(1f, 1f, 1f, 0.6f);

        slot.letter.text = item != null && sprite == null && !string.IsNullOrEmpty(item.itemName) ? item.itemName.Substring(0, 1) : "";
        slot.letter.color = selected ? CozyTheme.Text : CozyTheme.MutedText;
    }
}
