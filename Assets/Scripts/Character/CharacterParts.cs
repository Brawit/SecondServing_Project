using System;
using System.Collections.Generic;
using UnityEngine;

// หน้าตาของตัวละคร 1 คน: ชื่อชิ้นส่วน + สีที่ย้อม
// ชื่อชิ้นส่วน = ชื่อไฟล์ใน Assets/Resources/Characters (ว่าง = ไม่ใส่)
[Serializable]
public class CharacterLook
{
    [Header("Body")]
    public Color skin = new Color32(0xF6, 0xC9, 0xA0, 0xFF);
    public Color eyes = new Color32(0x6B, 0x4A, 0x2E, 0xFF);

    [Tooltip("หน้าแบบผู้หญิง (ขนตา แก้มชัดขึ้น) เสื้อผ้าและทรงผมใส่ได้ทุกเพศ")]
    public bool feminine = false;

    [Header("Hair")]
    [Tooltip("hair_short, hair_messy, hair_part, hair_buzz, hair_bob, hair_long, hair_ponytail, hair_bun, hair_curly")]
    public string hair = "hair_messy";
    public Color hairColor = new Color32(0x6B, 0x41, 0x28, 0xFF);

    [Header("Clothes")]
    [Tooltip("top_tee, top_stripe, top_plaid, top_hoodie, top_knit, top_overalls, top_cardigan, top_polo, top_tank, top_jacket, top_shirt, top_tie, top_chef, top_apron")]
    public string top = "top_plaid";
    public Color topColor = new Color32(0xB8, 0x43, 0x3A, 0xFF);

    [Tooltip("bottom_pants, bottom_shorts, bottom_skirt, bottom_longskirt")]
    public string bottom = "bottom_pants";
    public Color bottomColor = new Color32(0x5B, 0x6F, 0x96, 0xFF);

    [Tooltip("shoes_sneakers, shoes_boots")]
    public string shoes = "shoes_sneakers";
    public Color shoesColor = new Color32(0xC8, 0x57, 0x4A, 0xFF);

    [Tooltip("head_cap, head_beanie, head_straw, head_chefhat, head_headband (ว่าง = ไม่ใส่หมวก)")]
    public string head = "";
    public Color headColor = new Color32(0x3F, 0x6F, 0xA0, 0xFF);

    [Tooltip("back_backpack (ว่าง = ไม่สะพาย)")]
    public string back = "";
    public Color backColor = new Color32(0xD0, 0x8A, 0x3E, 0xFF);

    public CharacterLook Clone()
    {
        return (CharacterLook)MemberwiseClone();
    }
}

// ประกอบภาพตัวละครจากชิ้นส่วน (เสื้อผ้าแบบซ้อนชั้น / paper doll) ให้เป็นภาพแผ่นเดียว
// - ทำเป็นภาพเดียวต่อคน ไม่ใช่ SpriteRenderer หลายตัว = ระบบเรียงหน้า/หลังและระบบจางใช้ของเดิมได้เลย
// - แผ่นภาพ: 6 ท่า (ยืน ก้าว1 ยืน2 ก้าว2 นั่ง กะพริบตา) x 3 ทิศ (หันลง หันขึ้น หันขวา) ช่องละ 32 x 40 พิกเซล หันซ้าย = กลับด้าน
// - พิกเซลสีเทา 6 ระดับ (0 50 100 150 200 250) = แสงเงาที่เกมย้อมสี / พิกเซลมีสี = สีคงที่
public static class CharacterParts
{
    public const int CellWidth = 32;
    public const int CellHeight = 40;
    public const int Columns = 6;
    public const int Rows = 3;
    public const int SheetWidth = CellWidth * Columns;
    public const int SheetHeight = CellHeight * Rows;
    public const float PixelsPerUnit = 16f;

    // จุดหมุน 7 พิกเซลเหนือขอบล่าง = เท้าอยู่ต่ำกว่าตำแหน่งวัตถุ ตรงกับตัวกันทางที่เท้าเดิม
    public const float PivotPixels = 7f;

    // หัวสูงกว่ากล่องสี่เหลี่ยมเดิมเท่าไร (ใช้ยกข้อความเหนือหัว)
    public const float HeadRaise = 1.25f;

    private const string Folder = "Characters/";
    private static readonly Color Shade = new Color32(38, 20, 45, 255);
    private static readonly Color Light = new Color32(255, 250, 215, 255);
    private static readonly Dictionary<string, Color32[]> cache = new Dictionary<string, Color32[]>();

    // มีภาพชิ้นส่วนพร้อมใช้หรือไม่ (ไม่มี = ใช้กล่องสี่เหลี่ยมแบบเดิม)
    public static bool IsAvailable => Load("body") != null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ClearCache()
    {
        cache.Clear(); // แก้ภาพแล้วกด Play ใหม่ = เห็นภาพใหม่ แม้ปิด Domain Reload
    }

