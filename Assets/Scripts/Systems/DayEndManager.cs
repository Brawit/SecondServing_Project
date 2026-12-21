using System;
using System.Collections.Generic;
using UnityEngine;

// สาเหตุที่วันจบ
public enum DayEndReason
{
    Slept,     // ไปนอนที่เตียงเอง
    PassedOut  // ไม่ได้นอนจนถึงเวลาสลบ
}

// ข้อมูลที่ส่งให้หน้าสรุปวัน
public class DaySummaryData
{
    public int Day;
    public DayEndReason Reason;
    public bool OpenedShop;

    // [2.6] ร้าน (เงินเข้ากระเป๋าไปแล้วตอนขาย หน้าสรุปแค่แสดง)
    public int DishesSold;
    public int CustomersLeft;
    public int ShopIncome;      // ราคา + ทิป
    public int Tips;

    // [2.6] ชื่อเสียง
    public int ReputationGained;
    public int Reputation;
    public int BarSize;
    public int ShopLevel;
    public bool BarFull;

    // [2.6b] รายได้ข้ามคืน (กล่องขาย) เข้ากระเป๋าตอนสรุป
    public int OvernightIncome;

    // [2.7] ทุกรายการที่ขายวันนี้ (ร้านอาหาร + ร้านของชำ + กล่องขาย) ให้หน้าสรุปแยกหัวข้อแบบ Stardew (ทิปแยกอยู่ที่ Tips)
    public List<SaleRecord> Sales = new List<SaleRecord>();

    // [2.6b] ขายของให้ร้านของชำวันนี้ (ได้เงินไปแล้วตอนขาย แค่สรุป)
    public int StoreSales;

    // [2.6b] ชื่อเสียงจากการขายจาน (รวมอยู่ใน ReputationGained แล้ว)
    public int SalesReputation;

    // [2.6] เงินรวมหลังสรุป
    public int Money;

    // [2.7] ค่าในหลอดชื่อเสียงตอนเริ่มเติม (หน้าสรุปครั้งก่อน / ไม่มี = ค่าตอนนี้ - ชื่อเสียงที่ได้วันนี้)
    public int ReputationBefore;
}

// ตัวจัดการการจบวัน: นอน/สลบ -> [v2 งาน 3] หน้าจอก่อนสรุป (DayEndScreens) -> หน้าสรุป -> เซฟ (ผ่าน OnDayEnded) -> วันใหม่ 06:00 -> ย้ายผู้เล่นไปจุดตื่น
public class DayEndManager : MonoBehaviour
{
    public static DayEndManager Instance { get; private set; }

    [Header("References")]
    [Tooltip("ตัวควบคุมการเดินของผู้เล่น (ลาก Player มาใส่)")]
    [SerializeField] private PlayerController playerController;

    [Tooltip("ตัววาร์ปของผู้เล่น (ลาก Player มาใส่)")]
    [SerializeField] private PlayerTeleporter playerTeleporter;

    [Tooltip("หน้าสรุปวัน (เว้นว่างได้ ถ้าว่างจะจบวันทันทีโดยไม่แสดงสรุป)")]
    [SerializeField] private DaySummaryUI summaryUI;

    [Header("Wake Up After Sleeping")]
    [Tooltip("จุดที่ผู้เล่นตื่นหลังนอน (วัตถุเปล่าข้างเตียง)")]
    [SerializeField] private Transform bedWakePoint;

    [Tooltip("ขอบกล้องของพื้นที่ที่มีเตียง (CameraBounds_Shop)")]
    [SerializeField] private Collider2D bedCameraBounds;

    [Header("Wake Up After Passing Out")]
    [Tooltip("จุดที่ผู้เล่นตื่นหลังสลบ (โรงพยาบาล ยังย้ายไปวางที่อื่นทีหลังได้)")]
    [SerializeField] private Transform hospitalWakePoint;

    [Tooltip("ขอบกล้องของพื้นที่โรงพยาบาล")]
    [SerializeField] private Collider2D hospitalCameraBounds;

    [Header("Game Start")]
    [Tooltip("ตอนเปิดเกม/โหลดเซฟ ให้ผู้เล่นเริ่มที่ข้างเตียง")]
    [SerializeField] private bool startAtBed = true;

