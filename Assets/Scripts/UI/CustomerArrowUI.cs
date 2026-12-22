using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// [22 ธ.ค. เฟส 2 ข้อ 2 ผู้ใช้เลือกแบบ B] ป้ายกลมที่ขอบจอ ชี้ลูกค้าที่รออยู่นอกจอ
// - ขึ้นเฉพาะตอนเปิดร้าน (รวม Last call) กับลูกค้าที่รออาหาร หรือถามหาเมนูที่ร้านไม่มี และตัวอยู่นอกจอ
// - [22 ธ.ค. ผู้ใช้] ถูกป้ายเวลา / หลอดพลัง / ช่องเงินบัง หรือชิดขอบบนจนอ่านชื่อจานเหนือหัวไม่ได้ = นับว่ามองไม่เห็น ป้ายขึ้นใต้ตัวลูกค้า
// - กลางป้าย = ไอคอนจานที่สั่ง (ยังไม่มีภาพ = ตัวอักษรแรก + ป้ายชื่อจาน) / "?" พื้นเหลือง = ต้องเดินไปกด E / ดาว = เมนูนิยม
// - วงแหวน = เวลาที่ลูกค้ายังรอได้ เขียว > เหลือง > แดง (แดง = ป้ายเต้นเบาๆ)
// - สร้างตัวเองตอนเล่น ไม่ต้องวางในฉาก / ปรับค่าได้ที่วัตถุ "CozyUI" (ใต้ DontDestroyOnLoad) ระหว่าง Play
// - อ่านข้อมูลลูกค้าอย่างเดียว ไม่เปลี่ยนอะไรในระบบลูกค้า และไม่รับเมาส์
[DefaultExecutionOrder(1000)] // ทำงานหลังกล้อง Cinemachine เลื่อนแล้ว ป้ายจะได้ไม่ช้ากว่าภาพ
public class CustomerArrowUI : MonoBehaviour
{
    private enum Edge
    {
        Top,
        Bottom,
        Left,
        Right
    }

    // ป้าย 1 อัน (ใช้ซ้ำกับลูกค้าคนใหม่ได้)
    private class Badge
    {
        public Customer owner;
        public Customer lastOwner;      // เจ้าของก่อนเริ่มจางหาย (กลับมาระหว่างจาง = ใช้ป้ายเดิมต่อ)
        public bool fading;             // กำลังจางหาย (owner ว่างแล้ว)
        public bool seen;               // ยังต้องแสดงอยู่ในเฟรมนี้ไหม
        public bool justShown;          // เพิ่งขึ้น = วางที่ตำแหน่งจริงเลย ไม่เลื่อนมาจากที่เก่า

        public RectTransform root;
        public CanvasGroup group;
        public RectTransform ring;      // วงกลมทั้งวง (ส่วนที่เต้น)
        public Image ringFill;
        public Image inner;
        public Image icon;
        public TMP_Text letter;
        public GameObject star;
        public RectTransform arrow;
        public Image arrowFill;
        public RectTransform label;
        public TMP_Text labelText;

        public bool contentReady;
        public bool shownAsking;
        public RecipeData shownRecipe;
        public bool hasLabel;
        public Vector2 labelSize;

        public Edge edge;
        public Vector2 target;          // ตำแหน่งลูกค้าบน Canvas (อยู่นอกจอ)
        public bool bodyOnScreen;       // ตัวอยู่ในจอแต่ถูก HUD บัง / ชื่อจานหลุดขอบบน
        public Vector2 position;        // ตำแหน่งป้ายที่ควรอยู่
    }

    [Header("Size")]
    [Tooltip("เส้นผ่านศูนย์กลางของป้าย (หน่วยเดียวกับ Canvas 1920 x 1080)")]
    [Range(50f, 160f)] [SerializeField] private float badgeSize = 88f;

    [Tooltip("ระยะจากขอบจอถึงปลายลูกศร")]
    [Min(0f)] [SerializeField] private float screenMargin = 10f;

    [Tooltip("ช่องว่างระหว่างป้ายที่อยู่ใกล้กัน")]
    [Min(0f)] [SerializeField] private float badgeSpacing = 10f;

    [Header("Off-screen Check (tiles)")]
    [Tooltip("กลางตัวลูกค้าต้องเลยขอบจอไปเท่านี้ ป้ายถึงจะขึ้น (พอกลางตัวกลับเข้าจอ ป้ายหาย) ค่ามากกว่า 0 = กันป้ายกะพริบ")]
    [Min(0f)] [SerializeField] private float showDistance = 0.35f;

