using System.Collections.Generic;
using UnityEngine;

// [เฟอร์นิเจอร์ F1] เฟอร์นิเจอร์ 1 ชิ้นในฉาก: จำชนิด ช่องมุมซ้ายล่าง (anchor) และทิศ
// - วางอยู่ = วัตถุเปิดอยู่ / เก็บเข้ากระเป๋า = วัตถุถูกปิด (ไม่ถูกลบ ของที่ใช้งานได้จึงยังผูกกับระบบอื่นเหมือนเดิม)
// - Followers = วัตถุที่ต้องย้ายตาม เช่น จุดตื่นข้างเตียง (เก็บระยะห่างจากตัวนี้ไว้)
// - FurnitureManager เป็นคนเรียก ApplyPlacement / เก็บ / วาง
public class PlacedFurniture : MonoBehaviour
{
    [Header("Furniture")]
    [Tooltip("ชนิดเฟอร์นิเจอร์")]
    [SerializeField] private FurnitureData data;

    [Tooltip("รหัสประจำชิ้น ใช้ในไฟล์เซฟ ห้ามซ้ำ (ตั้งโดย Setup Furniture)")]
    [SerializeField] private string furnitureId;

    [Header("Placement")]
    [Tooltip("ช่องมุมซ้ายล่างบนพื้น")]
    [SerializeField] private Vector2Int anchor;

    [Tooltip("ทิศ 0 = ปกติ, 1 = หมุน 90 องศา")]
    [SerializeField] private int rotation;

    [Header("Old Saves")]
    [Tooltip("[บ้านเริ่มต้น 22 ธ.ค.] ชิ้นที่เพิ่มมาทีหลัง: โหลดเซฟเก่าที่ไม่มีชิ้นนี้ = เข้ากระเป๋าให้ผู้เล่นวางเอง (ไม่วางทับของที่จัดไว้)")]
    [SerializeField] private bool bagInOldSaves;

    [Header("Followers")]
    [Tooltip("วัตถุที่ย้ายตามชิ้นนี้ (เช่น BedWakePoint)")]
    [SerializeField] private Transform[] followers = new Transform[0];

    [Tooltip("ระยะของ Followers จากตัวนี้ (ตั้งโดย Setup Furniture)")]
    [SerializeField] private Vector2[] followerOffsets = new Vector2[0];

    // ตำแหน่งที่นั่งของโต๊ะตอนยังไม่หมุน (จำไว้ตอนเริ่ม)
    private readonly Dictionary<Transform, Vector3> seatBasePositions = new Dictionary<Transform, Vector3>();

    public FurnitureData Data => data;
    public string FurnitureId => furnitureId;
    public Vector2Int Anchor => anchor;
    public int Rotation => rotation;
    public bool IsPlaced => gameObject.activeSelf;
    public bool BagInOldSaves => bagInOldSaves;
    public Vector2Int Size => data != null ? data.GetSize(rotation) : Vector2Int.one;
    public RectInt Footprint => new RectInt(anchor, Size);

    public int FollowerCount => followers != null ? followers.Length : 0;

    public Transform GetFollower(int index)
    {
        return followers != null && index >= 0 && index < followers.Length ? followers[index] : null;
    }

    // [แก้ 12 ธ.ค.] ย้าย Follower ไปจุดอื่น (เช่น จุดตื่นข้างเตียงชนผนัง) คงค่า z เดิม
    public void MoveFollower(int index, Vector2 position)
    {
        Transform follower = GetFollower(index);
        if (follower != null)
        {
            follower.position = new Vector3(position.x, position.y, follower.position.z);
        }
    }

    // ตั้งค่าครั้งแรก (Setup Furniture / ชิ้นที่สร้างใหม่จาก prefab)
    public void Initialize(FurnitureData furnitureData, string id)
    {
        data = furnitureData;
        furnitureId = id;
    }

    public void SetFollowers(Transform[] targets)
    {
        followers = targets ?? new Transform[0];
        followerOffsets = new Vector2[followers.Length];
        for (int i = 0; i < followers.Length; i++)
        {
            followerOffsets[i] = followers[i] != null ? (Vector2)(followers[i].position - transform.position) : Vector2.zero;
        }
    }

