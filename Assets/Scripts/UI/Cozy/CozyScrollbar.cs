using UnityEngine;
using UnityEngine.UI;

// [20 ธ.ค. ผู้ใช้เลือกแบบ A] แถบเลื่อนแนวตั้งแบบ cozy ใช้ทั้งเกม (แก้หน้าตาที่นี่ที่เดียว)
// - ร่องกระดาษสีแทนขอบน้ำตาลอ่อน + ปุ่มจับไม้ขอบเข้ม มีขีดจับ 3 ขีด / กว้าง 14 px
// - ปุ่มจับยาวตามสัดส่วนที่มองเห็น (ScrollRect ตั้งให้) / ลากได้ คลิกร่องได้ ลูกล้อได้ / ชี้หรือลาก = สว่างขึ้นนิด
// - ซ่อนเองเมื่อรายการสั้นพอดีกรอบ
// - ไม่ทับแถว:
//   * มี Viewport แยก (แบบที่ฉากสร้าง) = แถบอยู่ขวาของ ScrollRect และ Unity ย่อ Viewport ให้เองตอนแถบโผล่ (AutoHideAndExpandViewport)
//   * Viewport คือตัวเอง (แบบที่โค้ดสร้าง) = แถบอยู่ขวาในกรอบ แล้วย่อขวาของเนื้อหาไว้ถาวร
// - ตอนโหลดฉาก: ใส่ให้ทุก ScrollRect แนวตั้งในฉากเอง (รวมที่ซ่อนอยู่) / ที่โค้ดสร้างทีหลังให้เรียก Attach เอง / เรียกซ้ำได้ ไม่สร้างซ้ำ
public static class CozyScrollbar
{
    public const float Width = 14f;
    public const float Gap = 6f;
    public const string ObjectName = "CozyScrollbar";

