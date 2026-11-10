using NextGenCinema.DTOs.Request;
using NextGenCinema.DTOs.Responses;

namespace NextGenCinema.Service.interfaces;

public interface IBookingService
{
    Task<List<BookingQueryResponseDto>> BookingQueryAsync(BookingQueryRequestDto request);
}
