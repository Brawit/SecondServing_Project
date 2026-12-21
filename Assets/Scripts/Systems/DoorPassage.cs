using UnityEngine;

// [20 ธ.ค. ค่ำ] ประตูที่ NPC เดินทะลุเข้าออก (ใส่ไว้ที่ภาพประตู เช่น DoorSouth_1)
// - OutsidePosition = จุดในช่องประตู ลูกค้าเกิดตรงนี้ตอนเข้า และหายตรงนี้ตอนออก
// - PlayOpenSound() = เสียงเปิดประตู มีตัวกันไม่ให้เล่นซ้อนถี่เกินไปตอนหลายคนเดินผ่านพร้อมกัน
// ประตูหน้าร้านเลื่อนตามเลเวลร้าน (ShopExpansion ย้ายวัตถุนี้) จุดในช่องประตูจึงเลื่อนตามเอง
// NPC อื่นในอนาคตที่เดินเข้าออกบ้านหรือร้านใช้คอมโพเนนต์นี้ได้เลย
public class DoorPassage : MonoBehaviour
{
    [Header("Passage")]
    [Tooltip("ระยะจากตำแหน่งวัตถุนี้ไปยังจุดในช่องประตู (หน่วยช่อง) ค่าลบ = ต่ำลงไปทางนอกร้าน")]
    [SerializeField] private Vector2 outsideOffset = new Vector2(0f, -0.25f);

    [Header("Sound")]
    [Tooltip("เสียงเปิดประตู (เว้นว่าง = ไม่มีเสียง)")]
    [SerializeField] private AudioClip openSound;

    [Range(0f, 1f)]
    [SerializeField] private float volume = 0.6f;

    [Tooltip("สุ่มความสูงเสียงเล็กน้อยทุกครั้ง จะได้ไม่ซ้ำจนน่าเบื่อ")]
    [SerializeField] private Vector2 pitchRange = new Vector2(0.94f, 1.06f);

    [Tooltip("เวลาขั้นต่ำระหว่างเสียงสองครั้ง (วินาที) กันเสียงซ้อนตอนหลายคนเดินผ่านพร้อมกัน")]
    [Min(0f)] [SerializeField] private float minInterval = 0.3f;

    [SerializeField] private bool verboseLog;

    private AudioSource source;
    private float lastPlayTime = -999f;

    // จุดในช่องประตู (ตำแหน่งโลก)
    public Vector3 OutsidePosition
    {
        get
        {
            Vector3 p = transform.position;
            return new Vector3(p.x + outsideOffset.x, p.y + outsideOffset.y, 0f);
        }
    }

    public AudioClip OpenSound
    {
        get => openSound;
        set => openSound = value;
    }

    private void Awake()
    {
        EnsureSource();
    }

    private void EnsureSource()
    {
        if (source != null)
        {
            return;
        }

        source = GetComponent<AudioSource>();
        if (source == null)
        {
            source = gameObject.AddComponent<AudioSource>();
        }

        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f; // เสียง 2D ได้ยินเท่ากันทุกที่ในร้าน
    }

    public void PlayOpenSound()
    {
        if (openSound == null)
        {
            return;
        }

        if (Time.time - lastPlayTime < minInterval)
        {
            if (verboseLog) Debug.Log($"DoorPassage '{name}': Sound skipped (played {Time.time - lastPlayTime:0.00}s ago).", this);
            return;
        }

        EnsureSource();
        lastPlayTime = Time.time;
        source.pitch = Random.Range(Mathf.Min(pitchRange.x, pitchRange.y), Mathf.Max(pitchRange.x, pitchRange.y));
        source.PlayOneShot(openSound, volume);
        if (verboseLog) Debug.Log($"DoorPassage '{name}': Played open sound.", this);
    }

    [ContextMenu("Debug: Play Open Sound")]
    private void DebugPlayOpenSound()
    {
        lastPlayTime = -999f;
        PlayOpenSound();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.6f, 0.1f, 0.9f);
        Gizmos.DrawWireSphere(OutsidePosition, 0.2f);
    }
}