    // ตำแหน่งของวัตถุสำหรับช่องมุมซ้ายล่าง + ทิศนี้
    public static Vector3 PositionFor(FurnitureData furnitureData, Vector2Int cell, int rot, float z)
    {
        Vector2Int s = furnitureData.GetSize(rot);
        float x = cell.x + s.x * 0.5f;

        // [แขวนผนัง 22 ธ.ค.] กลางภาพอยู่กลางพื้นที่บนผนังเสมอ (ไม่ขึ้นกับจุดหมุนของภาพ)
        if (furnitureData.hangsOnWall)
        {
            Sprite sprite = furnitureData.GetSprite(rot);
            Vector3 spriteCenter = sprite != null ? sprite.bounds.center : Vector3.zero;
            return new Vector3(x - spriteCenter.x, cell.y + s.y * 0.5f - spriteCenter.y, z);
        }

        float y = cell.y + (furnitureData.pivotAtCenter ? s.y * 0.5f : 0f);
        return new Vector3(x, y, z);
    }

    // ช่องมุมซ้ายล่างที่ใกล้ตำแหน่งปัจจุบันที่สุด (ใช้ตอนแปลงของเดิมในฉาก)
    public Vector2Int GuessAnchor()
    {
        Vector2Int s = data.GetSize(rotation);
        Vector3 p = transform.position;
        float left = p.x - s.x * 0.5f;
        float bottom = p.y - (data.pivotAtCenter ? s.y * 0.5f : 0f);
        return new Vector2Int(Mathf.FloorToInt(left + 0.5f), Mathf.FloorToInt(bottom + 0.5f));
    }

    // ย้ายไปช่องนี้ + หมุนตามทิศ + ย้าย Followers
    public void ApplyPlacement(Vector2Int cell, int rot)
    {
        if (data == null)
        {
            Debug.LogWarning($"PlacedFurniture '{name}': No Furniture Data.", this);
            return;
        }

        anchor = cell;
        rotation = data.rotatable ? ((rot % 2) + 2) % 2 : 0;

        transform.position = PositionFor(data, anchor, rotation, transform.position.z);
        ApplyRotationVisuals();

        for (int i = 0; i < followers.Length; i++)
        {
            if (followers[i] == null)
            {
                continue;
            }

            Vector2 offset = i < followerOffsets.Length ? followerOffsets[i] : Vector2.zero;
            followers[i].position = new Vector3(transform.position.x + offset.x, transform.position.y + offset.y, followers[i].position.z);
        }
    }

    // ---------- ภาพตามทิศ ----------

    private void ApplyRotationVisuals()
    {
        if (data.role == FurnitureRole.DiningTable)
        {
            ApplyTableRotation();
            return;
        }

        // ของตกแต่ง: ภาพอยู่บนตัวเอง
        SpriteRenderer spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null && data.role == FurnitureRole.Decor)
        {
            Sprite sprite = data.GetSprite(rotation);
            if (sprite != null)
            {
                spriteRenderer.sprite = sprite;
            }
        }

