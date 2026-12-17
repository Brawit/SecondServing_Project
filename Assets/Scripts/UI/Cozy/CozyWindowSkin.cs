using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// [16 ธ.ค. ผู้ใช้ งาน cozy 2+3] เปลี่ยนหน้าต่างทุกบานของเกมให้เป็นธีม cozy แบบเดียวกับการแจ้งเตือน
// (กระเป๋า ร้านค้า ขายของ กล่องส่ง เลือกเมนู เลือกอาหารเพื่อทำ ทำอาหาร จดหมาย ช่างก่อสร้าง กล่องยืนยัน กล่องรายละเอียด ฯลฯ)
// วิธีทำงาน (รอบแรก ขัดเกลาทีหลัง):
// - ไม่แก้ฉาก/Prefab: ตอนเล่น ค้นหาภาพ/ตัวหนังสือของ UI ที่เปิดอยู่ทุกครึ่งวินาที แล้วเปลี่ยนสีตามกฎ
//   พื้นเข้มบานนอกสุด → กระดาษครีมกรอบไม้ / พื้นเข้มข้างใน → ช่องกระดาษเข้ม มุมโค้ง / ปุ่มสีสด → สีอุ่นมุมโค้ง
//   ตัวหนังสือสีขาว → น้ำตาล / สีเทา → น้ำตาลอ่อน / สีสด (ทอง เขียว แดง ฟ้า) → โทนเข้มที่อ่านบนกระดาษได้ / ตัวหนังสือบนปุ่มสีสด → ครีม
//   สีในข้อความ (<color=#...>) ก็เปลี่ยนตามกฎเดียวกัน
// - สคริปต์หน้าต่างเปลี่ยนสีเองทีหลัง (เช่น แถวที่เลือก) = เปลี่ยนตามกฎให้อีกครั้งในเฟรมเดียวกัน (LateUpdate)
// - ไม่แตะ: ภาพที่มีรูปจริง (ไอคอน ภาพอาหาร) / HUD ที่แต่งแล้ว / หน้าสรุปวัน / แถบเสิร์ฟ (รอแบบร่าง) / จอดำตอนเปลี่ยนฉาก / UI บนโลกเกม
// - มินิเกมทำอาหาร: เปลี่ยนแค่พื้นหลังกับตัวหนังสือ ไม่แตะแถบสี/โซนสีของเกม
// - ปิดคอมโพเนนต์นี้ (วัตถุ "CozyUI") ก่อนเปิดหน้าต่าง = ไม่เปลี่ยน
public class CozyWindowSkin : MonoBehaviour
{
    [Tooltip("ค้นหา UI ใหม่ทุกกี่วินาที")]
    [Min(0.1f)] [SerializeField] private float rescanInterval = 0.5f;

    [Tooltip("ภาพที่บาง/เล็กกว่านี้ (พิกเซล) ไม่ใส่มุมโค้ง (เช่น เส้นคั่น)")]
    [Min(0f)] [SerializeField] private float minRoundedSize = 14f;

    private enum Role { Ignore, Panel, Inset, Dim, Plain, Text, HoverFrame }

    private class Entry
    {
        public Graphic graphic;
        public Role role;
        public bool minigame;
        public bool onButton;
        public Color applied;
        public string appliedText;
    }

    private readonly Dictionary<Graphic, Entry> entries = new Dictionary<Graphic, Entry>();
    private readonly List<Entry> active = new List<Entry>();
    private readonly HashSet<Transform> excludedRoots = new HashSet<Transform>();
    private readonly HashSet<Transform> minigameRoots = new HashSet<Transform>();
    private readonly List<Graphic> fresh = new List<Graphic>();
    private float rescanTimer;
    private Sprite roundSprite;

    private static readonly Regex ColorTag = new Regex(@"<color=#([0-9A-Fa-f]{6,8})>");
    private static readonly string[] ExcludedNames = { "NotificationToasts", "NotificationBanner", "CozyBackground", "ServeBar" };

    // [16 ธ.ค. ผู้ใช้] เลิกใช้แล้ว (เดาสีผิด + กะพริบตอนเปิด) → ใช้เมนู Tools > Second Serving > Cozy Theme แทน / ไม่สร้างตัวเองอีก
    private static void AutoCreate()
    {
        GameObject host = CozyUIHost.Get();
        if (host.GetComponent<CozyWindowSkin>() == null)
        {
            host.AddComponent<CozyWindowSkin>();
        }
    }

