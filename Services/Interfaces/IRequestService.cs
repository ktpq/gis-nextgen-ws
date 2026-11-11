using RoadReport.Api.DTOs;

namespace RoadReport.Api.Services;

public interface IRequestService
{
    // userId มาจาก JWT claim ที่ Controller อ่านมาให้ ไม่ได้มาจาก param
    Task<CreateRequestResponse?> CreateAsync(int userId, CreateRequestParameter param, CancellationToken cancellationToken = default);
}
