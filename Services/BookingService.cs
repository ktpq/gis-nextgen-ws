
using NextGenCinema.Api.DTOs;
using NextGenCinema.Api.Repositories;

namespace NextGenCinema.Api.Services;

public class BookingService : IBookingService
{
    private readonly IBookingRepository _repo;
    public BookingService(IBookingRepository bookingRepo)
    {
        _repo = bookingRepo;
    }

    public async Task<List<BookingResponse>> QueryBookingAsync(BookingParameter param)
    {
        return await _repo.QueryBookingAsync(param);
    }
}