    [Tooltip("ชื่อจานเหนือหัวอยู่สูงจากกลางตัวลูกค้ากี่ช่อง (จุดนี้ถูก HUD บังหรือเลยขอบบน = ป้ายขึ้น)")]
    [Min(0f)] [SerializeField] private float dishTextHeight = 0.95f;

    [Header("Patience Ring")]
    [Tooltip("เวลาเหลือต่ำกว่าสัดส่วนนี้ = สีเหลือง")]
    [Range(0f, 1f)] [SerializeField] private float warningBelow = 0.6f;

    [Tooltip("เวลาเหลือต่ำกว่าสัดส่วนนี้ = สีแดง และป้ายเต้น (0.3 = จุดเดียวกับที่ข้อความเหนือหัวลูกค้าเป็นสีแดง)")]
    [Range(0f, 1f)] [SerializeField] private float urgentBelow = 0.3f;

    [SerializeField] private Color calmColor = new Color(0.427f, 0.604f, 0.227f, 1f);
    [SerializeField] private Color warningColor = new Color(0.878f, 0.663f, 0.18f, 1f);
    [SerializeField] private Color urgentColor = new Color(0.753f, 0.224f, 0.169f, 1f);

    [Header("Animation")]
    [Tooltip("ป้ายขยายสูงสุดเท่าไรตอนเต้น (0 = ไม่เต้น)")]
    [Range(0f, 0.3f)] [SerializeField] private float pulseAmount = 0.07f;

    [Tooltip("จำนวนครั้งที่เต้นต่อวินาที")]
    [Min(0f)] [SerializeField] private float pulseSpeed = 1.5f;

    [Tooltip("ความเร็วที่ป้ายเลื่อนไปตำแหน่งใหม่ (มาก = ไว / 0 = ย้ายทันที)")]
    [Min(0f)] [SerializeField] private float followSpeed = 18f;

    [Tooltip("เวลาที่ป้ายค่อยๆ ปรากฏ และค่อยๆ จางหาย (วินาที)")]
    [Min(0f)] [SerializeField] private float fadeDuration = 0.12f;

    // ขนาดคงที่ของชิ้นส่วน (คิดจากป้ายขนาด 88 แล้วขยายตาม badgeSize)
    private const float DesignSize = 88f;
    private const float ArrowWidth = 34f;
    private const float ArrowHeight = 21f;
    private const float ArrowGap = 1f;
    private const float LabelGap = 4f;
    private const float LabelMaxTextWidth = 150f;
    private const float HudGap = 8f;
    private const float CoveredShowDepth = 10f; // จุดที่ดูต้องถูกบังลึกเท่านี้ป้ายถึงขึ้น (กันกะพริบ)
    private const float BodyHalfTiles = 0.6f;   // จากกลางตัวถึงเท้า + เผื่อ (ป้ายวางใต้ตัวลูกค้า)

    private static readonly Color RingBack = new Color(0.851f, 0.765f, 0.612f, 1f);
    private static readonly Color AskingPaper = new Color(0.984f, 0.882f, 0.604f, 1f);
    private static readonly Color UrgentPaper = new Color(0.984f, 0.835f, 0.773f, 1f);
    private static readonly Color StarGold = new Color(1f, 0.812f, 0.247f, 1f);

    private readonly List<Badge> badges = new List<Badge>();
    private readonly List<Badge> edgeGroup = new List<Badge>();
    private readonly List<Rect> hudRects = new List<Rect>();
    private readonly List<float> wanted = new List<float>();
    private readonly List<float> blockSum = new List<float>();
    private readonly List<int> blockCount = new List<int>();
    private readonly Vector3[] corners = new Vector3[4];

    private RectTransform canvasRect;
    private RectTransform container;
    private RectTransform statsRect;
    private RectTransform moneyRect;
    private RectTransform timerRect;
    private Camera cam;
    private bool warnedNoCanvas;

    private static Sprite circleSprite;
    private static Sprite triangleSprite;
    private static Sprite starSprite;

    private float Scale => badgeSize / DesignSize;
    private float Radius => badgeSize * 0.5f;
    private float ArrowReach => Radius + (ArrowGap + ArrowHeight) * Scale; // จากกลางป้ายถึงปลายลูกศร

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreate()
    {
        GameObject host = CozyUIHost.Get();
        if (host.GetComponent<CustomerArrowUI>() == null)
        {
            host.AddComponent<CustomerArrowUI>();
        }
    }

