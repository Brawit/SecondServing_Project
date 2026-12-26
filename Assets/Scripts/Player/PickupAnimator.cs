using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// แอนิเมชันตอนเก็บของป่าแบบ Stardew (วางบน Player)
// ของจริงถูกลบทันทีตอนเก็บ (ระบบเซฟจะได้ไม่นับซ้ำ) ส่วนที่เห็นลอยเป็น "ภาพสำเนา" ชั่วคราว
// ลำดับ: ยืดหด → เด้งขึ้นเป็นเส้นโค้ง → พุ่งเข้าหาตัวผู้เล่น หดเล็กและจางหาย
[DisallowMultipleComponent]
public class PickupAnimator : MonoBehaviour
{
    [Header("Timing")]
    [Tooltip("ความยาวแอนิเมชันทั้งหมด (วินาที) รวมช่วงยืดหด")]
    [Min(0.05f)] [SerializeField] private float totalDuration = 0.35f;

    [Tooltip("ช่วงยืดหดตอนแรก (วินาที) ต้องน้อยกว่าความยาวทั้งหมด")]
    [Min(0f)] [SerializeField] private float squashDuration = 0.08f;

    [Tooltip("ตัวละครหยุดเดินกี่วินาทีตอนเก็บ (0 = ไม่หยุด)")]
    [Min(0f)] [SerializeField] private float movementPause = 0.2f;

    [Header("Squash")]
    [Tooltip("ขนาดตอนแบน (x = กว้าง, y = สูง) เทียบกับขนาดเดิม")]
    [SerializeField] private Vector2 squashScale = new Vector2(1.25f, 0.75f);

    [Tooltip("ขนาดตอนเด้งกลับยืดสูง (x = กว้าง, y = สูง) เทียบกับขนาดเดิม")]
    [SerializeField] private Vector2 stretchScale = new Vector2(0.85f, 1.2f);

    [Header("Flight")]
    [Tooltip("ความสูงของเส้นโค้งตอนเด้ง (หน่วยโลก 1 = 1 ช่อง tile)")]
    [Min(0f)] [SerializeField] private float arcHeight = 0.6f;

    [Tooltip("จุดที่ของลอยเข้าไป เทียบกับจุดกลางผู้เล่น")]
    [SerializeField] private Vector2 targetOffset = Vector2.zero;

    [Tooltip("ขนาดตอนจบ เทียบกับขนาดเดิม")]
    [Range(0f, 1f)] [SerializeField] private float endScale = 0.4f;

    [Tooltip("เริ่มจางเมื่อลอยไปได้กี่ส่วน (0 = จางตั้งแต่เริ่มลอย, 1 = ไม่จาง)")]
    [Range(0f, 1f)] [SerializeField] private float fadeStart = 0.6f;

    [Tooltip("วาดภาพที่ลอยทับตัวผู้เล่น (ใช้ Sorting Layer ของผู้เล่น + Order สูงกว่า 1)")]
    [SerializeField] private bool drawAbovePlayer = true;

    [Header("Sound (ไฟล์เสียงเฟส 4 / ว่างไว้ได้)")]
    [Tooltip("เสียงตอนเก็บของ")]
    [SerializeField] private AudioClip collectSound;

    [Range(0f, 1f)] [SerializeField] private float collectVolume = 1f;

    [Header("References (เว้นว่าง = หาบน GameObject เดียวกัน)")]
    [SerializeField] private PlayerController playerController;
    [SerializeField] private SpriteRenderer playerRenderer;

    private AudioSource audioSource; // สร้างเองตอนมีเสียงให้เล่นครั้งแรก
    private readonly List<GameObject> activeEffects = new List<GameObject>();

    private void Awake()
    {
        if (playerController == null)
        {
            playerController = GetComponent<PlayerController>();
        }

        if (playerRenderer == null)
        {
            playerRenderer = GetComponent<SpriteRenderer>();
        }
    }

    private void OnDisable()
    {
        // ผู้เล่นถูกปิด (เช่น เปลี่ยนฉาก) = ลบภาพสำเนาที่ค้างอยู่ทั้งหมด
        StopAllCoroutines();
        foreach (GameObject effect in activeEffects)
        {
            if (effect != null)
            {
                Destroy(effect);
            }
        }
        activeEffects.Clear();
    }

