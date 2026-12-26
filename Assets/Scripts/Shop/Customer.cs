using System.Collections.Generic;
using TMPro;
using UnityEngine;

// สถานะของลูกค้า
public enum CustomerState
{
    WalkingToSeat,  // เดินจากประตูไปที่นั่ง
    Ordering,       // นั่งแล้ว กำลังเลือกเมนู
    WaitingForFood, // สั่งแล้ว รออาหาร (ผู้เล่นกด E เพื่อเสิร์ฟ)
    Eating,         // กำลังกิน
    Leaving,        // เดินออกจากร้าน
    Asking          // [2.4b] ถามหาเมนูนิยมที่ร้านไม่มี รอผู้เล่นกด E แนะนำเมนูวันนี้ (เพิ่มต่อท้ายเท่านั้น)
}

// เหตุผลที่ลูกค้าออกจากร้าน (ใช้ในสรุปวันและชื่อเสียงขั้น 2.6)
public enum CustomerLeaveReason
{
    Finished,     // กินเสร็จ จ่ายเงินแล้ว
    NoFoodLeft,   // ไม่มีเมนูเหลือให้สั่ง
    OutOfPatience,// รอนานเกินไป
    ShopClosed,   // ร้านปิดระหว่างที่ยังอยู่ (ถูกเก็บออกทันที)
    SoldOutPolite // [15 ธ.ค. S4] จานที่สั่งทำให้ไม่ได้แล้ว และไม่เหลือเมนูอื่น = กลับบ้านอย่างสุภาพ (ไม่นับว่าไม่พอใจ)
}

// [2.4b] ลูกค้าสั่งอาหารแบบไหน (CustomerManager.TryPickOrder คืนค่านี้ ใช้คิดความพอใจ)
public enum CustomerOrderKind
{
    None,       // ไม่มีอะไรเหลือให้สั่ง
    Normal,     // สั่งจานปกติ
    Popular,    // ได้สั่งเมนูนิยมของวันนี้
    Substitute, // ถามหาเมนูนิยมที่ไม่มี แล้วเปลี่ยนมากินเมนูวันนี้ตามที่ผู้เล่นแนะนำ
    Asking      // ถามหาเมนูนิยมที่ไม่มี (ยังไม่ได้สั่ง รอผู้เล่นแนะนำ)
}

// [2.4b] อารมณ์หลังกินเสร็จ (ใช้คิดความพอใจ)
public enum CustomerMood
{
    None,  // ยังไม่ได้กิน
    Loved, // ชอบมาก
    Good,  // อร่อยดี
    Meh    // เฉยๆ
}

// ลูกค้า 1 คน: เดินไปที่นั่ง → สั่งอาหารจากเมนูประจำวัน → รอ → (ผู้เล่นกด E เสิร์ฟ + จ่ายเงิน) → กิน → เดินออก
// [2.5] กด E ตอนมีจานที่สั่งในกระเป๋ามากกว่า 1 คุณภาพ = เปิดแถบเลือกคุณภาพ (ServePicker) เหนือหัว
// [v2] ตัวเลือก = แบบ × คุณภาพ (เช่น Salmon · Perfect / Tilapia · OK) มีตัวเลือกเดียว = เสิร์ฟทันที
// [2.5 รอบ 2] ถือจานที่ลูกค้าสั่ง + E = เสิร์ฟจานในมือ / ถือจานอื่น = แจ้งเตือน / ไม่มีจานเลย = บอกให้ไปทำที่เตา
// [2.4b] บางคนถามหาเมนูนิยมที่ร้านไม่มี → ผู้เล่นกด E แนะนำเมนูวันนี้ → ลูกค้าเปลี่ยนจาน → รอ → เสิร์ฟ → กิน → อารมณ์หลังกิน
// ถ้ารอนานเกินไป หรือไม่มีเมนูเหลือ จะเดินออกเลย
// ได้อาหารแล้ว = ไม่นับเป็นลูกค้าที่ร้านต้องรอ (ร้านปิดได้ทันทีหลังเสิร์ฟคนสุดท้าย ส่วนลูกค้าจะกินจนเสร็จแล้วเดินออกทีหลัง)
// ต้องมี Collider2D แบบ Trigger (ให้ผู้เล่นกด E ได้) และ Rigidbody2D แบบ Kinematic บนตัวเดียวกัน
// [19 ธ.ค. S5] ลูกค้าหิวพิเศษ (CustomerManager สุ่มตอนเข้าร้าน ผู้เล่นไม่รู้ล่วงหน้า): กินจานแรกเสร็จ = จ่ายเงินจานแรกทันที
//   แล้วขึ้น "Still hungry! One more..." สั่งจานที่ 2 (ไม่เอาจานเดิมถ้ายังมีจานอื่น) เวลารอเริ่มใหม่เต็ม / จาน "ระหว่างรอ" ได้คนละครั้งตลอดการมา
//   จานที่ 2 คิดอารมณ์ เงิน ชื่อเสียงแยกจากจานแรก / ร้านปิดหรือไม่เหลือเมนู = กลับบ้านแบบกินเสร็จตามปกติ
// CustomerManager เป็นคนสร้างลูกค้าและเรียก Init
public class Customer : MonoBehaviour, IInteractable
{
    [Header("Movement")]
    [Tooltip("ความเร็วเดิน (หน่วยต่อวินาที)")]
    [Min(0.1f)] [SerializeField] private float moveSpeed = 2.5f;

    [Tooltip("ตอนเดินออกจากร้าน เดินเร็วกว่าปกติกี่เท่า")]
    [Min(0.1f)] [SerializeField] private float leaveSpeedMultiplier = 1.6f;

    [Tooltip("ระยะที่ถือว่าถึงจุดแล้ว")]
    [Min(0.01f)] [SerializeField] private float arriveDistance = 0.05f;

    [Header("Seated Blocker")]
    [Tooltip("[13 ธ.ค. รอบ 5 ผู้ใช้] ลูกค้านั่งที่โต๊ะแล้ว (คิด / ถาม / รอ / กิน) = กันทางผู้เล่น เดินทะลุไม่ได้\n" +
             "ตอนเดินเข้า/ออกจากร้านไม่กันทาง (ไม่ขวางผู้เล่นกลางทาง)")]
    [SerializeField] private bool blockWhenSeated = true;

    [Tooltip("ขนาดตัวกันทางตอนนั่ง (หน่วยโลก 1 = 1 ช่อง) บริเวณเท้า แบบเดียวกับผู้เล่น")]
    [SerializeField] private Vector2 seatedBlockerSize = new Vector2(0.6f, 0.4f);

    [Tooltip("ตำแหน่งตัวกันทางจากกลางตัวลูกค้า (หน่วยโลก)")]
    [SerializeField] private Vector2 seatedBlockerOffset = new Vector2(0f, -0.2f);

    [Header("Timing (seconds)")]
    [Tooltip("เวลาคิดก่อนสั่ง หลังนั่งลง")]
    [Min(0f)] [SerializeField] private float thinkTime = 1.5f;

    [Tooltip("เวลารออาหารต่ำสุด")]
    [Min(1f)] [SerializeField] private float minPatience = 35f;

    [Tooltip("เวลารออาหารสูงสุด")]
    [Min(1f)] [SerializeField] private float maxPatience = 50f;

    [Tooltip("[v2] เวลารอที่บวกเพิ่ม เมื่อผู้เล่นกด E แนะนำเมนูให้ลูกค้าที่ถามหาเมนูนิยม (ชดเชยเวลาที่ใช้เดินไปคุย) / 0 = ไม่บวก")]
    [Min(0f)] [SerializeField] private float recommendPatienceBonus = 20f;

    [Tooltip("เวลากิน")]
    [Min(0f)] [SerializeField] private float eatDuration = 5f;