    private void Start()
    {
        // ภาพมุมโค้งสีขาว (ย้อมด้วย Image.color) ขอบบางๆ เข้มขึ้นนิด ให้ช่องดูมีกรอบ
        roundSprite = CozyTheme.MakeRounded(32, 9f, 0f, 1.5f, Color.white, new Color(0.86f, 0.8f, 0.72f, 1f), Color.white);
        Rescan();
    }

    private void LateUpdate()
    {
        rescanTimer -= Time.unscaledDeltaTime;
        if (rescanTimer <= 0f)
        {
            Rescan();
        }

        // สคริปต์หน้าต่างเปลี่ยนสี/ข้อความเองระหว่างเฟรม = ทำตามกฎอีกครั้ง
        for (int i = active.Count - 1; i >= 0; i--)
        {
            Entry e = active[i];
            if (e.graphic == null)
            {
                active.RemoveAt(i);
                continue;
            }
            if (!e.graphic.isActiveAndEnabled) continue;
            Refresh(e);
        }
    }

    // ---------- ค้นหา UI ----------

    private void Rescan()
    {
        rescanTimer = rescanInterval;
        CollectRoots();

        fresh.Clear();
        foreach (Graphic g in FindObjectsByType<Graphic>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (!entries.ContainsKey(g)) fresh.Add(g);
        }
        if (fresh.Count == 0)
        {
            CleanDead();
            return;
        }

        // พ่อก่อนลูก (รู้ว่าบานไหนเป็นบานนอกสุด)
        fresh.Sort((a, b) => Depth(a.transform).CompareTo(Depth(b.transform)));
        foreach (Graphic g in fresh)
        {
            Entry e = Classify(g);
            entries[g] = e;
            if (e.role != Role.Ignore)
            {
                active.Add(e);
                Refresh(e);
            }
        }
        CleanDead();
    }

    private void CleanDead()
    {
        List<Graphic> dead = null;
        foreach (KeyValuePair<Graphic, Entry> pair in entries)
        {
            if (pair.Key == null) (dead ??= new List<Graphic>()).Add(pair.Key);
        }
        if (dead == null) return;
        foreach (Graphic g in dead) entries.Remove(g);
    }

    private void CollectRoots()
    {
        excludedRoots.Clear();
        minigameRoots.Clear();
        AddRoots<ClockUI>(excludedRoots);
        AddRoots<MoneyUI>(excludedRoots);
        AddRoots<StatsUI>(excludedRoots);
        AddRoots<HotbarUI>(excludedRoots);
        AddRoots<ServiceTimerUI>(excludedRoots);
        AddRoots<CozySummaryWindow>(excludedRoots);
        AddRoots<DaySummaryUI>(excludedRoots);
        AddRoots<ScreenFader>(excludedRoots);
        AddRoots<DragIconUI>(excludedRoots);
        AddRoots<ServeBarUI>(excludedRoots);
        AddRoots<CookingMinigameView>(minigameRoots);
    }

    private static void AddRoots<T>(HashSet<Transform> set) where T : Component
    {
        foreach (T c in FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            set.Add(c.transform);
        }
    }

    private Entry Classify(Graphic g)
    {
        Entry e = new Entry { graphic = g, role = Role.Ignore };

        Canvas canvas = g.canvas;
        if (canvas == null || canvas.rootCanvas.renderMode == RenderMode.WorldSpace) return e;

        for (Transform t = g.transform; t != null; t = t.parent)
        {
            if (excludedRoots.Contains(t)) return e;
            if (minigameRoots.Contains(t)) e.minigame = true;
            foreach (string n in ExcludedNames)
            {
                if (t.name == n) return e;
            }
        }

        if (g is TMP_Text)
        {
            e.role = Role.Text;
            e.onButton = IsOnColoredButton(g.transform);
            return e;
        }

        if (!(g is Image image)) return e; // RawImage ฯลฯ = ภาพจริง ไม่แตะ

        // กรอบตอนเมาส์ชี้ (HoverHighlight) เดิมสีครีม มองไม่เห็นบนกระดาษ → น้ำตาลไม้
        if (g.transform.parent != null && g.transform.parent.name == HoverHighlight.FrameObjectName)
        {
            e.role = Role.HoverFrame;
            return e;
        }
        if (image.sprite != null && !IsPlainSprite(image.sprite)) return e;
        if (image.type == Image.Type.Filled) return e; // หลอด/วงกลมนับเวลา

        Color c = image.color;
        if (c.a < 0.02f)
        {
            // ตอนนี้โปร่งใส (เช่น ไฮไลต์ที่ยังไม่ได้เลือก) = จำไว้ เปลี่ยนสีตอนสคริปต์ทำให้มันโผล่
            if (!e.minigame) e.role = Role.Plain;
            return e;
        }

        if (IsDark(c))
        {
            if (IsFullScreen(image.rectTransform) && c.a < 0.9f) e.role = Role.Dim;
            else e.role = HasDarkAncestor(g.transform) ? Role.Inset : Role.Panel;
        }
        else
        {
            if (e.minigame) return e; // มินิเกม: สีสด = ส่วนของเกม ไม่แตะ
            e.role = Role.Plain;
        }
        return e;
    }

