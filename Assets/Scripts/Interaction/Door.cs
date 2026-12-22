using UnityEngine;

// ประตูวาร์ป: กด E แล้วย้ายผู้เล่นไปจุดปลายทาง พร้อมเปลี่ยนขอบกล้อง
// ต้องมี Collider2D (Is Trigger) บนวัตถุเดียวกัน
public class Door : MonoBehaviour, IInteractable
{
    [Header("Destination")]
    [Tooltip("จุดที่ผู้เล่นจะไปโผล่ (วัตถุเปล่าวางไว้หน้าประตูอีกฝั่ง)")]
    [SerializeField] private Transform destination;

    [Tooltip("ขอบกล้องของพื้นที่ปลายทาง (เช่น CameraBoundsMap หรือ CameraBounds_Shop)")]
    [SerializeField] private Collider2D destinationCameraBounds;

    [Header("Arrival (22 Dec)")]
    [Tooltip("โผล่ชิดประตูอีกฝั่ง (ขยับจากจุดปลายทางเข้าหาประตูจนเท้าเกือบชนผนัง) ไม่ติ๊ก = โผล่ตรงจุดปลายทางพอดี")]
    [SerializeField] private bool arriveAtDoor = true;

    [Tooltip("ช่องว่างระหว่างเท้ากับผนังตอนโผล่ (ช่อง)")]
    [Min(0.02f)] [SerializeField] private float arrivalGap = 0.1f;

    [Tooltip("ประตูอีกฝั่งต้องอยู่ห่างจากจุดปลายทางไม่เกินกี่ช่อง (ไกลกว่านี้ = ใช้จุดปลายทางตามเดิม)")]
    [Min(0f)] [SerializeField] private float pairedDoorDistance = 3f;

    [Header("Rules")]
    [Tooltip("ห้ามใช้ประตูนี้ระหว่างเปิดร้าน (ติ๊กไว้กับประตูทางออกจากร้าน)")]
    [SerializeField] private bool blockedWhileServing = true;

    [Tooltip("ข้อความแจ้งเตือนตอนใช้ประตูไม่ได้เพราะเปิดร้านอยู่")]
    [SerializeField] private string blockedMessage = "You can't leave while the shop is open.";

    // [21 ธ.ค.] เสียงประตูตอนผู้เล่นใช้ (ทั้งเข้าและออก) + เสียงประตูล็อกตอนเปิดร้าน
    [Header("Sound")]
    [Tooltip("เสียงตอนผู้เล่นเปิดประตูผ่าน (เว้นว่าง = ไม่มีเสียง)")]
    [SerializeField] private AudioClip openSound;

    [Range(0f, 1f)]
    [SerializeField] private float openVolume = 0.6f;

    [Tooltip("เสียงตอนประตูล็อก ใช้ไม่ได้เพราะเปิดร้านอยู่ (เว้นว่าง = ไม่มีเสียง)")]
    [SerializeField] private AudioClip lockedSound;

    [Range(0f, 1f)]
    [SerializeField] private float lockedVolume = 1f;

    [Tooltip("เวลาขั้นต่ำระหว่างเสียงสองครั้ง (วินาที) กันเสียงรัวตอนกด E ซ้ำเร็วๆ")]
    [Min(0f)] [SerializeField] private float minSoundInterval = 0.3f;

    private AudioSource source;
    private float lastSoundTime = -999f;
    private static readonly RaycastHit2D[] arrivalHits = new RaycastHit2D[16];

    public AudioClip OpenSound
    {
        get => openSound;
        set => openSound = value;
    }

    public AudioClip LockedSound
    {
        get => lockedSound;
        set => lockedSound = value;
    }

    public bool BlockedWhileServing => blockedWhileServing;

    private void Awake()
    {
        if (destination == null) Debug.LogWarning($"Door '{name}': Destination is not assigned.", this);
        if (GetComponent<Collider2D>() == null) Debug.LogWarning($"Door '{name}': Needs a Collider2D (Is Trigger) to be found by the player.", this);
    }

    // ---------- IInteractable ----------