    private void OnDisable()
    {
        // ปิดคอมโพเนนต์ = ซ่อนทันที (ไม่มี LateUpdate มาทำให้จางแล้ว)
        foreach (Badge badge in badges)
        {
            Release(badge);
            FinishFade(badge);
        }
    }

    private void LateUpdate()
    {
        UpdateFading();

        bool serving = ShopManager.Instance != null && ShopManager.Instance.IsServing;
        if (!serving || CustomerManager.Instance == null)
        {
            HideAll();
            return;
        }

        if (cam == null) cam = Camera.main;
        if (cam == null || !EnsureContainer())
        {
            return;
        }

        CollectHudRects(); // ต้องมาก่อน: ใช้ดูว่าลูกค้าถูก HUD บังไหม
        CollectBadges();
        PlaceEdge(Edge.Top);
        PlaceEdge(Edge.Bottom);
        PlaceEdge(Edge.Left);
        PlaceEdge(Edge.Right);

        foreach (Badge badge in badges)
        {
            if (badge.owner != null) Draw(badge);
        }
    }

    // ---------- เลือกลูกค้าที่ต้องมีป้าย ----------

    private void CollectBadges()
    {
        foreach (Badge badge in badges) badge.seen = false;

        // ระยะ 1 ช่องในเกม = กี่หน่วยบน Canvas
        Vector2 canvasSize = canvasRect.rect.size;
        float unitsPerTile = canvasSize.y / (cam.orthographicSize * 2f);
        float showBeyond = showDistance * unitsPerTile;

        foreach (Customer customer in CustomerManager.Instance.Customers)
        {
            if (customer == null) continue;
            if (customer.State != CustomerState.WaitingForFood && customer.State != CustomerState.Asking) continue;

            Vector3 viewport = cam.WorldToViewportPoint(customer.transform.position);
            Vector2 target = new Vector2((viewport.x - 0.5f) * canvasSize.x, (viewport.y - 0.5f) * canvasSize.y);

            // เลยขอบจอไปเท่าไร (ติดลบ = ยังอยู่ในจอ)
            float beyondX = Mathf.Abs(target.x) - canvasSize.x * 0.5f;
            float beyondY = Mathf.Abs(target.y) - canvasSize.y * 0.5f;
            float beyond = Mathf.Max(beyondX, beyondY);

            Badge badge = FindBadge(customer);
            bool offScreen = beyond > (badge != null && !badge.bodyOnScreen ? 0f : showBeyond);

            // ตัวยังอยู่ในจอ แต่ตัวหรือชื่อจานถูกบัง
            if (!offScreen)
            {
                Vector2 textPoint = target + new Vector2(0f, dishTextHeight * unitsPerTile);
                float covered = Mathf.Max(textPoint.y - canvasSize.y * 0.5f, Mathf.Max(HudDepth(target), HudDepth(textPoint)));
                if (covered <= (badge != null ? 0f : CoveredShowDepth)) continue;
            }

            if (badge == null) badge = TakeBadge(customer);
            badge.seen = true;
            badge.target = target;
            badge.bodyOnScreen = !offScreen;
            if (!offScreen) badge.edge = Edge.Top; // HUD ที่บังอยู่ด้านบนของจอทั้งหมด
            else if (beyondY >= beyondX) badge.edge = target.y > 0f ? Edge.Top : Edge.Bottom;
            else badge.edge = target.x > 0f ? Edge.Right : Edge.Left;

            UpdateContent(badge);
        }

        foreach (Badge badge in badges)
        {
            if (!badge.seen) Release(badge);
        }
    }

    private Badge FindBadge(Customer customer)
    {
        foreach (Badge badge in badges)
        {
            // เทียบตัววัตถุตรงๆ: ป้ายว่าง (owner = null) ไม่ตรงกับใคร
            if (ReferenceEquals(badge.owner, customer)) return badge;
        }
        return null;
    }

    private Badge TakeBadge(Customer customer)
    {
        // ลูกค้าคนเดิมกลับมาระหว่างป้ายกำลังจาง = ป้ายเดิมสว่างขึ้นต่อ ไม่เริ่มใหม่
        foreach (Badge candidate in badges)
        {
            if (candidate.fading && ReferenceEquals(candidate.lastOwner, customer))
            {
                candidate.fading = false;
                candidate.owner = customer;
                candidate.lastOwner = null;
                return candidate;
            }
        }

        Badge badge = null;
        foreach (Badge candidate in badges)
        {
            if (ReferenceEquals(candidate.owner, null) && !candidate.fading)
            {
                badge = candidate;
                break;
            }
        }

        if (badge == null)
        {
            badge = CreateBadge();
            badges.Add(badge);
        }

        badge.owner = customer;
        badge.justShown = true;
        badge.contentReady = false;
        badge.group.alpha = 0f;
        badge.root.gameObject.SetActive(true);
        return badge;
    }

