using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// [2.5] สูตร 1 รายการในหน้าต่างทำอาหารนอกเวลาร้าน (CookingMenuUI) คลิก = เริ่มทำ
// CookingMenuUI สร้างรายการนี้จากแม่แบบ (template)
// [v2] สูตรที่มีช่องหมวด (any_fish ฯลฯ): มีตัวเลือกวัตถุดิบมุมขวาบน
// [18 ธ.ค. ผู้ใช้เลือกแบบ A] ตัวเลือก = คำว่า "Using" + ป้ายกระดาษ "Corn x14" + สามเหลี่ยมไม้ซ้าย/ขวา
//      - สามเหลี่ยมขึ้นเฉพาะแถวที่เลือกอยู่ (กรอบทอง) / ไม่วนรอบ สุดแล้วสามเหลี่ยมฝั่งนั้นจาง
//      - วัตถุดิบเรียงตามชื่อ A → Z
//      - เมาส์ชี้แถว = เลือกแถวนั้น (ส่ง OnHovered ให้หน้าต่าง) / ไม่ใช้กรอบน้ำตาล HoverHighlight แล้ว (ให้มีไฮไลต์อันเดียว)
//      - ตัวเลือกสร้างด้วยโค้ดตอน Awake (ไม่ต้องแก้ฉาก/แม่แบบ)
public class CookingRecipeItemUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("References")]
    [Tooltip("ปุ่มของรายการนี้ (บนตัวเดียวกัน)")]
    [SerializeField] private Button button;

    [Tooltip("ชื่อสูตร")]
    [SerializeField] private TMP_Text nameText;

    [Tooltip("ข้อมูลเพิ่ม เช่น ทำได้กี่จาน และมีในกระเป๋ากี่จาน")]
    [SerializeField] private TMP_Text infoText;

    [Header("Ingredient Choice")]
    [Tooltip("ความกว้างป้ายวัตถุดิบ รวมสามเหลี่ยม 2 ข้าง (px)")]
    [Min(120f)] [SerializeField] private float choiceWidth = 230f;

    [Tooltip("ข้อความในป้าย ({0} = ชื่อวัตถุดิบ, {1} = จำนวนในกระเป๋า)")]
    [SerializeField] private string choiceFormat = "{0} x{1}";

    [Tooltip("คำนำหน้าป้าย บอกว่าเป็นวัตถุดิบที่จะใส่")]
    [SerializeField] private string usingLabel = "Using";

    [Header("Selection")]
    [Tooltip("สีกรอบแถวที่เลือกอยู่ (ทองอุ่น แบบเดียวกับแถบเสิร์ฟ)")]
    [SerializeField] private Color selectedFrameColor = new Color(0.949f, 0.757f, 0.306f, 1f);

    [Header("Not Enough Ingredients (22 Dec)")]
    [Tooltip("ข้อความแทนจำนวนที่ทำได้ ตอนวัตถุดิบไม่พอ")]
    [SerializeField] private string notEnoughText = "Not enough ingredients";

    [Tooltip("สีพื้นแถวตอนวัตถุดิบไม่พอ")]
    [SerializeField] private Color dimRowColor = new Color(0.918f, 0.859f, 0.741f, 1f);

    [Tooltip("สีชื่อสูตรตอนวัตถุดิบไม่พอ")]
    [SerializeField] private Color dimNameColor = new Color(0.553f, 0.467f, 0.365f, 1f);

    [Tooltip("สีข้อมูลใต้ชื่อตอนวัตถุดิบไม่พอ")]
    [SerializeField] private Color dimInfoColor = new Color(0.584f, 0.498f, 0.4f, 1f);

    public RecipeData Recipe { get; private set; }

    // [v2] วัตถุดิบที่เลือกใส่ช่องหมวดอยู่ตอนนี้ (null = สูตรไม่มีช่องหมวด)
    public ItemData Choice { get; private set; }

    // สูตรนี้มีช่องหมวดให้เลือกวัตถุดิบไหม
    public bool HasChoice => Recipe != null && Recipe.HasCategorySlot;

    // กดทำได้ตอนนี้ไหม (วัตถุดิบพอ)
    public bool IsReady { get; private set; }

    public bool IsSelected { get; private set; }

    // [19 ธ.ค.] เมาส์อยู่บนแถวนี้ไหม (หน้าต่างใช้หาแถวใต้เมาส์ตอนผู้เล่นขยับเมาส์หลังใช้คีย์บอร์ด)
    public bool IsPointerInside { get; private set; }

    // ส่งสัญญาณเมื่อคลิกรายการนี้ (สูตร, วัตถุดิบที่เลือก)
    public event Action<RecipeData, ItemData> OnCookClicked;

    // ส่งสัญญาณเมื่อคลิกรายการนี้ (แบบเดิม ไม่มีวัตถุดิบที่เลือก)
    public event Action<RecipeData> OnClicked;

    // [v2] ส่งสัญญาณเมื่อเปลี่ยนวัตถุดิบ (สูตร, ตัวใหม่)
    public event Action<RecipeData, ItemData> OnChoiceChanged;

    // [18 ธ.ค.] เมาส์เข้ามาในแถวนี้ (หน้าต่างย้ายกรอบเลือกมาที่แถวนี้)
    public event Action<CookingRecipeItemUI> OnHovered;

    private const float TagHeight = 30f;
    private const float ArrowSize = 22f;
    private const float UsingWidth = 52f;

    private readonly List<ItemData> candidates = new List<ItemData>();
    private Inventory inventory;
    private int cookable;
    private Vector2 nameOffsetMax;
    private bool nameOffsetSaved;

    // ส่วนที่สร้างด้วยโค้ด
    private RectTransform choiceRoot;
    private TMP_Text usingText;
    private TMP_Text choiceText;
    private Button prevButton;
    private Button nextButton;
    private Image prevImage;
    private Image nextImage;
    private Image selectedFrame;

    // [19 ธ.ค.] สีปุ่มเดิมจากธีม (ไว้คืนค่าตอนไม่ได้เลือก)
    private ColorBlock baseColors;
    private bool baseColorsSaved;
    private Color baseNameColor;
    private Color baseInfoColor;

    private static Sprite leftTriangle;
    private static Sprite rightTriangle;

    private void Awake()
    {
        if (button == null)
        {
            button = GetComponent<Button>();
        }

        if (button != null)
        {
            button.onClick.AddListener(HandleClicked);
            // [18 ธ.ค.] หน้าต่างอ่านปุ่ม W/S/A/D/Space เอง → ไม่ให้ระบบ UI ของ Unity ใช้ปุ่มเหล่านี้เลื่อนโฟกัส/กดปุ่มซ้ำ
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            baseColors = button.colors;
            baseColorsSaved = true;
        }

        if (nameText != null) baseNameColor = nameText.color;
        if (infoText != null) baseInfoColor = infoText.color;

        // แถวที่ถูกคัดลอกจากแม่แบบเก่าอาจมีกรอบน้ำตาล HoverHighlight ติดมา = ปิดไว้ (ใช้กรอบทองแทน)
        HoverHighlight oldHover = GetComponent<HoverHighlight>();
        if (oldHover != null)
        {
            oldHover.Interactable = false;
        }

        EnsureChoiceSelector();
        EnsureSelectedFrame();
        SetChoiceVisible(false);
        SetSelected(false);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        IsPointerInside = true;
        OnHovered?.Invoke(this);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        IsPointerInside = false;
    }

    private void OnDisable()
    {
        IsPointerInside = false;
    }

    private void HandleClicked()
    {
        // [แก้ 28 พ.ย.] ปุ่มที่คลิกแล้วค้างสถานะ "ถูกเลือก" ไว้ในระบบ UI → เปิดหน้าต่างใหม่แล้วปุ่มไม่เปลี่ยนสีตอนเมาส์วาง จึงล้างทิ้ง
        if (button != null && EventSystem.current != null && EventSystem.current.currentSelectedGameObject == button.gameObject)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }

        OnClicked?.Invoke(Recipe);
        OnCookClicked?.Invoke(Recipe, Choice);
    }

    // คลิกสามเหลี่ยมแล้วระบบ UI จำปุ่มนั้นเป็น "ถูกเลือก" → กด Space ต่อจะกดสามเหลี่ยมซ้ำด้วย จึงล้างทิ้ง
    private static void ClearUiSelection()
    {
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    // [18 ธ.ค.] กดทำด้วยคีย์บอร์ด (E / Space) / ทำไม่ได้ (วัตถุดิบไม่พอ) = false
    public bool TryCook()
    {
        if (!IsReady)
        {
            return false;
        }

        HandleClicked();
        return true;
    }

    // cookable = วัตถุดิบในกระเป๋าทำได้กี่จาน, inBag = จานนี้ที่ทำไว้แล้วในกระเป๋า
    public void Show(RecipeData recipe, int cookable, int inBag)
    {
        Show(recipe, cookable, inBag, null, null);
    }

    // [v2] inv = กระเป๋า (ใช้หาวัตถุดิบในหมวด) / choice = ตัวที่จะเลือกไว้ก่อน (ใช้ไม่ได้ = ตัวแรก A → Z)
    public void Show(RecipeData recipe, int cookable, int inBag, Inventory inv, ItemData choice)
    {
        Recipe = recipe;
        inventory = inv;
        this.cookable = cookable;

        if (nameText != null)
        {
            nameText.text = recipe != null ? recipe.recipeName : "";
        }

        if (infoText != null)
        {
            if (recipe == null)
            {
                infoText.text = "";
            }
            else
            {
                string bagNote = inBag > 0 ? $" · In bag {inBag}" : "";
                infoText.text = $"{StarsOf(recipe)}  {recipe.cuisine} · {recipe.course} · {(cookable > 0 ? $"Can cook {cookable}" : notEnoughText)}{bagNote}";
            }
        }

        // ตัวเลือกวัตถุดิบ เรียงตามชื่อ A → Z
        candidates.Clear();
        Choice = null;
        bool hasSlot = recipe != null && recipe.HasCategorySlot && inv != null;
        if (hasSlot)
        {
            candidates.AddRange(RecipeRequirements.GetCandidates(recipe, inv));
            candidates.Sort(CompareByName);
            Choice = candidates.Contains(choice) ? choice : (candidates.Count > 0 ? candidates[0] : null);
        }
        SetChoiceVisible(hasSlot);
        RefreshChoice();
    }

    // เรียงตามชื่อที่แสดง (ไม่สนตัวพิมพ์เล็กใหญ่) ชื่อซ้ำ = ตาม itemId
    private static int CompareByName(ItemData a, ItemData b)
    {
        int byName = string.Compare(a.itemName, b.itemName, StringComparison.OrdinalIgnoreCase);
        return byName != 0 ? byName : string.CompareOrdinal(a.itemId, b.itemId);
    }

    // [18 ธ.ค.] เลื่อนวัตถุดิบ (ไม่วนรอบ) / เลื่อนได้จริง = true
    public bool StepChoice(int delta)
    {
        if (candidates.Count <= 1 || delta == 0)
        {
            return false;
        }

        int index = Mathf.Max(0, candidates.IndexOf(Choice));
        int next = Mathf.Clamp(index + delta, 0, candidates.Count - 1);
        if (next == index)
        {
            return false;
        }

        Choice = candidates[next];
        RefreshChoice();
        OnChoiceChanged?.Invoke(Recipe, Choice);
        return true;
    }

    // [18 ธ.ค.] แถวที่เลือกอยู่ = กรอบทอง + สามเหลี่ยม
    public void SetSelected(bool selected)
    {
        IsSelected = selected;

        if (selectedFrame != null)
        {
            selectedFrame.enabled = selected;
            if (selected && selectedFrame.transform.GetSiblingIndex() != transform.childCount - 1)
            {
                selectedFrame.transform.SetAsLastSibling();
            }
        }

        ApplySelectedTint();
        RefreshArrows();
    }

    // [19 ธ.ค. ผู้ใช้] แถวที่เลือกอยู่ = พื้นเหลืองอ่อนแบบตอนเมาส์ชี้ (เลือกด้วยคีย์บอร์ดก็เห็น)
    // แถวที่ไม่ได้เลือก = เมาส์ชี้แล้วไม่เหลือง (เมาส์ชี้แถวไหน แถวนั้นถูกเลือกอยู่แล้ว) → พื้นเหลืองมีแถวเดียวเสมอ
    // [22 ธ.ค.] แถวที่กดไม่ได้ (วัตถุดิบไม่พอ) = พื้นจาง / ถ้าเลือกอยู่ = พื้นเหลืองเหมือนแถวอื่น (ตัวหนังสือยังจาง)
    private void ApplySelectedTint()
    {
        if (button == null || !baseColorsSaved)
        {
            return;
        }

        ColorBlock colors = baseColors;
        if (IsSelected)
        {
            colors.normalColor = baseColors.highlightedColor;
            colors.selectedColor = baseColors.highlightedColor;
            colors.disabledColor = baseColors.highlightedColor;
        }
        else
        {
            colors.highlightedColor = baseColors.normalColor;
            colors.selectedColor = baseColors.normalColor;
            colors.disabledColor = dimRowColor;
        }
        button.colors = colors; // ตั้งค่าแล้ว Unity เปลี่ยนสีตามสถานะปัจจุบันให้ทันที
    }

    private void RefreshChoice()
    {
        if (choiceText != null)
        {
            choiceText.text = Choice != null
                ? string.Format(choiceFormat, Choice.itemName, inventory != null ? inventory.GetCount(Choice) : 0)
                : (Recipe != null && Recipe.HasCategorySlot ? $"No {RecipeSlot.CategoryLabel(Recipe.CategorySlot.category)}" : "");
        }

        // สูตรที่มีช่องหมวดต้องมีวัตถุดิบที่เลือกและพอทำ (ไม่มีของในหมวดเลย = กดไม่ได้ ไม่ error)
        bool ready = Recipe != null && cookable > 0;
        if (ready && Recipe.HasCategorySlot)
        {
            ready = Choice != null && RecipeRequirements.HasAll(Recipe, inventory, Choice);
        }
        IsReady = ready;

        if (button != null)
        {
            button.interactable = ready;
        }

        // [22 ธ.ค.] วัตถุดิบไม่พอ = ตัวหนังสือจาง
        if (nameText != null) nameText.color = ready ? baseNameColor : dimNameColor;
        if (infoText != null) infoText.color = ready ? baseInfoColor : dimInfoColor;

        RefreshArrows();
    }

    // สามเหลี่ยม: ขึ้นเฉพาะแถวที่เลือก / ฝั่งที่เลื่อนต่อไม่ได้ = จาง กดไม่ได้
    private void RefreshArrows()
    {
        int index = Choice != null ? candidates.IndexOf(Choice) : -1;
        bool canPrev = index > 0;
        bool canNext = index >= 0 && index < candidates.Count - 1;
        SetArrow(prevButton, prevImage, IsSelected, canPrev);
        SetArrow(nextButton, nextImage, IsSelected, canNext);
    }

    private static void SetArrow(Button arrow, Image background, bool visible, bool active)
    {
        if (arrow == null)
        {
            return;
        }

        if (arrow.gameObject.activeSelf != visible)
        {
            arrow.gameObject.SetActive(visible);
        }

        arrow.interactable = active;
        if (background != null)
        {
            background.color = active ? CozyTheme.Wood : CozyTheme.Separator;
        }
    }

    private void SetChoiceVisible(bool visible)
    {
        if (choiceRoot != null)
        {
            choiceRoot.gameObject.SetActive(visible);
        }
        if (usingText != null)
        {
            usingText.gameObject.SetActive(visible);
        }

        // หลบชื่อสูตรไม่ให้ทับตัวเลือก (ป้าย + คำว่า Using)
        if (nameText != null && choiceRoot != null)
        {
            RectTransform rt = nameText.rectTransform;
            if (!nameOffsetSaved)
            {
                nameOffsetMax = rt.offsetMax;
                nameOffsetSaved = true;
            }
            float room = choiceRoot.sizeDelta.x + UsingWidth + 12f;
            rt.offsetMax = visible ? new Vector2(nameOffsetMax.x - room, nameOffsetMax.y) : nameOffsetMax;
        }
    }

    // ---------- สร้างส่วนต่างๆ ด้วยโค้ด ----------

    // กรอบทองรอบแถว (ภาพ CozyFrame ย้อมสี) ไม่บังการคลิก
    private void EnsureSelectedFrame()
    {
        if (selectedFrame != null || !(transform is RectTransform))
        {
            return;
        }

        Transform existing = transform.Find("SelectedFrame");
        GameObject go = existing != null ? existing.gameObject : new GameObject("SelectedFrame", typeof(RectTransform));
        go.layer = gameObject.layer;
        go.transform.SetParent(transform, false);

        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        LayoutElement le = go.GetComponent<LayoutElement>();
        if (le == null) le = go.AddComponent<LayoutElement>();
        le.ignoreLayout = true;

        selectedFrame = go.GetComponent<Image>();
        if (selectedFrame == null) selectedFrame = go.AddComponent<Image>();
        CozyTheme.ApplySliced(selectedFrame, CozyTheme.FrameSprite, selectedFrameColor);
        selectedFrame.raycastTarget = false;
        selectedFrame.enabled = false;
    }

    // ตัวเลือก: [Using] [◀ Corn x14 ▶] ชิดมุมขวาบนของแถว
    private void EnsureChoiceSelector()
    {
        if (choiceRoot != null || !(transform is RectTransform))
        {
            return;
        }

        // แถวที่คัดลอกจากแถวที่เคยสร้างแล้ว (แม่แบบเก่า) = ลบของเดิมก่อน ไม่ให้ซ้อน 2 ชุด
        Transform old = transform.Find("ChoiceSelector");
        if (old != null) Destroy(old.gameObject);
        Transform oldUsing = transform.Find("ChoiceUsing");
        if (oldUsing != null) Destroy(oldUsing.gameObject);

        if (leftTriangle == null) leftTriangle = MakeTriangleSprite(false);
        if (rightTriangle == null) rightTriangle = MakeTriangleSprite(true);

        // ป้ายกระดาษ
        GameObject rootGo = new GameObject("ChoiceSelector", typeof(RectTransform));
        rootGo.layer = gameObject.layer;
        choiceRoot = (RectTransform)rootGo.transform;
        choiceRoot.SetParent(transform, false);
        choiceRoot.anchorMin = new Vector2(1f, 1f);
        choiceRoot.anchorMax = new Vector2(1f, 1f);
        choiceRoot.pivot = new Vector2(1f, 1f);
        choiceRoot.anchoredPosition = new Vector2(-12f, -6f);
        choiceRoot.sizeDelta = new Vector2(choiceWidth, TagHeight);

        Image tag = rootGo.AddComponent<Image>();
        CozyTheme.ApplySliced(tag, CozyTheme.InsetSprite, CozyTheme.PaperDark);
        tag.raycastTarget = false; // คลิกที่ป้าย (นอกสามเหลี่ยม) = คลิกแถว = ทำอาหาร เหมือนเดิม

        prevButton = CreateArrow("PrevButton", leftTriangle, 0f, out prevImage);
        nextButton = CreateArrow("NextButton", rightTriangle, 1f, out nextImage);
        prevButton.onClick.AddListener(() => { ClearUiSelection(); StepChoice(-1); });
        nextButton.onClick.AddListener(() => { ClearUiSelection(); StepChoice(1); });

        // ข้อความในป้าย (เว้นที่ให้สามเหลี่ยมทั้ง 2 ข้างเสมอ ป้ายไม่ขยับตอนสามเหลี่ยมซ่อน)
        GameObject labelGo = new GameObject("ChoiceText", typeof(RectTransform));
        labelGo.layer = gameObject.layer;
        RectTransform labelRt = (RectTransform)labelGo.transform;
        labelRt.SetParent(choiceRoot, false);
        labelRt.anchorMin = new Vector2(0f, 0f);
        labelRt.anchorMax = new Vector2(1f, 1f);
        labelRt.offsetMin = new Vector2(ArrowSize + 8f, 0f);
        labelRt.offsetMax = new Vector2(-ArrowSize - 8f, 0f);

        choiceText = MakeLabel(labelGo, 17f, CozyTheme.Text, TextAlignmentOptions.Center);
        choiceText.overflowMode = TextOverflowModes.Truncate;

        // คำว่า "Using" ทางซ้ายของป้าย
        GameObject usingGo = new GameObject("ChoiceUsing", typeof(RectTransform));
        usingGo.layer = gameObject.layer;
        RectTransform usingRt = (RectTransform)usingGo.transform;
        usingRt.SetParent(transform, false);
        usingRt.anchorMin = new Vector2(1f, 1f);
        usingRt.anchorMax = new Vector2(1f, 1f);
        usingRt.pivot = new Vector2(1f, 1f);
        usingRt.anchoredPosition = new Vector2(choiceRoot.anchoredPosition.x - choiceWidth - 6f, choiceRoot.anchoredPosition.y);
        usingRt.sizeDelta = new Vector2(UsingWidth, TagHeight);

        usingText = MakeLabel(usingGo, 14f, CozyTheme.MutedText, TextAlignmentOptions.MidlineRight);
        usingText.text = usingLabel;
    }

    // ปุ่มสามเหลี่ยม: พื้นไม้มุมโค้ง + สามเหลี่ยมครีม / anchorX 0 = ซ้าย, 1 = ขวา
    private Button CreateArrow(string objectName, Sprite triangle, float anchorX, out Image background)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform));
        go.layer = gameObject.layer;
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(choiceRoot, false);
        rt.anchorMin = new Vector2(anchorX, 0.5f);
        rt.anchorMax = new Vector2(anchorX, 0.5f);
        rt.pivot = new Vector2(anchorX, 0.5f);
        rt.anchoredPosition = new Vector2(anchorX < 0.5f ? 4f : -4f, 0f);
        rt.sizeDelta = new Vector2(ArrowSize, ArrowSize);

        background = go.AddComponent<Image>();
        CozyTheme.ApplySliced(background, CozyTheme.RoundSprite, CozyTheme.Wood);

        Button arrow = go.AddComponent<Button>();
        arrow.targetGraphic = background;
        // สีตอนชี้/กด ไม่ทับสีพื้นที่ตั้งเอง (ตั้งค่าคูณ)
        ColorBlock colors = arrow.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
        colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        colors.selectedColor = Color.white;
        colors.disabledColor = Color.white; // สีจางตั้งเองใน SetArrow
        colors.colorMultiplier = 1f;
        arrow.colors = colors;
        arrow.navigation = new Navigation { mode = Navigation.Mode.None }; // ไม่ให้ระบบ UI ใช้ลูกศรคีย์บอร์ดเลื่อนโฟกัสเอง

        GameObject triGo = new GameObject("Triangle", typeof(RectTransform));
        triGo.layer = gameObject.layer;
        RectTransform triRt = (RectTransform)triGo.transform;
        triRt.SetParent(rt, false);
        triRt.anchorMin = new Vector2(0.5f, 0.5f);
        triRt.anchorMax = new Vector2(0.5f, 0.5f);
        triRt.pivot = new Vector2(0.5f, 0.5f);
        triRt.anchoredPosition = Vector2.zero;
        triRt.sizeDelta = new Vector2(8f, 14f);

        Image tri = triGo.AddComponent<Image>();
        tri.sprite = triangle;
        tri.color = CozyTheme.RibbonText;
        tri.raycastTarget = false;
        return arrow;
    }

    private TMP_Text MakeLabel(GameObject go, float size, Color color, TextAlignmentOptions align)
    {
        TextMeshProUGUI label = go.AddComponent<TextMeshProUGUI>();
        ApplyFont(label);
        label.fontSize = size;
        label.color = color;
        label.fontStyle = FontStyles.Bold; // [17 ธ.ค.] แถวรายการ = ตัวหนา
        label.alignment = align;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.richText = false;
        label.raycastTarget = false;
        return label;
    }

    // สามเหลี่ยมพิกเซล 4 × 7 ชี้ซ้าย/ขวา (ฟอนต์ในเกมไม่มีตัว ◀ ▶)
    private static Sprite MakeTriangleSprite(bool pointRight)
    {
        const int width = 4;
        const int height = 7;
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.hideFlags = HideFlags.DontSave;

        for (int x = 0; x < width; x++)
        {
            // คอลัมน์ฐาน (กว้างสุด) อยู่ฝั่งตรงข้ามกับปลายแหลม
            int half = pointRight ? (width - 1 - x) : x;
            for (int y = 0; y < height; y++)
            {
                bool filled = Mathf.Abs(y - height / 2) <= half;
                texture.SetPixel(x, y, filled ? Color.white : new Color(1f, 1f, 1f, 0f));
            }
        }
        texture.Apply();

        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 16f);
        sprite.hideFlags = HideFlags.DontSave;
        return sprite;
    }

    private void ApplyFont(TMP_Text text)
    {
        if (CozyTheme.Font != null) text.font = CozyTheme.Font;
        else if (nameText != null && nameText.font != null) text.font = nameText.font;
        else if (TMP_Settings.defaultFontAsset != null) text.font = TMP_Settings.defaultFontAsset;
    }

    // [2.5b] ดาวความยาก (ข้อความตั้งใน CookingSettings) / [19 ธ.ค.] public ให้การ์ดสูตร (CookingRecipeDetailPanel) ใช้ด้วย
    public static string StarsOf(RecipeData recipe)
    {
        CookingSettings settings = CookingSession.Instance != null ? CookingSession.Instance.Settings : null;
        string stars = settings != null ? settings.Stars(recipe.Difficulty) : $"Lv{recipe.Difficulty}";
        return $"<noparse>{stars}</noparse>";
    }
}
