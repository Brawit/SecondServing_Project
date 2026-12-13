using UnityEngine;

// ของป่าบนพื้น ผู้เล่นกด E เก็บผ่าน PlayerInteractor
public class ForageItem : MonoBehaviour, IInteractable
{
    [Header("Item")]
    [SerializeField] private ItemData itemData; // วัตถุดิบชนิดไหน
    [SerializeField] private int amount = 1;    // ให้กี่ชิ้น

    [Header("Blocking (Stardew style)")]
    [Tooltip("[A3] ของป่ากันทางเดินแบบ Stardew (ยืนทับไม่ได้) โดยเพิ่ม Collider ทึบด้วยโค้ดตอนเกิด / Collider Trigger เดิมยังใช้หาของเหมือนเดิม")]
    [SerializeField] private bool blocksMovement = true;

    [Tooltip("[A3] รัศมีของ Collider ทึบ (หน่วยโลก 1 = 1 ช่อง tile) 0.35 ≈ ของกินที่ 70% ของช่อง")]
    [Min(0.01f)] [SerializeField] private float blockerRadius = 0.35f;

    // ให้ระบบอื่นอ่านได้ว่าเป็นของอะไร (ระบบเซฟใช้ itemId จากตรงนี้)
    public ItemData ItemData => itemData;
    public int Amount => amount;

    // [เก็บของ] เตือนครั้งเดียวทั้งเกม ถ้า Player ไม่มี PickupAnimator
    private static bool warnedMissingAnimator;

    // ---------- กันทางเดิน ----------

    private void Awake()
    {
        if (blocksMovement)
        {
            AddBlocker();
        }
    }

    // [A3] เพิ่ม Collider ทึบ (ไม่ใช่ Trigger) ไม่แก้ prefab / รัศมีเป็นหน่วยโลก แปลงตามขนาดวัตถุ
    private void AddBlocker()
    {
        CircleCollider2D blocker = gameObject.AddComponent<CircleCollider2D>();
        blocker.isTrigger = false;

        Vector3 scale = transform.lossyScale;
        float largest = Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y));
        blocker.radius = largest > 0.0001f ? blockerRadius / largest : blockerRadius;
    }

    // ---------- IInteractable ----------

    public bool CanInteract(PlayerInteractor interactor)
    {
        return itemData != null && interactor != null && interactor.Inventory != null;
    }

    public void Interact(PlayerInteractor interactor)
    {
        Collect(interactor.Inventory);
    }

    // ---------- การเก็บ ----------

    // เก็บของเข้ากระเป๋า คืนค่า true ถ้าเก็บสำเร็จ
    public bool Collect(Inventory inventory)
    {
        if (itemData == null)
        {
            Debug.LogWarning("ForageItem has no ItemData assigned!", this);
            return false;
        }

        if (!inventory.AddItem(itemData, amount)) return false;

        Debug.Log($"Collected: {itemData.itemName} x{amount}");

        // [12 ธ.ค. รอบ 4] ใส่ Hotbar ให้ด้วย (มีอยู่แล้ว = ช่องเดิม / ใหม่ = ช่องว่างถัดไป)
        Hotbar hotbar = inventory.GetComponent<Hotbar>();
        if (hotbar != null)
        {
            hotbar.AddPickedUp(itemData);
        }

        // [เก็บของ] แอนิเมชันแบบ Stardew: คัดลอกภาพไปเล่นก่อน แล้วค่อยลบของจริง
        // (กระเป๋าเต็ม = ออกไปก่อนถึงตรงนี้ → ไม่มีแอนิเมชัน ไม่หยุดเดิน)
        PickupAnimator animator = inventory.GetComponent<PickupAnimator>();
        if (animator != null)
        {
            animator.PlayPickup(GetComponentInChildren<SpriteRenderer>(), transform.position);
        }
        else if (!warnedMissingAnimator)
        {
            warnedMissingAnimator = true;
            Debug.LogWarning("ForageItem: Player has no PickupAnimator. Items are collected without animation.", inventory);
        }

        Destroy(gameObject); // ของหายไปจากพื้นทันที (ระบบเซฟจะไม่นับของชิ้นนี้อีก)
        return true;
    }
}
