namespace RoadReport.Api.Constants;

// รหัสผลลัพธ์ที่ SP ฝั่ง action ส่งกลับมาทาง @PO_RESULT_CODE
//
// มีไว้เพื่อให้ API เลือก HTTP status ได้ถูกต้องโดยไม่ต้องเดาจากข้อความไทย
// (ถ้าเดาจากข้อความ วันที่มีคนแก้คำว่า "มีช่างรับไปแล้ว" ระบบจะเปลี่ยนจาก 409 เป็น 400 เงียบ ๆ)
public static class ActionResultCodes
{
    public const string Ok = "OK";

    // ไม่พบงาน หรือมีแต่ไม่ใช่ของคนที่ขอ — ตอบ 404 เหมือนกันทั้งสองกรณี
    // จะได้ไม่บอกว่า id ไหนมีอยู่จริงในระบบ
    public const string NotFound = "NOT_FOUND";

    // สถานะปัจจุบันของงานไม่อนุญาตให้ทำ เช่น มีคนรับไปแล้ว หรือยังไม่ได้กดเริ่มงาน
    // ไม่ใช่ข้อมูลที่ส่งมาผิด จึงเป็น 409 ไม่ใช่ 400
    public const string Conflict = "CONFLICT";
}
