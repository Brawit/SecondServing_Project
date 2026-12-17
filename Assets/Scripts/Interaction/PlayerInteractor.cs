using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// ตัวกด E ของผู้เล่น: หาสิ่งที่ใช้งานได้ (IInteractable) แล้วใช้งานชิ้นเดียว
// ใช้แทน PlayerForager เดิม (ของป่า ประตู เคาน์เตอร์ เตียง ใช้ปุ่มเดียวกันหมด)
// [A3 แบบ Stardew] ลำดับการเลือกของ (ใช้ร่วมกันทั้ง E / คลิกขวา / กรอบ):
// - กด E: (1) เมาส์ชี้ของที่ใช้งานได้ในตาราง 3 x 3 ช่องรอบตัว → (2) ของในช่องข้างหน้า → (3) ของในช่องที่ยืน → ไม่มี = ไม่เกิดอะไร
// - คลิกขวา: เมาส์อยู่ในตาราง 3 x 3 = ของใต้เมาส์ (ว่าง = ไม่ทำอะไร)
//            เมาส์อยู่นอกตาราง = ข้อ (2) แล้ว (3) ของ E
//            ไม่มีของ = ปล่อยให้ PlayerActionController ใช้คลิกขวาเหมือนเดิม (กิน / Heavy Attack)
// - กรอบสีสว่าง: ชิ้นที่ "กด E ตอนนี้แล้วจะได้" เฉพาะเมื่อเป็นของป่า (ForageItem)
[RequireComponent(typeof(Inventory))]
public class PlayerInteractor : MonoBehaviour
{
    [Header("Grid")]
    [Tooltip("ตาราง tile ที่ใช้นับช่อง (เว้นว่าง = หา Grid ในฉากเอง / ไม่เจอ = ถือว่าช่องละ 1 หน่วยตามพิกัดเต็ม)")]
    [SerializeField] private Grid grid;

    [Tooltip("หดกล่องช่องเข้ามาเล็กน้อย (หน่วยโลก) กันของที่แค่แตะขอบช่องข้างๆ ถูกนับ")]
    [Min(0f)] [SerializeField] private float cellInset = 0.02f;

    [Header("Mouse")]
    [Tooltip("ระยะเมาส์: กี่ช่องรอบช่องที่ยืน (1 = ตาราง 3 x 3 แบบ Stardew)")]
    [Min(0)] [SerializeField] private int mouseRangeCells = 1;

    [Tooltip("[A3] ช่องข้างหน้าว่าง = ดูช่องที่ยืนด้วย (เช่น ยืนเหยียบประตู)")]
    [SerializeField] private bool checkStandingCell = true;

    [Header("Target Frame")]
    [Tooltip("แสดงกรอบรอบของป่าที่กดแล้วจะได้")]
    [SerializeField] private bool showTargetFrame = true;

    [SerializeField] private Color frameColor = new Color(1f, 0.97f, 0.85f, 0.95f);

    [Tooltip("ความหนาของเส้นกรอบ (หน่วยโลก)")]
    [Min(0.005f)] [SerializeField] private float frameThickness = 0.05f;

    [Tooltip("ระยะห่างจากขอบภาพ (หน่วยโลก)")]
    [Min(0f)] [SerializeField] private float framePadding = 0.06f;

    [Tooltip("วัสดุของเส้นกรอบ (เว้นว่าง = ใช้วัสดุเดียวกับภาพผู้เล่น)")]
    [SerializeField] private Material frameMaterial;

    [Tooltip("ลำดับการวาดของกรอบ (บน Sorting Layer ของผู้เล่น)")]
    [SerializeField] private int frameSortingOrder = 100;

    // ให้สิ่งที่ถูกใช้งานเข้าถึงส่วนต่างๆ ของผู้เล่นได้
    public Inventory Inventory { get; private set; }
    public PlayerController PlayerController { get; private set; }
    public PlayerTeleporter Teleporter { get; private set; }

    // เป้าหมาย 1 ชิ้น (ตัวที่ใช้งาน + Collider ที่เจอ ใช้วาดกรอบ/หันหน้า)
    private struct Target
    {
        public IInteractable Interactable;
        public Collider2D Collider;
        public bool IsValid => Interactable != null && Collider != null;
    }

