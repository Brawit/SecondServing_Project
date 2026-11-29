using System.Collections;
using UnityEngine;

// [v2] สลบเพราะ Stamina ติดลบ (แบบที่ผู้ใช้ออกแบบ 29 พ.ย.)
// - Stamina เหลือ 0 = ยังทำกิจกรรมได้ / ใช้ Stamina ต่อจนติดลบ = สลบ (PlayerStats ยิง OnStaminaOverdrawn)
// - สลบคนเดียว: ตัวเอียงล้ม → จอค่อยๆ มืด → ค้างมืด → เวลาผ่านไป 2 ชั่วโมง → ได้ Stamina 10% ของเพดาน → จอค่อยๆ สว่าง ลุกขึ้นที่จุดเดิม
// - ต่างจากสลบตอนตี 3 (GameClock.OnPassedOut) และสลบเพราะ Health หมด: ไม่จบวัน ไม่เซฟ ไม่ส่งจดหมาย
// - ถ้าเวลา 2 ชั่วโมงเลยตี 3 = ปล่อยให้การสลบตอนดึกทำงานตามปกติ (หน้าสรุปวัน → วันใหม่)
// - ระหว่างสลบ: นาฬิกาหยุด เดินไม่ได้ ใช้ Hotbar ไม่ได้ เปิดกระเป๋าไม่ได้ กด E ไม่ได้
//
// [เฟส 3] NPC พาไปส่ง (ยังไม่ทำ ตอนนี้ไม่มี NPC → สลบคนเดียวเสมอ):
// - มี NPC อยู่แถวนั้น = NPC พาไปส่งคลินิก/สถานพยาบาล
// - NPC ทั่วไปที่สุ่มตามแผนที่ = "ผู้ไม่ประสงค์ออกนาม" พามา / NPC ที่มีชื่อและเนื้อเรื่อง = บอกชื่อคนที่พามา
// - ได้ Stamina 30% ของเพดาน + เวลาผ่านไป 4 ชั่วโมง
// - สลบหลัง 18:00 = ตื่นที่คลินิกตอนเช้าวันถัดไปแทน
// ค่าตัวเลขเก็บไว้ในหัวข้อ "Rescued by NPC" แล้ว จุดต่อคือ FindRescuer()
[RequireComponent(typeof(PlayerStats))]
public class ExhaustionCollapse : MonoBehaviour
{
    [Header("Alone")]
    [Tooltip("Stamina ที่ได้ตอนตื่น เป็นสัดส่วนของเพดาน (0.1 = 10%) ปัดลง")]
    [Range(0f, 1f)] [SerializeField] private float aloneStaminaPercent = 0.10f;

    [Tooltip("เวลาในเกมที่ผ่านไประหว่างสลบ (ชั่วโมง)")]
    [Min(0)] [SerializeField] private int aloneHoursPassed = 2;

    [Header("Fade (real seconds)")]
    [Tooltip("จอค่อยๆ มืดนานกี่วินาที")]
    [Min(0f)] [SerializeField] private float fadeOutSeconds = 1f;

    [Tooltip("ค้างจอมืดนานกี่วินาที")]
    [Min(0f)] [SerializeField] private float holdBlackSeconds = 1f;

    [Tooltip("จอค่อยๆ สว่างนานกี่วินาที")]
    [Min(0f)] [SerializeField] private float fadeInSeconds = 1f;

    [Header("Look")]
    [Tooltip("หมุนตัวผู้เล่นระหว่างสลบ (แทนแอนิเมชันล้ม จนกว่าจะมีภาพจริงในเฟส 4)")]
    [SerializeField] private bool tiltPlayerWhileCollapsed = true;

    [Tooltip("มุมที่หมุน (องศา)")]
    [SerializeField] private float tiltAngle = 90f;

    [Header("Messages")]
    [Tooltip("ข้อความตอนตื่น ({0} = จำนวนชั่วโมงที่ผ่านไป)")]
    [SerializeField] private string aloneWakeMessageFormat = "You collapsed from exhaustion. {0} hours have passed.";

    [Header("Rescued by NPC (Phase 3, not used yet)")]
    [Tooltip("[เฟส 3] Stamina ที่ได้ตอนตื่นที่คลินิก เป็นสัดส่วนของเพดาน")]
    [Range(0f, 1f)] [SerializeField] private float rescuedStaminaPercent = 0.30f;

    [Tooltip("[เฟส 3] เวลาในเกมที่ผ่านไป เมื่อ NPC พาไปส่งคลินิก (ชั่วโมง)")]
    [Min(0)] [SerializeField] private int rescuedHoursPassed = 4;

    [Tooltip("[เฟส 3] สลบตั้งแต่ชั่วโมงนี้ขึ้นไป = ตื่นที่คลินิกตอนเช้าวันถัดไป")]
    [SerializeField] private int rescuedNextMorningAfterHour = 18;

    // กำลังสลบอยู่ไหม (ให้ระบบอื่นเช็กเพื่อไม่รับปุ่ม เช่น Hotbar กระเป๋า)
    public static bool IsCollapsed { get; private set; }

    // [เฟส 3] ค่าของการพาไปส่งคลินิก (ให้ระบบ NPC อ่าน)
    public float RescuedStaminaPercent => rescuedStaminaPercent;
    public int RescuedHoursPassed => rescuedHoursPassed;
    public int RescuedNextMorningAfterHour => rescuedNextMorningAfterHour;

    private PlayerStats stats;
    private PlayerController controller;
    private Rigidbody2D rb;
    private Coroutine routine;
    private Quaternion savedRotation;
    private bool tilted;
    private bool pausedClockByThis;