    [Header("References")]
    [Tooltip("ข้อความลอยเหนือหัว (TextMeshPro แบบ 3D ไม่ใช่ UI)")]
    [SerializeField] private TMP_Text bubbleText;

    [Tooltip("รูปตัวลูกค้า (ใช้สุ่มสีให้แต่ละคนต่างกัน)")]
    [SerializeField] private SpriteRenderer bodyRenderer;

    [Header("Look")]
    [Tooltip("สุ่มสีตัวลูกค้าตอนเกิด (ใช้แยกแต่ละคนระหว่างยังไม่มีสไปรต์จริง)")]
    [SerializeField] private bool randomizeColor = true;

    [Tooltip("ความกว้างข้อความเหนือหัวสูงสุด (ช่อง) ยาวกว่านี้ตัดขึ้นบรรทัดใหม่")]
    [Min(1f)] [SerializeField] private float bubbleMaxWidth = 3.4f;

    [Header("Text")]
    [SerializeField] private string thinkingText = "...";
    [SerializeField] private string soldOutText = "Nothing left...";
    [SerializeField] private string impatientLeaveText = "Too slow!";
    [SerializeField] private string eatingText = "Yum!";
    [SerializeField] private string happyLeaveText = "Thanks!";
    [SerializeField] private string shopClosedText = "Closed already?";

    [Tooltip("ข้อความตอนได้กินเมนูนิยม")]
    [SerializeField] private string popularEatingText = "So good!!";

    [Tooltip("ลูกค้าถามหาเมนูนิยม ({0} = ชื่อเมนู หรือคำใบ้ถ้ายังไม่รู้สูตร)")]
    [SerializeField] private string askFormat = "Got {0}?";

    [Tooltip("ข้อความของผู้เล่นตอนแนะนำเมนูวันนี้ (แสดงที่แจ้งเตือน) {0} = ชื่อเมนูที่ลูกค้าถามหา")]
    [SerializeField] private string recommendFormat = "Sorry, no {0} today. Try our menu, it's tasty!";

    [Tooltip("ลูกค้าตอบตกลงเปลี่ยนจาน ({0} = จานใหม่)")]
    [SerializeField] private string acceptFormat = "OK, I'll try {0}!";

    [Tooltip("แสดงข้อความตอบตกลงกี่วินาที ก่อนกลับไปแสดงชื่อจานและเวลา")]
    [Min(0f)] [SerializeField] private float acceptTextDuration = 1.5f;

    [Header("Mood text (after eating)")]
    [SerializeField] private string lovedLeaveText = "Loved it!!";
    [SerializeField] private string goodLeaveText = "Tasty, thanks!";
    [SerializeField] private string mehLeaveText = "It was okay.";

    [Tooltip("ข้อความแจ้งเตือนตอนเสิร์ฟไม่ได้ ({0} = ชื่อเมนู)")]
    [SerializeField] private string cannotServeFormat = "Can't serve {0} right now.";

    [Header("Chef's Choice (15 Dec)")]
    [Tooltip("[15 ธ.ค. S3] เสิร์ฟจานคนละประเภท (\"ระหว่างรอ\") แล้วลูกค้าได้เวลารอเพิ่มกี่วินาที (หลอดเวลายืดตาม)")]
    [Min(0f)] [SerializeField] private float whileWaitingPatienceBonus = 20f;

    [Tooltip("ลูกค้ารับจานคนละประเภทไว้ระหว่างรอ (ร้านเลี้ยง ไม่เก็บเงิน)")]
    [SerializeField] private string whileWaitingText = "Ooh, something while I wait! Thank you!";

    [Tooltip("[15 ธ.ค. ผู้ใช้] รับจาน \"ระหว่างรอ\" เฉพาะตอนรอมานานแล้ว: ความอดทนเหลือน้อยกว่าสัดส่วนนี้ (0.5 = ไม่ถึงครึ่ง)")]
    [Range(0f, 1f)] [SerializeField] private float whileWaitingAcceptBelow = 0.5f;

    [Tooltip("ยังไม่ได้รอนาน = ปฏิเสธจาน \"ระหว่างรอ\" อย่างสุภาพ (จานไม่หาย)")]
    [SerializeField] private string whileWaitingDeclineText = "I'm fine, thanks! Just my order.";

    [Tooltip("[15 ธ.ค. ผู้ใช้] ลูกค้าไม่รับจานแทน (จานไม่หาย ความอดทนลดลง)")]
    [SerializeField] private string chefsChoiceRefuseText = "That's not what I ordered...";

    [Tooltip("[19 ธ.ค. ผู้ใช้] ปฏิเสธจานแทนไปแล้ว เสิร์ฟจานแทนอีก (จานไหนก็ได้) = ปฏิเสธทุกครั้ง ({0} = จานที่สั่ง)")]
    [SerializeField] private string waitForOrderFormat = "I'll just wait for my {0}.";

    [Tooltip("[15 ธ.ค. ผู้ใช้] เงินที่ได้ แสดงในฟองตอนลูกค้าลุกจากเก้าอี้ ({0} = เงินรวมทิป)")]
    [SerializeField] private string paidFormat = "<color=#FFD966>+{0}</color>";

    [Tooltip("เสิร์ฟจานคนละประเภทซ้ำ (ได้คนละ 1 จาน) = ลูกค้าปฏิเสธ")]
    [SerializeField] private string stillWaitingText = "I'm still waiting for my order.";

    [Tooltip("[15 ธ.ค. S4] จานที่สั่งทำให้ไม่ได้แล้ว ลูกค้าเปลี่ยนเมนูเอง ({0} = เมนูใหม่)")]
    [SerializeField] private string soldOutSwitchFormat = "Oh, sold out? Then I'll have the {0}!";

    [Tooltip("[15 ธ.ค. S4] จานที่สั่งทำให้ไม่ได้ และไม่เหลือเมนูอื่น = กลับบ้านอย่างสุภาพ")]
    [SerializeField] private string soldOutPoliteText = "No worries, I'll come back another day!";

    [Tooltip("ได้จานแทนแล้วชอบมาก (ข้อความตอนกินเสร็จ)")]
    [SerializeField] private string chefsChoiceLovedText = "I didn't order this... but wow!";

    [Tooltip("ได้จานแทนที่แพงกว่า แล้วชอบมาก = ยอมจ่ายเต็ม (ข้อความตอนกิน)")]
    [SerializeField] private string worthItText = "Worth every coin!";

    [Tooltip("แจ้งผู้เล่นตอนร้านเลี้ยงส่วนต่าง ({0} = ราคาที่ลูกค้าจ่าย, {1} = ชื่อเสียงที่ได้เพิ่ม)")]
    [SerializeField] private string treatNoticeFormat = "On the house! They paid {0} for their order. Reputation +{1}.";

    [Tooltip("[2.5] ไม่มีจานนี้ทั้งในมือและในกระเป๋า ({0} = ชื่อเมนู)")]
    [SerializeField] private string cookFirstFormat = "Cook {0} at the stove first.";

    [Header("Extra Hungry (19 Dec S5)")]
    [Tooltip("ข้อความตอนกินจานแรกเสร็จแล้วจะสั่งจานที่ 2 (ต่อท้ายข้อความอารมณ์ + เงิน)")]
    [SerializeField] private string stillHungryText = "Still hungry! One more...";

    [Tooltip("เวลาคิดก่อนสั่งจานที่ 2 (วินาที) ให้ผู้เล่นอ่านฟองเงินกับข้อความทัน")]
    [Min(0f)] [SerializeField] private float secondOrderThinkTime = 2.5f;

    // ---------- สถานะ ----------

    public CustomerState State { get; private set; } = CustomerState.WalkingToSeat;

