using System.Collections.Generic;
using UnityEngine;

// [ความลึก 11 ธ.ค.] ทำให้ผู้เล่นอยู่หน้า/หลังต้นไม้ บ้าน เฟอร์นิเจอร์ได้ถูกต้อง + เดินผ่านช่องแคบ 1 ช่องได้ง่าย
// - ไม่ต้องวางในฉาก: ถ้าผู้เล่นยังไม่มีคอมโพเนนต์นี้ จะเพิ่มให้เองตอนเริ่มเกม (เพิ่มเองบน Player ก็ได้ ถ้าอยากปรับค่าใน Inspector)
// - 1) ตัวกันทางของผู้เล่นเหลือแค่บริเวณเท้า (ขอบบนอยู่กลางตัว) ส่วนหัวถึงเข่าซ้อนหน้าวัตถุได้
// - 2) เรียงการวาดตามความสูงบนจอ: กล้องเรียงตามแกน Y (ต่ำกว่า = วาดทีหลัง = อยู่หน้า)
//      ผู้เล่นใช้ลำดับการวาดเดียวกับวัตถุในโลก (5) และวัตถุใช้จุดหมุนที่ขอบล่างเป็นจุดเรียง
// - 3) วัตถุที่บังผู้เล่น (ผู้เล่นอยู่หลังวัตถุ) ค่อยๆ จางลง เดินออกมาแล้วกลับเป็นปกติ
// - วัตถุที่สนใจ = SpriteRenderer ใต้ World_Blockout, Village_Blockout, Interior_Decor ที่มีลำดับการวาด = World Object Order
public class PlayerDepth : MonoBehaviour
{
    [Header("Foot Collider")]
    [Tooltip("เปลี่ยน BoxCollider2D ของผู้เล่นให้กันทางแค่บริเวณเท้า")]
    [SerializeField] private bool useFootCollider = true;

    [Tooltip("ขนาดตัวกันทางที่เท้า (หน่วยโลก 1 = 1 ช่อง) กว้างน้อยกว่า 1 จะเดินผ่านช่องแคบ 1 ช่องได้ง่าย")]
    [SerializeField] private Vector2 footSize = new Vector2(0.6f, 0.4f);

    [Tooltip("ตำแหน่งตัวกันทางจากกลางตัว (ขอบบนควรอยู่ที่กลางตัวพอดี: offset y = -size y / 2)")]
    [SerializeField] private Vector2 footOffset = new Vector2(0f, -0.2f);

    [Header("Sorting")]
    [Tooltip("ลำดับการวาดของวัตถุในโลก (ต้นไม้ บ้าน เฟอร์นิเจอร์) ผู้เล่นจะใช้ค่านี้ด้วย")]
    [SerializeField] private int worldObjectOrder = 5;

    [Tooltip("ชื่อวัตถุแม่ในฉากที่เก็บต้นไม้ บ้าน เฟอร์นิเจอร์")]
    [SerializeField] private string[] occluderRoots = { "World_Blockout", "Village_Blockout", "Interior_Decor" };

    [Header("Fade When Behind")]
    [Tooltip("ความทึบของวัตถุตอนบังผู้เล่น (0 = หายไป, 1 = ไม่จาง)")]
    [Range(0f, 1f)] [SerializeField] private float fadedAlpha = 0.4f;

    [Tooltip("ความเร็วในการจาง/กลับเป็นปกติ (ต่อวินาที)")]
    [Min(0.1f)] [SerializeField] private float fadeSpeed = 6f;

    [Tooltip("[13 ธ.ค. รอบ 5] ภาพวัตถุต้องทับตัวผู้เล่นในแนวนอนอย่างน้อยกี่ส่วนของความกว้างตัว ถึงจะจาง\n" +
             "(ยืนด้านข้างวัตถุ = ภาพแค่แตะขอบ ไม่จาง / 0 = แตะนิดเดียวก็จางแบบเดิม)")]
    [Range(0f, 1f)] [SerializeField] private float minSideOverlap = 0.4f;

    [Header("Debug")]
    [SerializeField] private bool logSetup = true;

    private SpriteRenderer playerRenderer;
    private readonly List<SpriteRenderer> occluders = new List<SpriteRenderer>();
    private readonly List<float> baseAlphas = new List<float>();