    public bool CanInteract(PlayerInteractor interactor)
    {
        return destination != null && interactor != null && interactor.Teleporter != null;
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (blockedWhileServing && ShopManager.Instance != null && ShopManager.Instance.IsServing)
        {
            NotificationUI.Post(blockedMessage);
            PlaySound(lockedSound, lockedVolume);
            return;
        }

        PlaySound(openSound, openVolume);
        interactor.Teleporter.TeleportTo(GetArrivalPosition(interactor), destinationCameraBounds);
        Debug.Log($"Door '{name}' used.");
    }

    // ---------- จุดโผล่ ----------

    // [22 ธ.ค. ผู้ใช้] จุดปลายทางเดิมห่างประตูราว 1 ช่อง ดูเหมือนเดินเลยประตูไปแล้ว → ขยับเข้าหาประตูอีกฝั่ง
    // ไม่ย้ายวัตถุจุดปลายทางในฉาก เพราะลูกค้าใช้จุดเดียวกัน (ShopEntryFront)
    private Vector3 GetArrivalPosition(PlayerInteractor interactor)
    {
        Vector2 start = destination.position;
        Door paired = arriveAtDoor ? FindPairedDoor(start) : null;
        BoxCollider2D box = interactor.GetComponent<BoxCollider2D>();
        if (paired == null || box == null)
        {
            return destination.position;
        }

        // เดินตรงแกนเดียว (ขึ้นลง หรือ ซ้ายขวา) ไปไม่เกินกลางประตู
        Vector2 toDoor = (Vector2)paired.transform.position - start;
        Vector2 direction;
        float distance;
        if (Mathf.Abs(toDoor.y) >= Mathf.Abs(toDoor.x))
        {
            direction = new Vector2(0f, Mathf.Sign(toDoor.y));
            distance = Mathf.Abs(toDoor.y);
        }
        else
        {
            direction = new Vector2(Mathf.Sign(toDoor.x), 0f);
            distance = Mathf.Abs(toDoor.x);
        }
        if (distance < 0.01f)
        {
            return destination.position;
        }

        // ลากกล่องเท้าของผู้เล่นไปหาประตู หยุดก่อนชนผนัง
        Vector3 scale = interactor.transform.lossyScale;
        Vector2 size = new Vector2(box.size.x * Mathf.Abs(scale.x), box.size.y * Mathf.Abs(scale.y));
        Vector2 offset = new Vector2(box.offset.x * scale.x, box.offset.y * scale.y);
        ContactFilter2D filter = new ContactFilter2D { useTriggers = false };
        int count = Physics2D.BoxCast(start + offset, size, 0f, direction, filter, arrivalHits, distance + arrivalGap);
        for (int i = 0; i < count; i++)
        {
            Collider2D hit = arrivalHits[i].collider;
            if (hit == null || hit.transform.IsChildOf(interactor.transform)) continue;
            distance = Mathf.Min(distance, Mathf.Max(0f, arrivalHits[i].distance - arrivalGap));
        }

        Vector2 arrival = start + direction * distance;
        return new Vector3(arrival.x, arrival.y, destination.position.z);
    }

    // ประตูที่ใกล้จุดปลายทางที่สุด = ประตูอีกฝั่ง
    private Door FindPairedDoor(Vector2 point)
    {
        Door nearest = null;
        float best = pairedDoorDistance;
        foreach (Door door in FindObjectsByType<Door>(FindObjectsSortMode.None))
        {
            if (door == this) continue;
            float distance = Vector2.Distance(door.transform.position, point);
            if (distance <= best)
            {
                best = distance;
                nearest = door;
            }
        }
        return nearest;
    }

    // ---------- เสียง ----------

    private void PlaySound(AudioClip clip, float volume)
    {
        if (clip == null || Time.time - lastSoundTime < minSoundInterval)
        {
            return;
        }

        if (source == null)
        {
            source = GetComponent<AudioSource>();
            if (source == null) source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f; // เสียง 2D ได้ยินเท่ากันไม่ว่ากล้องอยู่ไหน (ผู้เล่นวาร์ปไปแล้วเสียงยังดังต่อ)
        }

        lastSoundTime = Time.time;
        source.PlayOneShot(clip, volume);
    }

    // วาดเส้นจากประตูไปจุดปลายทางใน Scene view
    private void OnDrawGizmos()
    {
        if (destination == null)
        {
            return;
        }

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(transform.position, destination.position);
        Gizmos.DrawWireSphere(destination.position, 0.25f);
    }
}
