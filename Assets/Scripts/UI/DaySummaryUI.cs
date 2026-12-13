using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// หน้าสรุปวัน: แสดงตอนนอน/สลบ กด Space/Enter หรือปุ่ม Continue เพื่อไปวันถัดไป
// หมายเหตุ: ต้องวางสคริปต์นี้บนวัตถุที่เปิดอยู่ตลอด (ไม่ใช่ตัวหน้าต่างที่ถูกซ่อน)
public class DaySummaryUI : MonoBehaviour
{
    [Header("References")]
    [Tooltip("ตัวหน้าต่างที่จะซ่อน/แสดง")]
    [SerializeField] private GameObject windowRoot;

    [Tooltip("หัวข้อ เช่น Day 3 Complete")]
    [SerializeField] private TMP_Text titleText;

    [Tooltip("เนื้อหาสรุป")]
    [SerializeField] private TMP_Text bodyText;

    [Tooltip("ปุ่มไปวันถัดไป (เว้นว่างได้ ใช้คีย์บอร์ดแทน)")]
    [SerializeField] private Button continueButton;

    [Header("Settings")]
    [Tooltip("รอกี่วินาทีก่อนรับปุ่มปิด (กันกดปิดทันทีโดยไม่ได้ตั้งใจ)")]
    [SerializeField] private float inputDelaySeconds = 0.5f;

    [Header("Text")]
    [SerializeField] private string titleFormat = "Day {0} Complete";
    [SerializeField] private string sleptLine = "You went to bed.";
    [SerializeField] private string passedOutLine = "You passed out and woke up at the clinic.";
    [SerializeField] private string shopOpenedLine = "Shop: Opened";
    [SerializeField] private string shopNotOpenedLine = "Shop: Not opened";
    [SerializeField] private string continueHintLine = "Press Space to continue";

    [Header("Text (2.6)")]
    [Tooltip("{0} = จานที่ขาย, {1} = ลูกค้าที่เดินออก")]
    [SerializeField] private string dishesFormat = "Dishes sold: {0}   Customers who left: {1}";
    [Tooltip("{0} = รายได้ร้าน, {1} = ค่าอาหาร, {2} = ทิป")]
    [SerializeField] private string shopIncomeFormat = "Restaurant (already received)   {0}   (dishes {1} + tips {2})";
    [Tooltip("{0} = รายได้ข้ามคืน")]
    [SerializeField] private string overnightFormat = "Shipping box (received now)   {0}";
    [Tooltip("{0} = ยอดขายให้ร้านของชำวันนี้")]
    [SerializeField] private string storeSalesFormat = "General store sales (already received)   {0}";
    [Tooltip("{0} = ชื่อเสียงจากการขายจาน")]
    [SerializeField] private string salesReputationFormat = "Dish sales reputation +{0}";
    [Tooltip("{0} = รวมวันนี้")]
    [SerializeField] private string totalFormat = "Total today   {0}";
    [Tooltip("{0} = ชื่อเสียงที่ได้, {1} = หลอด, {2} = ขนาดหลอด, {3} = เลเวลร้าน")]
    [SerializeField] private string reputationFormat = "Reputation +{0}   ({1:N0} / {2:N0}, shop level {3})";
    [SerializeField] private string barFullLine = "<color=#FFD24A>Reputation bar is full! Visit the builder to upgrade your shop.</color>";
    [Tooltip("{0} = เงินรวม")]
    [SerializeField] private string moneyFormat = "Money   {0}";

    [Header("Cozy Window (2.7)")]
    [Tooltip("ใช้หน้าต่างสรุปแบบ cozy ที่สร้างด้วยโค้ด (เอาติ๊กออก = กลับไปใช้หน้าต่างเดิมในฉาก)")]
    [SerializeField] private bool useCozyWindow = true;

    [Tooltip("สีและขนาดของหน้าต่าง cozy (แก้ระหว่าง Play แล้วนอนอีกรอบจะเห็นผล ยกเว้นสีกรอบ/ริบบิ้นที่สร้างครั้งแรกครั้งเดียว)")]
    [SerializeField] private CozySummaryStyle cozyStyle = new CozySummaryStyle();

