using System;
using UnityEngine;

// แสดงภาพตัวละครบน SpriteRenderer ตัวเดียว: เลือกทิศ ท่าเดิน ท่านั่ง และกะพริบตา
// ตัวที่สั่งงาน = PlayerVisual (ผู้เล่น) และ CustomerVisual (ลูกค้า) / เฟส 3 ชาวบ้านใช้ตัวนี้ได้เลย
public class CharacterVisual : MonoBehaviour
{
    private const int StandColumn = 0;
    private const int SitColumn = 4;
    private const int BlinkColumn = 5;
    private const float BlinkDuration = 0.12f;

    private SpriteRenderer target;
    private Texture2D sheet;
    private Sprite[] sprites;

    private Vector2Int direction = Vector2Int.down;
    private float framesPerSecond;
    private bool sitting;
    private float frameTime;
    private int lastColumn = -1;
    private float blinkTimer;

    // เท้าแตะพื้นตอนเดิน (ใช้เล่นเสียงฝีเท้า)
    public event Action OnFootstep;

    // กรอบตัวคนจริงเทียบกับตำแหน่งวัตถุ (ภาพ 1 ช่องมีที่ว่างรอบตัว จึงใช้ SpriteRenderer.bounds ไม่ได้)
    public static Bounds BodyBounds(Vector3 position)
    {
        return new Bounds(position + new Vector3(0f, 0.6f, 0f), new Vector3(1f, 2f, 0.1f));
    }

    public void Setup(SpriteRenderer spriteRenderer)
    {
        target = spriteRenderer;
        target.color = Color.white;
        target.drawMode = SpriteDrawMode.Simple;
        target.spriteSortPoint = SpriteSortPoint.Pivot;
        blinkTimer = UnityEngine.Random.Range(1f, 4f);
    }

    public void SetLook(CharacterLook look)
    {
        if (look == null) return;

        ReleaseSheet();
        sheet = CharacterParts.Compose(look);
        sprites = CharacterParts.Slice(sheet);
        ApplySprite(sitting ? SitColumn : StandColumn);
    }

    // stepsFps = จำนวนภาพต่อวินาทีของท่าเดิน (0 = ยืนนิ่ง)
    public void SetPose(Vector2Int facing, float stepsFps, bool isSitting)
    {
        if (facing != Vector2Int.zero) direction = facing;
        framesPerSecond = Mathf.Max(0f, stepsFps);
        sitting = isSitting;
    }

    private void LateUpdate()
    {
        if (sprites == null || target == null) return;

        int column = StandColumn;
        if (sitting)
        {
            column = SitColumn;
        }
        else if (framesPerSecond > 0f)
        {
            // เริ่มเดิน = ก้าวขาทันที ไม่ค้างท่ายืน
            if (frameTime <= 0f) frameTime = 1f;
            frameTime += framesPerSecond * Time.deltaTime;
            column = Mathf.FloorToInt(frameTime) % 4;
        }
        else
        {
            frameTime = 0f;
            blinkTimer -= Time.deltaTime;
            if (blinkTimer <= 0f)
            {
                column = BlinkColumn;
                if (blinkTimer <= -BlinkDuration) blinkTimer = UnityEngine.Random.Range(2.5f, 5f);
            }
        }

        if (column != lastColumn && (column == 1 || column == 3)) OnFootstep?.Invoke();
        ApplySprite(column);
    }

    private void ApplySprite(int column)
    {
        lastColumn = column;
        if (target == null || sprites == null) return;

        int row = direction.x != 0 ? 2 : (direction.y > 0 ? 1 : 0);
        target.sprite = sprites[row * CharacterParts.Columns + column];
        target.flipX = direction.x < 0;
    }

    private void OnDestroy()
    {
        ReleaseSheet();
    }

    // ภาพที่สร้างตอนเล่นต้องลบเอง ไม่งั้นหน่วยความจำเพิ่มทุกครั้งที่มีลูกค้าใหม่
    private void ReleaseSheet()
    {
        if (sprites != null)
        {
            foreach (Sprite sprite in sprites)
            {
                if (sprite != null) Destroy(sprite);
            }
            sprites = null;
        }
        if (sheet != null)
        {
            Destroy(sheet);
            sheet = null;
        }
    }
}
