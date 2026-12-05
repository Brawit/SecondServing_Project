using UnityEngine;

// [A2] กรอบสีสว่างรอบของที่กด E / คลิกขวาแล้วจะได้ (PlayerInteractor สร้างเองตอนเริ่มเกม ไม่ต้องวางในฉาก)
// เส้น 4 เส้นทำจาก SpriteRenderer สีขาว 1 x 1 หน่วย (สร้างด้วยโค้ด ไม่ใช้ไฟล์ภาพ)
public class InteractTargetFrame : MonoBehaviour
{
    private static Sprite whiteSprite;

    private SpriteRenderer top;
    private SpriteRenderer bottom;
    private SpriteRenderer left;
    private SpriteRenderer right;

    // สร้างกรอบใหม่ (วัสดุ null = วัสดุตั้งต้นของ SpriteRenderer)
    public static InteractTargetFrame Create(Material material, int sortingLayerId, int sortingOrder)
    {
        GameObject go = new GameObject("InteractTargetFrame");
        InteractTargetFrame frame = go.AddComponent<InteractTargetFrame>();
        frame.Build(material, sortingLayerId, sortingOrder);
        frame.Hide();
        return frame;
    }

    private void Build(Material material, int sortingLayerId, int sortingOrder)
    {
        top = CreateBar("Top", material, sortingLayerId, sortingOrder);
        bottom = CreateBar("Bottom", material, sortingLayerId, sortingOrder);
        left = CreateBar("Left", material, sortingLayerId, sortingOrder);
        right = CreateBar("Right", material, sortingLayerId, sortingOrder);
    }

    private SpriteRenderer CreateBar(string barName, Material material, int sortingLayerId, int sortingOrder)
    {
        GameObject go = new GameObject(barName);
        go.transform.SetParent(transform, false);

        SpriteRenderer bar = go.AddComponent<SpriteRenderer>();
        bar.sprite = GetWhiteSprite();
        if (material != null)
        {
            bar.sharedMaterial = material;
        }
        bar.sortingLayerID = sortingLayerId;
        bar.sortingOrder = sortingOrder;
        return bar;
    }

    // ภาพสีขาว 1 x 1 หน่วยโลก (สร้างครั้งเดียว ใช้ร่วมกันทุกเส้น)
    private static Sprite GetWhiteSprite()
    {
        if (whiteSprite == null)
        {
            Texture2D texture = Texture2D.whiteTexture;
            whiteSprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), texture.width);
            whiteSprite.name = "InteractFrameWhite";
        }

        return whiteSprite;
    }

    // แสดงกรอบรอบ bounds (thickness / padding เป็นหน่วยโลก)
    public void Show(Bounds bounds, float thickness, float padding, Color color)
    {
        Vector3 center = bounds.center;
        float width = bounds.size.x + padding * 2f;
        float height = bounds.size.y + padding * 2f;
        float halfW = width * 0.5f;
        float halfH = height * 0.5f;

        // เส้นบน/ล่างยาวเกินมุมเท่าความหนา ให้มุมเต็ม
        SetBar(top, new Vector3(center.x, center.y + halfH, 0f), new Vector2(width + thickness, thickness), color);
        SetBar(bottom, new Vector3(center.x, center.y - halfH, 0f), new Vector2(width + thickness, thickness), color);
        SetBar(left, new Vector3(center.x - halfW, center.y, 0f), new Vector2(thickness, height + thickness), color);
        SetBar(right, new Vector3(center.x + halfW, center.y, 0f), new Vector2(thickness, height + thickness), color);

        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
        }
    }

    public void Hide()
    {
        if (gameObject.activeSelf)
        {
            gameObject.SetActive(false);
        }
    }

    private static void SetBar(SpriteRenderer bar, Vector3 position, Vector2 size, Color color)
    {
        bar.transform.position = position;
        bar.transform.localScale = new Vector3(size.x, size.y, 1f);
        bar.color = color;
    }
}
