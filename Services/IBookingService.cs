using NextGenCinema.Api.DTOs;

namespace NextGenCinema.Api.Services;

public interface IBookingService
{
    Task<List<BookingResponse>> QueryBookingAsync(BookingParameter param);
}