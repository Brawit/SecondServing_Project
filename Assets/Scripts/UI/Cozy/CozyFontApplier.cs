using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// [16 ธ.ค. ผู้ใช้] เปลี่ยนฟอนต์ตัวหนังสือทุกตัวในเกมเป็นฟอนต์ cozy (Nunito)
// - เพิ่มตัวเองตอนโหลดฉาก (วัตถุ "CozyUI" ใน Hierarchy ระหว่าง Play) ไม่ต้องวางในฉาก
// - ตอนเริ่ม: เปลี่ยนทุกตัวที่มีอยู่ / ระหว่างเล่น: ตัวหนังสือที่สร้างใหม่หรือข้อความเปลี่ยน = เปลี่ยนให้ในเฟรมนั้นเลย (LateUpdate)
// - ไม่แตะตัวหนังสือที่ตั้งฟอนต์อื่นไว้เอง / ปิดคอมโพเนนต์นี้ระหว่าง Play = หยุดเปลี่ยน (ตัวที่เปลี่ยนแล้วยังเป็นฟอนต์ใหม่)
public class CozyFontApplier : MonoBehaviour
{
    private readonly HashSet<TMP_Text> pending = new HashSet<TMP_Text>();
    private readonly List<TMP_Text> buffer = new List<TMP_Text>();
    private TMP_FontAsset cozyFont;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreate()
    {
        GameObject host = CozyUIHost.Get();
        if (host.GetComponent<CozyFontApplier>() == null)
        {
            host.AddComponent<CozyFontApplier>();
        }
    }

    private void OnEnable()
    {
        cozyFont = CozyTheme.Font;
        if (cozyFont == null)
        {
            enabled = false;
            return;
        }

        TMPro_EventManager.TEXT_CHANGED_EVENT.Add(HandleTextChanged);
        SceneManager.sceneLoaded += HandleSceneLoaded;
        ApplyToAll();
    }

    private void OnDisable()
    {
        TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(HandleTextChanged);
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        pending.Clear();
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplyToAll();
    }

    // เปลี่ยนทุกตัวที่มีอยู่ (รวมที่ปิดอยู่)
    private void ApplyToAll()
    {
        int changed = 0;
        foreach (TMP_Text text in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (CozyTheme.UsesOriginalFont(text))
            {
                ApplyFont(text);
                changed++;
            }
        }
        Debug.Log($"CozyFontApplier: Switched {changed} texts to {cozyFont.name}.");
    }

    // [เฟส 2 ข้อ 10] Nunito ไม่มีตัว … → ตัดข้อความแทน ไม่งั้น Console เตือนทุกครั้ง
    private void ApplyFont(TMP_Text text)
    {
        if (text.overflowMode == TextOverflowModes.Ellipsis) text.overflowMode = TextOverflowModes.Truncate;
        text.font = cozyFont;
    }

    // ตัวหนังสือเปลี่ยน (รวมตัวที่เพิ่งสร้าง) = จดไว้ เปลี่ยนฟอนต์ใน LateUpdate (ไม่เปลี่ยนกลางการวาด)
    private void HandleTextChanged(Object obj)
    {
        if (obj is TMP_Text text && CozyTheme.UsesOriginalFont(text))
        {
            pending.Add(text);
        }
    }

    private void LateUpdate()
    {
        if (pending.Count == 0)
        {
            return;
        }

        buffer.Clear();
        buffer.AddRange(pending);
        pending.Clear();
        foreach (TMP_Text text in buffer)
        {
            if (text != null && CozyTheme.UsesOriginalFont(text))
            {
                ApplyFont(text);
            }
        }
    }
}

// วัตถุกลางของระบบ cozy UI (สร้างครั้งเดียว ข้ามฉากได้)
public static class CozyUIHost
{
    private static GameObject host;

    public static GameObject Get()
    {
        if (host == null)
        {
            host = new GameObject("CozyUI");
            Object.DontDestroyOnLoad(host);
        }
        return host;
    }
}
