namespace NextGenCinema.Api.Models;

// Model = หน้าตาข้อมูลที่ได้จาก SP BOOKING_Q (ชื่อ property ต้องตรงกับชื่อคอลัมน์ที่ SELECT)
// ใช้ภายในเท่านั้น ไม่ส่งออก API ตรง ๆ ให้ใช้ BookingResponse แทน
public class BookingModel
{
    public int BookingId { set; get; }
    public string BookingStatus { set; get; } = string.Empty;
    public string BookingAt { set; get; } = string.Empty;
    public string CustomerName { set; get; } = string.Empty;
    public string TitleName { set; get; } = string.Empty;
    public string Genre { set; get; } = string.Empty;
}