using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// [v2] กล่องข้อความลอยตามเมาส์ ใช้ร่วมกันได้หลายระบบ (ตอนนี้ใช้กับ Hotbar)
// - สร้างตัวเองตอนเรียก Show ครั้งแรก บน Canvas หลักของ UI ที่เรียก (ไม่ต้องวางในฉาก ไม่ต้องรัน Build ใดๆ)
// - owner = ใครเป็นคนเปิด Hide จะปิดเฉพาะกล่องที่ตัวเองเปิด (กันช่องหนึ่งปิดกล่องของอีกช่อง)
// - ไม่ล้นขอบจอ (ดันกลับเข้ามาในกรอบ Canvas)
// - [description] จำกัดความกว้าง: ข้อความยาวเกิน maxWidth = ตัดขึ้นบรรทัดใหม่ / สั้นกว่า = กล่องแคบตามข้อความ
public class FloatingTooltip : MonoBehaviour
{
    private static FloatingTooltip instance;

    private RectTransform rect;
    private TMP_Text text;
    private Canvas canvas;
    private object owner;
    private Vector2 offset;

    // ตอนนี้กล่องแสดงอยู่ไหม
    public static bool IsShowing => instance != null && instance.gameObject.activeSelf;

    // เปิดกล่อง / เปลี่ยนข้อความ
    // pivot (0,0) = มุมซ้ายล่างของกล่องอยู่ที่เมาส์ + offset (กล่องขึ้นด้านบนขวา เหมาะกับของที่อยู่ล่างจอ)
    // maxWidth = ความกว้างสูงสุดของข้อความ (หน่วยตาม Canvas) 0 หรือน้อยกว่า = ไม่จำกัด
    public static void Show(object who, string content, Component anyUiOnCanvas, Vector2 pivot, Vector2 mouseOffset, float fontSize, float maxWidth = 0f)
    {
        if (who == null || string.IsNullOrEmpty(content) || anyUiOnCanvas == null)
        {
            return;
        }

        Canvas hostCanvas = anyUiOnCanvas.GetComponentInParent<Canvas>();
        if (hostCanvas == null)
        {
            return;
        }
        hostCanvas = hostCanvas.rootCanvas;

        if (instance == null || instance.canvas != hostCanvas)
        {
            if (instance != null)
            {
                Destroy(instance.gameObject);
            }
            instance = Create(hostCanvas);
        }

        instance.owner = who;
        instance.offset = mouseOffset;
        instance.rect.pivot = pivot;
        instance.text.fontSize = fontSize;
        instance.text.text = content;
        ApplyMaxWidth(instance.text, maxWidth);

        if (!instance.gameObject.activeSelf)
        {
            instance.gameObject.SetActive(true);
        }
        instance.rect.SetAsLastSibling();

        // ให้ขนาดกล่องตามข้อความใหม่ทันที (ใช้ดันกล่องเข้าขอบจอในเฟรมนี้)
        LayoutRebuilder.ForceRebuildLayoutImmediate(instance.rect);
        instance.FollowMouse();
    }

    // [description] ให้ข้อความกว้างไม่เกิน maxWidth (ใช้ร่วมกับกล่องในกระเป๋าได้)
    // ต้องอยู่ใน Layout Group ที่คุมความกว้างลูก (childControlWidth) ถึงจะมีผล
    // เรียกหลังเปลี่ยนข้อความทุกครั้ง: วัดความกว้างแบบไม่ตัดบรรทัด แล้วใช้ค่าที่น้อยกว่า
    public static void ApplyMaxWidth(TMP_Text label, float maxWidth)
    {
        if (label == null)
        {
            return;
        }

        LayoutElement element = label.GetComponent<LayoutElement>();
        if (element == null)
        {
            element = label.gameObject.AddComponent<LayoutElement>();
        }

        if (maxWidth <= 0f)
        {
            element.preferredWidth = -1f; // ไม่จำกัด = ใช้ขนาดตามข้อความเหมือนเดิม
            return;
        }

        float natural = label.GetPreferredValues(label.text, Mathf.Infinity, Mathf.Infinity).x;
        element.preferredWidth = Mathf.Min(Mathf.Ceil(natural), maxWidth);
    }

    // ปิดกล่อง (เฉพาะเมื่อ who เป็นคนเปิดอยู่)
    public static void Hide(object who)
    {
        if (instance != null && instance.owner == who && instance.gameObject.activeSelf)
        {
            instance.owner = null;
            instance.gameObject.SetActive(false);
        }
    }

    private void LateUpdate()
    {
        FollowMouse();
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    // วางกล่องตามเมาส์ แล้วดันกลับเข้ามาในกรอบ Canvas
    private void FollowMouse()
    {
        Mouse mouse = Mouse.current;
        RectTransform canvasRect = canvas != null ? canvas.transform as RectTransform : null;
        if (mouse == null || canvasRect == null)
        {
            return;
        }

        Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, mouse.position.ReadValue(), cam, out Vector2 local))
        {
            return;
        }

        Vector2 pos = local + offset;
        Vector2 size = rect.rect.size;
        Vector2 half = canvasRect.rect.size * 0.5f;
        Vector2 pivot = rect.pivot;

        float minX = -half.x + pivot.x * size.x;
        float maxX = half.x - (1f - pivot.x) * size.x;
        float minY = -half.y + pivot.y * size.y;
        float maxY = half.y - (1f - pivot.y) * size.y;

        pos.x = maxX >= minX ? Mathf.Clamp(pos.x, minX, maxX) : minX;
        pos.y = maxY >= minY ? Mathf.Clamp(pos.y, minY, maxY) : maxY;
        rect.anchoredPosition = pos;
    }

    // สร้างกล่อง (พื้นหลังเข้ม + ข้อความ ขยายตามเนื้อหา) หน้าตาเดียวกับกล่องในกระเป๋า
    private static FloatingTooltip Create(Canvas hostCanvas)
    {
        GameObject box = new GameObject("FloatingTooltip", typeof(RectTransform));
        box.transform.SetParent(hostCanvas.transform, false);
        box.layer = hostCanvas.gameObject.layer;

        RectTransform boxRect = box.GetComponent<RectTransform>();
        boxRect.anchorMin = new Vector2(0.5f, 0.5f);
        boxRect.anchorMax = new Vector2(0.5f, 0.5f);
        boxRect.pivot = new Vector2(0f, 0f);

        Image bg = box.AddComponent<Image>();
        CozyTheme.ApplySliced(bg, CozyTheme.PanelSprite, Color.white); // [16 ธ.ค.] ธีม cozy
        bg.raycastTarget = false;

        VerticalLayoutGroup layout = box.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(16, 16, 12, 12);
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter = box.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        GameObject textGo = new GameObject("Text", typeof(RectTransform));
        textGo.transform.SetParent(box.transform, false);
        textGo.layer = box.layer;
        TextMeshProUGUI label = textGo.AddComponent<TextMeshProUGUI>();
        label.color = CozyTheme.Text;
        label.raycastTarget = false;

        FloatingTooltip tooltip = box.AddComponent<FloatingTooltip>();
        tooltip.rect = boxRect;
        tooltip.text = label;
        tooltip.canvas = hostCanvas;

        box.SetActive(false);
        return tooltip;
    }
}
