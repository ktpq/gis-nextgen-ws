using Newtonsoft.Json;

namespace NextGenCinema.Api.DTOs;

// DTO ฝั่งขาเข้า: พารามิเตอร์ที่ client ส่งมา (SP กำหนดให้ keyword ต้องยาว 3 ตัวอักษรขึ้นไป)
public class BookingParameter
{
    [JsonProperty("keyword")]
    public string keyword { set; get; } = string.Empty;

}