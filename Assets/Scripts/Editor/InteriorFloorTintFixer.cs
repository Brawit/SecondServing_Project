using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

// [งาน 1 สีพื้น 20 ธ.ค. ผู้ใช้เลือกทาง ข.] ล้างสีย้อมที่ซ่อนอยู่ในช่องพื้นภายในบ้าน
// เมนู: Tools > Second Serving > Clear Interior Floor Tint
// - สาเหตุเดิม: ช่องพื้นในร้าน ครัว และห้องนอนทุกช่องในฉากมีสีส้มย้อมทับ (Tilemap สีรายช่อง R 0.90 G 0.65 B 0)
//   ส่วนไฟล์ภาพพื้นเป็นสีครีมซีด → ช่องที่ทาใหม่ตอนขยายร้านจึงออกมาสีครีม ไม่เข้ากับพื้นเดิม
// - แก้: ใส่สีส้มลงในไฟล์ภาพพื้น 3 ไฟล์แล้ว (IntShopFloor / IntKitchenFloor / IntRoomFloor) + เมนูนี้ล้างสีย้อมรายช่องให้เป็นสีขาว
//   หลังกดแล้ว ภาพที่เห็นในเกม = ไฟล์ภาพ / ช่องใหม่ที่ทาตอนเล่นจะสีเดียวกับช่องเดิม
// - ล้างเฉพาะช่องที่เป็น tile พื้นภายใน 3 ชนิดนี้ใน Tilemap Ground (ไม่แตะพื้นนอกบ้าน ผนัง หรือ Tilemap อื่น)
// - ต้องกดหลังจาก Unity นำเข้าภาพพื้นใหม่แล้ว (ไม่งั้นพื้นจะกลายเป็นสีครีมชั่วคราวจนกว่าภาพใหม่จะเข้า)
// - Ctrl+Z ย้อนได้ / ไม่บันทึกฉากให้เอง / กดซ้ำได้ (ครั้งที่สอง = ไม่มีช่องให้ล้าง)
public static class InteriorFloorTintFixer
{
    private const string MenuPath = "Tools/Second Serving/Clear Interior Floor Tint";
    private const string DialogTitle = "Clear Interior Floor Tint";
    private const string UndoName = "Clear Interior Floor Tint";

    // tile พื้นภายในบ้าน (ชื่อไฟล์ใน Assets/Tiles/World)
    private static readonly string[] FloorTileNames = { "IntShopFloor", "IntKitchenFloor", "IntRoomFloor" };

    [MenuItem(MenuPath)]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog(DialogTitle, "Stop Play mode first. Nothing was changed.", "OK");
            return;
        }

        Grid grid = Object.FindFirstObjectByType<Grid>();
        Tilemap ground = WorldBlockoutBuilder.FindTilemap(grid, WorldBlockoutBuilder.GroundName);
        if (ground == null)
        {
            EditorUtility.DisplayDialog(DialogTitle, $"Tilemap '{WorldBlockoutBuilder.GroundName}' was not found. Nothing was changed.", "OK");
            return;
        }

        HashSet<TileBase> floorTiles = new HashSet<TileBase>();
        List<string> missing = new List<string>();
        foreach (string tileName in FloorTileNames)
        {
            TileBase tile = AssetDatabase.LoadAssetAtPath<TileBase>($"{WorldBlockoutBuilder.TileFolder}/World_{tileName}.asset");
            if (tile != null) floorTiles.Add(tile);
            else missing.Add(tileName);
        }
        if (floorTiles.Count == 0)
        {
            EditorUtility.DisplayDialog(DialogTitle, "No interior floor tiles were found in Assets/Tiles/World. Nothing was changed.", "OK");
            return;
        }

        // หาช่องที่ต้องล้างก่อน (ยังไม่แตะฉาก)
        List<Vector3Int> tinted = new List<Vector3Int>();
        foreach (Vector3Int cell in ground.cellBounds.allPositionsWithin)
        {
            TileBase tile = ground.GetTile(cell);
            if (tile == null || !floorTiles.Contains(tile)) continue;
            if (ground.GetColor(cell) != Color.white) tinted.Add(cell);
        }

        if (tinted.Count == 0)
        {
            EditorUtility.DisplayDialog(DialogTitle, "No tinted interior floor cells were found. Nothing was changed.", "OK");
            return;
        }

        Color sample = ground.GetColor(tinted[0]);
        if (!EditorUtility.DisplayDialog(DialogTitle,
                $"Clear the hidden tint on {tinted.Count} interior floor cell(s)?\n\n" +
                $"Example tint: R {sample.r:0.00}  G {sample.g:0.00}  B {sample.b:0.00}\n\n" +
                "The floor images already contain this color now, so the floor should look the same after this.\n" +
                "Ctrl+Z can undo it. The scene is not saved for you.", "Clear", "Cancel"))
        {
            return;
        }

        Undo.RegisterCompleteObjectUndo(ground, UndoName);
        foreach (Vector3Int cell in tinted)
        {
            TileFlags flags = ground.GetTileFlags(cell);
            bool locked = (flags & TileFlags.LockColor) != 0;
            if (locked) ground.SetTileFlags(cell, flags & ~TileFlags.LockColor);
            ground.SetColor(cell, Color.white);
            if (locked) ground.SetTileFlags(cell, flags);
        }
        EditorUtility.SetDirty(ground);
        EditorSceneManager.MarkSceneDirty(ground.gameObject.scene);

        string message = $"Cleared the tint on {tinted.Count} interior floor cell(s).";
        if (missing.Count > 0) message += $"\nTile not found (skipped): {string.Join(", ", missing)}.";
        message += "\nSave the scene (Ctrl+S) to keep it.";
        Debug.Log($"InteriorFloorTintFixer: {message.Replace('\n', ' ')}");
        EditorUtility.DisplayDialog(DialogTitle, message, "OK");
    }
}