    // ---------- ใส่สี ----------

    private void Refresh(Entry e)
    {
        if (e.role == Role.Text)
        {
            TMP_Text text = (TMP_Text)e.graphic;
            if (text.color != e.applied)
            {
                e.applied = MapText(text.color, e.onButton);
                text.color = e.applied;
            }
            string current = text.text;
            if (current != e.appliedText && current != null && current.Contains("<color=#"))
            {
                bool onButton = e.onButton;
                e.appliedText = ColorTag.Replace(current, m => "<color=#" + MapTagColor(m.Groups[1].Value, onButton) + ">");
                if (e.appliedText != current) text.text = e.appliedText;
            }
            else if (current != e.appliedText)
            {
                e.appliedText = current;
            }
            return;
        }

        Image image = (Image)e.graphic;
        if (image.color == e.applied && (e.role != Role.Panel || image.sprite == CozyTheme.PanelSprite)) return;

        Color c = image.color;
        switch (e.role)
        {
            case Role.Panel:
                if (IsDark(c))
                {
                    CozyTheme.ApplySliced(image, CozyTheme.PanelSprite, Color.white);
                }
                else
                {
                    image.color = MapImage(c);
                }
                break;

            case Role.HoverFrame:
                image.color = WithAlpha(CozyTheme.Wood, Mathf.Max(c.a, 0.85f));
                break;

            case Role.Dim:
                image.color = new Color(CozyTheme.Outline.r, CozyTheme.Outline.g, CozyTheme.Outline.b, Mathf.Min(c.a, 0.5f));
                break;

            case Role.Inset:
            case Role.Plain:
                if (c.a < 0.02f) break;
                Color mapped = MapImage(c);
                if (e.minigame && !IsDark(c)) return;
                Round(image);
                image.color = mapped;
                break;
        }
        e.applied = image.color;
    }

    private void Round(Image image)
    {
        if (image.sprite != null && image.sprite != roundSprite && !IsPlainSprite(image.sprite)) return;
        Rect r = image.rectTransform.rect;
        if (r.width < minRoundedSize || r.height < minRoundedSize) return;
        if (image.sprite == roundSprite) return;
        image.sprite = roundSprite;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 1f;
    }

    // ---------- กฎสี ----------

    private static Color MapImage(Color c)
    {
        Color.RGBToHSV(c, out float h, out float s, out float v);
        float a = c.a;

        if (IsDark(c))
        {
            // ช่อง/แถวพื้นเข้ม → กระดาษเข้ม (โปร่งมาก = เส้นแทนบางๆ)
            return a > 0.45f ? WithAlpha(CozyTheme.PaperDark, 1f) : WithAlpha(CozyTheme.Separator, Mathf.Clamp01(a * 1.6f));
        }

        if (s > 0.3f && v > 0.25f)
        {
            return WithAlpha(WarmAccent(h * 360f, false), a);
        }

        // สีอ่อน/ขาว: โปร่ง = แสงไฮไลต์ตอนชี้/เลือก / ทึบ = เส้นคั่น สีแทน
        if (v > 0.6f)
        {
            return a < 0.6f ? WithAlpha(CozyTheme.Highlight, Mathf.Clamp01(a * 1.2f + 0.15f)) : CozyTheme.BarBack;
        }

        // เทากลาง
        return WithAlpha(CozyTheme.Separator, a);
    }