    // เพิ่มคอมโพเนนต์ให้ผู้เล่นเองตอนโหลดฉาก (ถ้ายังไม่มี)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoAttach()
    {
        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player != null && player.GetComponent<PlayerDepth>() == null)
        {
            player.gameObject.AddComponent<PlayerDepth>();
        }
    }

    private void Awake()
    {
        playerRenderer = GetComponent<SpriteRenderer>();
        SetupCameraSorting();
        SetupPlayer();
    }

    private void Start()
    {
        // Start = หลังทุกวัตถุในฉากพร้อมแล้ว
        CollectOccluders();

        // [โต๊ะหรู L2 14 ธ.ค.] เฟอร์นิเจอร์ที่สร้างใหม่ระหว่างเล่น (เช่น โต๊ะที่ซื้อมาแล้ววาง) ต้องจางได้ด้วย = เก็บรายการใหม่ทุกครั้งที่เฟอร์นิเจอร์เปลี่ยน
        if (FurnitureManager.Instance != null)
        {
            FurnitureManager.Instance.OnChanged += RefreshOccluders;
        }
    }

    private void OnDestroy()
    {
        if (FurnitureManager.Instance != null)
        {
            FurnitureManager.Instance.OnChanged -= RefreshOccluders;
        }
    }

    // [โต๊ะหรู L2] คืนความทึบเดิมให้ทุกชิ้นก่อน (ไม่ให้ชิ้นที่กำลังจางถูกจำค่าจางเป็นค่าปกติ) แล้วเก็บรายการใหม่ ไม่เขียน Console ซ้ำ
    private void RefreshOccluders()
    {
        for (int i = 0; i < occluders.Count; i++)
        {
            if (occluders[i] == null)
            {
                continue;
            }

            Color color = occluders[i].color;
            color.a = baseAlphas[i];
            occluders[i].color = color;
        }

        CollectOccluders(false);
    }

    // ---------- ตั้งค่า ----------

    // กล้องเรียงตามแกน Y (ตั้งทุกกล้อง เผื่อมีกล้องมากกว่าหนึ่งตัว)
    private void SetupCameraSorting()
    {
        foreach (Camera cam in Camera.allCameras)
        {
            cam.transparencySortMode = TransparencySortMode.CustomAxis;
            cam.transparencySortAxis = new Vector3(0f, 1f, 0f);
        }
    }

    private void SetupPlayer()
    {
        if (useFootCollider)
        {
            BoxCollider2D box = GetComponent<BoxCollider2D>();
            if (box != null)
            {
                Vector3 scale = transform.lossyScale;
                box.size = new Vector2(footSize.x / Mathf.Max(0.0001f, Mathf.Abs(scale.x)), footSize.y / Mathf.Max(0.0001f, Mathf.Abs(scale.y)));
                box.offset = new Vector2(footOffset.x / Mathf.Max(0.0001f, Mathf.Abs(scale.x)), footOffset.y / Mathf.Max(0.0001f, Mathf.Abs(scale.y)));
            }
            else
            {
                Debug.LogWarning("PlayerDepth: Player has no BoxCollider2D. Foot collider was not applied.", this);
            }
        }

        if (playerRenderer != null)
        {
            playerRenderer.sortingOrder = worldObjectOrder;
            playerRenderer.spriteSortPoint = SpriteSortPoint.Pivot;
        }
        else
        {
            Debug.LogWarning("PlayerDepth: Player has no SpriteRenderer. Sorting was not applied.", this);
        }
    }

    private void CollectOccluders(bool log = true)
    {
        occluders.Clear();
        baseAlphas.Clear();

        foreach (string rootName in occluderRoots)
        {
            GameObject root = GameObject.Find(rootName);
            if (root == null)
            {
                continue;
            }

            foreach (SpriteRenderer spriteRenderer in root.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (spriteRenderer.sortingOrder != worldObjectOrder)
                {
                    continue; // ของแบนบนพื้น (พรม ดอกไม้) ไม่ต้องเรียงและไม่ต้องจาง
                }

                // จุดหมุนของภาพวัตถุอยู่กลางขอบล่าง = ใช้เป็นจุดเรียง
                // [13 ธ.ค. รอบ 5] ยกเว้นภาพตัวโต๊ะลูกค้า (เรียงที่กลางภาพ ตั้งโดย FurnitureManager)
                if (!FurnitureManager.IsTableTopArt(spriteRenderer))
                {
                    spriteRenderer.spriteSortPoint = SpriteSortPoint.Pivot;
                }
                occluders.Add(spriteRenderer);
                baseAlphas.Add(spriteRenderer.color.a);
            }
        }

        // [13 ธ.ค. รอบ 4] เฟอร์นิเจอร์ที่ย้ายได้ (เตา เคาน์เตอร์ ฯลฯ ที่ไม่ได้อยู่ใต้วัตถุแม่ด้านบน) จางได้ด้วย
        if (FurnitureManager.Instance != null)
        {
            foreach (PlacedFurniture piece in FurnitureManager.Instance.Pieces)
            {
                if (piece == null)
                {
                    continue;
                }

                foreach (SpriteRenderer spriteRenderer in piece.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (spriteRenderer.sortingOrder != worldObjectOrder || occluders.Contains(spriteRenderer))
                    {
                        continue;
                    }

                    if (!FurnitureManager.IsTableTopArt(spriteRenderer))
                    {
                        spriteRenderer.spriteSortPoint = SpriteSortPoint.Pivot;
                    }
                    occluders.Add(spriteRenderer);
                    baseAlphas.Add(spriteRenderer.color.a);
                }
            }
        }

        if (logSetup && log)
        {
            Debug.Log($"PlayerDepth: Foot collider {(useFootCollider ? footSize.ToString() : "off")}, Y sorting on, {occluders.Count} objects can fade.");
        }
    }

    // ---------- จางเมื่อบัง ----------

    private void LateUpdate()
    {
        if (playerRenderer == null || occluders.Count == 0)
        {
            return;
        }

        Bounds playerBounds = playerRenderer.bounds;
        float playerY = SortY(playerRenderer);
        float minOverlapX = playerBounds.size.x * minSideOverlap;
        float step = fadeSpeed * Time.deltaTime;

        for (int i = 0; i < occluders.Count; i++)
        {
            SpriteRenderer occluder = occluders[i];
            if (occluder == null)
            {
                continue;
            }

            // บัง = วัตถุถูกวาดหน้าผู้เล่น (จุดเรียงต่ำกว่า) และภาพทับตัวผู้เล่นจริง
            // [13 ธ.ค. รอบ 5] - จุดเรียงใช้แบบเดียวกับที่กล้องใช้วาด (ขอบล่าง หรือกลางภาพของโต๊ะลูกค้า)
            //                - ต้องทับในแนวนอนพอสมควร (ยืนข้างๆ ภาพแค่แตะขอบ = ไม่จาง)
            Bounds occluderBounds = occluder.bounds;
            float overlapX = Mathf.Min(occluderBounds.max.x, playerBounds.max.x) - Mathf.Max(occluderBounds.min.x, playerBounds.min.x);
            // [13 ธ.ค. ดึก ผู้ใช้] + กลางตัวผู้เล่นต้องอยู่ในความกว้างของภาพวัตถุ
            //   (โต๊ะแนวตั้ง: ยืนข้างครึ่งบนของโต๊ะ ภาพโต๊ะกว้างกว่าตัวกันทางเลยทับตัวเกิน 40% แต่กลางตัวอยู่นอกภาพ = ยืนข้างๆ ไม่ใช่ข้างหลัง)
            float playerCenterX = playerBounds.center.x;
            bool covering = occluder.isVisible
                && SortY(occluder) < playerY
                && occluderBounds.Intersects(playerBounds)
                && overlapX > 0f
                && overlapX >= minOverlapX
                && playerCenterX > occluderBounds.min.x
                && playerCenterX < occluderBounds.max.x;

            float target = covering ? baseAlphas[i] * fadedAlpha : baseAlphas[i];
            Color color = occluder.color;
            if (!Mathf.Approximately(color.a, target))
            {
                color.a = Mathf.MoveTowards(color.a, target, step);
                occluder.color = color;
            }
        }
    }

    // [13 ธ.ค. รอบ 5] ตำแหน่ง Y ที่กล้องใช้เรียงภาพนี้ (เรียงที่จุดหมุน = ตำแหน่งวัตถุ / ไม่งั้น = กลางภาพ)
    private static float SortY(SpriteRenderer spriteRenderer)
    {
        return spriteRenderer.spriteSortPoint == SpriteSortPoint.Pivot
            ? spriteRenderer.transform.position.y
            : spriteRenderer.bounds.center.y;
    }

    private void OnValidate()
    {
        footSize.x = Mathf.Max(0.05f, footSize.x);
        footSize.y = Mathf.Max(0.05f, footSize.y);
    }
}
