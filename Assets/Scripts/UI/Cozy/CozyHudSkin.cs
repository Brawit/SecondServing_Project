using System.Collections;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// [16 ธ.ค. ผู้ใช้ งาน cozy 1] เปลี่ยนหน้าตา HUD ที่เห็นตลอดให้เป็นแนว cozy (กระดาษครีม กรอบไม้ ตัวหนังสือน้ำตาล)
// - นาฬิกา / เงิน / หลอดพลัง / Hotbar / เวลานับถอยหลังตอนเปิดร้าน (ข้อความแจ้งเตือน = NotificationUI สร้างแบบ cozy เอง)
// - ทำตอนเริ่มเกม กับของที่มีอยู่ในฉาก (ไม่แก้ฉาก ไม่ต้องกด Build ใดๆ) / หยุด Play = กลับเป็นแบบเดิมในฉาก
// - สีที่สคริปต์ HUD ตั้งเองตอนเล่น (สีช่วงเวลา สีเงินขึ้นลง สีเวลาใกล้หมด) เปลี่ยนเป็นโทนเข้มที่อ่านบนกระดาษได้
// - ปิดคอมโพเนนต์นี้ (วัตถุ "CozyUI" ใน Hierarchy) ก่อนเริ่มเกม = ไม่เปลี่ยน / เปลี่ยนแล้วปิดไม่ย้อนกลับ
public class CozyHudSkin : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreate()
    {
        GameObject host = CozyUIHost.Get();
        if (host.GetComponent<CozyHudSkin>() == null)
        {
            host.AddComponent<CozyHudSkin>();
        }
    }

    private IEnumerator Start()
    {
        // รอ 1 เฟรม ให้ HUD ทุกตัววาดครั้งแรกเสร็จก่อน (บางตัวจำสีเดิมไว้ตอนวาดครั้งแรก)
        yield return null;
        ApplyAll();
    }

    public void ApplyAll()
    {
        SkinClock();
        SkinMoney();
        SkinStats();
        SkinHotbar();
        SkinServiceTimer();
        Debug.Log("CozyHudSkin: HUD skinned (clock, money, stats, hotbar, service timer).");
    }

    // ---------- แต่ละชิ้น ----------

    private void SkinClock()
    {
        ClockUI clock = FindFirstObjectByType<ClockUI>(FindObjectsInactive.Include);
        if (clock == null) return;

        PaperPanel(clock.GetComponent<Image>());
        TextsUnder(clock.transform, CozyTheme.Text);

        // สีช่วงเวลา (เดิมสว่าง สำหรับพื้นดำ)
        SetField(clock, "morningColor", new Color(0.74f, 0.5f, 0.08f, 1f));
        SetField(clock, "afternoonColor", new Color(0.78f, 0.38f, 0.14f, 1f));
        SetField(clock, "eveningColor", new Color(0.36f, 0.36f, 0.68f, 1f));
        SetField(clock, "nightColor", new Color(0.3f, 0.24f, 0.52f, 1f));
    }

    private void SkinMoney()
    {
        MoneyUI money = FindFirstObjectByType<MoneyUI>(FindObjectsInactive.Include);
        if (money == null) return;

        PaperPanel(money.GetComponent<Image>());
        TextsUnder(money.transform, CozyTheme.MoneyText);
        SetField(money, "normalColor", CozyTheme.MoneyText);
        SetField(money, "gainColor", CozyTheme.GainText);
        SetField(money, "lossColor", CozyTheme.LossText);
    }

    private void SkinStats()
    {
        StatsUI stats = FindFirstObjectByType<StatsUI>(FindObjectsInactive.Include);
        if (stats == null) return;

        // ไม่มีพื้นหลังเดิม = เพิ่มแผ่นกระดาษข้างหลัง (ลูกตัวแรก ไม่ถูก Layout จัด)
        AddBackground(stats.transform, CozyTheme.PanelSprite, Color.white, new Vector4(16f, 14f, 16f, 14f));

        foreach (Transform row in stats.transform)
        {
            if (row.name == BackgroundName) continue;

            Transform label = row.Find("Label");
            if (label != null && label.TryGetComponent(out TMP_Text labelText))
            {
                labelText.color = CozyTheme.Text;
            }

            Transform back = row.Find("BarBackground");
            if (back == null) continue;
            if (back.TryGetComponent(out Image backImage))
            {
                CozyTheme.ApplySliced(backImage, CozyTheme.BarBackSprite, Color.white);
            }

            Transform fill = back.Find("Fill");
            if (fill != null && fill.TryGetComponent(out Image fillImage))
            {
                // สีไส้หลอด StatsUI ตั้งเองทุกครั้ง (คงไว้) เปลี่ยนแค่รูปทรง
                Color keep = fillImage.color;
                CozyTheme.ApplySliced(fillImage, CozyTheme.BarFillSprite, keep);
            }

            Transform value = back.Find("ValueText");
            if (value != null && value.TryGetComponent(out TMP_Text valueText))
            {
                valueText.color = CozyTheme.Text;
            }
        }

        // สีไส้หลอดแบบอุ่นขึ้น (เดิมสดเกิน)
        SetStatBarColor(stats, "healthBar", new Color(0.85f, 0.42f, 0.3f, 1f));
        SetStatBarColor(stats, "staminaBar", new Color(0.48f, 0.68f, 0.29f, 1f));
        SetStatBarColor(stats, "manaBar", new Color(0.36f, 0.55f, 0.8f, 1f));
        SetStatBarColor(stats, "feverBar", new Color(0.93f, 0.55f, 0.2f, 1f));
    }

    private void SkinHotbar()
    {
        HotbarUI hotbar = FindFirstObjectByType<HotbarUI>(FindObjectsInactive.Include);
        if (hotbar == null) return;

        // ฐานแผ่นไม้ใต้ช่องทั้งหมด
        AddBackground(hotbar.transform, CozyTheme.WoodSprite, Color.white, new Vector4(10f, 8f, 10f, 8f));

        foreach (HotbarSlotUI slot in hotbar.GetComponentsInChildren<HotbarSlotUI>(true))
        {
            if (slot.TryGetComponent(out Image slotImage))
            {
                CozyTheme.ApplySliced(slotImage, CozyTheme.SlotSprite, Color.white);
            }

            Transform frame = slot.transform.Find("SelectionFrame");
            if (frame != null && frame.TryGetComponent(out Image frameImage))
            {
                CozyTheme.ApplySliced(frameImage, CozyTheme.FrameSprite, CozyTheme.Highlight);
            }

            Transform key = slot.transform.Find("KeyText");
            if (key != null && key.TryGetComponent(out TMP_Text keyText))
            {
                keyText.color = CozyTheme.MutedText;
            }

            Transform count = slot.transform.Find("CountText");
            if (count != null && count.TryGetComponent(out TMP_Text countText))
            {
                countText.color = CozyTheme.Text;
                // HotbarSlotUI จำสีตัวเลขเดิมไว้ใช้ตอนช่องไม่จำคุณภาพ
                SetField(slot, "baseCountColor", CozyTheme.Text);
                SetField(slot, "countColorCached", true);
            }

            // กรอบตอนเมาส์ชี้: เดิมสีครีม มองไม่เห็นบนช่องกระดาษ → น้ำตาลไม้
            HoverHighlight.Ensure(slot.gameObject).SetLook(CozyTheme.Wood, 3f, 0f);
        }

        // ชื่อไอเทมที่เลือก + คำใบ้สลับจาน (ลอยเหนือแถบ บนฉากเกม) = คงสีเดิม (สีอ่อน อ่านบนพื้นหญ้า/พื้นห้องได้)

        hotbar.Refresh();
    }

    private void SkinServiceTimer()
    {
        ServiceTimerUI timer = FindFirstObjectByType<ServiceTimerUI>(FindObjectsInactive.Include);
        if (timer == null) return;

        foreach (Image image in timer.GetComponentsInChildren<Image>(true))
        {
            PaperPanel(image);
        }
        TextsUnder(timer.transform, CozyTheme.Text);
        SetField(timer, "normalColor", CozyTheme.Text);
        SetField(timer, "warningColor", CozyTheme.Warning);
        SetField(timer, "dangerColor", CozyTheme.Danger);
        SetField(timer, "soldOutColor", CozyTheme.GainText);
    }

    // ---------- ตัวช่วย ----------

    private const string BackgroundName = "CozyBackground";

    // พื้นหลังกระดาษ + กรอบไม้ (Image เดิมของหน้าต่าง)
    private static void PaperPanel(Image image)
    {
        CozyTheme.ApplySliced(image, CozyTheme.PanelSprite, Color.white);
    }

    // ตัวหนังสือทุกตัวใต้วัตถุนี้ = สีนี้
    private static void TextsUnder(Transform root, Color color)
    {
        foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
        {
            text.color = color;
        }
    }

    // เพิ่มพื้นหลังเป็นลูกตัวแรก ขยายออกจากขอบตามระยะ (ซ้าย ล่าง ขวา บน) / มีแล้ว = ไม่เพิ่มซ้ำ
    private static void AddBackground(Transform parent, Sprite sprite, Color color, Vector4 padding)
    {
        if (parent.Find(BackgroundName) != null) return;

        GameObject go = new GameObject(BackgroundName, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.SetAsFirstSibling();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(-padding.x, -padding.y);
        rt.offsetMax = new Vector2(padding.z, padding.w);

        Image image = go.AddComponent<Image>();
        image.raycastTarget = false;
        CozyTheme.ApplySliced(image, sprite, color);

        LayoutElement layout = go.AddComponent<LayoutElement>();
        layout.ignoreLayout = true;
    }

    // ตั้งค่าช่องที่ซ่อนอยู่ในสคริปต์อื่น (private SerializeField) ระหว่างเล่น / ไม่เจอ = เตือนครั้งเดียวแล้วข้าม
    private static void SetField(object target, string fieldName, object value)
    {
        if (target == null) return;
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        if (field == null)
        {
            Debug.LogWarning($"CozyHudSkin: Field '{fieldName}' not found on {target.GetType().Name}. Skipped.");
            return;
        }
        field.SetValue(target, value);
    }

    // หลอดพลัง: StatsUI เก็บสีไว้ในช่อง fillColor ของแต่ละหลอด
    private static void SetStatBarColor(StatsUI stats, string barField, Color color)
    {
        FieldInfo field = typeof(StatsUI).GetField(barField, BindingFlags.Instance | BindingFlags.NonPublic);
        if (field == null)
        {
            Debug.LogWarning($"CozyHudSkin: Stat bar '{barField}' not found. Skipped.");
            return;
        }

        object bar = field.GetValue(stats);
        FieldInfo colorField = bar != null ? bar.GetType().GetField("fillColor") : null;
        if (colorField == null) return;
        colorField.SetValue(bar, color);
        // StatBar เป็นคลาส (อ้างอิง) แก้ในที่เดิมได้เลย / ถ้าเป็น struct ต้องใส่กลับ
        if (bar.GetType().IsValueType) field.SetValue(stats, bar);
    }
}
