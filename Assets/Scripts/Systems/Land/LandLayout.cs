using System.Collections.Generic;
using UnityEngine;

// [26 ธ.ค. ผู้ใช้] สุ่มตำแหน่งของในที่ดินตอนเริ่มเกมใหม่ ให้เกาะกลุ่มแบบธรรมชาติ (ไม่ผูกกับฉาก รับข้อมูลเข้าแล้วคืนรายการช่อง)
// - ของที่ใช้เครื่องมือเดียวกันใช้แผนที่ความหนาแน่นเดียวกัน: ต้นไม้ ตอ ท่อนไม้ กิ่งไม้ = ดงเดียวกัน / หิน = ลานหิน / หญ้ารก = กอหญ้า
// - รกถึงรอบบ้าน (ผู้ใช้ขอ 26 ธ.ค.) / ชิ้นใหญ่ไม่ติดกันเอง ของเล็กอยู่ใต้ต้นไม้ได้
public static class LandLayout
{
    public struct Piece
    {
        public int id;       // ลำดับของผู้เรียก ส่งกลับไปใน Spot
        public int group;    // กลุ่มความหนาแน่น
        public bool isLarge; // ต้นไม้ หินใหญ่ ท่อนไม้ (ชิ้นใหญ่ไม่ติดกันเอง)
        public bool isWide;  // ภาพกว้าง 2 ช่อง (หินใหญ่ ท่อนไม้) ไม่มีของชิดซ้ายขวา
    }

    public struct Spot
    {
        public int id;
        public Vector2Int cell;
    }

    private const int Candidates = 14;       // สุ่มกี่ช่องแล้วเลือกช่องที่เหมาะสุด (มาก = เกาะกลุ่มแน่นขึ้น)
    private const float ClumpSize = 9f;      // ขนาดกลุ่มโดยประมาณ (ช่อง)
    private const float OpenRadius = 7f;     // รอบบ้านในระยะนี้โปร่งที่สุด
    private const float WildRadius = 22f;    // ไกลเกินนี้รกเต็มที่

    // free = ช่องที่วางได้ / home = กลางบ้าน / seed เดียวกัน = ผังเดียวกัน
    public static List<Spot> Build(List<Piece> pieces, List<Vector2Int> free, Vector2 home, int seed)
    {
        System.Random random = new System.Random(seed);
        List<Spot> result = new List<Spot>(pieces.Count);
        HashSet<Vector2Int> freeSet = new HashSet<Vector2Int>(free);
        Dictionary<Vector2Int, Piece> used = new Dictionary<Vector2Int, Piece>();

        // ชิ้นใหญ่ก่อน ไม่งั้นหาที่ว่างไม่ได้
        for (int pass = 0; pass < 2; pass++)
        {
            foreach (Piece piece in pieces)
            {
                if (piece.isLarge != (pass == 0)) continue;

                bool found = false;
                float bestScore = float.MinValue;
                Vector2Int best = default;
                int valid = 0;
                for (int attempt = 0; attempt < 300 && valid < Candidates; attempt++)
                {
                    if (free.Count == 0) break;
                    Vector2Int cell = free[random.Next(free.Count)];
                    if (!Fits(cell, piece, freeSet, used)) continue;

                    valid++;
                    float distance = Mathf.InverseLerp(OpenRadius, WildRadius, Vector2.Distance(cell, home));
                    float score = Density(cell, piece.group, seed) + distance * 0.06f + (float)random.NextDouble() * 0.3f;
                    if (score <= bestScore) continue;
                    bestScore = score;
                    best = cell;
                    found = true;
                }
                if (!found) continue; // ที่ไม่พอ = ข้ามชิ้นนี้

                used[best] = piece;
                result.Add(new Spot { id = piece.id, cell = best });
            }
        }
        return result;
    }

    private static bool Fits(Vector2Int cell, Piece piece, HashSet<Vector2Int> free, Dictionary<Vector2Int, Piece> used)
    {
        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                Vector2Int near = new Vector2Int(cell.x + x, cell.y + y);
                bool taken = used.TryGetValue(near, out Piece other);
                if (x == 0 && y == 0)
                {
                    if (taken) return false;
                    continue;
                }
                if (taken && piece.isLarge && other.isLarge) return false;
                if (taken && y == 0 && (piece.isWide || other.isWide)) return false;
                if (piece.isLarge && !free.Contains(near)) return false; // ชิ้นใหญ่ไม่ชิดน้ำ ถนน หรือขอบ
            }
        }
        return true;
    }

    // ความหนาแน่น 0–1 แบบลื่นๆ (คลื่นใหญ่ผสมคลื่นเล็ก)
    private static float Density(Vector2Int cell, int group, int seed)
    {
        int salt = unchecked(seed * 31 + group * 7919);
        return Noise(cell.x / ClumpSize, cell.y / ClumpSize, salt) * 0.75f + Noise(cell.x / (ClumpSize * 0.4f), cell.y / (ClumpSize * 0.4f), salt + 1) * 0.25f;
    }

    private static float Noise(float x, float y, int salt)
    {
        int x0 = (int)System.Math.Floor(x), y0 = (int)System.Math.Floor(y);
        float fx = Smooth(x - x0), fy = Smooth(y - y0);
        float bottom = Mathf.Lerp(Hash(x0, y0, salt), Hash(x0 + 1, y0, salt), fx);
        float top = Mathf.Lerp(Hash(x0, y0 + 1, salt), Hash(x0 + 1, y0 + 1, salt), fx);
        return Mathf.Lerp(bottom, top, fy);
    }

    private static float Smooth(float t)
    {
        return t * t * (3f - 2f * t);
    }

    private static float Hash(int x, int y, int salt)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + salt * 1274126177);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / (float)0xFFFFFF;
        }
    }
}
