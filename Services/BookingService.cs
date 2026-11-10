using NextGenCinema.DTOs.Request;
using NextGenCinema.DTOs.Responses;
using NextGenCinema.Repositories.Interfaces;
using NextGenCinema.Service.interfaces;

namespace NextGenCinema.Service;

public class BookingService : IBookingService
{
    private readonly IBookingRepositories _bookingRepository;
    public BookingService(IBookingRepositories bookingRepositories)
    {
        _bookingRepository = bookingRepositories;
    }

    public async Task<List<BookingQueryResponseDto>> BookingQueryAsync(BookingQueryRequestDto request)
    {
        var result = await _bookingRepository.BookingQueryAsync(request);
        var response = result.Select(row => new BookingQueryResponseDto() { 
            MovieName = row.TITLE_NAME, 
            Genre = row.GENRE
        });
        return response.ToList();
    }
}