    // เลิกตามลูกค้าคนนี้ แล้วเริ่มจางหาย [22 ธ.ค. ผู้ใช้: หายแบบค่อยๆ จางเหมือนตอนขึ้น]
    private static void Release(Badge badge)
    {
        if (ReferenceEquals(badge.owner, null)) return;
        badge.lastOwner = badge.owner;
        badge.owner = null;
        badge.fading = true;
    }

    private void UpdateFading()
    {
        foreach (Badge badge in badges)
        {
            if (!badge.fading) continue;
            if (badge.root == null || fadeDuration <= 0f)
            {
                FinishFade(badge);
                continue;
            }

            badge.group.alpha = Mathf.MoveTowards(badge.group.alpha, 0f, Time.unscaledDeltaTime / fadeDuration);
            if (badge.group.alpha <= 0f) FinishFade(badge);
        }
    }

    private static void FinishFade(Badge badge)
    {
        badge.fading = false;
        badge.lastOwner = null;
        if (badge.root != null) badge.root.gameObject.SetActive(false);
    }

    private void HideAll()
    {
        foreach (Badge badge in badges) Release(badge);
    }

    // ---------- เนื้อหาในป้าย ----------

    // เปลี่ยนไอคอน/ชื่อ เฉพาะตอนที่สิ่งที่สั่งเปลี่ยน
    private void UpdateContent(Badge badge)
    {
        Customer customer = badge.owner;
        bool asking = customer.State == CustomerState.Asking;
        RecipeData recipe = asking ? null : customer.Order;

        if (badge.contentReady && badge.shownAsking == asking && badge.shownRecipe == recipe) return;
        badge.contentReady = true;
        badge.shownAsking = asking;
        badge.shownRecipe = recipe;

        // ไอคอนของสูตร > ไอคอนของจาน > ตัวอักษรแรก
        Sprite sprite = null;
        string dishName = "";
        if (recipe != null)
        {
            dishName = recipe.recipeName ?? "";
            sprite = recipe.icon;
            if (sprite == null && recipe.dishItem != null) sprite = recipe.dishItem.icon;
        }

        badge.icon.sprite = sprite;
        badge.icon.enabled = sprite != null;

        if (asking) badge.letter.text = "?";
        else if (sprite == null && dishName.Length > 0) badge.letter.text = dishName.Substring(0, 1);
        else badge.letter.text = "";
        badge.letter.color = asking ? CozyTheme.MoneyText : CozyTheme.Text;

        badge.star.SetActive(!asking && customer.OrderKind == CustomerOrderKind.Popular);

        // ป้ายชื่อจาน: เฉพาะจานที่ยังไม่มีภาพ
        badge.hasLabel = !asking && sprite == null && dishName.Length > 0;
        badge.label.gameObject.SetActive(badge.hasLabel);
        badge.labelSize = Vector2.zero;
        if (badge.hasLabel)
        {
            badge.labelText.text = dishName;
            Vector2 oneLine = badge.labelText.GetPreferredValues(dishName, 10000f, 10000f);
            float textWidth = Mathf.Min(Mathf.Ceil(oneLine.x) + 2f, LabelMaxTextWidth);
            Vector2 wrapped = badge.labelText.GetPreferredValues(dishName, textWidth, 10000f);
            badge.labelSize = new Vector2(textWidth + 20f, Mathf.Ceil(wrapped.y) + 6f);
            badge.label.sizeDelta = badge.labelSize;
        }
    }

    // ---------- จัดตำแหน่ง ----------

    // กรอบของ HUD ที่ป้ายต้องหลบ (หน่วย Canvas กลางจอ = 0,0)
    private void CollectHudRects()
    {
        hudRects.Clear();
        AddHudRect(timerRect);
        AddHudRect(statsRect);
        AddHudRect(moneyRect);
    }

    private void AddHudRect(RectTransform rect)
    {
        if (rect == null || !rect.gameObject.activeInHierarchy) return;
        rect.GetWorldCorners(corners);
        Vector2 min = canvasRect.InverseTransformPoint(corners[0]);
        Vector2 max = canvasRect.InverseTransformPoint(corners[2]);
        hudRects.Add(Rect.MinMaxRect(min.x - HudGap, min.y - HudGap, max.x + HudGap, max.y + HudGap));
    }

