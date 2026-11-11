using RoadReport.Api.DTOs;

namespace RoadReport.Api.Services;

public interface IUserService
{
    Task<UserListResponse> ListAsync(ListUserParameter param);

    Task<(string ResultCode, string? Message, UserListItemResponse? User)> CreateAsync(CreateUserParameter param);

    // actorId มาจาก JWT claim ที่ Controller อ่านมาให้
    Task<(string ResultCode, string? Message, UserListItemResponse? User)> UpdateAsync(int targetId, int actorId, UpdateUserParameter param);

    Task<(string ResultCode, string? Message, UserListItemResponse? User)> SetActiveAsync(int targetId, int actorId, bool isActive);
}
