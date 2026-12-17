using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// [16 ธ.ค. ผู้ใช้] เมนูใส่ธีม cozy ให้หน้าต่าง UI ทีละกลุ่ม (บันทึกลงฉาก/Prefab จริง → ไม่กะพริบ เห็นผลใน Edit mode)
// Tools > Second Serving > Cozy Theme > ...
// - ครั้งแรกสร้างไฟล์ภาพมุมโค้งที่ Assets/Resources/UI/Cozy (ใช้ร่วมกับ HUD/แจ้งเตือนตอนเล่น)
// - แก้เฉพาะสี/รูปพื้นหลัง/สีตัวหนังสือ ไม่ย้ายตำแหน่งหรือขนาด
// - ฉากถูกแก้ = ต้องกด Ctrl+S บันทึกฉากเอง / Undo (Ctrl+Z) ได้เฉพาะส่วนในฉาก (Prefab บันทึกทันที)
public static class CozyThemeBuilder
{
    private const string SpriteAssetFolder = "Assets/Resources/" + CozyTheme.SpriteFolder;

    // ---------- ทำทุกกลุ่มทีเดียว ----------

    // [17 ธ.ค.] ใช้หลังแก้กฎธีม (เช่น ตัวหนาในแถวรายการ) ให้ทุกหน้าต่างตรงกัน
    [MenuItem("Tools/Second Serving/Cozy Theme/0. Apply All (1-5)")]
    public static void ApplyAll()
    {
        ApplyInventory();
        ApplyCooking();
        ApplyTodaysMenu();
        ApplyShop();
        ApplyBuilderAndMail();
        Debug.Log("CozyThemeBuilder: All cozy theme groups applied. Save the scene with Ctrl+S.");
    }

    // ---------- 1. กระเป๋า + กล่องรายละเอียด ----------

    [MenuItem("Tools/Second Serving/Cozy Theme/1. Inventory + Tooltips")]
    public static void ApplyInventory()
    {
        Dictionary<string, Sprite> s = EnsureSprites();
        if (s == null) return;

        InventoryUI inventory = FindInScene<InventoryUI>();
        if (inventory == null)
        {
            Debug.LogWarning("CozyThemeBuilder: InventoryUI not found in the open scene. Open the game scene first.");
            return;
        }

        Transform window = inventory.transform.Find("InventoryWindow");
        if (window == null)
        {
            Debug.LogWarning("CozyThemeBuilder: 'InventoryWindow' not found under InventoryUI.");
            return;
        }

        int changed = 0;

        // บานหน้าต่าง: [17 ธ.ค. ผู้ใช้] แผ่นไม้สีน้ำตาล (ไม่กลืนกับช่องกระดาษ) ตัวหนังสือบนไม้ = ครีม
        changed += SetImage(window, s["CozyWoodPanel"], Color.white);
        changed += SetText(window.Find("TitleText"), CozyTheme.RibbonText, FontStyles.Bold);
        changed += SetText(window.Find("BagLevelText"), WithAlpha(CozyTheme.RibbonText, 0.85f));
        changed += SetText(window.Find("ProgressText"), WithAlpha(CozyTheme.RibbonText, 0.85f));

        // แท็บ: ปกติ = สีแทน / ชี้ = สว่างขึ้น / แท็บที่เลือกอยู่ (ปุ่มกดไม่ได้ = Disabled Color) = ทองอุ่น
        Transform tabBar = window.Find("TabBar");
        if (tabBar != null)
        {
            foreach (Transform tab in tabBar)
            {
                changed += SetImage(tab, s["CozyInset"], Color.white);
                if (tab.TryGetComponent(out Button button))
                {
                    Undo.RecordObject(button, "Cozy Theme");
                    ColorBlock colors = button.colors;
                    colors.normalColor = CozyTheme.BarBack;
                    colors.highlightedColor = new Color(0.96f, 0.9f, 0.78f, 1f);
                    colors.pressedColor = CozyTheme.Separator;
                    colors.selectedColor = CozyTheme.BarBack;
                    colors.disabledColor = CozyTheme.Highlight;
                    colors.colorMultiplier = 1f;
                    button.colors = colors;
                    EditorUtility.SetDirty(button);
                }
                foreach (TMP_Text text in tab.GetComponentsInChildren<TMP_Text>(true))
                {
                    changed += SetText(text.transform, CozyTheme.Text, FontStyles.Bold);
                }
            }
        }

        // พื้นที่ช่องของ: กระดาษสีแทน (ช่องครีมวางบนนี้)
        Transform scroll = window.Find("SlotScrollView");
        changed += SetImage(scroll, s["CozyInset"], CozyTheme.BarBack);
        if (scroll != null) changed += SetText(scroll.Find("EmptyTabText"), WithAlpha(CozyTheme.MutedText, 0.85f));

        // แผงรายละเอียด: กระดาษเข้มขึ้นนิด
        Transform detail = window.Find("DetailPanel");
        changed += SetImage(detail, s["CozyInset"], CozyTheme.PaperDark);
        if (detail != null)
        {
            changed += SetText(detail.Find("DetailName"), CozyTheme.Text, FontStyles.Bold);
            changed += SetText(detail.Find("DetailBody"), CozyTheme.Text);
        }

        // แผงของสวมใส่
        Transform equipment = window.Find("EquipmentPanel");
        changed += SetImage(equipment, s["CozyInset"], CozyTheme.PaperDark);
        if (equipment != null)
        {
            changed += SetText(equipment.Find("StatsLabel"), CozyTheme.Text, FontStyles.Bold);
            changed += SetText(equipment.Find("FashionLabel"), CozyTheme.Text, FontStyles.Bold);
            foreach (Transform slot in equipment)
            {
                if (!slot.name.StartsWith("EquipSlot")) continue;
                changed += SetImage(slot, s["CozySlot"], Color.white);
                changed += SetImage(slot.Find("SelectionFrame"), s["CozyFrame"], CozyTheme.Highlight);
                changed += SetText(slot.Find("Label"), CozyTheme.MutedText, FontStyles.Bold);
            }
        }

        // กันพลาด: ตัวหนังสือสีขาวที่เหลือในแผงกระดาษ = น้ำตาล
        changed += DarkenWhiteTexts(scroll);
        changed += DarkenWhiteTexts(detail);
        changed += DarkenWhiteTexts(equipment);

        // ค่าสีในสคริปต์กระเป๋า (ข้อความ mastery / วัตถุดิบที่ขาด)
        SerializedObject so = new SerializedObject(inventory);
        changed += SetColorProperty(so, "masteryColor", new Color(0.72f, 0.47f, 0.06f, 1f));
        changed += SetStringProperty(so, "missingIngredientColor", "#B8452F");
        so.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(inventory.gameObject.scene);

        // Prefab ช่องของในกระเป๋า
        changed += StylePrefab("Assets/Prefabs/InventorySlot.prefab", root =>
        {
            int n = 0;
            n += SetImage(root, s["CozySlot"], Color.white, false);
            n += SetImage(root.Find("SelectionFrame"), s["CozyFrame"], CozyTheme.Highlight, false);
            n += SetText(root.Find("NameText"), CozyTheme.Text, FontStyles.Bold, false);
            n += SetText(root.Find("CountText"), CozyTheme.Text, FontStyles.Bold, false);
            if (root.TryGetComponent(out InventorySlotUI slotUI))
            {
                SerializedObject slotSo = new SerializedObject(slotUI);
                // ของที่ยังไม่เคยเจอ = เงาสีน้ำตาล (เดิมดำ)
                n += SetColorProperty(slotSo, "undiscoveredColor", new Color(0.42f, 0.32f, 0.24f, 0.9f));
                slotSo.ApplyModifiedPropertiesWithoutUndo();
            }
            return n;
        });

        Debug.Log($"CozyThemeBuilder: Inventory themed ({changed} changes). Save the scene with Ctrl+S.");
    }

