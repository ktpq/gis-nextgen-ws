namespace NextGenCinema.Services.interfaces;

using NextGenCinema.DTOs.Responses;
using NextGenCinema.DTOs.Requests;


public interface IBookingService {

    Task<List<BookingQueryResponseDto>> BookingQueryAsync(BookingQueryRequestDto request);

}