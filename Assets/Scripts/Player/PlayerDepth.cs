using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// [ความลึก 11 ธ.ค.] ทำให้ผู้เล่นอยู่หน้า/หลังต้นไม้ บ้าน เฟอร์นิเจอร์ได้ถูกต้อง + เดินผ่านช่องแคบ 1 ช่องได้ง่าย
// - ไม่ต้องวางในฉาก: ถ้าผู้เล่นยังไม่มีคอมโพเนนต์นี้ จะเพิ่มให้เองตอนเริ่มเกม (เพิ่มเองบน Player ก็ได้ ถ้าอยากปรับค่าใน Inspector)
// - 1) ตัวกันทางของผู้เล่นเหลือแค่บริเวณเท้า (ขอบบนอยู่กลางตัว) ส่วนหัวถึงเข่าซ้อนหน้าวัตถุได้
// - 2) เรียงการวาดตามความสูงบนจอ: กล้องเรียงตามแกน Y (ต่ำกว่า = วาดทีหลัง = อยู่หน้า)
//      ผู้เล่นใช้ลำดับการวาดเดียวกับวัตถุในโลก (5) และวัตถุใช้จุดหมุนที่ขอบล่างเป็นจุดเรียง
// - 3) [26 ธ.ค. ผู้ใช้] วัตถุจางเฉพาะตอนบังผู้เล่นมิดทั้งตัว (ยังเห็นตัวอยู่บางส่วน = ไม่จาง)
//      วัดจากพิกเซลจริงของภาพ ที่ว่างข้างลำต้นไม่นับว่าบัง / หลายชิ้นช่วยกันบังจนมิด = จางทุกชิ้นที่บัง
// - 4) ตู้จดหมาย ป้ายเมนูนิยม กล่องขายของ: เรียงหน้า/หลังตามจุดที่ยืนเหมือนวัตถุอื่น และป้ายข้อความเลื่อนขึ้นพ้นหัวผู้เล่น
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

    [Tooltip("[26 ธ.ค. ผู้ใช้] ยืนหลังวัตถุได้ชิดขึ้นกี่ช่อง (ลดขอบบนของตัวกันทาง) ด้านหน้าและด้านข้างเหมือนเดิม\n" +
             "ควรน้อยกว่าความสูงตัวกันทางของผู้เล่น (0.4) ไม่งั้นเดินลอดระหว่างของที่วางต่อกันได้")]
    [Range(0f, 0.38f)] [SerializeField] private float behindReach = 0.1f;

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

    [Tooltip("ตัวผู้เล่นต้องถูกบังกี่ส่วน วัตถุถึงเริ่มจาง (1 = มิดทุกจุด)")]
    [Range(0.1f, 1f)] [SerializeField] private float hiddenToFade = 0.9f;

    [Tooltip("จางอยู่แล้ว: ถูกบังน้อยกว่านี้ถึงกลับเป็นปกติ (ต่ำกว่าค่าบน กันภาพกะพริบ)")]
    [Range(0f, 1f)] [SerializeField] private float hiddenToKeepFading = 0.7f;

    [Header("Signs")]
    [Tooltip("ระยะห่างจากหัวผู้เล่นถึงป้ายข้อความของตู้จดหมาย ป้ายเมนู และกล่องขายของ")]
    [Min(0f)] [SerializeField] private float labelGap = 0.2f;

    [Header("Debug")]
    [SerializeField] private bool logSetup = true;

    private SpriteRenderer playerRenderer;
    private readonly List<SpriteRenderer> occluders = new List<SpriteRenderer>();
    private readonly List<float> baseAlphas = new List<float>();

    // จุดตรวจบนตัวผู้เล่น (สัดส่วนของกรอบตัว 0–1) เว้นขอบไว้ เพราะมุมกรอบเป็นที่ว่าง
    private static readonly float[] SampleX = { 0.25f, 0.5f, 0.75f };
    private static readonly float[] SampleY = { 0.08f, 0.28f, 0.5f, 0.72f, 0.9f };
    private readonly Vector2[] samplePoints = new Vector2[15];
    private readonly bool[] sampleHidden = new bool[15];
    private readonly HashSet<SpriteRenderer> covering = new HashSet<SpriteRenderer>();
    private readonly Dictionary<Sprite, SolidPixels> masks = new Dictionary<Sprite, SolidPixels>();
    private readonly Dictionary<BoxCollider2D, Vector2> loweredBlockers = new Dictionary<BoxCollider2D, Vector2>(); // ขนาดหลังลดแล้ว
    private bool isFading;

    // พิกเซลทึบของภาพ 1 ภาพ
    private class SolidPixels
    {
        public int width;
        public int height;
        public bool[] solid;
    }

    private class SignLabel
    {
        public Transform transform;
        public float baseY;
    }
    private readonly List<SignLabel> signLabels = new List<SignLabel>();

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
        SetupSigns();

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

    // [เฟส 2 ข้อ 6] มีต้นไม้/หินใหม่ระหว่างเล่น (พายุ ต้นอ่อนโต) = เก็บรายการใหม่ ให้จางตอนบังผู้เล่นได้
    public static void NotifyWorldObjectsChanged()
    {
        PlayerDepth depth = FindFirstObjectByType<PlayerDepth>();
        if (depth != null) depth.RefreshOccluders();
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
                LowerBlocker(spriteRenderer.gameObject);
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

    // ---------- ยืนหลังวัตถุได้ชิด ----------

    // เดิมตัวกันทางกินที่ด้านหลังวัตถุ ยืนข้างหลังแล้วเหลือช่องว่าง วัตถุไม่บังขาเลย
    // ลดเฉพาะขอบบนของตัวกันทาง (ครั้งเดียวต่อชิ้น) ขอบล่างและความกว้างไม่เปลี่ยน
    private void LowerBlocker(GameObject target)
    {
        if (behindReach <= 0f) return;
        foreach (BoxCollider2D box in target.GetComponents<BoxCollider2D>())
        {
            // ลดไปแล้วและขนาดยังเท่าเดิม = ข้าม (หมุนเฟอร์นิเจอร์แล้วขนาดถูกตั้งใหม่ = ลดอีกครั้ง)
            if (box.isTrigger || (loweredBlockers.TryGetValue(box, out Vector2 lowered) && lowered == box.size)) continue;

            float scale = Mathf.Max(0.0001f, Mathf.Abs(box.transform.lossyScale.y));
            float cut = Mathf.Min(behindReach / scale, box.size.y - 0.62f / scale); // ตัวกันทางเตี้ยอยู่แล้ว = ไม่ลด (ไม่งั้นยืนซ้อนช่องเดียวกับของ)
            if (cut <= 0f) continue;
            box.size = new Vector2(box.size.x, box.size.y - cut);
            box.offset = new Vector2(box.offset.x, box.offset.y - cut * 0.5f);
            loweredBlockers[box] = box.size;
        }
    }

    // ---------- ตู้จดหมาย ป้ายเมนู กล่องขายของ ----------

    // เดิมภาพของป้ายมีลำดับการวาดคงที่ เลยทับหน้าผู้เล่นเสมอ
    // รวมภาพทุกชิ้นเป็นกลุ่มเดียว เรียงตามตำแหน่งวัตถุ (ป้ายข้อความไม่อยู่ในกลุ่ม = ยังอยู่บนสุด)
    private void SetupSigns()
    {
        foreach (Mailbox sign in FindObjectsByType<Mailbox>(FindObjectsInactive.Include, FindObjectsSortMode.None)) SetupSign(sign.transform);
        foreach (PopularBoard sign in FindObjectsByType<PopularBoard>(FindObjectsInactive.Include, FindObjectsSortMode.None)) SetupSign(sign.transform);
        foreach (ShippingBox sign in FindObjectsByType<ShippingBox>(FindObjectsInactive.Include, FindObjectsSortMode.None)) SetupSign(sign.transform);
    }

    private void SetupSign(Transform sign)
    {
        LowerBlocker(sign.gameObject);

        List<Transform> parts = new List<Transform>();
        foreach (Transform child in sign)
        {
            if (child.GetComponent<SpriteRenderer>() != null)
            {
                parts.Add(child);
            }
            else if (child.GetComponent<TMPro.TMP_Text>() != null)
            {
                signLabels.Add(new SignLabel { transform = child, baseY = child.position.y });
            }
        }
        if (parts.Count == 0) return;

        GameObject art = new GameObject("Art");
        art.transform.SetParent(sign, false);
        SortingGroup group = art.AddComponent<SortingGroup>();
        group.sortingOrder = worldObjectOrder;
        if (playerRenderer != null) group.sortingLayerID = playerRenderer.sortingLayerID;
        foreach (Transform part in parts) part.SetParent(art.transform, true);
    }

    // ผู้เล่นยืนตรงป้ายข้อความ = เลื่อนป้ายขึ้นพ้นหัว เดินออก = กลับที่เดิม
    private void LiftSignLabels(Bounds playerBounds)
    {
        foreach (SignLabel label in signLabels)
        {
            if (label.transform == null) continue;

            Vector3 position = label.transform.position;
            bool overlaps = Mathf.Abs(position.x - playerBounds.center.x) < 1.6f
                && playerBounds.max.y + labelGap > label.baseY
                && playerBounds.min.y < label.baseY + 0.8f;
            float target = overlaps ? playerBounds.max.y + labelGap : label.baseY;
            if (Mathf.Approximately(position.y, target)) continue;

            position.y = Mathf.MoveTowards(position.y, target, 12f * Time.deltaTime);
            label.transform.position = position;
        }
    }

    // ---------- จางเมื่อบังมิด ----------

    private void LateUpdate()
    {
        if (playerRenderer == null)
        {
            return;
        }

        // [23 ธ.ค.] ภาพคนมีที่ว่างรอบตัว ใช้กรอบตัวคนจริงแทนกรอบภาพ
        Bounds playerBounds = CharacterParts.IsAvailable ? CharacterVisual.BodyBounds(transform.position) : playerRenderer.bounds;
        LiftSignLabels(playerBounds);
        FindCovering(playerBounds);

        float step = fadeSpeed * Time.deltaTime;
        for (int i = 0; i < occluders.Count; i++)
        {
            SpriteRenderer occluder = occluders[i];
            if (occluder == null)
            {
                continue;
            }

            float target = isFading && covering.Contains(occluder) ? baseAlphas[i] * fadedAlpha : baseAlphas[i];
            Color color = occluder.color;
            if (!Mathf.Approximately(color.a, target))
            {
                color.a = Mathf.MoveTowards(color.a, target, step);
                occluder.color = color;
            }
        }
    }

    // หาวัตถุที่วาดทับตัวผู้เล่น แล้วดูว่ารวมกันบังมิดหรือยัง
    private void FindCovering(Bounds playerBounds)
    {
        covering.Clear();
        int index = 0;
        foreach (float x in SampleX)
        {
            foreach (float y in SampleY)
            {
                samplePoints[index] = new Vector2(Mathf.Lerp(playerBounds.min.x, playerBounds.max.x, x), Mathf.Lerp(playerBounds.min.y, playerBounds.max.y, y));
                sampleHidden[index] = false;
                index++;
            }
        }

        float playerY = SortY(playerRenderer);
        foreach (SpriteRenderer occluder in occluders)
        {
            if (occluder == null || !occluder.isVisible || occluder.sprite == null || SortY(occluder) >= playerY) continue;

            Bounds bounds = occluder.bounds;
            if (bounds.max.x <= playerBounds.min.x || bounds.min.x >= playerBounds.max.x || bounds.max.y <= playerBounds.min.y || bounds.min.y >= playerBounds.max.y) continue;

            for (int i = 0; i < samplePoints.Length; i++)
            {
                if (!CoversPoint(occluder, bounds, samplePoints[i])) continue;
                sampleHidden[i] = true;
                covering.Add(occluder);
            }
        }

        int hidden = 0;
        foreach (bool isHidden in sampleHidden)
        {
            if (isHidden) hidden++;
        }
        float hiddenPart = hidden / (float)sampleHidden.Length;
        isFading = hiddenPart >= (isFading ? hiddenToKeepFading : hiddenToFade);
    }

    // จุดนี้มีพิกเซลทึบของภาพไหม (อ่านภาพจริง ที่ว่างใสรอบลำต้นไม่นับว่าบัง)
    private bool CoversPoint(SpriteRenderer spriteRenderer, Bounds bounds, Vector2 point)
    {
        if (point.x < bounds.min.x || point.x > bounds.max.x || point.y < bounds.min.y || point.y > bounds.max.y) return false;
        if (spriteRenderer.drawMode != SpriteDrawMode.Simple) return true;

        Sprite sprite = spriteRenderer.sprite;
        SolidPixels mask = GetMask(sprite);
        if (mask == null) return true;

        Vector2 local = spriteRenderer.transform.InverseTransformPoint(new Vector3(point.x, point.y, spriteRenderer.transform.position.z));
        if (spriteRenderer.flipX) local.x = -local.x;
        if (spriteRenderer.flipY) local.y = -local.y;

        int x = Mathf.FloorToInt(local.x * sprite.pixelsPerUnit + sprite.pivot.x);
        int y = Mathf.FloorToInt(local.y * sprite.pixelsPerUnit + sprite.pivot.y);
        return x >= 0 && y >= 0 && x < mask.width && y < mask.height && mask.solid[y * mask.width + x];
    }

    // ไฟล์ภาพไม่ได้เปิด Read/Write เลยคัดลอกผ่านการ์ดจอมาอ่านครั้งเดียวต่อภาพ แล้วจำไว้
    private SolidPixels GetMask(Sprite sprite)
    {
        if (masks.TryGetValue(sprite, out SolidPixels mask)) return mask;

        Texture2D source = sprite.texture;
        Rect rect = sprite.rect;
        int width = Mathf.RoundToInt(rect.width);
        int height = Mathf.RoundToInt(rect.height);
        if (source != null && !sprite.packed && width > 0 && height > 0)
        {
            RenderTexture previous = RenderTexture.active;
            RenderTexture copy = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32);
            Texture2D readable = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
            Graphics.Blit(source, copy);
            RenderTexture.active = copy;
            readable.ReadPixels(new Rect(0f, 0f, source.width, source.height), 0, 0);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(copy);

            Color32[] pixels = readable.GetPixels32();
            Destroy(readable);
            mask = new SolidPixels { width = width, height = height, solid = new bool[width * height] };
            int left = Mathf.RoundToInt(rect.x);
            int bottom = Mathf.RoundToInt(rect.y);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    mask.solid[y * width + x] = pixels[(bottom + y) * source.width + left + x].a > 127;
                }
            }
        }
        masks[sprite] = mask;
        return mask;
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
        hiddenToKeepFading = Mathf.Min(hiddenToKeepFading, hiddenToFade);
    }
}