    // ---------- 2. เลือกอาหารเพื่อทำ + มินิเกมทำอาหาร ----------

    [MenuItem("Tools/Second Serving/Cozy Theme/2. Cooking Menu + Minigame")]
    public static void ApplyCooking()
    {
        Dictionary<string, Sprite> s = EnsureSprites();
        if (s == null) return;

        int changed = 0;
        UnityEngine.SceneManagement.Scene scene = default;

        // หน้าต่างเลือกอาหาร (แบบเดียวกับกระเป๋า: ไม้ข้างนอก กระดาษข้างใน)
        CookingMenuUI menu = FindInScene<CookingMenuUI>();
        Transform window = menu != null ? menu.transform.Find("CookingWindow") : null;
        if (window == null)
        {
            Debug.LogWarning("CozyThemeBuilder: CookingMenuUI/CookingWindow not found in the open scene.");
        }
        else
        {
            scene = menu.gameObject.scene;
            changed += SetImage(window, s["CozyWoodPanel"], Color.white);
            changed += SetText(window.Find("TitleText"), CozyTheme.RibbonText, FontStyles.Bold);
            changed += SetText(window.Find("HintText"), WithAlpha(CozyTheme.RibbonText, 0.85f));

            Transform scroll = window.Find("RecipeScrollView");
            changed += SetImage(scroll, s["CozyInset"], CozyTheme.BarBack);
            changed += SetText(window.Find("EmptyText"), CozyTheme.MutedText);

            // แถวสูตร (แม่แบบ): การ์ดครีม / ชี้หรือเลือก = เหลืองอ่อน / กด = ทอง
            Transform template = scroll != null ? scroll.Find("Viewport/Content/CookItemTemplate") : null;
            if (template == null)
            {
                Debug.LogWarning("CozyThemeBuilder: CookItemTemplate not found.");
            }
            else
            {
                changed += SetImage(template, s["CozyInset"], Color.white);
                changed += SetButtonColors(template, CozyTheme.Paper, new Color(1f, 0.93f, 0.74f, 1f), CozyTheme.Highlight,
                    new Color(1f, 0.93f, 0.74f, 1f), WithAlpha(CozyTheme.Paper, 0.5f));
                changed += SetText(template.Find("NameText"), CozyTheme.Text, FontStyles.Bold);
                changed += SetText(template.Find("InfoText"), CozyTheme.MutedText, FontStyles.Bold);
            }

            // ปุ่มยกเลิก: ปุ่มริบบิ้นส้มอิฐ ตัวหนังสือครีม
            changed += StyleRibbonButton(window.Find("CancelButton"), s);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        // มินิเกม: แผงกระดาษ แถบสีแทน เข็มน้ำตาลเข้ม (โซนสีของเกมคงเดิม)
        CookingMinigameView view = FindInScene<CookingMinigameView>();
        if (view == null)
        {
            Debug.LogWarning("CozyThemeBuilder: CookingMinigameView not found in the open scene.");
        }
        else
        {
            Transform panel = view.transform;
            changed += SetImage(panel, s["CozyPanel"], Color.white);
            changed += SetText(panel.Find("HeaderText"), CozyTheme.MutedText);
            changed += SetText(panel.Find("LabelText"), CozyTheme.Text, FontStyles.Bold);
            changed += SetText(panel.Find("KeysText"), CozyTheme.Text);
            changed += SetText(panel.Find("HintText"), CozyTheme.MutedText);

            Color barBack = new Color(0.86f, 0.77f, 0.62f, 1f);
            changed += SetImage(panel.Find("Bar"), s["CozyInset"], barBack);
            changed += SetSimpleColor(panel.Find("Bar/Needle"), CozyTheme.Outline);
            changed += SetSimpleColor(panel.Find("Bar/Zone"), new Color(0.42f, 0.72f, 0.3f, 0.85f));
            changed += SetSimpleColor(panel.Find("Bar/PerfectZone"), new Color(0.95f, 0.72f, 0.18f, 0.95f));
            changed += SetSimpleColor(panel.Find("TimerBar"), WithAlpha(CozyTheme.Wood, 0.25f));
            changed += SetSimpleColor(panel.Find("TimerBar/TimerFill"), CozyTheme.Wood);
            changed += SetSimpleColor(panel.Find("ProgressBar"), WithAlpha(CozyTheme.Wood, 0.25f));

            SerializedObject so = new SerializedObject(view);
            changed += SetColorProperty(so, "barColor", barBack);
            changed += SetColorProperty(so, "needleColor", CozyTheme.Outline);
            changed += SetColorProperty(so, "currentKeyColor", new Color(0.78f, 0.45f, 0.05f, 1f));
            changed += SetColorProperty(so, "correctKeyColor", CozyTheme.GainText);
            changed += SetColorProperty(so, "wrongKeyColor", CozyTheme.LossText);
            so.ApplyModifiedProperties();

            EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
        }

        Debug.Log($"CozyThemeBuilder: Cooking menu + minigame themed ({changed} changes). Save the scene with Ctrl+S.");
    }

    // ---------- 3. เลือกเมนูประจำวัน ----------

    [MenuItem("Tools/Second Serving/Cozy Theme/3. Today's Menu")]
    public static void ApplyTodaysMenu()
    {
        Dictionary<string, Sprite> s = EnsureSprites();
        if (s == null) return;

        MenuSelectionUI menu = FindInScene<MenuSelectionUI>();
        Transform window = menu != null ? menu.transform.Find("MenuWindow") : null;
        if (window == null)
        {
            Debug.LogWarning("CozyThemeBuilder: MenuSelectionUI/MenuWindow not found in the open scene.");
            return;
        }

        int changed = 0;
        Color creamDim = WithAlpha(CozyTheme.RibbonText, 0.85f);

        // บานไม้ ตัวหนังสือบนไม้ = ครีม
        changed += SetImage(window, s["CozyWoodPanel"], Color.white);
        changed += SetText(window.Find("TitleText"), CozyTheme.RibbonText, FontStyles.Bold);
        changed += SetText(window.Find("HintText"), creamDim);
        changed += SetText(window.Find("PopularText"), new Color(1f, 0.88f, 0.55f, 1f), FontStyles.Bold);
        changed += SetText(window.Find("RecipeLabel"), CozyTheme.RibbonText, FontStyles.Bold);
        changed += SetText(window.Find("TotalText"), CozyTheme.RibbonText, FontStyles.Bold);

        // ช่องเมนู 5 ช่อง (แม่แบบ): การ์ดครีม ปุ่ม - + สีแทน ปุ่ม X แดงอิฐ
        Transform slot = window.Find("SlotList/MenuSlotTemplate");
        if (slot == null)
        {
            Debug.LogWarning("CozyThemeBuilder: MenuSlotTemplate not found.");
        }
        else
        {
            changed += SetImage(slot, s["CozyInset"], CozyTheme.Paper);
            changed += SetText(slot.Find("NameText"), CozyTheme.Text, FontStyles.Bold);
            changed += SetText(slot.Find("InfoText"), CozyTheme.MutedText, FontStyles.Bold);
            changed += SetText(slot.Find("CountText"), CozyTheme.Text, FontStyles.Bold);
            Color tan = new Color(0.86f, 0.77f, 0.62f, 1f);
            changed += StyleButton(slot.Find("MinusButton"), s["CozyRound"], tan, CozyTheme.Text);
            changed += StyleButton(slot.Find("PlusButton"), s["CozyRound"], tan, CozyTheme.Text);
            changed += StyleButton(slot.Find("RemoveButton"), s["CozyRound"], new Color(0.8f, 0.38f, 0.3f, 1f), CozyTheme.RibbonText);
        }

        // รายการสูตรที่รู้ (แม่แบบ): แบบเดียวกับหน้าเลือกอาหาร
        Transform scroll = window.Find("RecipeScrollView");
        changed += SetImage(scroll, s["CozyInset"], CozyTheme.BarBack);
        Transform item = scroll != null ? scroll.Find("Viewport/Content/RecipeItemTemplate") : null;
        if (item == null)
        {
            Debug.LogWarning("CozyThemeBuilder: RecipeItemTemplate not found.");
        }
        else
        {
            changed += SetImage(item, s["CozyInset"], Color.white);
            changed += SetButtonColors(item, CozyTheme.Paper, new Color(1f, 0.93f, 0.74f, 1f), CozyTheme.Highlight,
                new Color(1f, 0.93f, 0.74f, 1f), WithAlpha(CozyTheme.Paper, 0.5f));
            changed += SetText(item.Find("NameText"), CozyTheme.Text, FontStyles.Bold);
            changed += SetText(item.Find("InfoText"), CozyTheme.MutedText, FontStyles.Bold);
            if (item.TryGetComponent(out MenuRecipeItemUI itemUI))
            {
                SerializedObject itemSo = new SerializedObject(itemUI);
                changed += SetColorProperty(itemSo, "popularColor", new Color(0.72f, 0.45f, 0.05f, 1f));
                itemSo.ApplyModifiedProperties();
            }
        }

        // ปุ่มล่าง: เปิดร้าน = เขียวอุ่น (ปุ่มหลัก) / ยกเลิก = ริบบิ้นส้มอิฐ
        changed += StyleButton(window.Find("OpenShopButton"), s["CozyRound"], new Color(0.42f, 0.62f, 0.27f, 1f), CozyTheme.RibbonText);
        changed += StyleRibbonButton(window.Find("CancelButton"), s);

        EditorSceneManager.MarkSceneDirty(menu.gameObject.scene);
        Debug.Log($"CozyThemeBuilder: Today's Menu themed ({changed} changes). Save the scene with Ctrl+S.");
    }

    // ---------- 4. ร้านขายของ + ขายของ + กล่องส่ง ----------

    [MenuItem("Tools/Second Serving/Cozy Theme/4. Shop + Sell + Shipping Box")]
    public static void ApplyShop()
    {
        Dictionary<string, Sprite> s = EnsureSprites();
        if (s == null) return;

        int changed = 0;
        Color creamDim = WithAlpha(CozyTheme.RibbonText, 0.85f);
        Color green = new Color(0.42f, 0.62f, 0.27f, 1f);
        Color tan = new Color(0.86f, 0.77f, 0.62f, 1f);
        Color cardHover = new Color(1f, 0.93f, 0.74f, 1f);
        Color moneyOnWood = new Color(1f, 0.88f, 0.55f, 1f);

        // ---- ร้านขายของ (ใช้ทั้งร้านทั่วไปและร้านช่างไม้) ----
        ShopUI shop = FindInScene<ShopUI>();
        Transform shopWindow = shop != null ? shop.transform.Find("ShopWindow") : null;
        if (shopWindow == null)
        {
            Debug.LogWarning("CozyThemeBuilder: ShopUI/ShopWindow not found in the open scene.");
        }
        else
        {
            changed += SetImage(shopWindow, s["CozyWoodPanel"], Color.white);
            changed += SetText(shopWindow.Find("TitleText"), CozyTheme.RibbonText, FontStyles.Bold);
            changed += SetText(shopWindow.Find("MoneyText"), moneyOnWood, FontStyles.Bold);
            changed += StyleRibbonButton(shopWindow.Find("CloseButton"), s);
            changed += StyleTab(shopWindow.Find("BuyTab"), s);
            changed += StyleTab(shopWindow.Find("SellTab"), s);
            changed += SetTabColorFields(shop);

            Transform buyList = shopWindow.Find("BuyRoot/BuyList");
            changed += SetImage(buyList, s["CozyInset"], CozyTheme.BarBack);
            Transform row = buyList != null ? buyList.Find("Viewport/Content/ShopRowTemplate") : null;
            if (row == null)
            {
                Debug.LogWarning("CozyThemeBuilder: ShopRowTemplate not found.");
            }
            else
            {
                changed += SetImage(row, s["CozyInset"], CozyTheme.Paper);
                changed += SetText(row.Find("NameText"), CozyTheme.Text, FontStyles.Bold);
                changed += SetText(row.Find("OwnedText"), CozyTheme.MutedText, FontStyles.Bold);
                changed += SetText(row.Find("PriceText"), CozyTheme.MoneyText, FontStyles.Bold);
                changed += SetText(row.Find("ReasonText"), CozyTheme.LossText, FontStyles.Bold);
                changed += StyleButton(row.Find("BuyOneButton"), s["CozyRound"], green, CozyTheme.RibbonText);
                changed += StyleButton(row.Find("BuyFiveButton"), s["CozyRound"], green, CozyTheme.RibbonText);
                if (row.TryGetComponent(out ShopEntryRowUI rowUI))
                {
                    SerializedObject rowSo = new SerializedObject(rowUI);
                    changed += SetColorProperty(rowSo, "problemColor", CozyTheme.LossText);
                    changed += SetColorProperty(rowSo, "learnedColor", CozyTheme.GainText);
                    rowSo.ApplyModifiedProperties();
                }
            }

            changed += SetText(shopWindow.Find("SellRoot/SellSummaryText"), CozyTheme.RibbonText, FontStyles.Bold);
            EditorSceneManager.MarkSceneDirty(shop.gameObject.scene);
        }

        // ---- กล่องส่ง ----
        ShippingBoxUI box = FindInScene<ShippingBoxUI>();
        Transform boxWindow = box != null ? box.transform.Find("ShippingBoxWindow") : null;
        if (boxWindow == null)
        {
            Debug.LogWarning("CozyThemeBuilder: ShippingBoxUI/ShippingBoxWindow not found in the open scene.");
        }
        else
        {
            changed += SetImage(boxWindow, s["CozyWoodPanel"], Color.white);
            changed += SetText(boxWindow.Find("TitleText"), CozyTheme.RibbonText, FontStyles.Bold);
            changed += StyleRibbonButton(boxWindow.Find("CloseButton"), s);

            Transform side = boxWindow.Find("Body/BoxSide");
            if (side != null)
            {
                changed += SetText(side.Find("BoxHeader"), CozyTheme.RibbonText, FontStyles.Bold);
                changed += SetText(side.Find("SummaryText"), CozyTheme.RibbonText, FontStyles.Bold);
                Transform boxList = side.Find("BoxList");
                changed += SetImage(boxList, s["CozyInset"], CozyTheme.BarBack);
                changed += SetText(side.Find("BoxEmptyText"), CozyTheme.MutedText);
                Transform boxRow = boxList != null ? boxList.Find("Viewport/Content/BoxRowTemplate") : null;
                if (boxRow == null)
                {
                    Debug.LogWarning("CozyThemeBuilder: BoxRowTemplate not found.");
                }
                else
                {
                    changed += SetImage(boxRow, s["CozyInset"], CozyTheme.Paper);
                    changed += SetText(boxRow.Find("NameText"), CozyTheme.Text, FontStyles.Bold);
                    changed += SetText(boxRow.Find("PriceText"), CozyTheme.MoneyText, FontStyles.Bold);
                    changed += StyleButton(boxRow.Find("TakeOneButton"), s["CozyRound"], tan, CozyTheme.Text);
                    changed += StyleButton(boxRow.Find("TakeAllButton"), s["CozyRound"], tan, CozyTheme.Text);
                }
            }
            else
            {
                Debug.LogWarning("CozyThemeBuilder: ShippingBoxWindow/Body/BoxSide not found.");
            }
            EditorSceneManager.MarkSceneDirty(box.gameObject.scene);
        }

        // ---- แผงขายของ (มีทั้งในร้านและในกล่องส่ง) ----
        int panels = 0;
        foreach (SellPanelUI panel in Object.FindObjectsByType<SellPanelUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!panel.gameObject.scene.IsValid()) continue;
            panels++;
            Transform p = panel.transform;
            changed += StyleTab(p.Find("IngredientsTab"), s);
            changed += StyleTab(p.Find("DishesTab"), s);
            changed += SetTabColorFields(panel);

            Transform sellList = p.Find("SellList");
            changed += SetImage(sellList, s["CozyInset"], CozyTheme.BarBack);
            changed += SetText(p.Find("EmptyText"), CozyTheme.MutedText);
            changed += SetText(p.Find("HintText"), creamDim);

            Transform sellRow = sellList != null ? sellList.Find("Viewport/Content/SellRowTemplate") : null;
            if (sellRow == null)
            {
                Debug.LogWarning("CozyThemeBuilder: SellRowTemplate not found.");
                continue;
            }
            changed += SetImage(sellRow, s["CozyInset"], Color.white);
            changed += SetButtonColors(sellRow, CozyTheme.Paper, cardHover, CozyTheme.Highlight, cardHover, WithAlpha(CozyTheme.Paper, 0.5f));
            changed += SetImage(sellRow.Find("SelectionFrame"), s["CozyFrame"], CozyTheme.Highlight);
            changed += SetText(sellRow.Find("NameText"), CozyTheme.Text, FontStyles.Bold);
            changed += SetText(sellRow.Find("CountText"), CozyTheme.MutedText, FontStyles.Bold);
            EditorSceneManager.MarkSceneDirty(panel.gameObject.scene);
        }
        if (panels == 0) Debug.LogWarning("CozyThemeBuilder: No SellPanelUI found in the open scene.");

        Debug.Log($"CozyThemeBuilder: Shop + sell + shipping box themed ({changed} changes, {panels} sell panels). Save the scene with Ctrl+S.");
    }

