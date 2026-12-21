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
        interactor.Teleporter.TeleportTo(destination.position, destinationCameraBounds);
        Debug.Log($"Door '{name}' used.");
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
