using NextGenCinema.Api.DTOs.Request;
using NextGenCinema.Api.DTOs.Response;
using NextGenCinema.Repositories.interfaces;
using NextGenCinema.Service.interfaces;


// namespace NextGenCinema.Service;

public class BookingService : IBookingService
{
    private readonly IBookingRepositories _bookingRepositories;
    public BookingService(IBookingRepositories bookingRepositories)
    {
        _bookingRepositories = bookingRepositories;
    }

    public async Task<List<BookingQueryResponse>> BookingQueryAsync(BookingQueryRequest request)
    {
        Console.WriteLine("request" + request.Keyword);
        var result = await _bookingRepositories.BookingQueryAsync(request);
        var response = result.Select(f => new BookingQueryResponse() { MovieName = f.MovieName, Genre = f.Genre});
        return response.ToList();
        // var data = new BookingRepositories
        // {
            
        // }

        // return result.FirstOrDefault() ?? new BookingQueryResponse{ MovieName = "", Genre = ""};
        // return new BookingQueryResponse{ MovieName = "", Genre = ""};
    }
}