    // ---------- 5. ช่าง + จดหมาย ----------

    [MenuItem("Tools/Second Serving/Cozy Theme/5. Builder + Mail")]
    public static void ApplyBuilderAndMail()
    {
        Dictionary<string, Sprite> s = EnsureSprites();
        if (s == null) return;

        int changed = 0;
        Color creamDim = WithAlpha(CozyTheme.RibbonText, 0.85f);
        Color green = new Color(0.42f, 0.62f, 0.27f, 1f);
        Color tan = new Color(0.86f, 0.77f, 0.62f, 1f);
        Color cardHover = new Color(1f, 0.93f, 0.74f, 1f);

        // ---- ช่างก่อสร้าง ----
        ConstructionUI builder = FindInScene<ConstructionUI>();
        Transform window = builder != null ? builder.transform.Find("BuilderWindow") : null;
        if (window == null)
        {
            Debug.LogWarning("CozyThemeBuilder: ConstructionUI/BuilderWindow not found in the open scene.");
        }
        else
        {
            changed += SetImage(window, s["CozyWoodPanel"], Color.white);
            changed += SetText(window.Find("TitleText"), CozyTheme.RibbonText, FontStyles.Bold);
            changed += SetText(window.Find("LevelText"), CozyTheme.RibbonText, FontStyles.Bold);
            foreach (string n in new[] { "ReputationText", "CostText", "TimeText", "UnlockText" })
            {
                changed += SetText(window.Find(n), CozyTheme.RibbonText);
            }
            changed += SetImage(window.Find("ReputationBar"), s["CozyBarBack"], Color.white);
            changed += SetSimpleColor(window.Find("ReputationBar/Fill"), CozyTheme.Highlight);
            changed += SetText(window.Find("StatusText"), CozyTheme.RibbonText, FontStyles.Bold);
            changed += StyleButton(window.Find("HireButton"), s["CozyRound"], green, CozyTheme.RibbonText);
            changed += StyleRibbonButton(window.Find("CloseButton"), s);

            // สถานะบนพื้นไม้: จ้างได้ = เขียวอ่อน / ติดปัญหา = ส้มชมพูอ่อน
            SerializedObject so = new SerializedObject(builder);
            changed += SetColorProperty(so, "okColor", new Color(0.78f, 0.95f, 0.6f, 1f));
            changed += SetColorProperty(so, "problemColor", new Color(1f, 0.74f, 0.62f, 1f));
            so.ApplyModifiedProperties();

            // กล่องยืนยันการจ้าง
            Transform confirm = window.Find("ConfirmPanel");
            changed += SetSimpleColor(confirm, WithAlpha(CozyTheme.Outline, 0.5f));
            Transform confirmBox = confirm != null ? confirm.Find("Box") : null;
            changed += SetImage(confirmBox, s["CozyPanel"], Color.white);
            if (confirmBox != null)
            {
                changed += SetText(confirmBox.Find("ConfirmText"), CozyTheme.Text, FontStyles.Bold);
                changed += StyleButton(confirmBox.Find("YesButton"), s["CozyRound"], green, CozyTheme.RibbonText);
                changed += StyleButton(confirmBox.Find("NoButton"), s["CozyRound"], tan, CozyTheme.Text);
            }
            EditorSceneManager.MarkSceneDirty(builder.gameObject.scene);
        }

        // ---- จดหมาย ----
        MailUI mail = FindInScene<MailUI>();
        Transform mailWindow = mail != null ? mail.transform.Find("MailWindow") : null;
        if (mailWindow == null)
        {
            Debug.LogWarning("CozyThemeBuilder: MailUI/MailWindow not found in the open scene.");
        }
        else
        {
            changed += SetImage(mailWindow, s["CozyWoodPanel"], Color.white);
            changed += SetText(mailWindow.Find("TitleText"), CozyTheme.RibbonText, FontStyles.Bold);
            changed += SetText(mailWindow.Find("HintText"), creamDim);
            changed += SetText(mailWindow.Find("EmptyText"), creamDim);
            changed += StyleRibbonButton(mailWindow.Find("CloseButton"), s);

            // รายการจดหมาย
            Transform list = mailWindow.Find("ListScrollView");
            changed += SetImage(list, s["CozyInset"], CozyTheme.BarBack);
            Transform item = list != null ? list.Find("Viewport/Content/MailItemTemplate") : null;
            if (item == null)
            {
                Debug.LogWarning("CozyThemeBuilder: MailItemTemplate not found.");
            }
            else
            {
                changed += SetImage(item, s["CozyInset"], Color.white);
                changed += SetButtonColors(item, CozyTheme.Paper, cardHover, CozyTheme.Highlight, cardHover, WithAlpha(CozyTheme.Paper, 0.5f));
                changed += SetImage(item.Find("SelectedFrame"), s["CozyFrame"], CozyTheme.Highlight);
                changed += SetText(item.Find("TitleText"), CozyTheme.Text, FontStyles.Bold);
                changed += SetText(item.Find("InfoText"), CozyTheme.MutedText, FontStyles.Bold);
                if (item.TryGetComponent(out MailListItemUI itemUI))
                {
                    SerializedObject itemSo = new SerializedObject(itemUI);
                    changed += SetStringProperty(itemSo, "newTag", "<color=#B5761A><b>NEW</b></color>  ");
                    changed += SetStringProperty(itemSo, "giftTag", "  <color=#B5761A>· gift</color>");
                    itemSo.ApplyModifiedProperties();
                }
            }

            // ตัวจดหมาย: กระดาษ (ตัวหนังสือเดิมเป็นน้ำตาลอยู่แล้ว)
            Transform letter = mailWindow.Find("LetterPanel");
            changed += SetImage(letter, s["CozyInset"], CozyTheme.Paper);
            Transform attachment = letter != null ? letter.Find("AttachmentRow/AttachmentTemplate") : null;
            if (attachment != null)
            {
                changed += SetImage(attachment, s["CozyInset"], Color.white);
                changed += SetButtonColors(attachment, CozyTheme.BarBack, cardHover, CozyTheme.Highlight, cardHover, WithAlpha(CozyTheme.BarBack, 0.6f));
                changed += SetImage(attachment.Find("Highlight"), s["CozyFrame"], CozyTheme.Highlight);
                changed += SetText(attachment.Find("Label"), CozyTheme.Text, FontStyles.Bold);
            }
            EditorSceneManager.MarkSceneDirty(mail.gameObject.scene);
        }

        Debug.Log($"CozyThemeBuilder: Builder + mail themed ({changed} changes). Save the scene with Ctrl+S.");
    }