    [Tooltip("ข้อความของหน้าต่าง cozy (ใช้ Title Format / บรรทัดนอน สลบ ร้าน จากช่องด้านบนร่วมกัน)")]
    [SerializeField] private CozySummaryText cozyText = new CozySummaryText();

    [Tooltip("ตัวคั่นระหว่างบรรทัดนอน/สลบ กับบรรทัดร้าน ใต้หัวหน้าต่าง")]
    [SerializeField] private string cozySubtitleSeparator = "   ·   ";

    // [2.7] หน้าต่าง cozy (สร้างครั้งแรกที่เปิด)
    private CozySummaryWindow cozyWindow;

    // หน้าต่างเปิดอยู่หรือไม่
    public bool IsOpen { get; private set; }

    // สิ่งที่ต้องทำหลังปิดหน้าต่าง
    private Action onClosed;

    // เวลาจริงที่เปิดหน้าต่าง
    private float openedAt;

    private void Awake()
    {
        if (windowRoot == null) Debug.LogWarning("DaySummaryUI: Window Root is not assigned.", this);
        if (titleText == null) Debug.LogWarning("DaySummaryUI: Title Text is not assigned.", this);
        if (bodyText == null) Debug.LogWarning("DaySummaryUI: Body Text is not assigned.", this);

        // ป้องกันการวางสคริปต์ผิดที่ (บนตัวหน้าต่างเอง)
        if (windowRoot == gameObject)
        {
            Debug.LogWarning("DaySummaryUI: Do not put this script on the Window Root itself. Put it on its parent.", this);
        }

        if (continueButton != null)
        {
            continueButton.onClick.AddListener(Close);
        }

        SetVisible(false);
    }

    private void OnDestroy()
    {
        if (cozyWindow != null)
        {
            Destroy(cozyWindow.gameObject);
        }

        if (continueButton != null)
        {
            continueButton.onClick.RemoveListener(Close);
        }
    }

    private void Update()
    {
        if (!IsOpen)
        {
            return;
        }

        // รอให้ผ่านไปสักครู่ก่อนรับปุ่ม
        if (Time.unscaledTime - openedAt < inputDelaySeconds)
        {
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        // [2.7] หน้ารายละเอียด: Esc = กลับหน้าหลัก / Space Enter ไม่ปิดหน้าต่าง (ปิดได้จากหน้าหลักเท่านั้น)
        if (cozyWindow != null && cozyWindow.IsShowingDetails)
        {
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                HandleCozyBack();
            }
            return;
        }

        // Space / Enter = ไปวันถัดไป
        if (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
        {
            Close();
        }
    }

    // เปิดหน้าสรุป closedCallback จะถูกเรียกหลังผู้เล่นปิด
    public void Show(DaySummaryData data, Action closedCallback)
    {
        if (data == null)
        {
            Debug.LogWarning("DaySummaryUI: Show was called with null data.", this);
            closedCallback?.Invoke();
            return;
        }

        onClosed = closedCallback;

        if (titleText != null)
        {
            titleText.text = string.Format(titleFormat, data.Day);
        }

        if (bodyText != null)
        {
            bodyText.text = BuildBody(data);
        }

        IsOpen = true;
        openedAt = Time.unscaledTime;
        // [2.7] หน้าต่าง cozy = หน้าต่างเดิมในฉากไม่เปิด
        bool cozy = useCozyWindow && ShowCozy(data);
        SetVisible(!cozy);
        Debug.Log($"DaySummaryUI: Showing summary for day {data.Day}.");
    }

    // สร้างข้อความสรุป (เงินและชื่อเสียงจะเพิ่มในเฟสต่อไป)
    private string BuildBody(DaySummaryData data)
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine(data.Reason == DayEndReason.PassedOut ? passedOutLine : sleptLine);
        sb.AppendLine(data.OpenedShop ? shopOpenedLine : shopNotOpenedLine);

        // [2.6] ร้าน (เงินเข้าไปแล้วตอนขาย แค่สรุป)
        if (data.OpenedShop)
        {
            sb.AppendLine(string.Format(dishesFormat, data.DishesSold, data.CustomersLeft));
            sb.AppendLine(string.Format(shopIncomeFormat, PlayerWallet.Format(data.ShopIncome), PlayerWallet.Format(data.ShopIncome - data.Tips), PlayerWallet.Format(data.Tips)));
        }

        // [2.6b] รายได้ข้ามคืน (เข้ากระเป๋าตอนนี้)
        if (data.OvernightIncome > 0)
        {
            sb.AppendLine(string.Format(overnightFormat, PlayerWallet.Format(data.OvernightIncome)));
        }
        if (data.StoreSales > 0)
        {
            sb.AppendLine(string.Format(storeSalesFormat, PlayerWallet.Format(data.StoreSales)));
        }
        if (data.OpenedShop || data.OvernightIncome > 0 || data.StoreSales > 0)
        {
            sb.AppendLine(string.Format(totalFormat, PlayerWallet.Format(data.ShopIncome + data.OvernightIncome + data.StoreSales)));
        }

        // [2.6] ชื่อเสียง + เงินรวม
        if (data.BarSize > 0)
        {
            sb.AppendLine(string.Format(reputationFormat, data.ReputationGained, data.Reputation, data.BarSize, data.ShopLevel));
        }
        if (data.SalesReputation > 0)
        {
            sb.AppendLine(string.Format(salesReputationFormat, data.SalesReputation));
        }
        if (data.BarFull)
        {
            sb.AppendLine(barFullLine);
        }
        sb.AppendLine(string.Format(moneyFormat, PlayerWallet.Format(data.Money)));
        sb.AppendLine();
        sb.Append(continueHintLine);
        return sb.ToString();
    }

