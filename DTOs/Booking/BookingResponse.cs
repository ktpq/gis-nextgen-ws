using Newtonsoft.Json;

namespace NextGenCinema.Api.DTOs;

// DTO ฝั่งขาออก: ข้อมูลที่ API ส่งให้ client เลือกเฉพาะฟิลด์ที่จำเป็นจาก BookingModel
public class BookingResponse
{
    [JsonProperty("movieName")]
    public string MovieName { set; get; } = string.Empty;

    [JsonProperty("genere")]
    public string Genre { set; get; } = string.Empty;
}