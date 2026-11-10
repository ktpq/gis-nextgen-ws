namespace NextGenCinema.Services;

using NextGenCinema.Services.interfaces;
using NextGenCinema.DTOs.Responses;
using NextGenCinema.DTOs.Requests;



public class BookingService: IBookingService {
    private readonly IBookingRepositories _bookingRepository;
    public BookingService(IBookingRepositories bookingRepositories){
        _bookingRepository = bookingRepositories;
    }
    public async Task<BookingQueryResponseDto> BookingQueryAsync(BookingQueryRequestDto request){

        Console.WriteLine("Request" + request.Keyword);
        var result = await _bookingRepository.BookingQueryAsync(request);
        var data = new BookingQueryResponseDto {
            
        }
        // return new BookingQueryResponseDto{ MoiveName = "", Genre = ""};
    }
}