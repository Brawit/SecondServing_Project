using UnityEngine;
using UnityEngine.InputSystem;

// บังคับให้วัตถุที่ใส่สคริปต์นี้ต้องมี Rigidbody2D เสมอ
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 4f; // ความเร็วเดิน (ปรับได้ใน Inspector)

    [Header("Run")]
    [Tooltip("วิ่งเร็วกว่าเดินกี่เท่า")]
    [Min(1f)] [SerializeField] private float runSpeedMultiplier = 1.7f;

    [Tooltip("วิ่งแล้วหัก Stamina ครั้งละเท่านี้ แบบ Stardew = 0 (วิ่งฟรี)")]
    [Min(0f)] [SerializeField] private float runStaminaCost = 0f;

    [Tooltip("หัก Stamina ทุกกี่วินาทีระหว่างวิ่ง (นับเฉพาะตอนขยับตัวจริง ยืนเฉยๆ ไม่หัก)")]
    [Min(0.05f)] [SerializeField] private float runStaminaInterval = 1f;

    [Tooltip("[v2] ยืนนิ่ง (ปล่อยปุ่มเดิน) หลังวิ่งไปแล้ว = กลับเป็นโหมดเดินเอง")]
    [SerializeField] private bool resetRunWhenStopped = true;

    [Tooltip("[v2] ต้องยืนนิ่งกี่วินาทีถึงกลับเป็นเดิน (กันการปล่อยปุ่มแป๊บเดียวตอนเปลี่ยนทิศ)")]
    [Min(0f)] [SerializeField] private float stopResetDelay = 0.15f;

    [Tooltip("ค่าสถานะของผู้เล่น (เว้นว่างไว้ จะหาบน GameObject เดียวกัน) ถ้าไม่มี = วิ่งได้ไม่หัก Stamina")]
    [SerializeField] private PlayerStats stats;

    private Rigidbody2D rb;
    private InputAction moveAction;   // ตัวรับค่าปุ่มเดิน
    private InputAction runToggleAction; // ปุ่มสลับเดิน/วิ่ง (Shift)
    private Vector2 moveInput;        // ทิศทางที่ผู้เล่นกดอยู่ในเฟรมนี้
    private float runStaminaTimer;    // นับเวลาถึงการหัก Stamina ครั้งถัดไป
    private float stillTimer;         // [v2] ยืนนิ่งมานานเท่าไรแล้วระหว่างโหมดวิ่ง
    private bool runToggledByShift;   // [13 ธ.ค.] Shift ที่กดค้างอยู่สลับเดิน/วิ่งไปแล้ว (ยกเลิกได้ด้วย CancelShiftRunToggle)
    private bool movedSinceRunOn;     // [v2] ขยับตัวแล้วหลังเปิดโหมดวิ่ง (กด Shift ตอนยืนอยู่ = ยังไม่ล้างจนกว่าจะเริ่มเดิน)
    private float movementPauseTimer; // [เก็บของ] เวลาที่เหลือของการหยุดเดินชั่วคราว (แยกจาก CanMove)

    // ตอนนี้ผู้เล่นเดินได้หรือไม่ (ปิดไว้ตอนเปิดกระเป๋า/เมนู)
    public bool CanMove { get; private set; } = true;

    // [เก็บของ] กำลังหยุดเดินชั่วคราวอยู่หรือไม่ (เช่น ก้มเก็บของป่า) ใช้แยกจาก CanMove
    // เพื่อไม่ให้ไปชนกับหน้าต่างที่ปิดการเดินอยู่ (กระเป๋า ร้านค้า ฯลฯ)
    public bool IsMovementPaused => movementPauseTimer > 0f;

    // [A2] ทิศที่หันหน้า 4 ทิศ (ขึ้น ลง ซ้าย ขวา) ใช้เลือกช่องข้างหน้าตอนกด E / เริ่มเกม = หันลง
    // (ยังไม่มีภาพหันหน้า เฟส 4 ใช้ค่านี้เลือกภาพได้)
    public Vector2Int Facing { get; private set; } = Vector2Int.down;

    // โหมดวิ่งเปิดอยู่หรือไม่ (กด Shift สลับ)
    public bool IsRunMode { get; private set; }

    // ค่า Stamina ที่วิ่งใช้ต่อครั้ง (ให้เมนู Debug ของ PlayerStats อ่าน)
    public float RunStaminaCost => runStaminaCost;

    // กำลังวิ่งจริงอยู่หรือไม่ (โหมดวิ่ง + กำลังขยับตัว) ใช้กับแอนิเมชันในอนาคต
    public bool IsRunning => IsRunMode && CanMove && moveInput.sqrMagnitude > 0.01f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        if (stats == null)
        {
            stats = GetComponent<PlayerStats>();
        }

        // สร้าง Input Action สำหรับเดิน โดยไม่ต้องพึ่งไฟล์ Input Actions ภายนอก
        moveAction = new InputAction("Move", InputActionType.Value);

        // WASD
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");

        // ปุ่มลูกศร
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/upArrow")
            .With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/leftArrow")
            .With("Right", "<Keyboard>/rightArrow");

        // จอยสติ๊กซ้าย (เผื่อรองรับจอย)
        moveAction.AddBinding("<Gamepad>/leftStick");

        // สลับเดิน/วิ่ง: Shift ซ้ายหรือขวา / กดจอยสติ๊กซ้าย
        runToggleAction = new InputAction("RunToggle", InputActionType.Button);
        runToggleAction.AddBinding("<Keyboard>/leftShift");
        runToggleAction.AddBinding("<Keyboard>/rightShift");
        runToggleAction.AddBinding("<Gamepad>/leftStickPress");
    }

    private void OnEnable()
    {
        moveAction.Enable(); // เริ่มรับค่าปุ่มเมื่อวัตถุทำงาน
        runToggleAction.Enable();
    }

    private void OnDisable()
    {
        moveAction.Disable(); // หยุดรับค่าปุ่มเมื่อวัตถุถูกปิด
        runToggleAction.Disable();
    }

    private void Update()
    {
        // [เก็บของ] นับเวลาหยุดเดินชั่วคราวถอยหลังเสมอ (ถึงจะเปิดหน้าต่างอยู่ก็นับ)
        if (movementPauseTimer > 0f)
        {
            movementPauseTimer -= Time.deltaTime;
        }

        // ถ้าห้ามเดินอยู่ ไม่ต้องอ่านปุ่ม ให้ทิศทางเป็นศูนย์
        // (หน้าต่างเลือกเมนูใช้ Shift เป็นปุ่ม ±5 จึงต้องไม่สลับวิ่งตอนนี้)
        if (!CanMove)
        {
            moveInput = Vector2.zero;
            return;
        }

        // กด Shift = สลับเดิน/วิ่ง
        if (runToggleAction.WasPressedThisFrame())
        {
            SetRunMode(!IsRunMode);
            runToggledByShift = true;
        }
        else if (!runToggleAction.IsPressed())
        {
            runToggledByShift = false;
        }

        // [เก็บของ] ระหว่างหยุดชั่วคราว: ยืนนิ่ง แต่ไม่นับเป็น "ยืนนิ่งหลังวิ่ง"
        // (ไม่งั้นหยุด 0.2 วินาที > stopResetDelay จะทำให้กลับเป็นเดินเอง)
        if (IsMovementPaused)
        {
            moveInput = Vector2.zero;
            stillTimer = 0f;
            return;
        }

        // อ่านค่าปุ่มทุกเฟรม และจำกัดความยาวไว้ไม่เกิน 1
        // เพื่อไม่ให้เดินเฉียงเร็วกว่าเดินตรง
        moveInput = Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f);

        UpdateFacing();
        UpdateRunReset();
        UpdateRunStamina();
    }

    // [A2] จำทิศเดินล่าสุดเป็น 4 ทิศ / เดินเฉียง = แกนที่กดแรงกว่า (เท่ากัน = คงแกนเดิม)
    private void UpdateFacing()
    {
        if (moveInput.sqrMagnitude < 0.01f)
        {
            return;
        }

        Facing = ToFourWay(moveInput, Facing.x != 0);
    }

    // [A2] หันหน้าไปทางจุดในโลก (เช่น ของที่คลิกขวาใช้งาน) / ระยะแกนเท่ากัน = หันซ้ายขวา
    public void FaceToward(Vector2 worldPoint)
    {
        Vector2 direction = worldPoint - (Vector2)transform.position;
        if (direction.sqrMagnitude < 0.0001f)
        {
            return;
        }

        Facing = ToFourWay(direction, true);
    }

    // แปลงทิศใดๆ เป็น 4 ทิศ (preferHorizontal = ใช้ตอนสองแกนเท่ากัน)
    private static Vector2Int ToFourWay(Vector2 direction, bool preferHorizontal)
    {
        float absX = Mathf.Abs(direction.x);
        float absY = Mathf.Abs(direction.y);

        bool horizontal = absX > absY || (Mathf.Approximately(absX, absY) && preferHorizontal);
        if (horizontal)
        {
            return direction.x >= 0f ? Vector2Int.right : Vector2Int.left;
        }

        return direction.y >= 0f ? Vector2Int.up : Vector2Int.down;
    }

    // [v2] วิ่งแล้วหยุดยืนนิ่ง = กลับเป็นเดิน (นับเฉพาะตอนเดินได้ / เปิดหน้าต่างค้างไว้ไม่นับ)
    private void UpdateRunReset()
    {
        if (!resetRunWhenStopped || !IsRunMode)
        {
            stillTimer = 0f;
            return;
        }

        if (moveInput.sqrMagnitude > 0.01f)
        {
            movedSinceRunOn = true;
            stillTimer = 0f;
            return;
        }

        if (!movedSinceRunOn)
        {
            return;
        }

        stillTimer += Time.deltaTime;
        if (stillTimer >= stopResetDelay)
        {
            SetRunMode(false);
        }
    }

    // หัก Stamina ระหว่างวิ่ง ถ้าไม่พอจะกลับเป็นเดินเอง
    // [v2] แบบ Stardew ตั้ง Run Stamina Cost = 0 → เมธอดนี้ไม่ทำงาน (วิ่งฟรี)
    // [v2] TrySpend ของ Stamina คืน true เสมอแล้ว (ติดลบ = สลบ) จึงไม่กลับเป็นเดินเพราะ Stamina ไม่พออีก
    private void UpdateRunStamina()
    {
        if (!IsRunning || stats == null || runStaminaCost <= 0f)
        {
            return;
        }

        runStaminaTimer -= Time.deltaTime;
        if (runStaminaTimer > 0f)
        {
            return;
        }

        runStaminaTimer = runStaminaInterval;

        // ไม่พอ: กลับเป็นเดิน (PlayerStats แจ้งเตือน "เหนื่อย" ให้เอง)
        if (!stats.TrySpend(StatType.Stamina, runStaminaCost))
        {
            SetRunMode(false);
        }
    }

    // [13 ธ.ค. รอบ 4] Shift ที่กดค้างอยู่ถูกใช้กับอย่างอื่น (เช่น Shift + ลูกล้อ สลับแบบจานใน Hotbar) = ยกเลิกการสลับเดิน/วิ่งจากการกด Shift ครั้งนี้
    public void CancelShiftRunToggle()
    {
        if (!runToggledByShift)
        {
            return;
        }

        runToggledByShift = false;
        SetRunMode(!IsRunMode);
    }

    // เปิด/ปิดโหมดวิ่ง
    public void SetRunMode(bool value)
    {
        if (IsRunMode == value)
        {
            return;
        }

        IsRunMode = value;

        // เริ่มวิ่งแล้วหักครั้งแรกทันทีที่ขยับ (กดสลับรัวๆ จะได้ไม่วิ่งฟรี)
        runStaminaTimer = 0f;

        // [v2] เริ่มนับการยืนนิ่งใหม่
        stillTimer = 0f;
        movedSinceRunOn = false;

        Debug.Log($"Player {(IsRunMode ? "running" : "walking")}.");
    }

    // [เก็บของ] หยุดเดินชั่วคราวกี่วินาที (เรียกซ้ำระหว่างหยุด = ใช้ค่าที่นานกว่า ไม่บวกเพิ่ม)
    // ไม่แตะ CanMove → เปิด/ปิดหน้าต่างระหว่างนี้ไม่ทำให้สถานะเดินผิด
    public void PauseMovement(float seconds)
    {
        if (seconds <= 0f)
        {
            return;
        }

        movementPauseTimer = Mathf.Max(movementPauseTimer, seconds);

        // หยุดตัวละครทันที ไม่ให้ไถลต่อ
        moveInput = Vector2.zero;
        rb.linearVelocity = Vector2.zero;
    }

    // เปิด/ปิดการเดิน ให้ระบบอื่นเรียกใช้ เช่น หน้าต่างกระเป๋า
    public void SetCanMove(bool value)
    {
        CanMove = value;

        if (!CanMove)
        {
            // หยุดตัวละครทันที ไม่ให้ไถลต่อด้วยความเร็วเดิม
            moveInput = Vector2.zero;
            rb.linearVelocity = Vector2.zero;
        }

        Debug.Log($"Player movement {(CanMove ? "enabled" : "disabled")}.");
    }

    private void FixedUpdate()
    {
        // ขยับตัวละครผ่านระบบฟิสิกส์ เพื่อให้ชนกำแพงและของต่างๆ ได้ถูกต้อง
        // หมายเหตุ: ใน Unity 6 ใช้ linearVelocity แทน velocity แบบเดิม
        float speed = IsRunning ? moveSpeed * runSpeedMultiplier : moveSpeed;
        rb.linearVelocity = moveInput * speed;
    }
}
