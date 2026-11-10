using NextGenCinema.Api.DTOs.Request;
using NextGenCinema.Api.DTOs.Response;
using NextGenCinema.Repositories.Models;

namespace NextGenCinema.Repositories.interfaces;

public interface IBookingRepositories
{
    Task<IEnumerable<BookingQueryModel>> BookingQueryAsync(BookingQueryRequest request);
}