        // ของตกแต่งที่หมุนได้: ตัวกันทางเท่าพื้นที่
        if (data.rotatable && data.blocksMovement)
        {
            BoxCollider2D box = GetSolidBox();
            if (box != null)
            {
                Vector2Int s = Size;
                box.size = new Vector2(s.x - 0.1f, s.y - 0.1f);
                // [22 ธ.ค.] ขอบล่างของตัวกันทาง = จุดหมุนพอดี (เดิมสูงกว่า 0.05 ยืนชิดด้านหน้าแล้วถูกนับว่าอยู่หลังเฟอร์นิเจอร์)
                box.offset = new Vector2(0f, data.pivotAtCenter ? 0f : s.y * 0.5f - 0.05f);
            }
        }
    }

    // โต๊ะลูกค้า: แนวนอน = เก้าอี้ซ้าย/ขวา / แนวตั้ง = เก้าอี้บน/ล่าง
    private void ApplyTableRotation()
    {
        bool vertical = rotation % 2 == 1;

        Transform art = transform.Find("Art");
        if (art != null && art.TryGetComponent(out SpriteRenderer tableArt))
        {
            Sprite sprite = data.GetPart(vertical ? 1 : 0);
            if (sprite != null)
            {
                tableArt.sprite = sprite;
            }

            // [โต๊ะหรู 14 ธ.ค.] ย้อมสีตามข้อมูลโต๊ะ
            ApplyTableTint();
            art.localPosition = new Vector3(0f, vertical ? -1f : -0.5f, 0f);
        }

        BoxCollider2D box = GetSolidBox();
        if (box != null)
        {
            Vector2 baseSize = new Vector2(1.6f, 0.8f);
            box.size = vertical ? new Vector2(baseSize.y, baseSize.x) : baseSize;
            box.offset = Vector2.zero;
        }

        SetSeat("Seat_Left", vertical, true);
        SetSeat("Seat_Right", vertical, false);
    }

    private void SetSeat(string seatName, bool vertical, bool isLeft)
    {
        Transform seat = transform.Find(seatName);
        if (seat == null)
        {
            return;
        }

        if (!seatBasePositions.ContainsKey(seat))
        {
            Vector3 p = seat.localPosition;
            // จำตำแหน่งแนวนอน (ถ้าตอนนี้เป็นแนวตั้งอยู่ = แปลงกลับ)
            seatBasePositions[seat] = Mathf.Abs(p.x) < 0.01f ? new Vector3(isLeft ? -Mathf.Abs(p.y) : Mathf.Abs(p.y), 0f, p.z) : p;
        }

        Vector3 basePos = seatBasePositions[seat];
        float distance = Mathf.Abs(basePos.x);
        // แนวตั้ง: เก้าอี้ซ้ายไปอยู่บน (หันหลังให้กล้อง) เก้าอี้ขวาอยู่ล่าง
        seat.localPosition = vertical ? new Vector3(0f, isLeft ? distance : -distance, basePos.z) : basePos;

        Transform art = seat.Find("Art");
        if (art != null && art.TryGetComponent(out SpriteRenderer chairArt))
        {
            Sprite front = data.GetPart(2);
            Sprite back = data.GetPart(3);
            if (vertical)
            {
                if (isLeft && back != null) chairArt.sprite = back;
                else if (!isLeft && front != null) chairArt.sprite = front;
                chairArt.flipX = false;
            }
            else
            {
                if (front != null) chairArt.sprite = front;
                chairArt.flipX = !isLeft;
            }
        }
    }

    // [โต๊ะหรู 14 ธ.ค.] โต๊ะลูกค้าที่วางอยู่ตั้งแต่เริ่มเกม: ย้อมสี + บอกโบนัสใน Console (เดิมย้อมแค่ตอนวาง/หมุน)
    private void Start()
    {
        if (data == null || data.role != FurnitureRole.DiningTable)
        {
            return;
        }

        ApplyTableTint();
        if (data.priceBonusPercent > 0 || data.reputationBonusPercent > 0)
        {
            Debug.Log($"PlacedFurniture '{name}': {data.itemName} bonus +{data.priceBonusPercent}% price, +{data.reputationBonusPercent}% reputation.", this);
        }
    }

    // [โต๊ะหรู 14 ธ.ค.] ย้อมสีภาพตัวโต๊ะตามข้อมูล (คงความโปร่งเดิม ไม่ชนกับการจางของ PlayerDepth)
    public void ApplyTableTint()
    {
        if (data == null || data.role != FurnitureRole.DiningTable)
        {
            return;
        }

        Transform art = transform.Find("Art");
        if (art != null && art.TryGetComponent(out SpriteRenderer tableArt))
        {
            Color tint = data.artTint;
            tableArt.color = new Color(tint.r, tint.g, tint.b, tableArt.color.a);
        }
    }

    // ตัวกันทาง (ไม่ใช่ Trigger) บนตัวเอง
    private BoxCollider2D GetSolidBox()
    {
        foreach (BoxCollider2D box in GetComponents<BoxCollider2D>())
        {
            if (!box.isTrigger)
            {
                return box;
            }
        }
        return null;
    }

    private void OnDrawGizmosSelected()
    {
        if (data == null)
        {
            return;
        }

        RectInt r = Footprint;
        Gizmos.color = data.blocksMovement ? new Color(1f, 0.6f, 0.2f, 0.9f) : new Color(0.4f, 0.8f, 1f, 0.9f);
        Gizmos.DrawWireCube(new Vector3(r.x + r.width * 0.5f, r.y + r.height * 0.5f, 0f), new Vector3(r.width, r.height, 0f));
    }
}
