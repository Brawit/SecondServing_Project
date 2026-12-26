using System.Collections;
using UnityEngine;

// [เฟส 2 ข้อ 6] สิ่งกีดขวาง 1 ชิ้นในฉาก เคลียร์ด้วยเครื่องมือ (LandManager เป็นคนสั่ง)
// - ในที่ดินตัวเอง: เคลียร์แล้วหายถาวร (วัตถุถูกลบ)
// - ในป่า/ทุ่ง (มี World Id): เคลียร์แล้วซ่อนไว้ กลับมาเองหลังผ่านไปหลายวัน
[RequireComponent(typeof(SpriteRenderer))]
public class Clearable : MonoBehaviour
{
    private const float MinBlockerHeight = 0.62f;

    [SerializeField] private ClearableData data;

    [Tooltip("แบบของภาพ (ลำดับใน Sprites ของข้อมูล)")]
    [SerializeField] private int variant;

    [Tooltip("รหัสของชิ้นในป่า/ทุ่ง (ว่าง = ของในที่ดินตัวเอง) ใช้ในไฟล์เซฟ")]
    [SerializeField] private string worldId = "";

    public ClearableData Data => data;
    public int Variant => variant;
    public string WorldId => worldId;
    public bool IsWorld => !string.IsNullOrEmpty(worldId);

    // เหลือแต่ตอแล้ว
    public bool IsStump { get; private set; }

    // ถูกเคลียร์หมดแล้ว (เฉพาะของในป่า/ทุ่ง ที่รอกลับมา)
    public bool IsCleared { get; private set; }

    // วันที่วาง (ต้นอ่อนใช้นับวันโต) หรือวันที่ถูกตัด (ของในป่าใช้นับวันกลับมา)
    public int Day { get; set; }

    public Vector2Int Cell => new Vector2Int(Mathf.FloorToInt(transform.position.x), Mathf.FloorToInt(transform.position.y + 0.01f));
    public SpriteRenderer Renderer => spriteRenderer != null ? spriteRenderer : spriteRenderer = GetComponent<SpriteRenderer>();

    private SpriteRenderer spriteRenderer;
    private Sprite fullSprite; // ภาพตอนสมบูรณ์ (ของในป่าใช้ภาพเดิมในฉาก)
    private int damage;
    private Coroutine shakeRoutine;
    private Vector3 restPosition;

    private void Awake()
    {
        fullSprite = Renderer.sprite;
    }

    // [26 ธ.ค. ผู้ใช้] หญ้ารก (ของที่ใช้เคียว) เดินผ่านได้: ตัวกันทางเป็นแบบทะลุได้
    public void ApplyBlocking()
    {
        if (data == null || !TryGetComponent(out BoxCollider2D box)) return;
        if (data.tool == ToolKind.Scythe)
        {
            box.isTrigger = true;
            return;
        }

        // [26 ธ.ค. ผู้ใช้] ยืนชิดด้านหลังแล้วตัวผู้เล่นต้องอยู่คนละช่องกับของ (ตัวกันทางเตี้ยกว่านี้ = ยืนซ้อนช่องเดียวกัน ทุบช่องถัดไปแล้วไม่โดน)
        if (box.size.y >= MinBlockerHeight) return;
        box.size = new Vector2(box.size.x, MinBlockerHeight);
        box.offset = new Vector2(box.offset.x, MinBlockerHeight * 0.5f);
    }

    // สร้างชิ้นใหม่ในที่ดิน (ใช้ทั้งตอนเล่นและในเครื่องมือ Editor)
    public static Clearable Create(ClearableData data, int variant, Vector2Int cell, Transform parent, Material material, int sortingOrder)
    {
        GameObject go = new GameObject($"{data.clearableId}_{cell.x}_{cell.y}");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(cell.x + 0.5f, cell.y, 0f);

        SpriteRenderer sprite = go.AddComponent<SpriteRenderer>();
        sprite.sprite = data.GetSprite(variant);
        sprite.sortingOrder = sortingOrder;
        sprite.spriteSortPoint = SpriteSortPoint.Pivot;
        if (material != null) sprite.sharedMaterial = material;

        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.size = data.blockerSize;
        box.offset = new Vector2(0f, data.blockerSize.y * 0.5f);

        Clearable clearable = go.AddComponent<Clearable>();
        clearable.data = data;
        clearable.variant = variant;
        clearable.fullSprite = sprite.sprite;
        return clearable;
    }

    // เครื่องมือ Editor: ทำให้ต้นไม้ที่มีอยู่แล้วในป่า/ทุ่งตัดได้
    public void SetupWorld(ClearableData newData, string id)
    {
        data = newData;
        variant = 0;
        worldId = id;
    }

    // ตี 1 ครั้ง คืนค่า true ถ้าครบแล้ว (ต้นล้ม หรือตอหมด)
    public bool Hit()
    {
        damage++;
        int needed = IsStump ? data.stumpHits : data.hits;
        if (damage >= needed)
        {
            damage = 0;
            return true;
        }

        Shake();
        return false;
    }

    public void BecomeStump(int day)
    {
        StopShake();
        IsStump = true;
        Day = day;
        damage = 0;
        if (data.stumpSprite != null) Renderer.sprite = data.stumpSprite;
    }

    // ของในป่า/ทุ่ง: ซ่อนไว้รอวันกลับมา
    public void ClearWorld(int day)
    {
        StopShake();
        IsCleared = true;
        IsStump = false;
        Day = day;
        damage = 0;
        gameObject.SetActive(false);
    }

    // กลับมาเป็นเหมือนเดิม
    public void Regrow()
    {
        StopShake();
        IsCleared = false;
        IsStump = false;
        damage = 0;
        if (fullSprite != null) Renderer.sprite = fullSprite;
        gameObject.SetActive(true);
    }

    // ---------- สั่นตอนโดนตี ----------

    private void Shake()
    {
        if (!isActiveAndEnabled) return;
        StopShake();
        restPosition = transform.localPosition;
        shakeRoutine = StartCoroutine(ShakeRoutine());
    }

    private void StopShake()
    {
        if (shakeRoutine == null) return;
        StopCoroutine(shakeRoutine);
        shakeRoutine = null;
        transform.localPosition = restPosition;
    }

    private IEnumerator ShakeRoutine()
    {
        const float duration = 0.18f;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float offset = Mathf.Sin(t * 70f) * 0.06f * (1f - t / duration);
            transform.localPosition = restPosition + new Vector3(offset, 0f, 0f);
            yield return null;
        }
        transform.localPosition = restPosition;
        shakeRoutine = null;
    }

    private void OnDisable()
    {
        StopShake();
    }
}
