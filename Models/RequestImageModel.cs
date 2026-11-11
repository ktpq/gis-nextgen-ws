namespace RoadReport.Api.Models;

// result set ที่ 2 ของ REQUESTS_DETAIL_Q
public class RequestImageModel
{
    public int ImageId { set; get; }
    public string ObjectKey { set; get; } = string.Empty;
    public string Stage { set; get; } = string.Empty;
    public DateTime UploadedAt { set; get; }
}