    private static Color MapText(Color c, bool onButton)
    {
        Color.RGBToHSV(c, out float h, out float s, out float v);
        float a = c.a;

        if (onButton && v > 0.6f && s < 0.3f) return WithAlpha(CozyTheme.RibbonText, a);
        if (v < 0.35f) return c; // ตัวหนังสือเข้มอยู่แล้ว
        if (s > 0.3f) return WithAlpha(WarmAccent(h * 360f, true), a);
        if (v > 0.75f) return WithAlpha(CozyTheme.Text, a);
        return WithAlpha(CozyTheme.MutedText, a);
    }

    private static string MapTagColor(string hex, bool onButton)
    {
        if (!ColorUtility.TryParseHtmlString("#" + hex, out Color c)) return hex;
        Color m = MapText(c, onButton);
        return hex.Length == 8 ? ColorUtility.ToHtmlStringRGBA(m) : ColorUtility.ToHtmlStringRGB(m);
    }

    // สีสด → สีอุ่น (forText = เข้มพอสำหรับตัวหนังสือบนกระดาษ)
    private static Color WarmAccent(float hue, bool forText)
    {
        if (hue < 18f || hue >= 330f) return forText ? CozyTheme.LossText : new Color(0.8f, 0.38f, 0.3f, 1f);           // แดง
        if (hue < 38f) return forText ? new Color(0.7f, 0.38f, 0.13f, 1f) : CozyTheme.Ribbon;                          // ส้ม
        if (hue < 70f) return forText ? CozyTheme.MoneyText : CozyTheme.Highlight;                                     // เหลือง ทอง
        if (hue < 170f) return forText ? CozyTheme.GainText : new Color(0.48f, 0.66f, 0.3f, 1f);                       // เขียว
        if (hue < 260f) return forText ? new Color(0.22f, 0.4f, 0.62f, 1f) : new Color(0.38f, 0.56f, 0.76f, 1f);      // ฟ้า น้ำเงิน
        return forText ? new Color(0.45f, 0.3f, 0.6f, 1f) : new Color(0.6f, 0.46f, 0.72f, 1f);                         // ม่วง ชมพู
    }

    // ---------- ตัวช่วย ----------

    private static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);

    private static bool IsDark(Color c)
    {
        Color.RGBToHSV(c, out _, out float s, out float v);
        return v < 0.32f || (v < 0.45f && s < 0.25f);
    }

    // ภาพพื้นฐานของ Unity (ไม่ใช่ภาพวาดจริง) หรือภาพโค้งของเรา
    private bool IsPlainSprite(Sprite sprite)
    {
        if (sprite == roundSprite || sprite == CozyTheme.PanelSprite) return true;
        string n = sprite.name;
        return n == "UISprite" || n == "Background" || n == "InputFieldBackground" || n == "UIMask" || n == "Knob";
    }

    private static bool IsFullScreen(RectTransform rt)
    {
        return rt.anchorMin == Vector2.zero && rt.anchorMax == Vector2.one && rt.offsetMin.sqrMagnitude < 4f && rt.offsetMax.sqrMagnitude < 4f
               && rt.parent != null && rt.parent.GetComponent<Canvas>() != null;
    }

    // มีพื้นเข้มอยู่ข้างนอกแล้วไหม (ไม่นับฉากหลังมืดเต็มจอ)
    private bool HasDarkAncestor(Transform t)
    {
        for (Transform p = t.parent; p != null; p = p.parent)
        {
            if (!p.TryGetComponent(out Image img) || !img.enabled) continue;
            if (entries.TryGetValue(img, out Entry known))
            {
                if (known.role == Role.Panel || known.role == Role.Inset) return true;
                continue;
            }
            if (img.sprite != null && !IsPlainSprite(img.sprite)) continue;
            if (IsDark(img.color) && img.color.a >= 0.02f && !(IsFullScreen(img.rectTransform) && img.color.a < 0.9f)) return true;
        }
        return false;
    }

    // ตัวหนังสืออยู่บนปุ่มที่มีพื้นสีสดไหม (→ ใช้ตัวหนังสือสีครีม)
    private static bool IsOnColoredButton(Transform t)
    {
        Transform p = t.parent;
        for (int i = 0; i < 2 && p != null; i++, p = p.parent)
        {
            if (p.TryGetComponent(out Selectable selectable) && selectable.targetGraphic is Image img)
            {
                Color.RGBToHSV(img.color, out _, out float s, out float v);
                return s > 0.3f && v > 0.25f;
            }
        }
        return false;
    }

    private static int Depth(Transform t)
    {
        int d = 0;
        for (; t != null; t = t.parent) d++;
        return d;
    }
}
