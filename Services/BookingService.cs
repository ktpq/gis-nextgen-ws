namespace NextGenCinema.Services;

using NextGenCinema.Services.interfaces;
using NextGenCinema.DTOs.Responses;
using NextGenCinema.DTOs.Requests;

using NextGenCinema.Repositories;
using NextGenCinema.Repositories.interfaces;




public class BookingService: IBookingService {
    private readonly IBookingRepositories _bookingRepository;
    public BookingService(IBookingRepositories bookingRepositories){
        _bookingRepository = bookingRepositories;
    }
    public async Task<List<BookingQueryResponseDto>> BookingQueryAsync(BookingQueryRequestDto request){

        Console.WriteLine("Request" + request.Keyword);
        var result = await _bookingRepository.BookingQueryAsync(request);
        var response = result.Select(f => new BookingQueryResponseDto() { TitleName = f.TitleName, Genre = f.Genre, CustomerName = f.CustomerName });
        return response.ToList();
    }
}