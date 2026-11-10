namespace NextGenCinema.Api.Models;

public class BookingModel
{
    public int BookingId { set; get; }
    public string BookingStatus { set; get; } = string.Empty;
    public string BookingAt { set; get; } = string.Empty;
    public string CustomerName { set; get; } = string.Empty;
    public string TitleName { set; get; } = string.Empty;
    public string Genre { set; get; } = string.Empty;
}