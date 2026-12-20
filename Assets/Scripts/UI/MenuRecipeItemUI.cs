using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// สูตร 1 รายการในหน้าต่างเลือกเมนู (ฝั่งขวา) คลิกเพื่อใส่ลงช่องเมนูที่ว่าง
// MenuSelectionUI สร้างรายการนี้จากแม่แบบ (template)
// [2.4b] เมนูนิยมของวันนี้: มีเครื่องหมายนำหน้าชื่อ และชื่อเป็นสีทอง
// [19 ธ.ค. ผู้ใช้] ป้ายประเภทสีหน้าชื่อ + ป้ายทอง Popular ท้ายชื่อ (MenuRowDecor) / ทำไม่ได้ = แถวจาง
public class MenuRecipeItemUI : MonoBehaviour
{
    [Header("References")]
    [Tooltip("ปุ่มของรายการนี้ (บนตัวเดียวกัน)")]
    [SerializeField] private Button button;

    [Tooltip("ชื่อสูตร")]
    [SerializeField] private TMP_Text nameText;

    [Tooltip("ข้อมูลเพิ่ม เช่น ประเทศ และทำได้กี่จาน")]
    [SerializeField] private TMP_Text infoText;

    [Header("Popular")]
    [Tooltip("สีชื่อของเมนูนิยมวันนี้")]
    [SerializeField] private Color popularColor = new Color(1f, 0.82f, 0.3f);

    public RecipeData Recipe { get; private set; }

    // สีชื่อปกติ (จำไว้ตอนเริ่ม)
    private Color normalNameColor = Color.white;
    private bool hasNormalColor;

    private MenuRowDecor decor;
    private CanvasGroup canvasGroup;

    // ส่งสัญญาณเมื่อคลิกรายการนี้
    public event Action<RecipeData> OnClicked;

    private void Awake()
    {
        if (button == null)
        {
            button = GetComponent<Button>();
        }

        if (button != null)
        {
            button.onClick.AddListener(() => OnClicked?.Invoke(Recipe));
        }

        RememberNormalColor();
    }

    private void RememberNormalColor()
    {
        if (!hasNormalColor && nameText != null)
        {
            normalNameColor = nameText.color;
            hasNormalColor = true;
        }
    }

    // available = ทำได้กี่จาน (หักของที่เมนูจองไว้แล้ว), onMenu = อยู่ในเมนูแล้ว
    // popular = เมนูนิยมวันนี้, marker = เครื่องหมายหน้าชื่อเมนูนิยม
    public void Show(RecipeData recipe, int available, bool onMenu, bool popular = false, string marker = "*")
    {
        Recipe = recipe;
        RememberNormalColor();

        if (nameText != null)
        {
            string displayName = recipe != null ? recipe.recipeName : "";
            nameText.text = popular && recipe != null ? $"{marker} {displayName}" : displayName;
            nameText.color = popular ? popularColor : normalNameColor;
        }

        if (infoText != null)
        {
            string popularNote = popular ? " · Popular today!" : "";

            if (recipe == null)
            {
                infoText.text = "";
            }
            else if (onMenu)
            {
                infoText.text = $"{recipe.cuisine} · {recipe.course} · On the menu{popularNote}";
            }
            else if (available > 0)
            {
                infoText.text = $"{recipe.cuisine} · {recipe.course} · Can serve {available}{popularNote}";
            }
            else
            {
                infoText.text = $"{recipe.cuisine} · {recipe.course} · Not enough ingredients{popularNote}";
            }
        }

        if (button != null)
        {
            button.interactable = recipe != null && !onMenu && available > 0;
        }

        // [19 ธ.ค.] ป้ายประเภท + ป้ายนิยม
        if (nameText != null)
        {
            if (decor == null) decor = new MenuRowDecor(nameText);
            decor.Apply(recipe != null, recipe != null ? recipe.course : DishCourse.Main, popular && recipe != null);
        }

        // [19 ธ.ค.] วัตถุดิบไม่พอ = ทั้งแถวจาง (รวมป้าย)
        if (canvasGroup == null)
        {
            canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }
        canvasGroup.alpha = recipe != null && !onMenu && available <= 0 ? 0.55f : 1f;
    }
}