    // จุดนี้อยู่ลึกเข้าไปใต้ HUD เท่าไร (ติดลบ = ไม่ถูกบัง)
    private float HudDepth(Vector2 point)
    {
        float deepest = -1f;
        foreach (Rect rect in hudRects)
        {
            float x = Mathf.Min(point.x - rect.xMin, rect.xMax - point.x);
            float y = Mathf.Min(point.y - rect.yMin, rect.yMax - point.y);
            deepest = Mathf.Max(deepest, Mathf.Min(x, y));
        }
        return deepest;
    }

    private void PlaceEdge(Edge edge)
    {
        edgeGroup.Clear();
        bool anyTop = false;
        bool anyBottom = false;
        float halfWidth = Radius;
        float labelHeight = 0f;
        foreach (Badge badge in badges)
        {
            if (ReferenceEquals(badge.owner, null)) continue;
            if (badge.edge == Edge.Top) anyTop = true;
            if (badge.edge == Edge.Bottom) anyBottom = true;
            if (badge.edge != edge) continue;

            edgeGroup.Add(badge);
            if (badge.hasLabel)
            {
                halfWidth = Mathf.Max(halfWidth, badge.labelSize.x * 0.5f);
                labelHeight = Mathf.Max(labelHeight, badge.labelSize.y + LabelGap);
            }
        }
        if (edgeGroup.Count == 0) return;

        Vector2 half = canvasRect.rect.size * 0.5f;
        float inset = screenMargin + ArrowReach;
        bool horizontal = edge == Edge.Top || edge == Edge.Bottom;

        if (horizontal)
        {
            edgeGroup.Sort(CompareByX);
            float limit = half.x - screenMargin - halfWidth;
            float bodyHalf = BodyHalfTiles * canvasRect.rect.height / (cam.orthographicSize * 2f);
            wanted.Clear();
            foreach (Badge badge in edgeGroup) wanted.Add(badge.target.x);
            Spread(wanted, -limit, limit, halfWidth * 2f + badgeSpacing, blockSum, blockCount);

            for (int i = 0; i < edgeGroup.Count; i++)
            {
                float y = edge == Edge.Top ? half.y - inset : -half.y + inset;
                // ขอบบน: ช่วงที่ตรงกับ HUD เลื่อนลงมาอยู่ใต้ HUD
                if (edge == Edge.Top) y = Mathf.Min(y, LowestHudBottom(wanted[i] - halfWidth, wanted[i] + halfWidth, half.y) - ArrowReach);
                // ตัวยังอยู่ในจอ: วางใต้ตัวลูกค้า ไม่ทับตัว
                if (edgeGroup[i].bodyOnScreen) y = Mathf.Min(y, edgeGroup[i].target.y - bodyHalf - ArrowReach);
                edgeGroup[i].position = new Vector2(wanted[i], y);
            }
            return;
        }

        // ขอบซ้าย/ขวา: เรียงตามแนวตั้ง เว้นที่ให้ HUD ด้านบน และแถวป้ายของขอบบน/ล่าง
        edgeGroup.Sort(CompareByY);
        float columnInset = Mathf.Max(inset, screenMargin + halfWidth);
        float x = edge == Edge.Right ? half.x - columnInset : -half.x + columnInset;
        float rowStep = badgeSize + labelHeight + badgeSpacing;
        float top = Mathf.Min(half.y - inset, LowestHudBottom(x - halfWidth, x + halfWidth, half.y) - Radius);
        float bottom = -half.y + inset + labelHeight;
        if (anyTop) top -= rowStep;
        if (anyBottom) bottom += rowStep;
        if (top < bottom) top = bottom;

        wanted.Clear();
        foreach (Badge badge in edgeGroup) wanted.Add(badge.target.y);
        Spread(wanted, bottom, top, rowStep, blockSum, blockCount);
        for (int i = 0; i < edgeGroup.Count; i++)
        {
            edgeGroup[i].position = new Vector2(x, wanted[i]);
        }
    }

    // ขอบล่างสุดของ HUD ครึ่งบนของจอที่ตรงกับช่วงแนวนอนนี้ (ไม่มี = ขอบบนของจอ)
    private float LowestHudBottom(float left, float right, float screenTop)
    {
        float lowest = screenTop;
        foreach (Rect rect in hudRects)
        {
            if (rect.center.y <= 0f) continue;
            if (rect.xMax <= left || rect.xMin >= right) continue;
            lowest = Mathf.Min(lowest, rect.yMin);
        }
        return lowest;
    }