    // ตำแหน่งเมาส์เทียบกับระยะ
    private enum MouseState
    {
        Unavailable, // ไม่มีเมาส์ / กล้อง หรือเมาส์ชี้บน UI
        InRange,     // อยู่ในตาราง 3 x 3
        OutOfRange   // อยู่นอกตาราง
    }

    // ใช้ซ้ำทุกครั้ง ไม่ต้องสร้าง List ใหม่ทุกครั้งที่กด
    private readonly List<Collider2D> hitBuffer = new List<Collider2D>();
    private ContactFilter2D contactFilter;
    private InteractTargetFrame targetFrame;

    // ผลของคลิกขวาในเฟรมนี้ (คิดครั้งเดียวต่อเฟรม ให้ PlayerActionController อ่านค่าเดียวกันไม่ว่าใครทำงานก่อน)
    private int rightClickFrame = -1;
    private Target rightClickTarget;

    // [17 ธ.ค. ผู้ใช้] ของที่กด E ตอนนี้แล้วจะใช้ได้จริง (คิดทุกเฟรม) → ป้าย "[E] ..." ขึ้นเฉพาะของชิ้นนี้
    // เดิมป้ายขึ้นตามระยะ แต่ E ใช้ช่องข้างหน้า → เห็นป้ายแต่กดแล้วไม่เกิดอะไร
    public static PlayerInteractor Instance { get; private set; }
    private IInteractable eTarget;

    // ของชิ้นนี้คือเป้าหมายของ E ตอนนี้ไหม
    public static bool IsETarget(IInteractable interactable)
    {
        return Instance != null && interactable != null && Instance.eTarget != null && ReferenceEquals(Instance.eTarget, interactable);
    }

    // ป้าย [E] ควรขึ้นไหม (ไม่มีผู้เล่นในฉาก = ใช้ระยะแบบเดิม)
    public static bool ShouldShowPrompt(IInteractable interactable, Vector3 playerPosition, Vector3 objectPosition, float fallbackDistance)
    {
        if (Instance != null) return IsETarget(interactable);
        return Vector2.Distance(playerPosition, objectPosition) <= fallbackDistance;
    }