    [Header("Messages")]
    [SerializeField] private string cannotSleepWhileServingMessage = "You can't sleep while the shop is open.";

    // กำลังอยู่ในขั้นตอนจบวัน (หน้าสรุปเปิดอยู่)
    public bool IsDayEnding { get; private set; }

    // ยิงตอนเริ่มขั้นตอนจบวัน และตอนวันใหม่เริ่มเสร็จแล้ว
    public event Action<DayEndReason> OnDayEndStarted;
    public event Action OnDayEndFinished;

    // สาเหตุของรอบจบวันปัจจุบัน
    private DayEndReason currentReason;

    // จำไว้ว่าระบบนี้เป็นคนหยุดนาฬิกาเอง
    private bool pausedClockByThis = false;
    private bool isSubscribed = false;

    // [v2 งาน 3] หน้าจอก่อนหน้าสรุปวันของคืนนี้ (เล่นทีละอัน)
    private List<IDayEndScreen> tonightScreens;
    private int tonightScreenIndex;
    private DaySummaryData pendingSummary;

    // [2.7] ค่าหลอดชื่อเสียงในหน้าสรุปครั้งก่อน (-1 = ยังไม่มี เช่น เพิ่งเริ่มเกม/โหลดเซฟ) ให้หลอดเติมจากค่านี้
    private int lastSummaryReputation = -1;
    private int lastSummaryLevel = -1;

    private void Awake()
    {
        // ป้องกันไม่ให้มีตัวจัดการจบวันซ้ำสองตัวในฉาก
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("DayEndManager: Duplicate instance found, destroying this one.");
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (playerController == null) Debug.LogWarning("DayEndManager: Player Controller is not assigned.", this);
        if (playerTeleporter == null) Debug.LogWarning("DayEndManager: Player Teleporter is not assigned.", this);
        if (summaryUI == null) Debug.LogWarning("DayEndManager: Summary UI is not assigned. The day will end without a summary.", this);
        if (bedWakePoint == null) Debug.LogWarning("DayEndManager: Bed Wake Point is not assigned.", this);
        if (hospitalWakePoint == null) Debug.LogWarning("DayEndManager: Hospital Wake Point is not assigned.", this);
    }

    private void Start()
    {
        Subscribe();

        // เริ่มเกมที่ข้างเตียงเสมอ (เหมือนตื่นนอนตอนเช้า)
        if (startAtBed)
        {
            MovePlayerTo(ResolveBedWakePoint(), bedCameraBounds);
        }
    }

    private void OnDestroy()
    {
        Unsubscribe();

        if (Instance == this)
        {
            Instance = null;
        }
    }

    // ---------- Events ของนาฬิกา ----------

    private void Subscribe()
    {
        if (isSubscribed)
        {
            return;
        }

        if (GameClock.Instance == null)
        {
            Debug.LogWarning("DayEndManager: GameClock.Instance not found. Day end will not work.", this);
            return;
        }

        GameClock.Instance.OnPassedOut += HandlePassedOut;
        isSubscribed = true;
    }

    private void Unsubscribe()
    {
        if (!isSubscribed)
        {
            return;
        }

        if (GameClock.Instance != null)
        {
            GameClock.Instance.OnPassedOut -= HandlePassedOut;
        }
        isSubscribed = false;
    }

    private void HandlePassedOut(int day)
    {
        // ถ้ากำลังเปิดร้านอยู่ (นาฬิกาควรหยุดอยู่ แต่กันไว้) ให้ปิดร้านก่อน
        if (ShopManager.Instance != null && ShopManager.Instance.IsServing)
        {
            ShopManager.Instance.ForceCloseShop();
        }

        StartDayEnd(DayEndReason.PassedOut);
    }

    // ---------- การนอน ----------

    // ตอนนี้นอนได้หรือไม่ ถ้าไม่ได้จะคืนเหตุผลมาด้วย
    public bool CanSleep(out string reason)
    {
        if (IsDayEnding)
        {
            reason = string.Empty;
            return false;
        }

        if (ShopManager.Instance != null && ShopManager.Instance.IsServing)
        {
            reason = cannotSleepWhileServingMessage;
            return false;
        }

        reason = string.Empty;
        return true;
    }

