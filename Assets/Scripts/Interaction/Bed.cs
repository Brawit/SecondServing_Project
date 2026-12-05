using UnityEngine;

// เตียงนอน: กด E แล้วถามยืนยันด้วยหน้าต่าง Yes / No (กันกดพลาด) แล้วจบวัน
// [A3] เปลี่ยนจาก "กด E ซ้ำภายในกี่วินาที" เป็นหน้าต่าง ConfirmDialog แบบ Stardew
// ต้องมี Collider2D (Is Trigger) บนวัตถุเดียวกัน
public class Bed : MonoBehaviour, IInteractable
{
    [Header("Confirm")]
    [Tooltip("ถามยืนยันก่อนนอน (เอาติ๊กออก = นอนทันที)")]
    [SerializeField] private bool requireConfirm = true;

    [Tooltip("ข้อความถามยืนยัน ([A3] ชื่อช่องใหม่ ไม่ใช้ข้อความ \"Press E again...\" ที่เก็บในฉากเดิม)")]
    [SerializeField] private string confirmQuestion = "Go to sleep for the night?";

    [Tooltip("ข้อความปุ่มตอบรับ / ปฏิเสธ")]
    [SerializeField] private string yesText = "Yes";
    [SerializeField] private string noText = "No";

    private void Awake()
    {
        if (GetComponent<Collider2D>() == null) Debug.LogWarning($"Bed '{name}': Needs a Collider2D (Is Trigger) to be found by the player.", this);
    }

    // ---------- IInteractable ----------

    public bool CanInteract(PlayerInteractor interactor)
    {
        return DayEndManager.Instance != null && !DayEndManager.Instance.IsDayEnding;
    }

    public void Interact(PlayerInteractor interactor)
    {
        // เช็กเงื่อนไขก่อนถามยืนยัน จะได้ไม่ถามแล้วค่อยบอกว่านอนไม่ได้
        if (!DayEndManager.Instance.CanSleep(out string reason))
        {
            NotificationUI.Post(reason);
            return;
        }

        if (!requireConfirm)
        {
            Sleep();
            return;
        }

        ConfirmDialog.Show(confirmQuestion, Sleep, null, yesText, noText);
    }

    // ตอบ Yes: เช็กซ้ำอีกรอบ (ระหว่างถาม เวลาในเกมอาจเดินจนนอนไม่ได้แล้ว)
    private void Sleep()
    {
        if (DayEndManager.Instance == null || DayEndManager.Instance.IsDayEnding)
        {
            return;
        }

        if (!DayEndManager.Instance.CanSleep(out string reason))
        {
            NotificationUI.Post(reason);
            return;
        }

        DayEndManager.Instance.RequestSleep();
    }
}