    private void Awake()
    {
        if (Instance == null || Instance == this) Instance = this;
        Inventory = GetComponent<Inventory>();
        PlayerController = GetComponent<PlayerController>();
        Teleporter = GetComponent<PlayerTeleporter>();

        // รวม Collider แบบ Trigger ด้วย เพราะของป่า/ประตูใช้ Trigger
        // ContactFilter2D.noFilter = ไม่กรองอะไรเลย (เวอร์ชันใหม่แทน NoFilter() ที่เลิกใช้แล้ว)
        contactFilter = ContactFilter2D.noFilter;
        contactFilter.useTriggers = true;

        if (Teleporter == null)
        {
            Debug.LogWarning("PlayerInteractor: PlayerTeleporter not found on Player. Doors will not work.", this);
        }

        if (grid == null)
        {
            grid = FindFirstObjectByType<Grid>();
            if (grid == null)
            {
                Debug.LogWarning("PlayerInteractor: No Grid found in the scene. Using 1-unit cells on whole coordinates.", this);
            }
        }

        if (showTargetFrame)
        {
            SpriteRenderer playerRenderer = GetComponent<SpriteRenderer>();
            Material material = frameMaterial != null ? frameMaterial : (playerRenderer != null ? playerRenderer.sharedMaterial : null);
            int sortingLayerId = playerRenderer != null ? playerRenderer.sortingLayerID : 0;
            targetFrame = InteractTargetFrame.Create(material, sortingLayerId, frameSortingOrder);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (targetFrame != null)
        {
            Destroy(targetFrame.gameObject);
        }
    }

    private void OnDisable()
    {
        if (targetFrame != null)
        {
            targetFrame.Hide();
        }
    }

    private void Update()
    {
        bool canAct = CanAct();

        // ---- คลิกขวา ----
        Mouse mouse = Mouse.current;
        if (canAct && mouse != null && mouse.rightButton.wasPressedThisFrame)
        {
            Target clicked = GetRightClickTarget();
            if (clicked.IsValid)
            {
                // ช่องที่ยืน (เช่น เหยียบประตู) = ไม่หัน กันทิศเพี้ยน / อื่นๆ = หันไปหา
                Use(clicked, !IsInStandingCell(clicked));
                canAct = CanAct(); // ใช้ของแล้วอาจเปิดหน้าต่าง/หยุดเดิน
            }
        }

        // ---- E ----
        Keyboard keyboard = Keyboard.current;
        if (canAct && keyboard != null && keyboard.eKey.wasPressedThisFrame)
        {
            TryInteract();
            canAct = CanAct();
        }

        UpdateTargetFrame(canAct);

        // เป้าหมายของ E (ใช้กับป้าย [E])
        Target eTargetNow = canAct ? GetInteractTarget() : default;
        eTarget = eTargetNow.IsValid ? eTargetNow.Interactable : null;
    }

    // ตอนนี้ใช้งานของได้ไหม
    private bool CanAct()
    {
        // ถ้าผู้เล่นถูกล็อกอยู่ (เช่น เปิดกระเป๋า หน้าสรุปวัน) ห้ามกด E
        // [เก็บของ] ระหว่างหยุดเดินชั่วคราว (ก้มเก็บของ) ก็ห้าม กันแอนิเมชันซ้อน
        // [A2] เฟรมที่เพิ่งปิดหน้าต่างยืนยัน (กด E ตอบ Yes) ห้ามใช้ E ต่อในเฟรมเดียวกัน
        if (ConfirmDialog.IsAnyOpen || ConfirmDialog.LastClosedFrame == Time.frameCount)
        {
            return false;
        }

        return PlayerController == null
            || (PlayerController.CanMove && !PlayerController.IsMovementPaused);
    }

    // ---------- E ----------

    // ใช้ของตามลำดับของ E คืนค่า true ถ้าเจอ
    public bool TryInteract()
    {
        // ได้มาจากเมาส์ = หันไปหา (แบบคลิกขวา) / ช่องข้างหน้าหรือช่องที่ยืน = ไม่เปลี่ยนทิศ
        Target target = FindMouseTarget(out _);
        bool fromMouse = target.IsValid;
        if (!fromMouse)
        {
            target = GetFacingOrStandingTarget();
        }

        if (!target.IsValid)
        {
            return false;
        }

        Use(target, fromMouse);
        return true;
    }

    // ลำดับของ E: เมาส์ในระยะ → ช่องข้างหน้า → ช่องที่ยืน
    private Target GetInteractTarget()
    {
        Target target = FindMouseTarget(out _);
        if (target.IsValid)
        {
            return target;
        }

        return GetFacingOrStandingTarget();
    }

    // ช่องข้างหน้า แล้วช่องที่ยืน
    private Target GetFacingOrStandingTarget()
    {
        Vector3Int cell = GetPlayerCell();
        Vector2Int facing = PlayerController != null ? PlayerController.Facing : Vector2Int.down;

        Target target = GetCellTarget(cell + new Vector3Int(facing.x, facing.y, 0));
        if (!target.IsValid && checkStandingCell)
        {
            target = GetCellTarget(cell);
        }

        return target;
    }

    // ของที่ Collider แตะช่องนี้ (หลายชิ้น = ใกล้กลางช่องที่สุด)
    private Target GetCellTarget(Vector3Int cell)
    {
        Vector2 center = GetCellCenter(cell);
        Vector2 size = GetCellSize();
        Vector2 boxSize = new Vector2(Mathf.Max(0.01f, size.x - cellInset * 2f), Mathf.Max(0.01f, size.y - cellInset * 2f));

        int count = Physics2D.OverlapBox(center, boxSize, 0f, contactFilter, hitBuffer);
        return PickNearest(count, center, null);
    }

    // ---------- คลิกขวา ----------

    // คลิกขวาในเฟรมนี้ถูกใช้กับของแล้วหรือยัง (PlayerActionController เรียกก่อนกิน / Heavy Attack)
    public bool IsRightClickUsedThisFrame()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.rightButton.wasPressedThisFrame || !CanActBeforeRightClick())
        {
            return false;
        }