    private static int CompareByX(Badge a, Badge b)
    {
        int result = a.target.x.CompareTo(b.target.x);
        return result != 0 ? result : a.owner.GetInstanceID().CompareTo(b.owner.GetInstanceID());
    }

    private static int CompareByY(Badge a, Badge b)
    {
        int result = a.target.y.CompareTo(b.target.y);
        return result != 0 ? result : a.owner.GetInstanceID().CompareTo(b.owner.GetInstanceID());
    }

    // ขยับค่าที่เรียงแล้วให้ห่างกันอย่างน้อย spacing โดยเลื่อนจากที่เดิมน้อยที่สุด และอยู่ในช่วง min–max
    // (ป้ายที่ชนกันรวมเป็นกลุ่มแล้ววางรอบค่าเฉลี่ย) / ป้ายเยอะเกินช่วง = บีบระยะให้พอดี
    private static void Spread(List<float> values, float min, float max, float spacing, List<float> sums, List<int> counts)
    {
        int n = values.Count;
        if (n == 0) return;
        if (max < min) max = min;
        if (n > 1) spacing = Mathf.Min(spacing, (max - min) / (n - 1));

        sums.Clear();
        counts.Clear();
        for (int i = 0; i < n; i++)
        {
            sums.Add(values[i] - i * spacing);
            counts.Add(1);
            while (sums.Count > 1)
            {
                int last = sums.Count - 1;
                if (sums[last - 1] / counts[last - 1] <= sums[last] / counts[last]) break;
                sums[last - 1] += sums[last];
                counts[last - 1] += counts[last];
                sums.RemoveAt(last);
                counts.RemoveAt(last);
            }
        }

        float highest = max - (n - 1) * spacing;
        int index = 0;
        for (int block = 0; block < sums.Count; block++)
        {
            float start = Mathf.Clamp(sums[block] / counts[block], min, Mathf.Max(min, highest));
            for (int k = 0; k < counts[block]; k++)
            {
                values[index] = start + index * spacing;
                index++;
            }
        }
    }

    // ---------- วาดทุกเฟรม ----------

    private void Draw(Badge badge)
    {
        float dt = Time.unscaledDeltaTime;

        // ตำแหน่ง
        Vector2 position = badge.position;
        if (!badge.justShown && followSpeed > 0f)
        {
            position = Vector2.Lerp(badge.root.anchoredPosition, badge.position, 1f - Mathf.Exp(-followSpeed * dt));
        }
        badge.justShown = false;
        badge.root.anchoredPosition = position;
        badge.group.alpha = fadeDuration > 0f ? Mathf.MoveTowards(badge.group.alpha, 1f, dt / fadeDuration) : 1f;

        // เวลาที่เหลือ
        float ratio = badge.owner.PatienceRatio;
        bool urgent = ratio < urgentBelow;
        Color ringColor = urgent ? urgentColor : (ratio < warningBelow ? warningColor : calmColor);
        badge.ringFill.fillAmount = ratio;
        badge.ringFill.color = ringColor;
        badge.inner.color = badge.shownAsking ? AskingPaper : (urgent ? UrgentPaper : CozyTheme.Paper);

        // เต้นตอนใกล้หมดเวลา
        float pulse = 1f;
        if (urgent && pulseAmount > 0f)
        {
            pulse += pulseAmount * Mathf.Abs(Mathf.Sin(Time.unscaledTime * pulseSpeed * Mathf.PI));
        }
        float scale = Scale;
        badge.ring.localScale = new Vector3(scale * pulse, scale * pulse, 1f);

        // ลูกศรอยู่รอบวงกลม หันไปหาลูกค้า
        Vector2 direction = badge.target - position;
        direction = direction.sqrMagnitude > 0.01f ? direction.normalized : Vector2.up;
        float distance = Radius * pulse + (ArrowGap + ArrowHeight * 0.5f) * scale;
        badge.arrow.anchoredPosition = direction * distance;
        badge.arrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f);
        badge.arrow.localScale = new Vector3(scale, scale, 1f);
        badge.arrowFill.color = urgent ? urgentColor : CozyTheme.Ribbon;

