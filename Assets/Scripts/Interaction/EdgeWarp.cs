using System.Collections;
using UnityEngine;

// [V1 หมู่บ้าน] จุดวาร์ปแบบเดินชนขอบพื้นที่ (ไม่ต้องกด E) ใช้ต่อพื้นที่ที่แยกกัน เช่น ที่ดินตัวเอง → หมู่บ้าน → ทุ่งหญ้า
// - วางบนวัตถุที่มี Collider2D แบบ Is Trigger (แถบยาวตรงปากทางที่ขอบพื้นที่)
// - ผู้เล่นเดินเข้าแถบ = จอมืดสั้นๆ → ย้ายไปจุดปลายทาง + เปลี่ยนขอบกล้อง (ใช้ PlayerTeleporter เดิม แบบเดียวกับประตูร้าน) → จอสว่าง
// - จุดปลายทางต้องวางห่างจากแถบวาร์ปของฝั่งโน้นอย่างน้อย 1–2 ช่อง ไม่งั้นจะวาร์ปกลับไปมา (มีช่วงพักกันไว้อีกชั้น)
// - ติ๊ก Is Locked = ทางปิด (เช่น ทางไปภูเขา / ชายหาด เฟส 3) เดินเข้าแล้วขึ้นข้อความ ไม่วาร์ป
// - สนใจเฉพาะผู้เล่น (วัตถุที่มี PlayerTeleporter) ลูกค้าเดินผ่านไม่มีผล
[RequireComponent(typeof(Collider2D))]
public class EdgeWarp : MonoBehaviour
{
    [Header("Destination")]
    [Tooltip("จุดที่ผู้เล่นจะไปโผล่ (วัตถุเปล่าในพื้นที่ปลายทาง ห่างจากแถบวาร์ปของฝั่งโน้น 1–2 ช่อง)")]
    [SerializeField] private Transform destination;

    [Tooltip("ขอบกล้องของพื้นที่ปลายทาง (เช่น CameraBoundsMap หรือ CameraBounds_Village) เว้นว่าง = ใช้ขอบเดิม")]
    [SerializeField] private Collider2D destinationCameraBounds;

    [Header("Lock")]
    [Tooltip("ทางปิดอยู่ (เดินเข้าแล้วขึ้นข้อความ ไม่วาร์ป) เช่น ทางไปพื้นที่เฟส 3")]
    [SerializeField] private bool isLocked;

    [Tooltip("ข้อความตอนทางปิด")]
    [SerializeField] private string lockedMessage = "This road is closed for now.";

    [Header("Rules")]
    [Tooltip("ห้ามวาร์ประหว่างเปิดร้าน (ปกติผู้เล่นอยู่ในร้านตลอดเวลาเปิดร้านอยู่แล้ว)")]
    [SerializeField] private bool blockedWhileServing = true;

    [Tooltip("ข้อความตอนวาร์ปไม่ได้เพราะเปิดร้านอยู่")]
    [SerializeField] private string blockedMessage = "You can't leave while the shop is open.";

    [Header("Fade")]
    [Tooltip("ทำจอมืดสั้นๆ ตอนข้ามพื้นที่ (ไม่ติ๊ก = วาร์ปทันที)")]
    [SerializeField] private bool useFade = true;

    [Tooltip("เวลาจอมืดลง (วินาทีจริง)")]
    [Min(0f)] [SerializeField] private float fadeOutSeconds = 0.15f;

    [Tooltip("เวลาจอสว่างขึ้น (วินาทีจริง)")]
    [Min(0f)] [SerializeField] private float fadeInSeconds = 0.2f;

    [Tooltip("หลังวาร์ป ห้ามแถบวาร์ปอันไหนทำงานซ้ำภายในกี่วินาที (กันวาร์ปกลับไปมา)")]
    [Min(0f)] [SerializeField] private float cooldownSeconds = 0.5f;

    // ใช้ร่วมกันทุกแถบ: กำลังวาร์ปอยู่ / เวลาที่วาร์ปได้อีกครั้ง
    private static bool isWarping;
    private static float nextWarpTime;