    private static Color32[] Load(string partName)
    {
        if (string.IsNullOrEmpty(partName)) return null;
        if (cache.TryGetValue(partName, out Color32[] pixels)) return pixels;

        Texture2D texture = Resources.Load<Texture2D>(Folder + partName);
        if (texture == null)
        {
            Debug.LogWarning($"CharacterParts: Part '{partName}' was not found in Resources/Characters.");
        }
        else if (!texture.isReadable)
        {
            Debug.LogWarning($"CharacterParts: '{partName}' is not readable. Tick Read/Write in its import settings.", texture);
        }
        else if (texture.width != SheetWidth || texture.height != SheetHeight)
        {
            Debug.LogWarning($"CharacterParts: '{partName}' must be {SheetWidth} x {SheetHeight} pixels.", texture);
        }
        else
        {
            pixels = texture.GetPixels32();
        }

        cache[partName] = pixels;
        return pixels;
    }

    // สร้างแผ่นภาพของคนนี้ (ผู้เรียกต้อง Destroy เองเมื่อเลิกใช้)
    public static Texture2D Compose(CharacterLook look)
    {
        Color32[] result = new Color32[SheetWidth * SheetHeight];

        // ลำดับ = จากหลังไปหน้า
        Paint(result, "body", look.skin);
        Paint(result, look.shoes, look.shoesColor);
        Paint(result, look.bottom, look.bottomColor);
        Paint(result, "arms", look.skin);
        Paint(result, look.top, look.topColor);
        Paint(result, "eyes", look.eyes);
        Paint(result, look.feminine ? "face_f" : "face_m", Color.white);
        Paint(result, look.back, look.backColor);
        Paint(result, look.hair, look.hairColor);
        Paint(result, look.head, look.headColor);

        Texture2D texture = new Texture2D(SheetWidth, SheetHeight, TextureFormat.RGBA32, false)
        {
            name = "CharacterSheet",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        texture.SetPixels32(AddOutline(result));
        texture.Apply(false, true);
        return texture;
    }

    // แถว 0 = หันลง, 1 = หันขึ้น, 2 = หันขวา
    public static Sprite[] Slice(Texture2D texture)
    {
        Sprite[] sprites = new Sprite[Columns * Rows];
        Vector2 pivot = new Vector2(0.5f, PivotPixels / CellHeight);
        for (int row = 0; row < Rows; row++)
        {
            for (int column = 0; column < Columns; column++)
            {
                Rect rect = new Rect(column * CellWidth, (Rows - 1 - row) * CellHeight, CellWidth, CellHeight);
                sprites[row * Columns + column] = Sprite.Create(texture, rect, pivot, PixelsPerUnit, 0, SpriteMeshType.FullRect);
            }
        }
        return sprites;
    }

    private static void Paint(Color32[] target, string partName, Color tint)
    {
        Color32[] source = Load(partName);
        if (source == null) return;

        Color32[] ramp =
        {
            Color.Lerp(tint, Shade, 0.62f), Color.Lerp(tint, Shade, 0.36f), Color.Lerp(tint, Shade, 0.18f),
            tint, Color.Lerp(tint, Light, 0.2f), Color.Lerp(tint, Light, 0.42f)
        };

        for (int i = 0; i < source.Length; i++)
        {
            Color32 pixel = source[i];
            if (pixel.a < 128) continue;

            if (pixel.r == pixel.g && pixel.g == pixel.b)
            {
                pixel = ramp[Mathf.Min(5, (pixel.r + 25) / 50)];
            }
            pixel.a = 255;
            target[i] = pixel;
        }
    }

    // เส้นขอบรอบตัวทั้งคน (ไม่ข้ามช่องภาพ) สี = พิกเซลข้างๆ ที่มืดที่สุด ผสมเงา
    private static Color32[] AddOutline(Color32[] source)
    {
        Color32[] result = (Color32[])source.Clone();
        for (int y = 0; y < SheetHeight; y++)
        {
            int cellY = y % CellHeight;
            for (int x = 0; x < SheetWidth; x++)
            {
                int index = y * SheetWidth + x;
                if (source[index].a != 0) continue;

                int cellX = x % CellWidth;
                int best = -1;
                int bestSum = int.MaxValue;
                if (cellX < CellWidth - 1) Darker(source, index + 1, ref best, ref bestSum);
                if (cellX > 0) Darker(source, index - 1, ref best, ref bestSum);
                if (cellY < CellHeight - 1) Darker(source, index + SheetWidth, ref best, ref bestSum);
                if (cellY > 0) Darker(source, index - SheetWidth, ref best, ref bestSum);

                if (best >= 0)
                {
                    result[index] = Color.Lerp(source[best], Shade, 0.66f);
                }
            }
        }
        return result;
    }

    private static void Darker(Color32[] source, int index, ref int best, ref int bestSum)
    {
        Color32 pixel = source[index];
        if (pixel.a == 0) return;

        int sum = pixel.r + pixel.g + pixel.b;
        if (sum < bestSum)
        {
            bestSum = sum;
            best = index;
        }
    }
}
