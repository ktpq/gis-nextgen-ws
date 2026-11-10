namespace NextGenCinema.Services.interfaces;

using NextGenCinema.DTOs.Responses;
using NextGenCinema.DTOs.Requests;


public interface IBookingService {

    Task<BookingQueryResponseDto> BookingQueryAsync(BookingQueryRequestDto request);

}