    private void Awake()
    {
        Collider2D trigger = GetComponent<Collider2D>();
        if (trigger != null && !trigger.isTrigger)
        {
            Debug.LogWarning($"EdgeWarp '{name}': Collider2D should have Is Trigger ticked.", this);
        }

        // [เฟส 2 ข้อ 9] ทางปิด = มีตัวกันจริง (ขอบแผนที่ตรงปากทางไม่มีกำแพง ไม่กันจะเดินหลุดออกนอกแผนที่)
        if (isLocked && trigger is BoxCollider2D box)
        {
            AddLockedBlocker(box);
        }

        if (!isLocked && destination == null)
        {
            Debug.LogWarning($"EdgeWarp '{name}': Destination is not assigned.", this);
        }
    }

    // ตัวกันบางกว่าแถบวาร์ปครึ่งหนึ่ง ผู้เล่นแตะแถบก่อน (ขึ้นข้อความ) แล้วค่อยชนตัวกัน
    private void AddLockedBlocker(BoxCollider2D box)
    {
        BoxCollider2D blocker = gameObject.AddComponent<BoxCollider2D>();
        blocker.isTrigger = false;
        blocker.offset = box.offset;
        blocker.size = box.size.x < box.size.y ? new Vector2(box.size.x * 0.5f, box.size.y) : new Vector2(box.size.x, box.size.y * 0.5f);
    }

    private void OnDisable()
    {
        // ถ้าวัตถุถูกปิดกลางทาง coroutine หยุด ต้องปลดสถานะไว้ ไม่งั้นแถบอื่นจะวาร์ปไม่ได้อีกเลย
        if (isWarping && warpRoutine != null)
        {
            isWarping = false;
            warpRoutine = null;
            ScreenFader.Get().SetBlack(false);
        }
    }

    private Coroutine warpRoutine;

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerTeleporter teleporter = other.GetComponentInParent<PlayerTeleporter>();
        if (teleporter == null)
        {
            return; // ไม่ใช่ผู้เล่น (เช่น ลูกค้า)
        }

        if (isLocked)
        {
            NotificationUI.Post(lockedMessage);
            return;
        }

        if (destination == null || isWarping || Time.unscaledTime < nextWarpTime)
        {
            return;
        }

        if (blockedWhileServing && ShopManager.Instance != null && ShopManager.Instance.IsServing)
        {
            NotificationUI.Post(blockedMessage);
            return;
        }

        warpRoutine = StartCoroutine(WarpRoutine(teleporter));
    }

    private IEnumerator WarpRoutine(PlayerTeleporter teleporter)
    {
        isWarping = true;

        // หยุดเดินระหว่างจอมืด (ใช้ PauseMovement ไม่ใช่ SetCanMove จะได้ไม่ชนกับหน้าต่างอื่นที่ล็อกการเดิน)
        PlayerController controller = teleporter.GetComponent<PlayerController>();
        if (controller != null)
        {
            controller.PauseMovement(fadeOutSeconds + fadeInSeconds);
        }

        // ถ้าจอมืดอยู่แล้วจากระบบอื่น (เช่น สลบ) ไม่ต้องทำจอมืดซ้ำ
        ScreenFader fader = useFade ? ScreenFader.Get() : null;
        bool doFade = fader != null && fader.Alpha <= 0.001f;

        if (doFade && fadeOutSeconds > 0f)
        {
            yield return fader.Fade(1f, fadeOutSeconds);
        }

        teleporter.TeleportTo(destination.position, destinationCameraBounds);
        Debug.Log($"EdgeWarp '{name}' used → {destination.name}.");

        if (doFade)
        {
            if (fadeInSeconds > 0f)
            {
                yield return fader.Fade(0f, fadeInSeconds);
            }
            else
            {
                fader.SetBlack(false);
            }
        }

        nextWarpTime = Time.unscaledTime + cooldownSeconds;
        isWarping = false;
        warpRoutine = null;
    }

    // Scene view: กรอบแถบวาร์ป (เขียว = เปิด, แดง = ปิด) + เส้นไปจุดปลายทาง
    private void OnDrawGizmos()
    {
        Collider2D trigger = GetComponent<Collider2D>();
        Gizmos.color = isLocked ? new Color(1f, 0.3f, 0.3f, 0.8f) : new Color(0.3f, 1f, 0.4f, 0.8f);
        if (trigger != null)
        {
            Bounds b = trigger.bounds;
            Gizmos.DrawWireCube(b.center, b.size);
        }

        if (!isLocked && destination != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(transform.position, destination.position);
            Gizmos.DrawWireSphere(destination.position, 0.25f);
        }
    }
}
