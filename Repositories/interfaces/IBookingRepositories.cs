namespace NextGenCinema.Repositories.interfaces;

using NextGenCinema.DTOs.Responses;
using NextGenCinema.DTOs.Requests;
using NextGenCinema.Repositories.Models;


public interface IBookingRepositories {

    // Task<BookingQueryResponseDto> BookingQueryAsync(BookingQueryRequestDto request);
    Task<IEnumerable<BookingQueryModel>> BookingQueryAsync(BookingQueryRequestDto request);

}