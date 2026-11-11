using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;
using RoadReport.Api.DTOs;
using RoadReport.Api.Models;

namespace RoadReport.Api.Repositories;

// Repository = ชั้นเดียวที่คุยกับฐานข้อมูล (ไม่ใส่ business logic ที่นี่)
public class UserRepository : IUserRepository
{
    private readonly string _conStr;

    public UserRepository(IConfiguration config)
    {
        _conStr = config.GetConnectionString("DefaultDb") ?? string.Empty;
    }

    public async Task<List<UserListModel>> ListAsync(ListUserParameter param)
    {
        using (SqlConnection conn = new(_conStr))
        {
            var spParam = new DynamicParameters();
            spParam.Add("PI_ROLE", param.Role, DbType.String, ParameterDirection.Input, size: 20);
            spParam.Add("PI_INCLUDE_INACTIVE", param.IncludeInactive, DbType.Boolean, ParameterDirection.Input);

            spParam.Add("PO_STATUS", dbType: DbType.Int32, direction: ParameterDirection.Output);
            spParam.Add("PO_STATUS_MSG", dbType: DbType.String, direction: ParameterDirection.Output, size: 4000);
            spParam.Add("PO_ERROR_DETAIL", dbType: DbType.String, direction: ParameterDirection.Output, size: 4000);

            var result = await conn.QueryAsync<UserListModel>("USERS_Q", spParam, commandType: CommandType.StoredProcedure);

            var status = spParam.Get<int>("PO_STATUS");
            if (status != 1)
            {
                throw new InvalidOperationException(spParam.Get<string>("PO_STATUS_MSG"));
            }

            return [.. result];
        }
    }

    public async Task<(string ResultCode, string? Message)> UpdateAsync(int targetId, int actorId, UpdateUserParameter param)
    {
        var spParam = BuildActorParams(targetId, actorId);
        spParam.Add("PI_NAME", param.Name, DbType.String, ParameterDirection.Input, size: 100);
        spParam.Add("PI_EMAIL", param.Email, DbType.String, ParameterDirection.Input, size: 100);
        spParam.Add("PI_PHONE", param.Phone, DbType.String, ParameterDirection.Input, size: 20);
        spParam.Add("PI_ROLE", param.Role, DbType.String, ParameterDirection.Input, size: 20);

        using (SqlConnection conn = new(_conStr))
        {
            await conn.ExecuteAsync("USERS_U", spParam, commandType: CommandType.StoredProcedure);
            return ReadActionResult(spParam);
        }
    }

    public async Task<(string ResultCode, string? Message)> SetActiveAsync(int targetId, int actorId, bool isActive)
    {
        var spParam = BuildActorParams(targetId, actorId);
        spParam.Add("PI_IS_ACTIVE", isActive, DbType.Boolean, ParameterDirection.Input);

        using (SqlConnection conn = new(_conStr))
        {
            await conn.ExecuteAsync("USERS_ACTIVE_U", spParam, commandType: CommandType.StoredProcedure);
            return ReadActionResult(spParam);
        }
    }

    // ดึงแถวเดียวโดยใช้ USERS_Q เดิมแล้วกรองเอา
    // จำนวนพนักงานอยู่ในหลักสิบ จึงไม่คุ้มที่จะเขียน SP ตัวใหม่แค่เพื่อดึงคนเดียว
    public async Task<UserListModel?> GetByIdAsync(int userId)
    {
        var all = await ListAsync(new ListUserParameter { IncludeInactive = true });
        return all.FirstOrDefault(u => u.Id == userId);
    }

    private static DynamicParameters BuildActorParams(int targetId, int actorId)
    {
        var spParam = new DynamicParameters();
        spParam.Add("PI_TARGET_ID", targetId, DbType.Int32, ParameterDirection.Input);
        spParam.Add("PI_ACTOR_ID", actorId, DbType.Int32, ParameterDirection.Input);

        spParam.Add("PO_RESULT_CODE", dbType: DbType.String, direction: ParameterDirection.Output, size: 20);
        spParam.Add("PO_STATUS", dbType: DbType.Int32, direction: ParameterDirection.Output);
        spParam.Add("PO_STATUS_MSG", dbType: DbType.String, direction: ParameterDirection.Output, size: 4000);
        spParam.Add("PO_ERROR_DETAIL", dbType: DbType.String, direction: ParameterDirection.Output, size: 4000);

        return spParam;
    }

    private static (string ResultCode, string? Message) ReadActionResult(DynamicParameters spParam)
    {
        // ไม่ throw เมื่อ PO_STATUS = 0 เพราะเคสล้มเหลวของ action เป็นเรื่องปกติ
        // ที่ต้องตอบ HTTP ต่างกัน (404 / 409) ไม่ใช่ error ที่ควรโยน exception
        return (spParam.Get<string>("PO_RESULT_CODE") ?? string.Empty,
                spParam.Get<string>("PO_STATUS_MSG"));
    }

    public async Task<(string ResultCode, string? Message, CreatedUserModel? Created)> CreateAsync(CreateUserParameter param, string passwordHash)
    {
        using (SqlConnection conn = new(_conStr))
        {
            var spParam = new DynamicParameters();
            spParam.Add("PI_NAME", param.Name, DbType.String, ParameterDirection.Input, size: 100);
            spParam.Add("PI_EMAIL", param.Email, DbType.String, ParameterDirection.Input, size: 100);
            spParam.Add("PI_PASSWORD_HASH", passwordHash, DbType.String, ParameterDirection.Input, size: 255);
            spParam.Add("PI_PHONE", param.Phone, DbType.String, ParameterDirection.Input, size: 20);
            spParam.Add("PI_ROLE", param.Role, DbType.String, ParameterDirection.Input, size: 20);

            spParam.Add("PO_USER_ID", dbType: DbType.Int32, direction: ParameterDirection.Output);

            // SP ตัวนี้ประกาศ PO_RESULT_CODE ไว้แบบมีค่า default ผู้เรียกฝั่งสมัครสมาชิกจึงไม่ต้องส่ง
            // แต่ที่นี่ส่ง เพราะต้องแยกว่าอีเมลซ้ำ (409) ออกจากข้อมูลไม่ผ่าน (400)
            spParam.Add("PO_RESULT_CODE", dbType: DbType.String, direction: ParameterDirection.Output, size: 20);
            spParam.Add("PO_STATUS", dbType: DbType.Int32, direction: ParameterDirection.Output);
            spParam.Add("PO_STATUS_MSG", dbType: DbType.String, direction: ParameterDirection.Output, size: 4000);
            spParam.Add("PO_ERROR_DETAIL", dbType: DbType.String, direction: ParameterDirection.Output, size: 4000);

            var result = await conn.QueryAsync<CreatedUserModel>("USER_REGISTER_I", spParam, commandType: CommandType.StoredProcedure);

            // อ่าน output param หลัง result set ถูกอ่านครบแล้วเท่านั้น
            return (spParam.Get<string>("PO_RESULT_CODE") ?? string.Empty,
                    spParam.Get<string>("PO_STATUS_MSG"),
                    result.FirstOrDefault());
        }
    }
}
