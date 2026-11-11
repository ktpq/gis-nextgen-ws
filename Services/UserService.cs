using RoadReport.Api.Constants;
using RoadReport.Api.DTOs;
using RoadReport.Api.Models;
using RoadReport.Api.Repositories;

namespace RoadReport.Api.Services;

// Service = ที่วาง business logic ของการจัดการบัญชีพนักงาน
public class UserService : IUserService
{
    private readonly IUserRepository _repo;

    public UserService(IUserRepository userRepo)
    {
        _repo = userRepo;
    }

    public async Task<UserListResponse> ListAsync(ListUserParameter param)
    {
        var rows = await _repo.ListAsync(param);

        return new UserListResponse
        {
            TotalCount = rows.Count,
            Items = [.. rows.Select(MapToListItem)]
        };
    }

    public async Task<(string ResultCode, string? Message, UserListItemResponse? User)> CreateAsync(CreateUserParameter param)
    {
        // BCrypt สร้าง salt สุ่มให้เองและฝังไว้ในผลลัพธ์ แบบเดียวกับตอนประชาชนสมัครเอง
        var passwordHash = BCrypt.Net.BCrypt.HashPassword(param.Password);

        var (code, message, created) = await _repo.CreateAsync(param, passwordHash);

        if (code != ActionResultCodes.Ok || created is null)
        {
            return (code, message, null);
        }

        return (code, message, new UserListItemResponse
        {
            Id = created.UserId,
            Name = created.Name,
            Email = created.Email,
            Phone = created.Phone,
            Role = created.Role,

            // ผู้ใช้ที่เพิ่งสร้างเปิดใช้งานอยู่เสมอ และยังไม่มีงานในมือ
            IsActive = true,
            ActiveJobs = 0,

            CreatedAt = DateTime.SpecifyKind(created.CreatedAt, DateTimeKind.Utc)
        });
    }

    public async Task<(string ResultCode, string? Message, UserListItemResponse? User)> UpdateAsync(int targetId, int actorId, UpdateUserParameter param)
    {
        var (code, message) = await _repo.UpdateAsync(targetId, actorId, param);
        return await WithFreshRowAsync(code, message, targetId);
    }

    public async Task<(string ResultCode, string? Message, UserListItemResponse? User)> SetActiveAsync(int targetId, int actorId, bool isActive)
    {
        var (code, message) = await _repo.SetActiveAsync(targetId, actorId, isActive);
        return await WithFreshRowAsync(code, message, targetId);
    }

    // ทุก action ที่สำเร็จคืนแถวล่าสุดกลับไป หน้าจอจะได้อัปเดตตารางทันทีโดยไม่ต้องยิงซ้ำ
    private async Task<(string ResultCode, string? Message, UserListItemResponse? User)> WithFreshRowAsync(
        string code, string? message, int targetId)
    {
        if (code != ActionResultCodes.Ok)
        {
            return (code, message, null);
        }

        var row = await _repo.GetByIdAsync(targetId);
        return (code, message, row is null ? null : MapToListItem(row));
    }

    private static UserListItemResponse MapToListItem(UserListModel row)
    {
        return new UserListItemResponse
        {
            Id = row.Id,
            Name = row.Name,
            Email = row.Email,
            Phone = row.Phone,
            Role = row.Role,
            IsActive = row.IsActive,
            ActiveJobs = row.ActiveJobs,

            // DB เก็บเป็น UTC แต่ค่าที่อ่านกลับมามี Kind = Unspecified
            // ถ้าไม่ SpecifyKind JSON จะไม่มี Z แล้ว JavaScript จะตีความเป็นเวลาท้องถิ่น
            CreatedAt = DateTime.SpecifyKind(row.CreatedAt, DateTimeKind.Utc)
        };
    }
}