    // เรียกจากเตียง คืนค่า true ถ้าเริ่มนอนสำเร็จ
    public bool RequestSleep()
    {
        if (!CanSleep(out string reason))
        {
            NotificationUI.Post(reason);
            return false;
        }

        StartDayEnd(DayEndReason.Slept);
        return true;
    }

    // ---------- ขั้นตอนจบวัน ----------

    private void StartDayEnd(DayEndReason reason)
    {
        if (IsDayEnding)
        {
            return;
        }

        IsDayEnding = true;
        currentReason = reason;
        Debug.Log($"DayEndManager: Day end started ({reason}).");

        // ล็อกการเดิน
        if (playerController != null)
        {
            playerController.SetCanMove(false);
        }

        // หยุดนาฬิกาไว้ระหว่างดูสรุป (ตอนสลบนาฬิกาหยุดรออยู่แล้ว)
        GameClock clock = GameClock.Instance;
        if (clock != null && !clock.IsPaused)
        {
            clock.Pause();
            pausedClockByThis = true;
        }

        OnDayEndStarted?.Invoke(reason);

        DaySummaryData data = new DaySummaryData();
        data.Day = clock != null ? clock.Day : 0;
        data.Reason = reason;
        data.OpenedShop = ShopManager.Instance != null && ShopManager.Instance.OpenedToday;

        // [2.6] สถิติร้าน + ชื่อเสียง + เงิน (สถิติลูกค้ารีเซ็ตตอนเริ่มวันใหม่ จึงยังเป็นของวันนี้)
        CustomerManager customers = CustomerManager.Instance;
        if (customers != null)
        {
            data.DishesSold = customers.ServedToday;
            data.CustomersLeft = customers.LeftUnhappyToday;
            data.ShopIncome = customers.EarnedToday;
            data.Tips = customers.TipsToday;
            data.ReputationGained = customers.ReputationToday;
            data.Sales.AddRange(customers.SalesToday); // [2.7]
        }
        // [2.6b] ปิดยอดกล่องขายข้ามคืน + ชื่อเสียงจากการขาย (ต้องทำก่อนอ่านหลอดชื่อเสียงและเงิน)
        SalesLedger ledger = SalesLedger.Instance;
        if (ledger != null)
        {
            // [2.7] จดรายการในกล่องก่อนปิดยอด (SettleDay ล้างกล่องทิ้ง) + ของที่ขายให้ร้านของชำ
            foreach (BoxEntry entry in ledger.Box)
            {
                DaySales.Add(data.Sales, entry.item, entry.quality, SalesLedger.UnitSellPrice(entry.item, entry.quality), entry.amount, SaleChannel.Box);
            }
            data.Sales.AddRange(ledger.StoreSalesToday);

            ledger.SettleDay(out int overnightIncome, out int salesReputation);
            data.OvernightIncome = overnightIncome;
            data.SalesReputation = salesReputation;
            data.StoreSales = ledger.ShopIncomeToday;
            data.ReputationGained += salesReputation;
        }

        ShopProgress progress = ShopProgress.Instance;
        if (progress != null)
        {
            data.Reputation = progress.Reputation;
            data.BarSize = progress.BarSize;
            data.ShopLevel = progress.Level;
            data.BarFull = progress.IsBarFull && !progress.IsMaxLevel;
        }
        data.Money = PlayerWallet.Instance != null ? PlayerWallet.Instance.Money : 0;

        // [2.7] หลอดเติมจากค่าในหน้าสรุปครั้งก่อน (รวมชื่อเสียงจากทุกทาง เช่น Debug / จดหมาย)
        // ไม่มีค่าครั้งก่อน / เลเวลเปลี่ยน / หลอดลดลง (จ้างช่าง) = ค่าตอนนี้ - ชื่อเสียงที่ได้วันนี้
        bool hasLast = lastSummaryReputation >= 0 && lastSummaryLevel == data.ShopLevel && lastSummaryReputation <= data.Reputation;
        data.ReputationBefore = hasLast ? lastSummaryReputation : Mathf.Max(0, data.Reputation - data.ReputationGained);
        lastSummaryReputation = data.Reputation;
        lastSummaryLevel = data.ShopLevel;

        // [2.7] รายการขายแยกหัวข้อ (ตรวจยอดกับหน้าสรุปได้ใน Console)
        Debug.Log(DaySales.Describe(data.Sales, data.Tips));

        // [v2 งาน 3] หน้าจอก่อนสรุปวัน (ความชำนาญ เฟส 3 → ค้นพบ Fine-dining) แล้วค่อยหน้าสรุป
        pendingSummary = data;
        tonightScreens = DayEndScreens.CollectTonight(reason);
        tonightScreenIndex = 0;
        if (tonightScreens.Count > 0) Debug.Log($"DayEndManager: {tonightScreens.Count} screen(s) before the summary tonight.");
        ShowNextScreenOrSummary();
    }