        return GetRightClickTarget().IsValid;
    }

    // คิดค่าครั้งเดียวต่อเฟรม (ก่อนใช้ของจะเปลี่ยนสถานะ เช่น หยุดเดิน)
    private Target GetRightClickTarget()
    {
        if (rightClickFrame != Time.frameCount)
        {
            rightClickFrame = Time.frameCount;
            rightClickTarget = FindRightClickTarget();
        }

        return rightClickTarget;
    }

    // ใช้เช็กใน IsRightClickUsedThisFrame: ถ้าเฟรมนี้คิดค่าไปแล้ว = เชื่อค่าที่คิดไว้ (ตอนนั้นยังใช้งานได้)
    private bool CanActBeforeRightClick()
    {
        return rightClickFrame == Time.frameCount || CanAct();
    }

    // เมาส์ในตาราง = ของใต้เมาส์ (ว่าง = ไม่มี) / เมาส์นอกตาราง = ช่องข้างหน้า แล้วช่องที่ยืน / ชี้ UI = ไม่มี
    private Target FindRightClickTarget()
    {
        Target target = FindMouseTarget(out MouseState state);
        if (target.IsValid)
        {
            return target;
        }

        if (state == MouseState.OutOfRange)
        {
            return GetFacingOrStandingTarget();
        }

        return default;
    }

    // ของใต้เมาส์ที่ใช้งานได้และ Collider แตะตาราง 3 x 3 / state = เมาส์อยู่ตรงไหน
    private Target FindMouseTarget(out MouseState state)
    {
        state = MouseState.Unavailable;

        Mouse mouse = Mouse.current;
        Camera cam = Camera.main;
        if (mouse == null || cam == null)
        {
            return default;
        }

        // เมาส์ชี้บน UI = ไม่นับ
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            return default;
        }

        Vector3 screen = mouse.position.ReadValue();
        screen.z = Mathf.Abs(cam.transform.position.z);
        Vector2 world = cam.ScreenToWorldPoint(screen);

        Bounds range = GetMouseRangeBounds();
        state = range.Contains(new Vector3(world.x, world.y, 0f)) ? MouseState.InRange : MouseState.OutOfRange;

        int count = Physics2D.OverlapPoint(world, contactFilter, hitBuffer);
        Target target = PickNearest(count, world, range);

        // ชี้ของชิ้นใหญ่ที่แตะตาราง (แม้จุดเมาส์อยู่นอกตาราง) = นับว่าอยู่ในระยะ
        if (target.IsValid)
        {
            state = MouseState.InRange;
        }

        return target;
    }

    // กล่องตาราง (1 + 2 x mouseRangeCells) ช่อง รอบช่องที่ยืน
    private Bounds GetMouseRangeBounds()
    {
        Vector2 center = GetCellCenter(GetPlayerCell());
        Vector2 size = GetCellSize() * (1 + mouseRangeCells * 2);
        size.x = Mathf.Max(0.01f, size.x - cellInset * 2f);
        size.y = Mathf.Max(0.01f, size.y - cellInset * 2f);

        // ความลึก (z) กว้างมาก ให้เทียบแค่ x / y
        return new Bounds(new Vector3(center.x, center.y, 0f), new Vector3(size.x, size.y, 1000f));
    }

    // ---------- ตัวช่วยร่วม ----------

    // เลือกของที่ใช้งานได้ที่ใกล้ point ที่สุด (range != null = ต้องแตะกล่องนี้)
    private Target PickNearest(int count, Vector2 point, Bounds? range)
    {
        Target best = default;
        float bestDistance = float.MaxValue;

        for (int i = 0; i < count; i++)
        {
            Collider2D hit = hitBuffer[i];
            if (hit == null)
            {
                continue;
            }

            // ข้าม Collider ของตัวผู้เล่นเอง
            if (hit.attachedRigidbody != null && hit.attachedRigidbody.gameObject == gameObject)
            {
                continue;
            }

            // สนใจเฉพาะวัตถุที่ใช้งานได้
            if (!hit.TryGetComponent(out IInteractable interactable) || !interactable.CanInteract(this))
            {
                continue;
            }

            if (range.HasValue && !range.Value.Intersects(hit.bounds))
            {
                continue;
            }

            float distance = Vector2.Distance(point, hit.ClosestPoint(point));
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = new Target { Interactable = interactable, Collider = hit };
            }
        }

        return best;
    }

    // Collider ของเป้าหมายครอบจุดกลางตัวผู้เล่น (ยืนทับอยู่)
    private bool IsInStandingCell(Target target)
    {
        return target.Collider != null && target.Collider.OverlapPoint(transform.position);
    }

    private void Use(Target target, bool faceToward)
    {
        if (faceToward && PlayerController != null)
        {
            PlayerController.FaceToward(target.Collider.bounds.center);
        }

        target.Interactable.Interact(this);
    }

    private Vector3Int GetPlayerCell()
    {
        if (grid != null)
        {
            return grid.WorldToCell(transform.position);
        }

        Vector3 p = transform.position;
        return new Vector3Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y), 0);
    }

    private Vector2 GetCellCenter(Vector3Int cell)
    {
        if (grid != null)
        {
            return grid.GetCellCenterWorld(cell);
        }

        return new Vector2(cell.x + 0.5f, cell.y + 0.5f);
    }

    private Vector2 GetCellSize()
    {
        if (grid != null)
        {
            Vector3 size = Vector3.Scale(grid.cellSize, grid.transform.lossyScale);
            return new Vector2(Mathf.Abs(size.x), Mathf.Abs(size.y));
        }

        return Vector2.one;
    }

    // ---------- กรอบเป้าหมาย ----------

    private void UpdateTargetFrame(bool canAct)
    {
        if (targetFrame == null)
        {
            return;
        }

        if (!canAct)
        {
            targetFrame.Hide();
            return;
        }

        // [A3] ชิ้นที่กด E แล้วจะได้ เฉพาะของป่า
        Target target = GetInteractTarget();
        if (!target.IsValid || !(target.Interactable is ForageItem))
        {
            targetFrame.Hide();
            return;
        }

        targetFrame.Show(GetVisualBounds(target.Collider), frameThickness, framePadding, frameColor);
    }

    // ขอบภาพของชิ้นนั้น (ไม่มีภาพบนวัตถุเดียวกัน = ขอบ Collider)
    private static Bounds GetVisualBounds(Collider2D collider)
    {
        if (collider.TryGetComponent(out SpriteRenderer spriteRenderer) && spriteRenderer.enabled && spriteRenderer.sprite != null)
        {
            return spriteRenderer.bounds;
        }

        return collider.bounds;
    }

    // วาดช่องข้างหน้า (เหลือง) และตาราง 3 x 3 (ฟ้า) ใน Scene view (เห็นเฉพาะตอนเลือกตัวละคร)
    private void OnDrawGizmosSelected()
    {
        Grid drawGrid = grid != null ? grid : FindFirstObjectByType<Grid>();
        Vector3Int cell;
        Vector3 cellSize;

        if (drawGrid != null)
        {
            cell = drawGrid.WorldToCell(transform.position);
            cellSize = Vector3.Scale(drawGrid.cellSize, drawGrid.transform.lossyScale);
        }
        else
        {
            cell = new Vector3Int(Mathf.FloorToInt(transform.position.x), Mathf.FloorToInt(transform.position.y), 0);
            cellSize = Vector3.one;
        }

        Vector3 Center(Vector3Int c) => drawGrid != null ? drawGrid.GetCellCenterWorld(c) : new Vector3(c.x + 0.5f, c.y + 0.5f, 0f);

        PlayerController controller = PlayerController != null ? PlayerController : GetComponent<PlayerController>();
        Vector2Int facing = controller != null ? controller.Facing : Vector2Int.down;

        Gizmos.color = Color.cyan;
        int span = 1 + mouseRangeCells * 2;
        Gizmos.DrawWireCube(Center(cell), new Vector3(cellSize.x * span, cellSize.y * span, 0f));

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(Center(cell + new Vector3Int(facing.x, facing.y, 0)), new Vector3(cellSize.x, cellSize.y, 0f));
    }
}