    // เมนูที่สั่ง (null = ยังไม่ได้สั่ง)
    public RecipeData Order { get; private set; }

    // [2.4b] สั่งแบบไหน (ปกติ / เมนูนิยม / จำใจสั่งจานแทน)
    public CustomerOrderKind OrderKind { get; private set; } = CustomerOrderKind.None;

    // [2.4b] ความพอใจของลูกค้าคนนี้ (ตั้งตอนได้อาหาร / ไม่ได้กิน = 0) ขั้น 2.6 ใช้คิดเงินและชื่อเสียง
    public float Satisfaction { get; private set; }

    // [2.4b] อารมณ์หลังกิน (สุ่มตอนได้อาหาร แสดงตอนกินเสร็จ)
    public CustomerMood Mood { get; private set; } = CustomerMood.None;

    // [2.4b] เมนูนิยมที่ถามหา (เฉพาะคนที่ถามหา)
    public RecipeData AskedFor { get; private set; }

    // [2.5] คุณภาพจานที่ได้ (ตั้งตอนเสิร์ฟ)
    public DishQuality ServedQuality { get; private set; } = DishQuality.Good;

    // [v2] ไอเทมจานที่ได้จริง (จานแม่ หรือจานแบบ เช่น "Sushi (Salmon)") ใช้คิดเงิน
    public ItemData ServedItem { get; private set; }

    // [15 ธ.ค. S2] ได้จานแทน (ประเภทเดียวกับที่สั่ง แต่ไม่ใช่จานที่สั่ง)
    public bool ServedChefsChoice { get; private set; }

    // [15 ธ.ค. S2] ชื่อเสียงที่ได้เพิ่มจากลูกค้าคนนี้ (ร้านเลี้ยงส่วนต่าง) CustomerManager.ReportPaid บวกให้
    public int BonusReputation { get; private set; }

    // [15 ธ.ค. S3] ได้จาน "ระหว่างรอ" ไปแล้ว (ได้คนละ 1 จาน)
    public bool HadWhileWaitingDish { get; private set; }

    // [15 ธ.ค. S2] จานแทนเป็นเมนูนิยม หรือดาวสูงกว่าที่สั่ง
    private bool chefsChoiceUpgrade;

    // [19 ธ.ค. ผู้ใช้เลือกแบบ ข] ปฏิเสธจานแทนไปแล้วสำหรับออเดอร์นี้ = รอแต่จานที่สั่ง (ไม่สุ่มใหม่ กันเสิร์ฟซ้ำจนผ่าน)
    // ล้างเมื่อเริ่มออเดอร์ใหม่ (สั่งครั้งแรก / จานที่ 2 / เปลี่ยนเมนูเพราะของหมด)
    private bool refusedChefsChoice;

    // [15 ธ.ค. ผู้ใช้] จ่ายเงินตอนลุกจากเก้าอี้ (คิดราคาไว้ตอนเสิร์ฟ จ่ายจริงตอนกินเสร็จ)
    private bool paymentOwed;
    private int owedPrice;
    private int owedTip;

    // [โต๊ะหรู 14 ธ.ค.] ข้อมูลโต๊ะที่นั่งอยู่ (หาจากเก้าอี้ขึ้นไปหาโต๊ะที่เป็นเฟอร์นิเจอร์) null = ไม่มีที่นั่ง / โต๊ะไม่ใช่เฟอร์นิเจอร์
    public FurnitureData SeatTableData
    {
        get
        {
            if (Seat == null)
            {
                return null;
            }

            PlacedFurniture piece = Seat.GetComponentInParent<PlacedFurniture>();
            return piece != null ? piece.Data : null;
        }
    }

    // [19 ธ.ค. S5] ลูกค้าหิวพิเศษ (CustomerManager ตั้งตอนเข้าร้าน) / จานที่เท่าไรของการมาครั้งนี้ (1 หรือ 2)
    public bool IsExtraHungry { get; private set; }
    public int MealNumber { get; private set; } = 1;

    // จะสั่งจานที่ 2 ต่อหลังกินจานนี้ (CustomerManager ใช้ตัดสินว่ายังต้องรอลูกค้าคนนี้อยู่ ร้านยังไม่ปิด)
    public bool WillOrderAgain => IsExtraHungry && MealNumber == 1;

    // จานแรกที่กินไปแล้ว (ใช้เลี่ยงสั่งซ้ำ)
    private RecipeData firstMeal;

    // สั่งไปแล้วหรือยัง (ใช้ให้ CustomerManager นับลูกค้าที่ยังไม่ได้สั่ง)
    public bool HasOrdered { get; private set; }

    // ยังต้องการผู้เล่นอยู่ไหม (ยังไม่ได้อาหาร) ลูกค้าที่ได้อาหารแล้วหรือกำลังเดินออกไม่นับ
    public bool NeedsService =>
        State == CustomerState.WalkingToSeat ||
        State == CustomerState.Ordering ||
        State == CustomerState.Asking ||
        State == CustomerState.WaitingForFood;

    // ความอดทนที่เหลือ 0–1 (ใช้แสดงผล)
    public float PatienceRatio => patienceMax > 0f ? Mathf.Clamp01(patienceLeft / patienceMax) : 0f;

    public Seat Seat { get; private set; }

    // [2.5] ข้อความเหนือหัว (ServePicker ใช้หาว่าคลิกโดนตัวเลือกไหน)
    public TMP_Text BubbleText => bubbleText;

    private CustomerManager manager;
    private Vector3 exitPosition;

    // [20 ธ.ค. ค่ำ] ประตูที่เดินทะลุเข้าออก (null = แบบเดิม เกิดและหายที่จุดในร้าน)
    // [21 ธ.ค.] เสียงเปิดประตูดังเฉพาะตอนลูกค้าเข้า (ตอนออกเงียบ ให้ผู้เล่นโฟกัสคนที่เข้ามา)
    private DoorPassage door;
    private Rigidbody2D rb;
    private Color bubbleBaseColor = Color.white;
    private WorldTextPaper paper;

    private readonly List<Vector3> path = new List<Vector3>();
    private int pathIndex;

    private float timer;
    private float patienceLeft;
    private float patienceMax;
    private float acceptTextTimer;
    private CustomerLeaveReason leaveReason;
    private bool finished;

