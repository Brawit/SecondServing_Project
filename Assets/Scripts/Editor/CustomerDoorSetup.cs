using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// [20 ธ.ค. ค่ำ] เมนูตั้งค่าเสียงประตูทั้งหมดในฉาก (กดซ้ำได้ ไม่สร้างของซ้ำ)
// 1) ลูกค้า: ใส่ DoorPassage ที่ภาพประตูหน้าร้าน (DoorSouth_1) + เสียงเปิดประตู แล้วใส่ให้ CustomerManager (ช่อง Front Door)
// 2) [21 ธ.ค.] ผู้เล่น: ใส่เสียงเปิดประตูให้ Door ทุกบาน และเสียงประตูล็อกให้บานที่ห้ามใช้ระหว่างเปิดร้าน
// เสียงเป็นไฟล์ที่ผู้ใช้หามาเอง (21 ธ.ค.)
public static class CustomerDoorSetup
{
    private const string DoorObjectName = "DoorSouth_1";
    private const string OpenSoundPath = "Assets/Audio/SFX/WoodDoorOpen.wav";
    private const string LockedSoundPath = "Assets/Audio/SFX/LockedDoorHandleJiggle.ogg";
    private const string Title = "Setup Door Sounds";

    [MenuItem("Tools/Second Serving/Setup Door Sounds")]
    public static void Setup()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog(Title, "Stop Play mode first.", "OK");
            return;
        }

        string report = "";

        AudioClip openClip = AssetDatabase.LoadAssetAtPath<AudioClip>(OpenSoundPath);
        AudioClip lockedClip = AssetDatabase.LoadAssetAtPath<AudioClip>(LockedSoundPath);
        if (openClip == null) report += $"WARNING: Sound not found at {OpenSoundPath}. Doors will be silent.\n";
        if (lockedClip == null) report += $"WARNING: Sound not found at {LockedSoundPath}. Locked doors will be silent.\n";

        report += SetupCustomerDoor(openClip);
        report += SetupPlayerDoors(openClip, lockedClip);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("DoorSoundSetup:\n" + report);
        EditorUtility.DisplayDialog(Title, report + "\nSave the scene (Ctrl+S).", "OK");
    }

    // ---------- ลูกค้า ----------

    private static string SetupCustomerDoor(AudioClip openClip)
    {
        string report = "[Customer door]\n";

        GameObject doorObject = FindInScene(DoorObjectName);
        if (doorObject == null)
        {
            return report + $"WARNING: Could not find '{DoorObjectName}' in the open scene.\n";
        }

        CustomerManager manager = Object.FindFirstObjectByType<CustomerManager>(FindObjectsInactive.Include);
        if (manager == null)
        {
            return report + "WARNING: Could not find CustomerManager in the open scene.\n";
        }

        DoorPassage passage = doorObject.GetComponent<DoorPassage>();
        if (passage == null)
        {
            passage = Undo.AddComponent<DoorPassage>(doorObject);
            report += $"Added DoorPassage to {DoorObjectName}.\n";
        }
        else
        {
            report += $"{DoorObjectName} already has DoorPassage (kept).\n";
        }

        if (openClip != null && passage.OpenSound != openClip)
        {
            Undo.RecordObject(passage, "Set Door Sound");
            passage.OpenSound = openClip;
            EditorUtility.SetDirty(passage);
            report += "Set open sound to WoodDoorOpen.\n";
        }
        else if (openClip != null)
        {
            report += "Open sound already set (kept).\n";
        }

        SerializedObject so = new SerializedObject(manager);
        SerializedProperty doorProp = so.FindProperty("frontDoor");
        if (doorProp == null)
        {
            report += "WARNING: CustomerManager has no 'frontDoor' field. Did the scripts compile?\n";
        }
        else if (doorProp.objectReferenceValue != passage)
        {
            doorProp.objectReferenceValue = passage;
            so.ApplyModifiedProperties();
            report += "Set CustomerManager > Front Door.\n";
        }
        else
        {
            report += "CustomerManager > Front Door already set (kept).\n";
        }

        return report;
    }

    // ---------- ผู้เล่น ----------

    private static string SetupPlayerDoors(AudioClip openClip, AudioClip lockedClip)
    {
        string report = "[Player doors]\n";
        int openSet = 0;
        int lockedSet = 0;
        int total = 0;

        foreach (Door door in Object.FindObjectsByType<Door>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!door.gameObject.scene.IsValid())
            {
                continue;
            }

            total++;
            bool changed = false;
            Undo.RecordObject(door, "Set Door Sounds");

            if (openClip != null && door.OpenSound != openClip)
            {
                door.OpenSound = openClip;
                openSet++;
                changed = true;
            }

            // เสียงล็อกใส่เฉพาะบานที่ห้ามใช้ระหว่างเปิดร้าน (บานอื่นไม่มีวันล็อก)
            if (lockedClip != null && door.BlockedWhileServing && door.LockedSound != lockedClip)
            {
                door.LockedSound = lockedClip;
                lockedSet++;
                changed = true;
            }

            if (changed)
            {
                EditorUtility.SetDirty(door);
                report += $"- {door.name}: sounds set{(door.BlockedWhileServing ? " (open + locked)" : " (open)")}.\n";
            }
        }

        report += $"Found {total} door(s). Open sound set on {openSet}, locked sound set on {lockedSet} (others kept).\n";
        return report;
    }

    private static GameObject FindInScene(string objectName)
    {
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.name == objectName && t.gameObject.scene.IsValid())
            {
                return t.gameObject;
            }
        }

        return null;
    }
}
