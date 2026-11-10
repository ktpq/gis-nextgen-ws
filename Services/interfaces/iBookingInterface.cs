using NextGenCinema.Api.DTOs.Request;
using NextGenCinema.Api.DTOs.Response;

namespace NextGenCinema.Service.interfaces;

public interface IBookingService
{
    Task<List<BookingQueryResponse>> BookingQueryAsync(BookingQueryRequest request);
}