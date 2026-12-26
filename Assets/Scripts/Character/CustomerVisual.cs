using TMPro;
using UnityEngine;

// ภาพลูกค้า: สุ่มหน้าตาทุกคน เดิน 4 ทิศ และนั่งหันหน้าเข้าโต๊ะ
// Customer เรียก TryAttach ตอนเกิด (ไม่มีภาพ = Customer ใช้กล่องสีแบบเดิม)
public class CustomerVisual : MonoBehaviour
{
    private const float WalkFps = 8f;

    private static readonly string[] SkinTones = { "FBD9BC", "F6C9A0", "E8B184", "C98A5E", "9A6240", "6E4530" };
    private static readonly string[] HairColors = { "2E2226", "4A2E22", "6B4128", "8E5232", "B5733A", "D9A650", "A8402E", "9AA0A8", "E3DED2" };
    private static readonly string[] EyeColors = { "6B4A2E", "3A2A26", "4F7A52", "4A7FA8" };
    private static readonly string[] ClothColors =
    {
        "F2EDE0", "B8433A", "E0AE3C", "6F9A5E", "6FA8D0", "3F5A94", "EFA0AC", "55586A", "8A6BA8", "C9A878", "3E8E86", "D9773E"
    };
    private static readonly string[] BottomColors = { "5B6F96", "4B4F63", "8A6A48", "C9A878", "5E7A5A", "7A4A52" };
    private static readonly string[] ShoeColors = { "6B4128", "3A3036", "C8574A", "4F6FA0", "D8C7A0" };

    private static readonly string[] ShortHair = { "hair_short", "hair_messy", "hair_part", "hair_buzz", "hair_curly" };
    private static readonly string[] LongHair = { "hair_bob", "hair_long", "hair_ponytail", "hair_bun", "hair_curly" };

    // ไม่รวมชุดเชฟ ผ้ากันเปื้อน เนกไท = เก็บไว้ให้ผู้เล่น
    private static readonly string[] Tops =
    {
        "top_tee", "top_stripe", "top_plaid", "top_hoodie", "top_knit", "top_overalls", "top_cardigan", "top_polo", "top_tank", "top_jacket", "top_shirt"
    };
    private static readonly string[] Trousers = { "bottom_pants", "bottom_pants", "bottom_shorts" };
    private static readonly string[] Skirts = { "bottom_skirt", "bottom_longskirt", "bottom_pants" };
    private static readonly string[] Hats = { "head_cap", "head_beanie", "head_straw", "head_headband" };

    private Customer customer;
    private CharacterVisual visual;
    private Vector2 lastPosition;
    private Vector2Int facing = Vector2Int.up; // เข้าร้านจากประตูล่าง
    private float stillTime;

    public static bool TryAttach(Customer owner, SpriteRenderer body, TMP_Text bubble)
    {
        if (owner == null || body == null || !CharacterParts.IsAvailable) return false;

        // กล่องเดิมถูกย่อเป็น 0.7 x 0.9 ภาพจริงต้องใช้ขนาดเต็ม
        body.transform.localPosition = Vector3.zero;
        body.transform.localScale = Vector3.one;
        if (bubble != null) bubble.transform.localPosition += new Vector3(0f, CharacterParts.HeadRaise, 0f);

        CustomerVisual look = owner.gameObject.AddComponent<CustomerVisual>();
        look.customer = owner;
        look.lastPosition = owner.transform.position;
        look.visual = owner.gameObject.AddComponent<CharacterVisual>();
        look.visual.Setup(body);
        look.visual.SetLook(RandomLook());
        return true;
    }

    public static CharacterLook RandomLook()
    {
        bool feminine = Random.value < 0.5f;
        CharacterLook look = new CharacterLook
        {
            feminine = feminine,
            skin = Pick(SkinTones),
            eyes = Pick(EyeColors),
            hair = PickName(feminine ? LongHair : ShortHair),
            hairColor = Pick(HairColors),
            top = PickName(Tops),
            topColor = Pick(ClothColors),
            bottom = PickName(feminine ? Skirts : Trousers),
            bottomColor = Pick(BottomColors),
            shoes = Random.value < 0.6f ? "shoes_sneakers" : "shoes_boots",
            shoesColor = Pick(ShoeColors),
            head = Random.value < 0.2f ? PickName(Hats) : "",
            headColor = Pick(ClothColors)
        };

        // เอี๊ยม = กางเกงสีเดียวกัน / หมวกฟาง = สีฟาง
        if (look.top == "top_overalls")
        {
            look.bottom = "bottom_pants";
            look.topColor = look.bottomColor;
        }
        if (look.head == "head_straw") look.headColor = Hex("E3B86A");
        return look;
    }

    private void Update()
    {
        if (customer == null || visual == null) return;

        bool walking = customer.State == CustomerState.WalkingToSeat || customer.State == CustomerState.Leaving;
        if (!walking)
        {
            visual.SetPose(DirectionToTable(), 0f, true);
            lastPosition = transform.position;
            return;
        }

        // ลูกค้าขยับใน FixedUpdate บางเฟรมจึงไม่ขยับ รอสักพักก่อนถือว่าหยุดเดิน
        Vector2 position = transform.position;
        Vector2 delta = position - lastPosition;
        lastPosition = position;
        if (delta.sqrMagnitude > 0.000001f)
        {
            stillTime = 0f;
            facing = FourWay(delta, facing);
        }
        else
        {
            stillTime += Time.deltaTime;
        }
        visual.SetPose(facing, stillTime < 0.1f ? WalkFps : 0f, false);
    }

    private Vector2Int DirectionToTable()
    {
        Table table = customer.Seat != null ? customer.Seat.Table : null;
        if (table == null) return Vector2Int.down;

        Collider2D tableCollider = table.GetComponentInChildren<Collider2D>();
        Vector2 center = tableCollider != null ? (Vector2)tableCollider.bounds.center : (Vector2)table.transform.position;
        return FourWay(center - (Vector2)transform.position, Vector2Int.down);
    }

    // แกนที่ยาวกว่าชนะ / ใกล้เคียงกัน = คงแกนเดิม (เดินเฉียงแล้วภาพไม่กะพริบสลับทิศ)
    private static Vector2Int FourWay(Vector2 delta, Vector2Int current)
    {
        float x = Mathf.Abs(delta.x);
        float y = Mathf.Abs(delta.y);
        if (x < 0.0001f && y < 0.0001f) return current;

        bool horizontal = current.x != 0 ? x * 1.3f >= y : x > y * 1.3f;
        if (horizontal) return delta.x >= 0f ? Vector2Int.right : Vector2Int.left;
        return delta.y >= 0f ? Vector2Int.up : Vector2Int.down;
    }

    private static string PickName(string[] names)
    {
        return names[Random.Range(0, names.Length)];
    }

    private static Color Pick(string[] colors)
    {
        return Hex(colors[Random.Range(0, colors.Length)]);
    }

    private static Color Hex(string value)
    {
        return ColorUtility.TryParseHtmlString("#" + value, out Color color) ? color : Color.white;
    }
}
