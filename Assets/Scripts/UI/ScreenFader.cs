using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// [v2] จอมืด/สว่างทั้งจอ ใช้ซ้ำได้หลายระบบ (ตอนนี้ใช้กับการสลบเพราะ Stamina ติดลบ)
// - ไม่ต้องวางในฉาก: เรียก ScreenFader.Get() แล้วสร้างตัวเองครั้งแรก (Canvas ของตัวเอง แบบ Screen Space Overlay อยู่บนสุด)
// - ไม่แตะ Canvas เดิม ไม่ต้องรัน Build ใดๆ
// - ใช้เวลาจริง (unscaled) ไม่ขึ้นกับการเร่งเวลา
// - ตอนจอมืด (alpha > 0) บังเมาส์ไม่ให้คลิก UI ข้างใต้
public class ScreenFader : MonoBehaviour
{
    private const int SortingOrder = 1000;

    private static ScreenFader instance;

    private CanvasGroup group;

    // ความมืดตอนนี้ (0 = ใส, 1 = ดำสนิท)
    public float Alpha => group != null ? group.alpha : 0f;

    // ดำสนิทอยู่ไหม
    public bool IsBlack => Alpha >= 0.999f;

    // หาตัวที่มีอยู่ หรือสร้างใหม่
    public static ScreenFader Get()
    {
        if (instance == null)
        {
            instance = Create();
        }
        return instance;
    }

    // ค่อยๆ เปลี่ยนความมืดไปที่ targetAlpha ใน seconds วินาที (ใช้กับ yield return ใน coroutine)
    public IEnumerator Fade(float targetAlpha, float seconds)
    {
        targetAlpha = Mathf.Clamp01(targetAlpha);
        float start = Alpha;

        if (seconds <= 0f)
        {
            SetAlpha(targetAlpha);
            yield break;
        }

        float t = 0f;
        while (t < seconds)
        {
            t += Time.unscaledDeltaTime;
            SetAlpha(Mathf.Lerp(start, targetAlpha, Mathf.Clamp01(t / seconds)));
            yield return null;
        }

        SetAlpha(targetAlpha);
    }

    // ตั้งความมืดทันที
    public void SetAlpha(float alpha)
    {
        if (group == null)
        {
            return;
        }

        group.alpha = Mathf.Clamp01(alpha);
        bool visible = group.alpha > 0.001f;
        group.blocksRaycasts = visible;
        group.interactable = false;
    }

    // ดำทันที / ใสทันที
    public void SetBlack(bool black)
    {
        SetAlpha(black ? 1f : 0f);
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    private static ScreenFader Create()
    {
        GameObject root = new GameObject("ScreenFader");

        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SortingOrder;
        root.AddComponent<GraphicRaycaster>();

        CanvasGroup canvasGroup = root.AddComponent<CanvasGroup>();

        GameObject imageGo = new GameObject("Black", typeof(RectTransform));
        imageGo.transform.SetParent(root.transform, false);
        RectTransform rect = imageGo.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image image = imageGo.AddComponent<Image>();
        image.color = Color.black;
        image.raycastTarget = true;

        ScreenFader fader = root.AddComponent<ScreenFader>();
        fader.group = canvasGroup;
        fader.SetAlpha(0f);
        return fader;
    }
}