    // เล่นแอนิเมชันเก็บของ: คัดลอกภาพจาก source ที่ตำแหน่ง worldPosition
    // ต้องเรียกก่อน Destroy ของจริง (คัดลอกค่าทันทีในเมธอดนี้)
    public void PlayPickup(SpriteRenderer source, Vector3 worldPosition)
    {
        if (playerController != null)
        {
            playerController.PauseMovement(movementPause);
        }

        // [23 ธ.ค.] ไม่ได้ใส่ Collect Sound = ใช้เสียงกลางของเกม
        if (collectSound != null) PlaySound(collectSound, collectVolume);
        else GameSfx.Play("pickup", collectVolume, 0.08f);

        if (source == null || source.sprite == null)
        {
            Debug.LogWarning("PickupAnimator: Source has no SpriteRenderer/sprite. Skipping animation.", this);
            return;
        }

        SpriteRenderer copy = CreateCopy(source, worldPosition);
        StartCoroutine(AnimatePickup(copy, source.transform.lossyScale));
    }

    // สร้างภาพสำเนา (มีแค่ SpriteRenderer ไม่มี Collider / ForageItem → เก็บซ้ำไม่ได้ ระบบเซฟไม่เห็น)
    private SpriteRenderer CreateCopy(SpriteRenderer source, Vector3 worldPosition)
    {
        GameObject effect = new GameObject($"PickupFx_{source.sprite.name}");
        effect.transform.position = worldPosition;
        effect.transform.localScale = source.transform.lossyScale;

        SpriteRenderer copy = effect.AddComponent<SpriteRenderer>();
        copy.sprite = source.sprite;
        copy.color = source.color;
        copy.flipX = source.flipX;
        copy.flipY = source.flipY;
        copy.sharedMaterial = source.sharedMaterial;

        if (drawAbovePlayer && playerRenderer != null)
        {
            copy.sortingLayerID = playerRenderer.sortingLayerID;
            copy.sortingOrder = playerRenderer.sortingOrder + 1;
        }
        else
        {
            copy.sortingLayerID = source.sortingLayerID;
            copy.sortingOrder = source.sortingOrder;
        }

        activeEffects.Add(effect);
        return copy;
    }

    private IEnumerator AnimatePickup(SpriteRenderer copy, Vector3 baseScale)
    {
        Transform fx = copy.transform;
        Vector3 start = fx.position;
        Color baseColor = copy.color;

        float squash = Mathf.Min(squashDuration, totalDuration * 0.9f);
        float flight = Mathf.Max(0.01f, totalDuration - squash);

        // ---------- ช่วงยืดหด: ปกติ → แบน → ยืดสูง ----------
        float t = 0f;
        while (t < squash)
        {
            if (fx == null) yield break;

            float u = t / squash;
            Vector2 factor = u < 0.5f
                ? Vector2.Lerp(Vector2.one, squashScale, u * 2f)
                : Vector2.Lerp(squashScale, stretchScale, (u - 0.5f) * 2f);
            fx.localScale = Scale(baseScale, factor);

            t += Time.deltaTime;
            yield return null;
        }

        // ---------- ช่วงลอย: เด้งเป็นเส้นโค้ง แล้วพุ่งเข้าหาตัว ----------
        t = 0f;
        while (t < flight)
        {
            if (fx == null) yield break;

            float u = t / flight;

            // ผู้เล่นอาจขยับ (หยุดเดินสั้นกว่าแอนิเมชัน) → ตามตำแหน่งทุกเฟรม
            Vector3 target = transform.position + (Vector3)targetOffset;

            // u*u = ช่วงแรกเคลื่อนเข้าหาช้า (เห็นเด้งขึ้น) แล้วค่อยพุ่งเข้าเร็ว
            Vector3 pos = Vector3.Lerp(start, target, u * u);
            pos.y += arcHeight * 4f * u * (1f - u);
            fx.position = pos;

            // ยืดสูง → ขนาดปกติเร็วๆ แล้วหดจนถึง endScale
            Vector2 factor = u < 0.2f
                ? Vector2.Lerp(stretchScale, Vector2.one, u / 0.2f)
                : Vector2.one * Mathf.Lerp(1f, endScale, (u - 0.2f) / 0.8f);
            fx.localScale = Scale(baseScale, factor);

            // จางช่วงท้าย
            if (fadeStart < 1f && u > fadeStart)
            {
                Color c = baseColor;
                c.a = baseColor.a * (1f - (u - fadeStart) / (1f - fadeStart));
                copy.color = c;
            }

            t += Time.deltaTime;
            yield return null;
        }

        if (fx != null)
        {
            activeEffects.Remove(fx.gameObject);
            Destroy(fx.gameObject);
        }
    }

    private static Vector3 Scale(Vector3 baseScale, Vector2 factor)
    {
        return new Vector3(baseScale.x * factor.x, baseScale.y * factor.y, baseScale.z);
    }

    // เล่นเสียงแบบ 2D (ไม่เบาลงตามระยะกล้อง) / ไม่มีไฟล์ = ไม่ทำอะไร
    private void PlaySound(AudioClip clip, float volume)
    {
        if (clip == null)
        {
            return;
        }

        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
        }

        audioSource.PlayOneShot(clip, volume);
    }
}
