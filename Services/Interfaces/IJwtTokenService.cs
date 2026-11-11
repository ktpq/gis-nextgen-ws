using RoadReport.Api.Models;

namespace RoadReport.Api.Services;

public interface IJwtTokenService
{
    (string Token, DateTime ExpiresAt) GenerateToken(UserModel user);
}
