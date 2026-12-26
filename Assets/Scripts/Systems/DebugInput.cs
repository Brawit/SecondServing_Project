using UnityEngine;

// [เฟส 2 ข้อ 9] ปุ่ม Debug ทั้งเกม (T, P, N, F7, F8, F9) ใช้ได้เฉพาะใน Unity Editor
// เกมที่ Build ออกไปให้คนอื่นเล่น = ปุ่มพวกนี้ไม่ทำงาน (เมนูคลิกขวา Debug ใน Inspector มีเฉพาะใน Editor อยู่แล้ว)
// ระบบใหม่ที่มีปุ่ม Debug ต้องเช็กค่านี้ก่อนเสมอ
public static class DebugInput
{
    public static bool Enabled => Application.isEditor;
}
