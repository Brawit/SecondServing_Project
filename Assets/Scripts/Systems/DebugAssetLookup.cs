#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

// [Debug] หาไอเทม/สูตรจากข้อความที่พิมพ์ โดยไม่ต้องจำรหัส (ใช้กับช่อง Debug Item Id / Debug Recipe Id)
// พิมพ์ได้ทั้ง รหัส (th_pad_kra_pao), ชื่ออังกฤษ (Pad Kra Pao), ชื่อไฟล์ (PadKraPao) หรือบางส่วนของชื่อ (kra pao)
// - ไม่สนตัวพิมพ์เล็กใหญ่ ช่องว่าง ขีดล่าง ขีด วงเล็บ เครื่องหมาย '
// - รหัสไม่ต้องพิมพ์ตัวนำหน้าประเทศ (pad kra pao = th_pad_kra_pao)
// - ลำดับ: ตรงทุกตัว → ตรงหลังตัดตัวนำหน้า → มีคำนี้อยู่ข้างใน / เจอหลายตัว = ไม่เลือกให้ พิมพ์รายชื่อใน Console ให้พิมพ์ชัดขึ้น
// ใช้ได้เฉพาะใน Editor (AssetDatabase)
public static class DebugAssetLookup
{
    private const int MaxListed = 15;

    // หาไอเทม (ItemData ทุกไฟล์ในโปรเจกต์ + จานแบบ "jp_sushi__salmon") คืน null ถ้าไม่เจอหรือกำกวม (เขียนเหตุผลใน Console)
    public static ItemData FindItem(string query, string logPrefix)
    {
        string trimmed = query != null ? query.Trim() : "";
        if (trimmed.Length == 0)
        {
            Debug.LogWarning($"{logPrefix}: Type an item id or name first.");
            return null;
        }

        // จานแบบ ใช้รหัสเต็มเท่านั้น
        if (trimmed.Contains(DishVariantRegistry.Separator))
        {
            ItemDatabase database = ItemDatabase.Active;
            ItemData variant = database != null ? database.GetById(trimmed) : null;
            if (variant != null) return variant;
            Debug.LogWarning($"{logPrefix}: Dish variant '{trimmed}' not found.");
            return null;
        }

        List<ItemData> items = LoadAll<ItemData>("t:ItemData");
        return Pick(items, trimmed, logPrefix, "item",
            item => item.itemId, item => item.itemName, item => item.name,
            item => $"{item.itemName} ({item.itemId})");
    }

    // หาสูตร (RecipeData ทุกไฟล์ในโปรเจกต์)
    public static RecipeData FindRecipe(string query, string logPrefix)
    {
        string trimmed = query != null ? query.Trim() : "";
        if (trimmed.Length == 0)
        {
            Debug.LogWarning($"{logPrefix}: Type a recipe id or name first.");
            return null;
        }

        List<RecipeData> recipes = LoadAll<RecipeData>("t:RecipeData");
        return Pick(recipes, trimmed, logPrefix, "recipe",
            recipe => recipe.recipeId, recipe => recipe.recipeName, recipe => recipe.name,
            recipe => $"{recipe.recipeName} ({recipe.recipeId})");
    }

    private static List<T> LoadAll<T>(string filter) where T : UnityEngine.Object
    {
        List<T> result = new List<T>();
        foreach (string guid in UnityEditor.AssetDatabase.FindAssets(filter))
        {
            T asset = UnityEditor.AssetDatabase.LoadAssetAtPath<T>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
            if (asset != null) result.Add(asset);
        }
        return result;
    }

    private static T Pick<T>(List<T> all, string query, string logPrefix, string kind,
        Func<T, string> getId, Func<T, string> getName, Func<T, string> getFile, Func<T, string> describe) where T : class
    {
        string q = Normalize(query);

        // 1) รหัสตรงทุกตัว
        List<T> exactId = all.FindAll(a => string.Equals(getId(a), query, StringComparison.OrdinalIgnoreCase));
        if (exactId.Count == 1) return exactId[0];

        // 2) ตรงหลังทำให้เป็นรูปเดียวกัน: รหัส / ชื่อ / ชื่อไฟล์ / รหัสที่ตัดตัวนำหน้าประเทศ
        List<T> exact = all.FindAll(a =>
            Normalize(getId(a)) == q || Normalize(getName(a)) == q || Normalize(getFile(a)) == q || Normalize(StripPrefix(getId(a))) == q);
        if (exact.Count == 1) return exact[0];
        if (exact.Count > 1)
        {
            LogChoices(exact, query, logPrefix, kind, describe);
            return null;
        }

        // 3) มีคำนี้อยู่ข้างใน
        List<T> partial = all.FindAll(a =>
            Normalize(getId(a)).Contains(q) || Normalize(getName(a)).Contains(q) || Normalize(getFile(a)).Contains(q));
        if (partial.Count == 1) return partial[0];
        if (partial.Count > 1)
        {
            LogChoices(partial, query, logPrefix, kind, describe);
            return null;
        }

        Debug.LogWarning($"{logPrefix}: No {kind} matches '{query}'.");
        return null;
    }

    private static void LogChoices<T>(List<T> matches, string query, string logPrefix, string kind, Func<T, string> describe)
    {
        StringBuilder sb = new StringBuilder();
        sb.Append($"{logPrefix}: '{query}' matches {matches.Count} {kind}s. Type more of the name or the id in brackets:");
        for (int i = 0; i < matches.Count && i < MaxListed; i++)
        {
            sb.Append($"\n  {describe(matches[i])}");
        }
        if (matches.Count > MaxListed) sb.Append($"\n  ... and {matches.Count - MaxListed} more");
        Debug.LogWarning(sb.ToString());
    }

    // ตัดตัวนำหน้าประเทศ/กลุ่ม เช่น th_ / jp_ / fd_th_ / house_
    private static string StripPrefix(string id)
    {
        if (string.IsNullOrEmpty(id)) return "";
        string[] prefixes = { "fd_th_", "fd_jp_", "fd_cn_", "fd_it_", "fd_us_", "fd_mx_", "fd_house_", "th_", "jp_", "cn_", "it_", "us_", "mx_", "house_" };
        foreach (string prefix in prefixes)
        {
            if (id.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return id.Substring(prefix.Length);
        }
        return id;
    }

    // ตัวเล็กหมด ตัดช่องว่าง ขีดล่าง ขีด วงเล็บ ' จุด
    private static string Normalize(string text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        StringBuilder sb = new StringBuilder(text.Length);
        foreach (char c in text)
        {
            if (char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
        }
        return sb.ToString();
    }
}
#endif