    // แท็บ: รูปมุมโค้งสีขาว (สีจริงตั้งตอนเล่นจากช่อง Active/Inactive Tab Color) ตัวหนังสือน้ำตาลตัวหนา
    private static int StyleTab(Transform t, Dictionary<string, Sprite> s)
    {
        if (t == null) return 0;
        int n = SetImage(t, s["CozyInset"], CozyTheme.BarBack);
        n += SetButtonColors(t, Color.white, new Color(1f, 0.97f, 0.9f, 1f), new Color(0.88f, 0.84f, 0.78f, 1f),
            Color.white, new Color(1f, 1f, 1f, 0.5f));
        foreach (TMP_Text text in t.GetComponentsInChildren<TMP_Text>(true))
        {
            n += SetText(text.transform, CozyTheme.Text, FontStyles.Bold);
        }
        return n;
    }

    // แท็บที่เลือก = ทองอุ่น / ไม่ได้เลือก = สีแทน
    private static int SetTabColorFields(Component target)
    {
        SerializedObject so = new SerializedObject(target);
        int n = SetColorProperty(so, "activeTabColor", CozyTheme.Highlight);
        n += SetColorProperty(so, "inactiveTabColor", CozyTheme.BarBack);
        so.ApplyModifiedProperties();
        return n;
    }