    // ล้างค่า static ตอนเริ่ม Play (เผื่อปิด Domain Reload)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        IsCollapsed = false;
    }

    private void Awake()
    {
        stats = GetComponent<PlayerStats>();
        controller = GetComponent<PlayerController>();
        rb = GetComponent<Rigidbody2D>();
    }

    private void OnEnable()
    {
        if (stats != null)
        {
            stats.OnStaminaOverdrawn += HandleStaminaOverdrawn;
        }
    }

    private void OnDisable()
    {
        if (stats != null)
        {
            stats.OnStaminaOverdrawn -= HandleStaminaOverdrawn;
        }

        // ถูกปิดกลางคัน: คืนทุกอย่างไม่ให้เกมค้าง
        if (routine != null)
        {
            StopCoroutine(routine);
            routine = null;
            Untilt();
            ResumeClockIfPausedByThis();
            ScreenFader.Get().SetBlack(false);
            if (controller != null) controller.SetCanMove(true);
            IsCollapsed = false;
        }
    }

    private void HandleStaminaOverdrawn()
    {
        // สลบอยู่แล้ว = ไม่สลบซ้อน
        if (IsCollapsed)
        {
            return;
        }

        routine = StartCoroutine(CollapseRoutine());
    }

    private IEnumerator CollapseRoutine()
    {
        IsCollapsed = true;
        GameClock clock = GameClock.Instance;

        // [เฟส 3] มี NPC พาไปส่งไหม ตอนนี้ยังไม่มี = สลบคนเดียวเสมอ
        string rescuer = FindRescuer();
        if (rescuer != null)
        {
            Debug.LogWarning($"ExhaustionCollapse: Rescue by '{rescuer}' is not implemented yet (Phase 3). Collapsing alone.");
        }

        float percent = aloneStaminaPercent;
        int hours = aloneHoursPassed;
        string timeText = clock != null ? clock.GetTimeString() : "no clock";
        Debug.Log($"ExhaustionCollapse: Player collapsed from exhaustion at {timeText} (alone, +{hours}h, Stamina {percent:P0}).");

        // ล็อกผู้เล่น + หยุดนาฬิกา (ถ้ามีคนหยุดไว้ก่อนแล้ว ไม่ยุ่ง)
        if (controller != null) controller.SetCanMove(false);
        pausedClockByThis = false;
        if (clock != null && !clock.IsPaused)
        {
            clock.Pause();
            pausedClockByThis = true;
        }

        Tilt();

        ScreenFader fader = ScreenFader.Get();
        yield return fader.Fade(1f, fadeOutSeconds);

        if (holdBlackSeconds > 0f)
        {
            yield return new WaitForSecondsRealtime(holdBlackSeconds);
        }

        // ข้ามเวลา (AdvanceTo หยุดที่ตี 3 และเรียกการสลบตอนดึกเองถ้าเลย)
        bool dayEnding = false;
        if (clock != null && hours > 0)
        {
            clock.AdvanceTo(clock.TotalMinutes + hours * 60);
            dayEnding = clock.IsWaitingForDayEnd;
        }

        if (dayEnding)
        {
            // เลยตี 3: ให้ DayEndManager ทำต่อ (หน้าสรุปวัน → วันใหม่ เติมเต็มทุกค่า ปลดล็อกการเดินเอง)
            ResumeClockIfPausedByThis();
            Untilt();
            fader.SetBlack(false);
            IsCollapsed = false;
            routine = null;
            Debug.Log("ExhaustionCollapse: Time passed the pass-out hour. Handing over to the normal late-night pass-out.");
            yield break;
        }

        stats.RestoreStaminaPercent(percent);
        Untilt();

        yield return fader.Fade(0f, fadeInSeconds);

        ResumeClockIfPausedByThis();
        if (controller != null) controller.SetCanMove(true);
        NotificationUI.Post(string.Format(aloneWakeMessageFormat, hours));
        Debug.Log($"ExhaustionCollapse: Woke up at {(clock != null ? clock.GetTimeString() : "no clock")} with Stamina {stats.Stamina:0}/{stats.MaxStamina}.");

        IsCollapsed = false;
        routine = null;
    }

    // [เฟส 3] คืนชื่อคนที่พาไปส่ง ("" = ผู้ไม่ประสงค์ออกนาม) / null = ไม่มีใครอยู่แถวนั้น สลบคนเดียว
    protected virtual string FindRescuer()
    {
        return null;
    }

    private void Tilt()
    {
        if (!tiltPlayerWhileCollapsed || tilted)
        {
            return;
        }

        savedRotation = transform.rotation;
        Quaternion target = savedRotation * Quaternion.Euler(0f, 0f, tiltAngle);
        transform.rotation = target;
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.rotation = target.eulerAngles.z;
        }
        tilted = true;
    }

    private void Untilt()
    {
        if (!tilted)
        {
            return;
        }

        transform.rotation = savedRotation;
        if (rb != null)
        {
            rb.rotation = savedRotation.eulerAngles.z;
        }
        tilted = false;
    }

    private void ResumeClockIfPausedByThis()
    {
        if (pausedClockByThis && GameClock.Instance != null)
        {
            GameClock.Instance.Resume();
        }
        pausedClockByThis = false;
    }

    // ---------- Debug (คลิกขวาที่หัวคอมโพเนนต์ใน Inspector ระหว่าง Play) ----------

    [ContextMenu("Debug: Collapse Now")]
    private void DebugCollapseNow()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("ExhaustionCollapse: Enter Play mode first.");
            return;
        }

        HandleStaminaOverdrawn();
    }
}