        // ป้ายชื่ออยู่ฝั่งในจอ (ตรงข้ามลูกศร)
        if (badge.hasLabel)
        {
            float offset = Radius + LabelGap + badge.labelSize.y * 0.5f;
            badge.label.anchoredPosition = new Vector2(0f, badge.edge == Edge.Bottom ? offset : -offset);
        }
    }

    // ---------- สร้างชิ้นส่วน ----------

    // หา Canvas ของ HUD (ตัวเดียวกับเวลานับถอยหลัง) แล้วสร้างที่วางป้ายเป็นลูกตัวแรก = อยู่หลังหน้าต่างทุกบาน
    private bool EnsureContainer()
    {
        if (container != null) return true;

        badges.Clear();
        ServiceTimerUI timer = FindFirstObjectByType<ServiceTimerUI>(FindObjectsInactive.Include);
        Canvas canvas = timer != null ? timer.GetComponentInParent<Canvas>(true) : null;
        if (canvas == null)
        {
            if (!warnedNoCanvas)
            {
                warnedNoCanvas = true;
                Debug.LogWarning("CustomerArrowUI: No Canvas with ServiceTimerUI found. Off-screen customer arrows are disabled.");
            }
            return false;
        }
        canvas = canvas.rootCanvas;
        canvasRect = (RectTransform)canvas.transform;

        // HUD ที่ป้ายต้องหลบ
        Image timerImage = timer.GetComponentInChildren<Image>(true);
        timerRect = timerImage != null ? timerImage.rectTransform : null;
        StatsUI stats = FindFirstObjectByType<StatsUI>(FindObjectsInactive.Include);
        statsRect = stats != null ? stats.transform as RectTransform : null;
        MoneyUI money = FindFirstObjectByType<MoneyUI>(FindObjectsInactive.Include);
        moneyRect = money != null ? money.transform as RectTransform : null;

        container = CozyUIFactory.MakeRect(canvasRect, "CustomerArrows");
        CozyUIFactory.Stretch(container, 0f, 0f, 0f, 0f);
        container.SetAsFirstSibling();
        CanvasGroup group = container.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;
        Debug.Log("CustomerArrowUI: Off-screen customer arrows ready.");
        return true;
    }

    private Badge CreateBadge()
    {
        Badge badge = new Badge();
        badge.root = MakeCentered(container, "CustomerArrow", Vector2.zero);
        badge.group = badge.root.gameObject.AddComponent<CanvasGroup>();

        // ลูกศร (สร้างก่อน = อยู่หลังวงกลม)
        badge.arrow = MakeCentered(badge.root, "Arrow", new Vector2(ArrowWidth, ArrowHeight));
        MakeShape(badge.arrow, "Outline", TriangleSprite, CozyTheme.Outline, new Vector2(ArrowWidth, ArrowHeight), Vector2.zero);
        badge.arrowFill = MakeShape(badge.arrow, "Fill", TriangleSprite, CozyTheme.Ribbon, new Vector2(ArrowWidth - 12f, ArrowHeight - 8f), new Vector2(0f, -1f));

        // วงกลมซ้อนกันจากนอกเข้าใน: ขอบ > พื้นวงแหวน > เวลาที่เหลือ > ขอบใน > กระดาษ
        badge.ring = MakeCentered(badge.root, "Ring", new Vector2(DesignSize, DesignSize));
        MakeShape(badge.ring, "Outline", CircleSprite, CozyTheme.Outline, new Vector2(88f, 88f), Vector2.zero);
        MakeShape(badge.ring, "RingBack", CircleSprite, RingBack, new Vector2(82f, 82f), Vector2.zero);
        badge.ringFill = MakeShape(badge.ring, "RingFill", CircleSprite, calmColor, new Vector2(82f, 82f), Vector2.zero);
        badge.ringFill.type = Image.Type.Filled;
        badge.ringFill.fillMethod = Image.FillMethod.Radial360;
        badge.ringFill.fillOrigin = (int)Image.Origin360.Top;
        badge.ringFill.fillClockwise = true;
        MakeShape(badge.ring, "InnerOutline", CircleSprite, CozyTheme.Outline, new Vector2(66f, 66f), Vector2.zero);
        badge.inner = MakeShape(badge.ring, "Paper", CircleSprite, CozyTheme.Paper, new Vector2(62f, 62f), Vector2.zero);

        badge.icon = MakeShape(badge.ring, "Icon", null, Color.white, new Vector2(44f, 44f), Vector2.zero);
        badge.icon.preserveAspect = true;
        badge.icon.enabled = false;

        badge.letter = CozyUIFactory.MakeText(badge.ring, "Letter", 38f, CozyTheme.Text, TextAlignmentOptions.Center, false);
        CozyUIFactory.Stretch(badge.letter.rectTransform, 0f, 0f, 0f, 0f);

        RectTransform star = MakeCentered(badge.ring, "PopularStar", new Vector2(34f, 34f));
        star.anchoredPosition = new Vector2(34f, 34f);
        MakeShape(star, "Outline", StarSprite, CozyTheme.Outline, new Vector2(34f, 34f), Vector2.zero);
        MakeShape(star, "Fill", StarSprite, StarGold, new Vector2(22f, 22f), Vector2.zero);
        badge.star = star.gameObject;

        // ป้ายชื่อจาน
        Image label = CozyUIFactory.MakeImage(badge.root, "DishName", CozyTheme.SlotSprite, Color.white, false);
        badge.label = label.rectTransform;
        Center(badge.label, Vector2.zero);
        badge.labelText = CozyUIFactory.MakeText(badge.label, "Text", 17f, CozyTheme.Text, TextAlignmentOptions.Center, true);
        CozyUIFactory.Stretch(badge.labelText.rectTransform, 8f, 8f, 2f, 2f);
        return badge;
    }

    private static RectTransform MakeCentered(Transform parent, string objectName, Vector2 size)
    {
        RectTransform rect = CozyUIFactory.MakeRect(parent, objectName);
        Center(rect, size);
        return rect;
    }

    private static void Center(RectTransform rect, Vector2 size)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = Vector2.zero;
    }

    private static Image MakeShape(Transform parent, string objectName, Sprite sprite, Color color, Vector2 size, Vector2 position)
    {
        RectTransform rect = MakeCentered(parent, objectName, size);
        rect.anchoredPosition = position;
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    // ---------- ภาพสีขาววาดด้วยโค้ด (ย้อมสีด้วย Image.color / เปลี่ยนเป็นภาพจริงได้ในเฟส 4) ----------

    private static Sprite CircleSprite
    {
        get
        {
            if (circleSprite == null)
            {
                Vector2[] points = new Vector2[64];
                for (int i = 0; i < points.Length; i++)
                {
                    float angle = i * Mathf.PI * 2f / points.Length;
                    points[i] = new Vector2(0.5f + 0.496f * Mathf.Cos(angle), 0.5f + 0.496f * Mathf.Sin(angle));
                }
                circleSprite = MakePolygonSprite("ArrowCircle", points, 128);
            }
            return circleSprite;
        }
    }

    public static Sprite TriangleSprite // [22 ธ.ค.] WorldTextPaper ใช้ร่วมด้วย
    {
        get
        {
            if (triangleSprite == null)
            {
                triangleSprite = MakePolygonSprite("ArrowTriangle",
                    new[] { new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.02f), new Vector2(0.5f, 0.98f) }, 64);
            }
            return triangleSprite;
        }
    }

    public static Sprite StarSprite // [22 ธ.ค.] WorldTextPaper ใช้ร่วมด้วย
    {
        get
        {
            if (starSprite == null)
            {
                Vector2[] points = new Vector2[10];
                for (int i = 0; i < points.Length; i++)
                {
                    float radius = i % 2 == 0 ? 0.49f : 0.23f;
                    float angle = Mathf.PI * 0.5f + i * Mathf.PI / 5f;
                    points[i] = new Vector2(0.5f + radius * Mathf.Cos(angle), 0.48f + radius * Mathf.Sin(angle));
                }
                starSprite = MakePolygonSprite("ArrowStar", points, 64);
            }
            return starSprite;
        }
    }

    // วาดรูปหลายเหลี่ยม (จุด 0–1) ขอบเนียนด้วยการสุ่มจุดย่อย 4 x 4 ต่อพิกเซล
    private static Sprite MakePolygonSprite(string spriteName, Vector2[] points, int size)
    {
        const int Samples = 4;
        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int hits = 0;
                for (int s = 0; s < Samples * Samples; s++)
                {
                    float px = (x + (s % Samples + 0.5f) / Samples) / size;
                    float py = (y + (s / Samples + 0.5f) / Samples) / size;
                    if (IsInside(points, px, py)) hits++;
                }
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255 * hits / (Samples * Samples)));
            }
        }

        // มี mipmap: ป้ายยังเนียนตอนเล่นจอเล็ก
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
        texture.name = spriteName;
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.hideFlags = HideFlags.DontSave;
        texture.SetPixels32(pixels);
        texture.Apply(true);

        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        sprite.name = spriteName;
        sprite.hideFlags = HideFlags.DontSave;
        return sprite;
    }

    private static bool IsInside(Vector2[] points, float x, float y)
    {
        bool inside = false;
        for (int i = 0, j = points.Length - 1; i < points.Length; j = i++)
        {
            if ((points[i].y > y) != (points[j].y > y) &&
                x < (points[j].x - points[i].x) * (y - points[i].y) / (points[j].y - points[i].y) + points[i].x)
            {
                inside = !inside;
            }
        }
        return inside;
    }
}