    // ---------- ภาพ ----------

    // สร้างไฟล์ภาพที่ยังไม่มี แล้วคืนภาพทั้งหมดตามชื่อ
    public static Dictionary<string, Sprite> EnsureSprites()
    {
        Directory.CreateDirectory(SpriteAssetFolder);
        bool created = false;
        foreach (CozyTheme.SpriteSpec spec in CozyTheme.SpriteSpecs)
        {
            string path = $"{SpriteAssetFolder}/{spec.name}.png";
            if (File.Exists(path)) continue;
            Texture2D texture = CozyTheme.MakeRoundedTexture(spec.size, spec.radius, spec.outline, spec.border, spec.fill, spec.borderColor, spec.outlineColor);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            created = true;
        }
        if (created) AssetDatabase.Refresh();

        Dictionary<string, Sprite> result = new Dictionary<string, Sprite>();
        foreach (CozyTheme.SpriteSpec spec in CozyTheme.SpriteSpecs)
        {
            string path = $"{SpriteAssetFolder}/{spec.name}.png";
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"CozyThemeBuilder: Could not import {path}.");
                return null;
            }

            float edge = CozyTheme.SliceBorder(spec);
            Vector4 border = new Vector4(edge, edge, edge, edge);
            if (importer.textureType != TextureImporterType.Sprite || importer.spriteBorder != border || importer.spritePixelsPerUnit != 100f
                || importer.filterMode != FilterMode.Bilinear || importer.mipmapEnabled || importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.spriteBorder = border;
                importer.filterMode = FilterMode.Bilinear;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                Debug.LogWarning($"CozyThemeBuilder: Sprite not found at {path}.");
                return null;
            }
            result[spec.name] = sprite;
        }
        return result;
    }

    // ---------- ตัวช่วย ----------

    private static T FindInScene<T>() where T : Component
    {
        foreach (T c in Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (c.gameObject.scene.IsValid()) return c;
        }
        return null;
    }

    private static int SetImage(Transform t, Sprite sprite, Color color, bool undo = true)
    {
        if (t == null || !t.TryGetComponent(out Image image)) return 0;
        if (undo) Undo.RecordObject(image, "Cozy Theme");
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.fillCenter = true;
        image.pixelsPerUnitMultiplier = 1f;
        image.color = color;
        EditorUtility.SetDirty(image);
        return 1;
    }

    private static int SetText(Transform t, Color color, FontStyles? style = null, bool undo = true)
    {
        if (t == null || !t.TryGetComponent(out TMP_Text text)) return 0;
        if (undo) Undo.RecordObject(text, "Cozy Theme");
        text.color = color;
        if (style.HasValue) text.fontStyle = style.Value;
        EditorUtility.SetDirty(text);
        return 1;
    }

    // ปุ่มหลัก: ริบบิ้นส้มอิฐ ตัวหนังสือครีมตัวหนา
    private static int StyleRibbonButton(Transform t, Dictionary<string, Sprite> s)
    {
        if (t == null) return 0;
        int n = SetImage(t, s["CozyRound"], Color.white);
        n += SetButtonColors(t, CozyTheme.Ribbon, new Color(0.86f, 0.56f, 0.33f, 1f), new Color(0.68f, 0.38f, 0.19f, 1f),
            new Color(0.86f, 0.56f, 0.33f, 1f), WithAlpha(CozyTheme.Ribbon, 0.45f));
        foreach (TMP_Text text in t.GetComponentsInChildren<TMP_Text>(true))
        {
            n += SetText(text.transform, CozyTheme.RibbonText, FontStyles.Bold);
        }
        return n;
    }

    // ปุ่มทั่วไป: มุมโค้ง สีพื้นตามที่ให้ (ชี้ = สว่างขึ้น / กด = เข้มลง) ตัวหนังสือตัวหนา
    private static int StyleButton(Transform t, Sprite sprite, Color normal, Color textColor)
    {
        if (t == null) return 0;
        Color lighter = Color.Lerp(normal, Color.white, 0.18f);
        Color darker = Color.Lerp(normal, Color.black, 0.15f);
        int n = SetImage(t, sprite, Color.white);
        n += SetButtonColors(t, normal, lighter, darker, lighter, WithAlpha(normal, 0.45f));
        foreach (TMP_Text text in t.GetComponentsInChildren<TMP_Text>(true))
        {
            n += SetText(text.transform, textColor, FontStyles.Bold);
        }
        return n;
    }

    private static int SetButtonColors(Transform t, Color normal, Color highlighted, Color pressed, Color selected, Color disabled)
    {
        if (t == null || !t.TryGetComponent(out Button button)) return 0;
        Undo.RecordObject(button, "Cozy Theme");
        ColorBlock colors = button.colors;
        colors.normalColor = normal;
        colors.highlightedColor = highlighted;
        colors.pressedColor = pressed;
        colors.selectedColor = selected;
        colors.disabledColor = disabled;
        colors.colorMultiplier = 1f;
        button.colors = colors;
        EditorUtility.SetDirty(button);
        return 1;
    }

    // เปลี่ยนแค่สี (ไม่เปลี่ยนรูป) เช่น เข็ม โซน แถบเวลา
    private static int SetSimpleColor(Transform t, Color color)
    {
        if (t == null || !t.TryGetComponent(out Image image)) return 0;
        Undo.RecordObject(image, "Cozy Theme");
        image.color = color;
        EditorUtility.SetDirty(image);
        return 1;
    }

    private static int DarkenWhiteTexts(Transform root)
    {
        if (root == null) return 0;
        int n = 0;
        foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if (IsWhitish(text.color)) n += SetText(text.transform, WithAlpha(CozyTheme.Text, text.color.a));
        }
        return n;
    }

    private static int SetColorProperty(SerializedObject so, string name, Color color)
    {
        SerializedProperty p = so.FindProperty(name);
        if (p == null || p.propertyType != SerializedPropertyType.Color)
        {
            Debug.LogWarning($"CozyThemeBuilder: Color field '{name}' not found on {so.targetObject.GetType().Name}.");
            return 0;
        }
        p.colorValue = color;
        return 1;
    }

    private static int SetStringProperty(SerializedObject so, string name, string value)
    {
        SerializedProperty p = so.FindProperty(name);
        if (p == null || p.propertyType != SerializedPropertyType.String)
        {
            Debug.LogWarning($"CozyThemeBuilder: Text field '{name}' not found on {so.targetObject.GetType().Name}.");
            return 0;
        }
        p.stringValue = value;
        return 1;
    }

    private static int StylePrefab(string path, System.Func<Transform, int> style)
    {
        if (!File.Exists(path))
        {
            Debug.LogWarning($"CozyThemeBuilder: Prefab not found: {path}");
            return 0;
        }
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            int n = style(root.transform);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            return n;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);

    private static bool IsWhitish(Color c)
    {
        Color.RGBToHSV(c, out _, out float s, out float v);
        return v > 0.8f && s < 0.2f;
    }
}