    // [13 ธ.ค. รอบ 5] ตัวกันทางตอนนั่ง (ลูกชื่อ "SeatedBlocker" สร้างตอน Awake / ไม่ใช่ Trigger)
    private BoxCollider2D seatedBlocker;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Kinematic;
        }

        Collider2D col = GetComponent<Collider2D>();
        if (col == null)
        {
            Debug.LogWarning($"Customer '{name}': Needs a Collider2D (Is Trigger) so the player can serve with E.", this);
        }
        else
        {
            col.isTrigger = true;
        }

        if (bubbleText != null)
        {
            // [22 ธ.ค.] กระดาษใต้ข้อความ (เปลี่ยนสีตัวหนังสือเป็นน้ำตาลเข้มด้วย จึงต้องมาก่อนจำสี)
            paper = WorldTextPaper.Ensure(bubbleText, bubbleMaxWidth);
            bubbleBaseColor = bubbleText.color;
        }

        // [23 ธ.ค.] มีภาพคนแล้ว = สุ่มหน้าตาและเสื้อผ้า / ไม่มีภาพ = กล่องสุ่มสีแบบเดิม
        if (!CustomerVisual.TryAttach(this, bodyRenderer, bubbleText) && randomizeColor && bodyRenderer != null)
        {
            bodyRenderer.color = Color.HSVToRGB(Random.value, 0.45f, 0.95f);
        }

        CreateSeatedBlocker();
    }

    // [13 ธ.ค. รอบ 5] สร้างตัวกันทางตอนนั่ง (ปิดไว้ก่อน เปิดเมื่อนั่งลง)
    // อยู่บนลูก ไม่ใช่ตัวเอง: ระบบอื่นที่หา Collider2D ของลูกค้า (Trigger สำหรับกด E) จะยังเจอตัวเดิม
    private void CreateSeatedBlocker()
    {
        if (!blockWhenSeated)
        {
            return;
        }

        GameObject blockerGo = new GameObject("SeatedBlocker");
        blockerGo.layer = gameObject.layer;
        blockerGo.transform.SetParent(transform, false);
        seatedBlocker = blockerGo.AddComponent<BoxCollider2D>();
        seatedBlocker.isTrigger = false;

        Vector3 scale = transform.lossyScale;
        float sx = Mathf.Max(0.0001f, Mathf.Abs(scale.x));
        float sy = Mathf.Max(0.0001f, Mathf.Abs(scale.y));
        seatedBlocker.size = new Vector2(seatedBlockerSize.x / sx, seatedBlockerSize.y / sy);
        seatedBlocker.offset = new Vector2(seatedBlockerOffset.x / sx, seatedBlockerOffset.y / sy);
        seatedBlocker.enabled = false;
    }

    // [13 ธ.ค. รอบ 5] เปิดตัวกันทางเฉพาะตอนนั่งอยู่ (ไม่ได้เดินเข้า/เดินออก)
    private void UpdateSeatedBlocker()
    {
        if (seatedBlocker == null)
        {
            return;
        }

        bool seated = State != CustomerState.WalkingToSeat && State != CustomerState.Leaving && !finished;
        if (seatedBlocker.enabled != seated)
        {
            seatedBlocker.enabled = seated;
        }
    }

    // CustomerManager เรียกหลังสร้าง: ตั้งที่นั่ง จุดทางออก แล้วเริ่มเดิน
    // [20 ธ.ค. ค่ำ] frontDoor != null = เกิดในช่องประตู เดินเข้ามาที่จุด exit (ในร้านหน้าประตู) ก่อน แล้วค่อยไปที่นั่ง
    public void Init(CustomerManager owner, Seat seat, Vector3 exit, DoorPassage frontDoor = null)
    {
        manager = owner;
        Seat = seat;
        exitPosition = exit;
        door = frontDoor;

        SetBubble(thinkingText);
        State = CustomerState.WalkingToSeat;
        Vector3 seatPosition = seat != null ? seat.SitPosition : transform.position;

        if (door != null)
        {
            door.PlayOpenSound();
            // ช่องประตูเป็นผนัง หาเส้นทางไม่ได้ จึงหาเส้นทางจากจุดหน้าประตูในร้าน แล้วเดินตรงจากช่องประตูไปจุดนั้นก่อน
            StartPathFrom(exitPosition, seatPosition);
            path.Insert(0, exitPosition);
        }
        else
        {
            StartPathTo(seatPosition);
        }
    }

    private void Update()
    {
        UpdateSeatedBlocker();

        switch (State)
        {
            case CustomerState.Ordering:
                timer -= Time.deltaTime;
                if (timer <= 0f)
                {
                    ChooseOrder();
                }
                break;

            case CustomerState.Asking:
                patienceLeft -= Time.deltaTime;
                UpdateAskingBubble();
                if (patienceLeft <= 0f)
                {
                    GiveUp();
                }
                break;

            case CustomerState.WaitingForFood:
                patienceLeft -= Time.deltaTime;
                if (acceptTextTimer > 0f) acceptTextTimer -= Time.deltaTime;
                UpdateWaitingBubble();
                if (patienceLeft <= 0f)
                {
                    GiveUp();
                }
                break;

            case CustomerState.Eating:
                timer -= Time.deltaTime;
                if (timer <= 0f)
                {
                    FinishMeal();
                }
                break;
        }
    }

    private void FixedUpdate()
    {
        if (State != CustomerState.WalkingToSeat && State != CustomerState.Leaving)
        {
            return;
        }

        if (pathIndex >= path.Count)
        {
            OnPathFinished();
            return;
        }

        Vector2 current = rb != null ? rb.position : (Vector2)transform.position;
        Vector2 target = path[pathIndex];
        float speed = State == CustomerState.Leaving ? moveSpeed * leaveSpeedMultiplier : moveSpeed;
        Vector2 next = Vector2.MoveTowards(current, target, speed * Time.fixedDeltaTime);

        if (rb != null) rb.MovePosition(next);
        else transform.position = next;

        if (Vector2.Distance(next, target) <= arriveDistance)
        {
            pathIndex++;
        }
    }

    // ---------- เดิน ----------

    private void StartPathTo(Vector3 destination)
    {
        StartPathFrom(transform.position, destination);
    }

    // [20 ธ.ค. ค่ำ] หาเส้นทางจากจุดที่กำหนด (ใช้ตอนเกิดในช่องประตู ซึ่งเป็นช่องผนังที่หาเส้นทางไม่ได้)
    private void StartPathFrom(Vector3 from, Vector3 destination)
    {
        path.Clear();
        pathIndex = 0;

        bool found = GridPathfinder.Instance != null && GridPathfinder.Instance.FindPath(from, destination, path);
        if (!found)
        {
            // หาเส้นทางไม่ได้: เดินตรงไปเลย (จะทะลุของ แต่เกมไม่ค้าง)
            Debug.LogWarning($"Customer '{name}': No path to {destination}. Walking straight.", this);
            path.Clear();
            path.Add(destination);
        }
    }

    private void OnPathFinished()
    {
        if (State == CustomerState.WalkingToSeat)
        {
            State = CustomerState.Ordering;
            timer = thinkTime;
            SetBubble(thinkingText);
        }
        else if (State == CustomerState.Leaving && !finished)
        {
            finished = true;
            if (manager != null)
            {
                manager.ReportLeft(this, leaveReason);
            }
            Destroy(gameObject);
        }
    }

    // [19 ธ.ค. S5] CustomerManager ตั้งตอนเข้าร้าน (หรือเมนู Debug)
    public void SetExtraHungry(bool hungry)
    {
        if (MealNumber != 1)
        {
            return;
        }
        IsExtraHungry = hungry;
    }

    // ---------- สั่ง / รอ / กิน ----------

    private void ChooseOrder()
    {
        // [19 ธ.ค. S5] จานที่ 2 ของลูกค้าหิวพิเศษ: ไม่ถามหาเมนูนิยม / ไม่เหลือเมนู = กลับบ้านแบบกินเสร็จ (ได้กินจานแรกแล้ว ไม่นับไม่พอใจ)
        if (MealNumber == 2)
        {
            RecipeData next = null;
            CustomerOrderKind nextKind = manager != null ? manager.TryPickSecondOrder(this, firstMeal, out next) : CustomerOrderKind.None;
            if (nextKind == CustomerOrderKind.None || next == null)
            {
                Debug.Log($"Customer '{name}': Wanted a second dish but nothing is left. Leaving happy.");
                SetBubble(happyLeaveText);
                Leave(CustomerLeaveReason.Finished);
                return;
            }

            StartWaiting(next, nextKind);
            Debug.Log($"Customer '{name}': Second order {next.recipeName} ({nextKind}, patience {patienceMax:0}s).");
            return;
        }

        RecipeData recipe = null;
        RecipeData wanted = null;
        CustomerOrderKind kind = manager != null ? manager.TryPickOrder(this, out recipe, out wanted) : CustomerOrderKind.None;

        // ถามหาเมนูนิยมที่ร้านไม่มี: ยังไม่นับว่าสั่ง รอผู้เล่นกด E (ความอดทนเริ่มนับตั้งแต่ตอนนี้)
        if (kind == CustomerOrderKind.Asking && wanted != null)
        {
            OrderKind = kind;
            AskedFor = wanted;
            StartPatience();
            State = CustomerState.Asking;
            UpdateAskingBubble();
            Debug.Log($"Customer '{name}': Asking for {wanted.recipeName} (patience {patienceMax:0}s).");
            return;
        }

        HasOrdered = true;

        if (kind == CustomerOrderKind.None || recipe == null)
        {
            OrderKind = CustomerOrderKind.None;
            SetBubble(soldOutText);
            Leave(CustomerLeaveReason.NoFoodLeft);
            return;
        }

        StartWaiting(recipe, kind);
        Debug.Log($"Customer '{name}': Ordered {recipe.recipeName} ({kind}, patience {patienceMax:0}s).");
    }

    // [2.4b] ผู้เล่นกด E ที่ลูกค้าที่ถามหาเมนูนิยม: ขอโทษแล้วแนะนำเมนูวันนี้ ลูกค้าเปลี่ยนจาน คืนค่า true ถ้าสำเร็จ
    public bool RecommendTodaysMenu()
    {
        if (State != CustomerState.Asking)
        {
            return false;
        }

        string askedName = GetAskedName();
        NotificationUI.Post(string.Format(recommendFormat, askedName));

        RecipeData recipe = null;
        CustomerOrderKind kind = manager != null ? manager.TryPickSubstitute(this, out recipe) : CustomerOrderKind.None;
        HasOrdered = true;

        if (kind == CustomerOrderKind.None || recipe == null)
        {
            // ระหว่างรอ เมนูอื่นหมดไปแล้ว
            OrderKind = CustomerOrderKind.None;
            SetBubble(soldOutText);
            Leave(CustomerLeaveReason.NoFoodLeft);
            return false;
        }

        StartWaiting(recipe, kind);

        // [v2] ผู้เล่นมาขอโทษแล้ว = ลูกค้าใจเย็นลง ได้เวลารอเพิ่ม (หลอดเวลายืดตาม)
        if (recommendPatienceBonus > 0f)
        {
            patienceLeft += recommendPatienceBonus;
            patienceMax += recommendPatienceBonus;
            UpdateWaitingBubble();
        }

        acceptTextTimer = acceptTextDuration;
        SetBubble(string.Format(acceptFormat, recipe.recipeName));
        Debug.Log($"Customer '{name}': Asked for {AskedFor?.recipeName}, switched to {recipe.recipeName} ({patienceLeft:0}s patience left).");
        return true;
    }

    // เริ่มนับความอดทน (ครั้งเดียวต่อคน ถามหาแล้วเปลี่ยนจาน = นับต่อจากเดิม ไม่รีเซ็ต แต่ได้ Recommend Patience Bonus เพิ่ม)
    private void StartPatience()
    {
        if (patienceMax > 0f)
        {
            return;
        }

        patienceMax = Random.Range(Mathf.Min(minPatience, maxPatience), Mathf.Max(minPatience, maxPatience));
        patienceLeft = patienceMax;
    }

    private void StartWaiting(RecipeData recipe, CustomerOrderKind kind)
    {
        Order = recipe;
        OrderKind = kind;
        refusedChefsChoice = false;
        StartPatience();
        State = CustomerState.WaitingForFood;
        UpdateWaitingBubble();
    }

    // ชื่อเมนูที่ถามหา: รู้สูตรแล้ว = ชื่อจริง / ยังไม่รู้ = คำใบ้ (เช่น "that Japanese dessert")
    private string GetAskedName()
    {
        if (AskedFor == null)
        {
            return "it";
        }

        return PopularDishes.Instance != null ? PopularDishes.Instance.GetRequestName(AskedFor) : AskedFor.recipeName;
    }

    private void UpdateAskingBubble()
    {
        if (bubbleText == null)
        {
            return;
        }

        bubbleText.text = $"{string.Format(askFormat, GetAskedName())}\n[E]";
        bubbleText.color = bubbleBaseColor;

        // [22 ธ.ค. ผู้ใช้เลือกแบบ 2] เวลาที่เหลือ = หลอดสีใต้ข้อความ (แทนตัวเลขวินาที)
        if (paper != null) paper.Set(PatienceRatio < WorldTextPaper.UrgentBelow ? WorldPaperTone.Urgent : WorldPaperTone.Asking, PatienceRatio, false);
    }

    private void UpdateWaitingBubble()
    {
        if (bubbleText == null || Order == null)
        {
            return;
        }

        // ยังแสดงข้อความตอบตกลงเปลี่ยนจานอยู่
        if (acceptTextTimer > 0f)
        {
            bubbleText.color = bubbleBaseColor;
            return;
        }

        // [22 ธ.ค.] เมนูนิยม = ดาวทองมุมกระดาษ (แทนเครื่องหมายหน้าชื่อ) / เวลา = หลอดสี (แทนตัวเลขวินาที)
        string text = Order.recipeName;

        // [2.5] แถบเลือกคุณภาพเปิดอยู่สำหรับลูกค้าคนนี้
        ServePicker picker = ServePicker.Instance;
        if (picker != null && picker.IsOpenFor(this))
        {
            text += "\n" + picker.GetLine(this);
        }

        bubbleText.text = text;
        bubbleText.color = bubbleBaseColor;
        if (paper != null)
        {
            paper.Set(PatienceRatio < WorldTextPaper.UrgentBelow ? WorldPaperTone.Urgent : WorldPaperTone.Normal, PatienceRatio,
                OrderKind == CustomerOrderKind.Popular);
        }
    }

    // [2.5] วาดข้อความเหนือหัวใหม่ (ServePicker เรียกตอนเปิด/ปิด/เลื่อนตัวเลือก)
    public void RefreshBubble()
    {
        if (State == CustomerState.WaitingForFood)
        {
            UpdateWaitingBubble();
        }
    }

    private void GiveUp()
    {
        Debug.Log($"Customer '{name}': Waited too long for {(Order != null ? Order.recipeName : AskedFor?.recipeName)}. Leaving.");
        if (manager != null && Order != null)
        {
            manager.ReleasePending(Order);
        }

        SetBubble(impatientLeaveText);
        Leave(CustomerLeaveReason.OutOfPatience);
    }

    // เสิร์ฟจานจากกระเป๋าให้ลูกค้าคนนี้ ใช้จานคุณภาพดีที่สุดที่มี คืนค่า true ถ้าสำเร็จ
    public bool TryServe()
    {
        return TryServe(null);
    }

    // [2.5] เสิร์ฟจานจากกระเป๋าด้วยคุณภาพที่เลือก (null = ดีที่สุดที่มี)
    public bool TryServe(DishQuality? quality)
    {
        return TryServe(null, quality);
    }

    // [v2] เสิร์ฟจานจากกระเป๋า เลือกแบบและคุณภาพ (dish null = แบบใดก็ได้ / quality null = ดีที่สุด)
    public bool TryServe(ItemData dish, DishQuality? quality)
    {
        if (State != CustomerState.WaitingForFood || Order == null)
        {
            return false;
        }

        DailyMenu menu = DailyMenu.Instance;
        if (menu == null || !menu.TryTakeServing(Order, dish, quality, out ItemData servedItem, out DishQuality served))
        {
            NotificationUI.Post(string.Format(cannotServeFormat, Order.recipeName));
            return false;
        }

        ApplyServed(servedItem, served);
        return true;
    }

    // [2.5 รอบ 2] เสิร์ฟจานที่ผู้เล่นถืออยู่ (ต้องเป็นจานที่ลูกค้าสั่ง) คืนค่า true ถ้าสำเร็จ
    public bool TryServeFromHand(CarriedDish hand)
    {
        if (State != CustomerState.WaitingForFood || Order == null || hand == null || !hand.IsHolding(Order))
        {
            return false;
        }

        DailyMenu menu = DailyMenu.Instance;
        DishQuality quality = hand.Quality;
        ItemData dish = hand.Item;
        if (menu == null || !menu.TryTakeServingFromHand(Order, quality))
        {
            NotificationUI.Post(string.Format(cannotServeFormat, Order.recipeName));
            return false;
        }

        hand.Clear();
        ApplyServed(dish, quality);
        return true;
    }

    // ได้อาหารแล้ว: ปิดแถบเลือก สุ่มอารมณ์ จ่ายเงิน เริ่มกิน
    // [v2] servedItem = จานที่ได้จริง (null = ใช้จานแม่ของสูตรที่สั่ง)
    private void ApplyServed(ItemData servedItem, DishQuality served)
    {
        ServedQuality = served;
        ServedItem = servedItem != null ? servedItem : (Order != null ? Order.dishItem : null);
        if (ServePicker.Instance != null && ServePicker.Instance.IsOpenFor(this))
        {
            ServePicker.Instance.Close();
        }

        // เปลี่ยนสถานะก่อนรายงาน ให้ระบบอื่นเห็นว่าลูกค้าคนนี้ไม่ต้องการผู้เล่นแล้ว
        State = CustomerState.Eating;

        // สุ่มอารมณ์หลังกินและตั้งความพอใจก่อนรายงาน ให้ CustomerManager นับรวมได้ (แสดงอารมณ์ตอนกินเสร็จ)
        // [15 ธ.ค. S2] จานแทน = ตารางโอกาสของจานแทน
        if (manager == null) Mood = CustomerMood.Good;
        else if (ServedChefsChoice) Mood = manager.DecideChefsChoiceMood(chefsChoiceUpgrade, served);
        else Mood = manager.DecideMood(OrderKind, served);
        Satisfaction = manager != null ? manager.GetSatisfaction(Mood) : 1f;

        // [2.5b] จานยาก (★) ลูกค้าพอใจมากขึ้น (ตัวคูณใน CookingSettings) / จานแทน = ดาวของจานที่ได้จริง
        RecipeData eatenRecipe = ServedChefsChoice ? DishVariantRegistry.RecipeOf(ServedItem) : Order;
        CookingSettings cooking = CookingSession.Instance != null ? CookingSession.Instance.Settings : null;
        if (cooking != null && eatenRecipe != null)
        {
            Satisfaction *= cooking.SatisfactionScale(eatenRecipe.Difficulty);
        }
        acceptTextTimer = 0f;

        // จ่ายเงินตอนได้อาหาร (ร้านอาจปิดไปแล้วระหว่างที่ลูกค้ายังกินอยู่ เงินต้องนับในวันนี้)
        if (manager != null)
        {
            manager.ReleasePending(Order);
            manager.ReportServed(this, Order);
            // [2.6] ราคาจาน + ทิปตามความพอใจ (ตั้งค่าใน CustomerManager)
            // [v2] ราคาจานที่ได้จริง (จานแบบ) × ตัวคูณ ดาว × คุณภาพ / ทิปคิดจากราคานี้
            int price = ServedItem != null ? DishPricing.SalePrice(ServedItem, served) : Order.sellPrice;

            // [15 ธ.ค. S2 ผู้ใช้เลือกแบบ ง.] จานแทนแพงกว่าที่สั่ง: ชอบมาก = จ่ายเต็ม / ไม่งั้น = จ่ายแค่ราคาที่สั่ง ร้านเลี้ยงส่วนต่าง ได้ชื่อเสียงเพิ่ม
            if (ServedChefsChoice)
            {
                price = ChefsChoicePrice(price, served);
            }

            price = ApplyTableBonus(price);

            // [15 ธ.ค. ผู้ใช้] ยังไม่จ่าย: จ่ายตอนกินเสร็จแล้วลุกจากเก้าอี้ (PayNow)
            owedPrice = price;
            owedTip = manager.ComputeTip(price, Satisfaction);
            paymentOwed = true;
        }

        timer = eatDuration;
        if (!ServedChefsChoice || !worthItShown)
        {
            SetBubble(OrderKind == CustomerOrderKind.Popular && !ServedChefsChoice ? popularEatingText : eatingText);
        }
        if (bubbleText != null) bubbleText.color = bubbleBaseColor;
    }

    // [15 ธ.ค. S2] ราคาจานแทน (แบบ ง.): ถูกกว่าหรือเท่าที่สั่ง = ราคาจานที่ได้ / แพงกว่า: ชอบมาก = เต็ม, ไม่งั้น = ราคาที่สั่ง + ร้านเลี้ยง
    private bool worthItShown;

    private int ChefsChoicePrice(int servedPrice, DishQuality served)
    {
        worthItShown = false;
        int orderedPrice = Order != null && Order.dishItem != null ? DishPricing.SalePrice(Order.dishItem, served) : (Order != null ? Order.sellPrice : servedPrice);

        if (Mood == CustomerMood.Loved && ShopProgress.Instance != null)
        {
            // Achievement "ตามใจเจ้าของร้าน" (เฟส 4)
            ShopProgress.Instance.RecordChefsWhimLoved();
        }

        if (servedPrice <= orderedPrice)
        {
            Debug.Log($"Customer '{name}': Chef's choice {ServedItem?.itemName} ({servedPrice}) instead of {Order?.recipeName} ({orderedPrice}), mood {Mood}, pays {servedPrice}.");
            return servedPrice;
        }

        if (Mood == CustomerMood.Loved)
        {
            worthItShown = true;
            SetBubble(worthItText);
            Debug.Log($"Customer '{name}': Chef's choice {ServedItem?.itemName} loved, pays full {servedPrice} (ordered {orderedPrice}).");
            return servedPrice;
        }

        int bonus = manager != null ? manager.TreatReputationBonus : 0;
        BonusReputation += bonus;
        NotificationUI.Post(string.Format(treatNoticeFormat, orderedPrice, bonus));
        Debug.Log($"Customer '{name}': Chef's choice {ServedItem?.itemName} ({servedPrice}), mood {Mood}, pays ordered price {orderedPrice}. On the house: reputation +{bonus}.");
        return orderedPrice;
    }

    // [โต๊ะหรู 14 ธ.ค.] นั่งโต๊ะหรู = ราคาจานเพิ่ม % (ทิปคิดจากราคาที่เพิ่มแล้ว)
    private int ApplyTableBonus(int price)
    {
        FurnitureData tableData = SeatTableData;
        if (tableData == null || tableData.priceBonusPercent <= 0)
        {
            return price;
        }

        int before = price;
        price = Mathf.RoundToInt(price * (1f + tableData.priceBonusPercent / 100f));
        Debug.Log($"Customer '{name}': {tableData.itemName} +{tableData.priceBonusPercent}% price ({before} -> {price}).");
        return price;
    }

    // ---------- [15 ธ.ค.] เสิร์ฟจานที่เลือก (จานที่สั่ง / จานแทน / ระหว่างรอ) ----------

    // จากแถบเสิร์ฟ (hand = null) หรือจานในมือ (hand = มือ) คืนค่า true ถ้าลูกค้ารับจาน
    public bool TryServeChoice(ItemData dish, DishQuality quality, CarriedDish hand)
    {
        if (State != CustomerState.WaitingForFood || Order == null || dish == null)
        {
            return false;
        }

        RecipeData recipe = DishVariantRegistry.RecipeOf(dish);

        // จานที่สั่ง = เสิร์ฟปกติ
        if (recipe == Order)
        {
            return hand != null ? TryServeFromHand(hand) : TryServe(dish, quality);
        }

        // ประเภทเดียวกัน = จานแทน / คนละประเภท = ระหว่างรอ
        if (recipe != null && recipe.course == Order.course)
        {
            return TryServeChefsChoice(recipe, dish, quality, hand);
        }
        return TryServeWhileWaiting(dish, quality, hand);
    }

    // [15 ธ.ค. S4] จานที่สั่งทำให้ไม่ได้แล้ว (CustomerManager ตรวจ) = เปลี่ยนไปสั่งเมนูอื่นที่ยังเหลือ เวลารอเริ่มใหม่เต็ม / ไม่เหลือ = กลับบ้านอย่างสุภาพ
    public void SwitchBecauseSoldOut()
    {
        if (State != CustomerState.WaitingForFood || Order == null)
        {
            return;
        }

        RecipeData old = Order;
        if (ServePicker.Instance != null && ServePicker.Instance.IsOpenFor(this))
        {
            ServePicker.Instance.Close();
        }

        RecipeData next = null;
        CustomerOrderKind kind = manager != null ? manager.TryPickReplacement(this, old, out next) : CustomerOrderKind.None;
        if (kind == CustomerOrderKind.None || next == null)
        {
            Debug.Log($"Customer '{name}': {old.recipeName} can't be made anymore and nothing else is left. Leaving politely.");
            SetBubble(soldOutPoliteText);
            Leave(CustomerLeaveReason.SoldOutPolite);
            return;
        }

        Order = next;
        OrderKind = kind;
        refusedChefsChoice = false;
        patienceLeft = patienceMax;
        acceptTextTimer = acceptTextDuration;
        SetBubble(string.Format(soldOutSwitchFormat, next.recipeName));
        Debug.Log($"Customer '{name}': {old.recipeName} can't be made anymore. Switched to {next.recipeName} ({kind}, patience reset to {patienceMax:0}s).");
    }

    // [S2] จานแทน: กินแทนจานที่สั่ง แล้วจบที่จานนั้น
    private bool TryServeChefsChoice(RecipeData recipe, ItemData dish, DishQuality quality, CarriedDish hand)
    {
        PopularDishes popularCheck = PopularDishes.Instance;
        bool upgrade = (popularCheck != null && popularCheck.IsPopular(recipe)) || recipe.Difficulty > Order.Difficulty;

        // [19 ธ.ค. ผู้ใช้ แบบ ข] เคยปฏิเสธจานแทนในออเดอร์นี้แล้ว = ปฏิเสธเลยไม่สุ่ม (ความอดทนลดทุกครั้ง)
        bool alreadyRefused = refusedChefsChoice;

        // [15 ธ.ค. ผู้ใช้] ลูกค้าอาจไม่รับจานที่ไม่ได้สั่ง (จานไม่หาย ความอดทนลดลง)
        if (alreadyRefused || (manager != null && manager.RollChefsChoiceRefusal(upgrade)))
        {
            refusedChefsChoice = true;
            float penalty = manager != null ? manager.ChefsChoiceRefusePenalty : 0f;
            patienceLeft = Mathf.Max(1f, patienceLeft - penalty);
            acceptTextTimer = acceptTextDuration;
            SetBubble(alreadyRefused ? string.Format(waitForOrderFormat, Order.recipeName) : chefsChoiceRefuseText);
            if (ServePicker.Instance != null && ServePicker.Instance.IsOpenFor(this))
            {
                ServePicker.Instance.Close();
            }
            Debug.Log($"Customer '{name}': Refused {dish.itemName} (ordered {Order.recipeName}{(alreadyRefused ? ", already refused once" : "")}). Patience -{penalty:0}s.");
            return false;
        }

        DailyMenu menu = DailyMenu.Instance;
        if (menu == null || !menu.TryTakeOtherDish(dish, quality, hand != null))
        {
            NotificationUI.Post(string.Format(cannotServeFormat, dish.itemName));
            return false;
        }

        if (hand != null)
        {
            hand.Clear();
        }

        chefsChoiceUpgrade = upgrade;
        ServedChefsChoice = true;
        Debug.Log($"Customer '{name}': Ordered {Order.recipeName}, served {dish.itemName} instead (upgrade {chefsChoiceUpgrade}).");
        ApplyServed(dish, quality);
        return true;
    }

    // [S3] ระหว่างรอ: รับจานคนละประเภทไว้ก่อน (คนละ 1 จาน) จ่ายราคาจานนั้น เวลารอเพิ่ม แล้วยังรอจานที่สั่งต่อ
    private bool TryServeWhileWaiting(ItemData dish, DishQuality quality, CarriedDish hand)
    {
        if (HadWhileWaitingDish)
        {
            NotificationUI.Post(stillWaitingText);
            acceptTextTimer = acceptTextDuration;
            SetBubble(stillWaitingText);
            return false;
        }

        // [15 ธ.ค. ผู้ใช้] ยังไม่ได้รอนาน = ไม่ต้องการ (จานไม่หาย ไม่นับว่าได้ไปแล้ว)
        if (PatienceRatio >= whileWaitingAcceptBelow)
        {
            acceptTextTimer = acceptTextDuration;
            SetBubble(whileWaitingDeclineText);
            if (ServePicker.Instance != null && ServePicker.Instance.IsOpenFor(this))
            {
                ServePicker.Instance.Close();
            }
            Debug.Log($"Customer '{name}': Declined {dish.itemName} while waiting (patience {PatienceRatio:P0} left, accepts below {whileWaitingAcceptBelow:P0}).");
            return false;
        }

        DailyMenu menu = DailyMenu.Instance;
        if (menu == null || !menu.TryTakeOtherDish(dish, quality, hand != null))
        {
            NotificationUI.Post(string.Format(cannotServeFormat, dish.itemName));
            return false;
        }

        if (hand != null)
        {
            hand.Clear();
        }

        if (ServePicker.Instance != null && ServePicker.Instance.IsOpenFor(this))
        {
            ServePicker.Instance.Close();
        }

        // [15 ธ.ค. ผู้ใช้] ร้านเลี้ยง ไม่เก็บเงิน (ปลอบใจที่ให้รอนาน) = ได้แค่เวลารอเพิ่ม
        HadWhileWaitingDish = true;
        if (manager != null)
        {
            manager.ReportWhileWaitingGiven(this, dish, quality);
        }

        if (whileWaitingPatienceBonus > 0f)
        {
            patienceLeft += whileWaitingPatienceBonus;
            patienceMax += whileWaitingPatienceBonus;
        }

        acceptTextTimer = acceptTextDuration;
        SetBubble(whileWaitingText);
        Debug.Log($"Customer '{name}': Took {dish.itemName} while waiting for {Order.recipeName} (on the house, {patienceLeft:0}s patience left).");
        return true;
    }

    private void FinishMeal()
    {
        // [15 ธ.ค. ผู้ใช้] จ่ายเงินตอนลุกจากเก้าอี้ + ตัวเลขเงินในฟอง
        int paid = PayNow();

        string text;
        if (ServedChefsChoice && Mood == CustomerMood.Loved)
        {
            // [15 ธ.ค.] ได้จานแทนแล้วชอบมาก = ข้อความพิเศษ
            text = chefsChoiceLovedText;
        }
        else
        {
            switch (Mood)
            {
                case CustomerMood.Loved: text = lovedLeaveText; break;
                case CustomerMood.Meh: text = mehLeaveText; break;
                case CustomerMood.Good: text = goodLeaveText; break;
                default: text = happyLeaveText; break;
            }
        }

        if (paid > 0 && !string.IsNullOrEmpty(paidFormat))
        {
            text += "\n" + string.Format(paidFormat, paid);
        }

        // [19 ธ.ค. S5] ลูกค้าหิวพิเศษกินจานแรกเสร็จ (จ่ายแล้วข้างบน) + ร้านยังรับออเดอร์ได้ = สั่งจานที่ 2
        if (WillOrderAgain && manager != null && manager.CanTakeSecondOrder())
        {
            BeginSecondMeal(text);
            return;
        }

        SetBubble(text);
        Leave(CustomerLeaveReason.Finished);
    }

    // [19 ธ.ค. S5] เริ่มรอบจานที่ 2: ล้างข้อมูลจานแรก (จ่ายไปแล้ว) แล้วกลับไปคิดเลือกเมนู
    // จาน "ระหว่างรอ" ไม่ล้าง (คนละครั้งตลอดการมา) / ความอดทนสุ่มใหม่เต็มตอนสั่ง
    private void BeginSecondMeal(string paidText)
    {
        firstMeal = Order;
        MealNumber = 2;

        Order = null;
        OrderKind = CustomerOrderKind.None;
        AskedFor = null;
        Mood = CustomerMood.None;
        Satisfaction = 0f;
        ServedItem = null;
        ServedChefsChoice = false;
        chefsChoiceUpgrade = false;
        BonusReputation = 0;
        worthItShown = false;
        paymentOwed = false;
        owedPrice = 0;
        owedTip = 0;
        patienceMax = 0f;
        patienceLeft = 0f;
        acceptTextTimer = 0f;

        State = CustomerState.Ordering;
        timer = secondOrderThinkTime;
        SetBubble(string.IsNullOrEmpty(paidText) ? stillHungryText : $"{paidText}\n{stillHungryText}");
        if (bubbleText != null) bubbleText.color = bubbleBaseColor;
        Debug.Log($"Customer '{name}': Finished {firstMeal?.recipeName}. Still hungry, ordering a second dish.");
    }

    // [15 ธ.ค.] จ่ายเงินที่ค้างไว้ (ครั้งเดียว) คืนค่าเงินรวมทิปที่จ่าย / ไม่มีค้าง = 0
    private int PayNow()
    {
        if (!paymentOwed)
        {
            return 0;
        }

        paymentOwed = false;
        if (manager != null)
        {
            manager.ReportPaid(this, owedPrice, owedTip);
        }
        return owedPrice + owedTip;
    }

    // [15 ธ.ค.] จบวันตอนลูกค้ายังกินไม่เสร็จ (CustomerManager เรียกก่อนหน้าสรุปวัน) = จ่ายเลย เงินจะได้นับในวันนี้
    public void PayIfOwed()
    {
        PayNow();
    }

    // ---------- ออกจากร้าน ----------

    private void Leave(CustomerLeaveReason reason)
    {
        leaveReason = reason;

        if (Seat != null)
        {
            Seat.Release(this);
        }

        State = CustomerState.Leaving;
        // [13 ธ.ค. รอบ 5] ลุกแล้ว = ปิดตัวกันทางก่อนหาเส้นทาง (ไม่ให้ช่องที่นั่งถูกนับว่าเดินไม่ได้)
        UpdateSeatedBlocker();
        StartPathTo(exitPosition);

        // [20 ธ.ค. ค่ำ] เดินต่อเข้าช่องประตูแล้วค่อยหาย (ไม่มีเสียง)
        if (door != null)
        {
            path.Add(door.OutsidePosition);
        }
    }

    // ร้านปิดก่อนได้อาหาร (เช่น กด F8): เลิกรอแล้วเดินออก (CustomerManager เรียก)
    // ลูกค้าที่ได้อาหารแล้วไม่ต้องเรียก จะกินจนเสร็จแล้วเดินออกเอง
    public void LeaveBecauseShopClosed()
    {
        if (!NeedsService)
        {
            return;
        }

        if (State == CustomerState.WaitingForFood && manager != null && Order != null)
        {
            manager.ReleasePending(Order);
        }

        HasOrdered = true;
        SetBubble(shopClosedText);
        if (bubbleText != null) bubbleText.color = bubbleBaseColor;
        Leave(CustomerLeaveReason.ShopClosed);
    }

    // หายไปทันที (ใช้เก็บกวาดตอนเริ่มวันใหม่ถ้ายังมีลูกค้าค้างอยู่)
    public void RemoveImmediately()
    {
        if (finished)
        {
            return;
        }

        finished = true;

        // [15 ธ.ค.] ได้อาหารแล้วแต่ยังไม่ได้จ่าย = จ่ายก่อนหาย (เงินไม่หาย)
        PayNow();

        if (Seat != null)
        {
            Seat.Release(this);
        }
        Destroy(gameObject);
    }

    // ---------- IInteractable ----------

    public bool CanInteract(PlayerInteractor interactor)
    {
        return State == CustomerState.WaitingForFood || State == CustomerState.Asking;
    }

    public void Interact(PlayerInteractor interactor)
    {
        // ถามหาเมนูนิยม = แนะนำเมนูวันนี้ / รออาหาร = เสิร์ฟ
        if (State == CustomerState.Asking)
        {
            RecommendTodaysMenu();
        }
        else
        {
            HandleServeInteract(interactor);
        }
    }

    // [2.5] กด E ที่ลูกค้าที่รออาหาร:
    // แถบเลือกเปิดอยู่ = เสิร์ฟตัวที่เลือก / [รอบ 2] ถือจานตรง = เสิร์ฟจานในมือ / ถือจานอื่น = แจ้งเตือน
    // มือว่าง: มีจานในกระเป๋า 2 ตัวเลือกขึ้นไป (แบบ × คุณภาพ) = เปิดแถบเลือก / ตัวเลือกเดียว = เสิร์ฟเลย / ไม่มี = บอกให้ไปทำที่เตา
    private void HandleServeInteract(PlayerInteractor interactor)
    {
        ServePicker picker = ServePicker.Instance;
        if (picker != null && picker.IsOpenFor(this))
        {
            picker.Confirm();
            return;
        }

        CarriedDish hand = CarriedDish.Instance;
        if (hand != null && hand.HasDish && Order != null)
        {
            // [15 ธ.ค.] จานในมือ: จานที่สั่ง = เสิร์ฟ / จานอื่น = จานแทนหรือระหว่างรอ (เดิม = แค่ข้อความเตือน)
            TryServeChoice(hand.Item, hand.Quality, hand);
            return;
        }

        Inventory bag = interactor != null && interactor.Inventory != null ? interactor.Inventory :
                        DailyMenu.Instance != null ? DailyMenu.Instance.Inventory : null;

        if (bag != null && Order != null && interactor != null)
        {
            // [15 ธ.ค. S1] ตัวเลือก = ทุกจานในกระเป๋า (จาน × คุณภาพ)
            int optionCount = ServePicker.CountOptions(Order, bag, out ItemData onlyDish, out DishQuality onlyQuality, out bool onlyIsOrder);

            // ตัวเลือกเดียวและเป็นจานที่สั่ง = เสิร์ฟทันที (เหมือนเดิม)
            if (optionCount == 1 && onlyIsOrder)
            {
                TryServe(onlyDish, onlyQuality);
                return;
            }

            if (optionCount >= 1)
            {
                // แถบเลือกของเตาใช้ scroll เหมือนกัน ปิดก่อน
                Stove.CloseAnyPicker();
                ServePicker.GetOrCreate().Open(this, interactor.transform, bag);
                return;
            }
        }

        // [2.5 รอบ 2] ไม่มีจานนี้เลย: ต้องไปทำที่เตาก่อน (เลิกทางลัดหักวัตถุดิบแล้ว)
        if (Order != null)
        {
            NotificationUI.Post(string.Format(cookFirstFormat, Order.recipeName));
        }
    }

    // ---------- ภายใน ----------

    private void SetBubble(string text)
    {
        if (bubbleText != null)
        {
            bubbleText.text = text;
            if (paper != null) paper.SetPlain();
        }
    }
}