    // ร่อง: กระดาษสีแทนเข้มกว่าพื้นรายการนิด / ปุ่มจับ: ไม้
    private static readonly Color TrackColor = new Color(0.851f, 0.761f, 0.604f, 1f);
    private static readonly Color HandleColor = new Color(0.545f, 0.369f, 0.235f, 1f);
    private static readonly Color GripColor = new Color(0.788f, 0.655f, 0.486f, 1f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AttachToSceneScrollRects()
    {
        int count = 0;
        foreach (ScrollRect scroll in Object.FindObjectsByType<ScrollRect>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (scroll != null && scroll.vertical && !scroll.horizontal && Attach(scroll) != null)
            {
                count++;
            }
        }
        Debug.Log($"CozyScrollbar: Scrollbars ready on {count} scroll area(s).");
    }

    // ใส่แถบเลื่อนให้ ScrollRect นี้ (มีแถบอยู่แล้ว = คืนตัวเดิม)
    public static Scrollbar Attach(ScrollRect scroll)
    {
        if (scroll == null)
        {
            return null;
        }

        if (scroll.verticalScrollbar != null)
        {
            return scroll.verticalScrollbar;
        }

        RectTransform root = scroll.transform as RectTransform;
        if (root == null)
        {
            return null;
        }

        RectTransform viewport = scroll.viewport != null ? scroll.viewport : root;
        bool separateViewport = viewport != root && viewport.IsChildOf(root);

        RectTransform parent = separateViewport ? root : viewport;
        Transform existing = parent.Find(ObjectName);
        if (existing != null && existing.TryGetComponent(out Scrollbar found))
        {
            scroll.verticalScrollbar = found;
            return found;
        }

        Scrollbar bar = CreateTrack(parent);
        scroll.verticalScrollbar = bar;

        if (separateViewport)
        {
            // Unity ย่อ Viewport เท่าความกว้างแถบ + ระยะห่าง ตอนแถบโผล่ / ขยายคืนตอนซ่อน
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
            scroll.verticalScrollbarSpacing = Gap;
        }
        else
        {
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            ShrinkContentRight(scroll.content, Width + Gap);
        }

        return bar;
    }

    // ร่อง + ปุ่มจับ ยึดขอบขวาของ parent (สูงเต็ม) / ไว้ใช้กับ ScrollRect ที่ตั้งเอง (เช่น หน้าสรุปวัน)
    public static Scrollbar CreateTrack(RectTransform parent)
    {
        GameObject trackGo = new GameObject(ObjectName, typeof(RectTransform));
        trackGo.layer = parent.gameObject.layer;
        RectTransform track = (RectTransform)trackGo.transform;
        track.SetParent(parent, false);
        track.anchorMin = new Vector2(1f, 0f);
        track.anchorMax = new Vector2(1f, 1f);
        track.pivot = new Vector2(1f, 0.5f);
        track.sizeDelta = new Vector2(Width, 0f);
        track.anchoredPosition = Vector2.zero;

        LayoutElement ignore = trackGo.AddComponent<LayoutElement>();
        ignore.ignoreLayout = true;

        Image trackImage = trackGo.AddComponent<Image>();
        CozyTheme.ApplySliced(trackImage, CozyTheme.BarBackSprite, TrackColor);
        trackImage.pixelsPerUnitMultiplier = 2f; // มุมโค้งเล็กลงให้พอดีร่องแคบ
        trackImage.raycastTarget = true;          // คลิกร่อง = กระโดด

        // พื้นที่ให้ปุ่มจับวิ่ง (เว้นขอบ 2 px)
        GameObject areaGo = new GameObject("Sliding Area", typeof(RectTransform));
        areaGo.layer = trackGo.layer;
        RectTransform area = (RectTransform)areaGo.transform;
        area.SetParent(track, false);
        area.anchorMin = Vector2.zero;
        area.anchorMax = Vector2.one;
        area.offsetMin = new Vector2(2f, 2f);
        area.offsetMax = new Vector2(-2f, -2f);

        GameObject handleGo = new GameObject("Handle", typeof(RectTransform));
        handleGo.layer = trackGo.layer;
        RectTransform handle = (RectTransform)handleGo.transform;
        handle.SetParent(area, false);
        handle.anchorMin = Vector2.zero;
        handle.anchorMax = Vector2.one;
        handle.offsetMin = Vector2.zero;
        handle.offsetMax = Vector2.zero;

        Image handleImage = handleGo.AddComponent<Image>();
        CozyTheme.ApplySliced(handleImage, CozyTheme.WoodSprite, HandleColor);
        handleImage.pixelsPerUnitMultiplier = 3f; // มุมโค้ง + ขอบเข้มบางลงให้พอดีปุ่มแคบ
        handleImage.raycastTarget = true;

        // ขีดจับ 3 ขีดกลางปุ่ม
        GameObject gripGo = new GameObject("Grip", typeof(RectTransform));
        gripGo.layer = trackGo.layer;
        RectTransform grip = (RectTransform)gripGo.transform;
        grip.SetParent(handle, false);
        grip.anchorMin = new Vector2(0.5f, 0.5f);
        grip.anchorMax = new Vector2(0.5f, 0.5f);
        grip.pivot = new Vector2(0.5f, 0.5f);
        grip.sizeDelta = new Vector2(6f, 10f);
        for (int i = 0; i < 3; i++)
        {
            GameObject lineGo = new GameObject($"Line{i + 1}", typeof(RectTransform));
            lineGo.layer = trackGo.layer;
            RectTransform line = (RectTransform)lineGo.transform;
            line.SetParent(grip, false);
            line.anchorMin = new Vector2(0f, 1f);
            line.anchorMax = new Vector2(1f, 1f);
            line.pivot = new Vector2(0.5f, 1f);
            line.sizeDelta = new Vector2(0f, 2f);
            line.anchoredPosition = new Vector2(0f, -i * 4f);
            Image lineImage = lineGo.AddComponent<Image>();
            lineImage.color = GripColor;
            lineImage.raycastTarget = false;
        }

        Scrollbar bar = trackGo.AddComponent<Scrollbar>();
        bar.handleRect = handle;
        bar.targetGraphic = handleImage;
        bar.direction = Scrollbar.Direction.BottomToTop;
        bar.navigation = new Navigation { mode = Navigation.Mode.None }; // ไม่ให้ปุ่มลูกศร/WASD ไปขยับแถบเอง

        // ชี้ = สว่างขึ้นนิด / กด = สว่างกว่า (คูณกับสีไม้)
        ColorBlock colors = bar.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.18f, 1.18f, 1.18f, 1f);
        colors.pressedColor = new Color(1.32f, 1.32f, 1.32f, 1f);
        colors.selectedColor = Color.white;
        colors.disabledColor = Color.white;
        colors.colorMultiplier = 1f;
        bar.colors = colors;

        return bar;
    }

    // ย่อขวาของเนื้อหา (ยึดซ้าย ไม่ให้ตำแหน่งขยับเวลาระบบอื่นตั้ง anchoredPosition = 0)
    private static void ShrinkContentRight(RectTransform content, float amount)
    {
        if (content == null)
        {
            return;
        }

        Vector2 offsetMin = content.offsetMin;
        Vector2 offsetMax = content.offsetMax;
        content.pivot = new Vector2(0f, content.pivot.y);
        content.offsetMin = offsetMin;
        content.offsetMax = new Vector2(offsetMax.x - amount, offsetMax.y);
    }
}
