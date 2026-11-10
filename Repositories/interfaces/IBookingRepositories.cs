using NextGenCinema.DTOs.Request;
using  NextGenCinema.Repositories.Models;

namespace  NextGenCinema.Repositories.Interfaces;

public interface IBookingRepositories
{
    Task<IEnumerable<BookingQueryModel>> BookingQueryAsync(BookingQueryRequestDto request);
}