    // [v2 งาน 3] เล่นหน้าจอถัดไปในคิว หมดแล้ว = เปิดหน้าสรุปวัน
    private void ShowNextScreenOrSummary()
    {
        while (tonightScreens != null && tonightScreenIndex < tonightScreens.Count)
        {
            IDayEndScreen screen = tonightScreens[tonightScreenIndex++];
            bool finished = false;
            try
            {
                screen.Show(() =>
                {
                    // กันเรียก done ซ้ำ
                    if (finished) return;
                    finished = true;
                    ShowNextScreenOrSummary();
                });
                return;
            }
            catch (Exception e)
            {
                // หน้าจอพัง = ข้ามไปอันถัดไป ไม่ให้เกมค้าง
                Debug.LogError($"DayEndManager: Screen {screen.GetType().Name} failed to show. Skipped. {e}");
                if (finished) return;
                finished = true;
            }
        }

        tonightScreens = null;
        DaySummaryData data = pendingSummary;
        pendingSummary = null;

        if (summaryUI != null && data != null)
        {
            summaryUI.Show(data, FinishDayEnd);
        }
        else
        {
            FinishDayEnd();
        }
    }

    // ผู้เล่นปิดหน้าสรุปแล้ว: เซฟ -> วันใหม่ -> ย้ายผู้เล่น -> ปลดล็อก
    private void FinishDayEnd()
    {
        if (!IsDayEnding)
        {
            return;
        }

        GameClock clock = GameClock.Instance;

        // EndDay จะยิง OnDayEnded (SaveManager เซฟตรงนี้) แล้วเริ่มวันใหม่ 06:00
        if (clock != null)
        {
            clock.EndDay();
        }

        // ย้ายผู้เล่นไปจุดตื่น
        if (currentReason == DayEndReason.PassedOut)
        {
            MovePlayerTo(hospitalWakePoint, hospitalCameraBounds);
        }
        else
        {
            MovePlayerTo(ResolveBedWakePoint(), bedCameraBounds);
        }

        // ให้นาฬิกาเดินต่อ เฉพาะกรณีที่ระบบนี้เป็นคนหยุดไว้
        if (pausedClockByThis && clock != null)
        {
            clock.Resume();
        }
        pausedClockByThis = false;

        // ปลดล็อกการเดิน
        if (playerController != null)
        {
            playerController.SetCanMove(true);
        }

        IsDayEnding = false;
        Debug.Log("DayEndManager: Day end finished.");
        OnDayEndFinished?.Invoke();
    }

    // [แผนขยายร้าน 20 ธ.ค.] จุดตื่นของเตียงที่วางอยู่ (เช่น เตียงคู่ที่ได้ตอนห้องนอนขั้น 3) ไม่มี = จุดตื่นเดิมในฉาก
    private Transform ResolveBedWakePoint()
    {
        Transform placed = FurnitureManager.Instance != null ? FurnitureManager.Instance.GetPlacedBedWakePoint() : null;
        return placed != null ? placed : bedWakePoint;
    }

    private void MovePlayerTo(Transform point, Collider2D cameraBounds)
    {
        if (point == null || playerTeleporter == null)
        {
            return;
        }

        playerTeleporter.TeleportTo(point.position, cameraBounds);
    }
}
