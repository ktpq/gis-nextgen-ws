
using NextGenCinema.Api.DTOs;
using NextGenCinema.Api.Repositories;

namespace NextGenCinema.Api.Services;

// Service = ที่วาง business logic (เช่น ตรวจเงื่อนไข, รวมข้อมูลหลายแหล่ง)
// ตอนนี้ยังไม่มี logic เลยแค่ส่งต่อให้ Repository
public class BookingService : IBookingService
{
    private readonly IBookingRepository _repo;

    // รับ interface ผ่าน constructor (Dependency Injection) ตัวจริงถูกลงทะเบียนไว้ใน Program.cs
    // ข้อดี: เขียน unit test โดยส่ง mock เข้ามาแทนได้
    public BookingService(IBookingRepository bookingRepo)
    {
        _repo = bookingRepo;
    }

    public async Task<List<BookingResponse>> QueryBookingAsync(BookingParameter param)
    {
        return await _repo.QueryBookingAsync(param);
    }
}