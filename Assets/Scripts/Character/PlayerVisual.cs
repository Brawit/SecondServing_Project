using UnityEngine;

// ภาพตัวเอก: หน้าตาพื้นฐาน + เสื้อผ้าที่สวมอยู่ในช่องแฟชัน (Head / Top / Bottom / Back) และรองเท้า
// - ไม่ต้องวางในฉาก: เพิ่มให้ผู้เล่นเองตอนเริ่มเกม
// - อยากเปลี่ยนหน้าตาถาวรตอนนี้: เพิ่มคอมโพเนนต์นี้บน Player เอง แล้วแก้ Base Look ใน Inspector
//   (หน้าสร้างตัวละครตอนเริ่มเกมจะมาแทนช่องนี้)
// - แก้ Base Look ระหว่าง Play = เห็นผลทันที
[DisallowMultipleComponent]
public class PlayerVisual : MonoBehaviour
{
    [Header("Look")]
    [SerializeField] private CharacterLook baseLook = new CharacterLook();

    [Header("Animation")]
    [Tooltip("ภาพต่อวินาทีตอนเดิน")]
    [Min(1f)] [SerializeField] private float walkFps = 8f;

    [Tooltip("ภาพต่อวินาทีตอนวิ่ง")]
    [Min(1f)] [SerializeField] private float runFps = 12f;

    private PlayerController controller;
    private PlayerEquipment equipment;
    private Rigidbody2D body;
    private CharacterVisual visual;
    private bool lookDirty;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoAttach()
    {
        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player != null && player.GetComponent<PlayerVisual>() == null)
        {
            player.gameObject.AddComponent<PlayerVisual>();
        }
    }

    private void Start()
    {
        SpriteRenderer spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null || !CharacterParts.IsAvailable)
        {
            Debug.LogWarning("PlayerVisual: Character art is missing. The player stays a square.", this);
            enabled = false;
            return;
        }

        controller = GetComponent<PlayerController>();
        equipment = GetComponent<PlayerEquipment>();
        body = GetComponent<Rigidbody2D>();

        visual = gameObject.AddComponent<CharacterVisual>();
        visual.Setup(spriteRenderer);
        visual.OnFootstep += PlayFootstep;
        if (equipment != null) equipment.OnChanged += MarkDirty;
        RefreshLook();
    }

    private void OnDestroy()
    {
        if (visual != null) visual.OnFootstep -= PlayFootstep;
        if (equipment != null) equipment.OnChanged -= MarkDirty;
    }

    private void OnValidate()
    {
        lookDirty = true;
    }

    private void MarkDirty()
    {
        lookDirty = true; // สลับหลายช่องในเฟรมเดียว = ประกอบภาพครั้งเดียว
    }

    private void Update()
    {
        if (visual == null) return;
        if (lookDirty) RefreshLook();

        // ใช้ความเร็วจริง: เดินดันกำแพงอยู่ = ยืนนิ่ง
        bool moving = body != null && body.linearVelocity.sqrMagnitude > 0.05f;
        bool running = controller != null && controller.IsRunning;
        Vector2Int facing = controller != null ? controller.Facing : Vector2Int.down;
        visual.SetPose(facing, moving ? (running ? runFps : walkFps) : 0f, false);
    }

    private void RefreshLook()
    {
        lookDirty = false;
        CharacterLook look = baseLook.Clone();
        Wear(EquipSlot.Top, ref look.top, ref look.topColor);
        Wear(EquipSlot.Bottom, ref look.bottom, ref look.bottomColor);
        Wear(EquipSlot.Shoes, ref look.shoes, ref look.shoesColor);
        Wear(EquipSlot.Head, ref look.head, ref look.headColor);
        Wear(EquipSlot.Back, ref look.back, ref look.backColor);
        visual.SetLook(look);
    }

    // สวมของที่มีภาพ = ใช้แทนชิ้นพื้นฐาน / ไม่มีภาพ (Wear Part ว่าง) = คงชิ้นพื้นฐาน
    private void Wear(EquipSlot slot, ref string part, ref Color color)
    {
        ItemData item = equipment != null ? equipment.GetSlot(slot) : null;
        if (item == null || string.IsNullOrEmpty(item.wearPart)) return;
        part = item.wearPart;
        color = item.wearColor;
    }

    private void PlayFootstep()
    {
        GameSfx.Play("step", 0.22f, 0.12f);
    }

    [ContextMenu("Debug: Random Look")]
    private void DebugRandomLook()
    {
        baseLook = CustomerVisual.RandomLook();
        lookDirty = true;
    }
}
