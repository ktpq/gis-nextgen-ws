using NextGenCinema.Api.DTOs;

namespace NextGenCinema.Api.Repositories;

public interface IBookingRepository
{
    Task<List<BookingResponse>> QueryBookingAsync(BookingParameter param);
}