    // [2.7] เปิดหน้าต่าง cozy (สร้างครั้งแรก) คืนค่า true ถ้าเปิดได้
    private bool ShowCozy(DaySummaryData data)
    {
        if (cozyWindow == null)
        {
            TMP_FontAsset font = bodyText != null ? bodyText.font : null;
            cozyWindow = CozySummaryWindow.Create(cozyStyle, cozyText, font);
            cozyWindow.OnContinueClicked += HandleCozyContinue;
            cozyWindow.OnCategoryClicked += HandleCozyCategory;
            cozyWindow.OnBackClicked += HandleCozyBack;
        }

        string reason = data.Reason == DayEndReason.PassedOut ? passedOutLine : sleptLine;
        string shop = data.OpenedShop ? shopOpenedLine : shopNotOpenedLine;
        cozyWindow.ShowMain(data, string.Format(titleFormat, data.Day), reason + cozySubtitleSeparator + shop);
        return true;
    }

    // ปุ่ม Continue ของหน้าต่าง cozy (รอเวลาเดียวกับคีย์บอร์ด)
    private void HandleCozyContinue()
    {
        if (!IsOpen || Time.unscaledTime - openedAt < inputDelaySeconds)
        {
            return;
        }

        Close();
    }

    // [2.7] คลิกหัวข้อรายได้ = หน้ารายละเอียด (เลื่อนไปหัวข้อนั้น)
    private void HandleCozyCategory(SaleCategory category)
    {
        if (!IsOpen || cozyWindow == null)
        {
            return;
        }

        cozyWindow.ShowDetails(category);
    }

    // [2.7] ปุ่ม Back / Esc = กลับหน้าหลัก
    private void HandleCozyBack()
    {
        if (cozyWindow != null)
        {
            cozyWindow.ShowMainPage();
        }
    }

    public void Close()
    {
        if (!IsOpen)
        {
            return;
        }

        IsOpen = false;
        SetVisible(false);
        if (cozyWindow != null)
        {
            cozyWindow.Hide();
        }
        Debug.Log("DaySummaryUI: Closed.");

        // เคลียร์ก่อนเรียก กันถูกเรียกซ้ำ
        Action callback = onClosed;
        onClosed = null;
        callback?.Invoke();
    }

    private void SetVisible(bool visible)
    {
        if (windowRoot != null)
        {
            windowRoot.SetActive(visible);
        }
    }
}
