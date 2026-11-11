using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;
using RoadReport.Api.DTOs;
using RoadReport.Api.Models;

namespace RoadReport.Api.Repositories;

// Repository = ชั้นเดียวที่คุยกับฐานข้อมูล (ไม่ใส่ business logic ที่นี่)
// SP ที่ใช้อยู่ใน Database/01_sp_user_register_i.sql และ Database/02_sp_user_login_q.sql
public class AuthRepository : IAuthRepository
{
    private readonly string _conStr;

    public AuthRepository(IConfiguration config)
    {
        // อ่าน connection string จาก appsettings.json ครั้งเดียวตอนสร้าง object
        _conStr = config.GetConnectionString("DefaultDb") ?? string.Empty;
    }

    public async Task<UserModel?> GetUserByEmailAsync(string email)
    {
        using (SqlConnection conn = new(_conStr))
        {
            // ชื่อ parameter ไม่ต้องใส่ @ และต้องตรงกับชื่อใน SP
            var spParam = new DynamicParameters();
            spParam.Add("PI_EMAIL", email, DbType.String, ParameterDirection.Input, size: 100);

            // Output ไม่ต้องส่งค่าเข้า; ชนิด string ต้องกำหนด size ไม่งั้นค่าที่ได้กลับมาอาจถูกตัด
            spParam.Add("PO_STATUS", dbType: DbType.Int32, direction: ParameterDirection.Output);
            spParam.Add("PO_STATUS_MSG", dbType: DbType.String, direction: ParameterDirection.Output, size: 4000);
            spParam.Add("PO_ERROR_DETAIL", dbType: DbType.String, direction: ParameterDirection.Output, size: 4000);

            var result = await conn.QueryAsync<UserModel>("USER_LOGIN_Q", spParam, commandType: CommandType.StoredProcedure);

            // output params อ่านได้หลัง result set ถูกอ่านจนครบแล้วเท่านั้น
            // สัญญาของทีม: PO_STATUS 1 = สำเร็จ, 0 = ไม่สำเร็จ (SP ไม่ throw แต่ส่งสถานะกลับทาง output)
            var status = spParam.Get<int>("PO_STATUS");
            if (status != 1)
            {
                // ส่งเฉพาะข้อความที่ปลอดภัยต่อผู้ใช้ (PO_ERROR_DETAIL เป็นรายละเอียดเทคนิค เก็บไว้ log ไม่ส่งออก API)
                throw new InvalidOperationException(spParam.Get<string>("PO_STATUS_MSG"));
            }

            // ไม่พบอีเมล -> result ว่าง -> คืน null ให้ Service ตัดสินใจว่าจะตอบอะไร
            return result.FirstOrDefault();
        }
    }

    public async Task<RegisterResponse?> RegisterAsync(RegisterParameter param, string passwordHash, string role)
    {
        using (SqlConnection conn = new(_conStr))
        {
            var spParam = new DynamicParameters();
            spParam.Add("PI_NAME", param.Name, DbType.String, ParameterDirection.Input, size: 100);
            spParam.Add("PI_EMAIL", param.Email, DbType.String, ParameterDirection.Input, size: 100);
            spParam.Add("PI_PASSWORD_HASH", passwordHash, DbType.String, ParameterDirection.Input, size: 255);
            spParam.Add("PI_PHONE", param.Phone, DbType.String, ParameterDirection.Input, size: 20);
            spParam.Add("PI_ROLE", role, DbType.String, ParameterDirection.Input, size: 20);

            spParam.Add("PO_USER_ID", dbType: DbType.Int32, direction: ParameterDirection.Output);
            spParam.Add("PO_STATUS", dbType: DbType.Int32, direction: ParameterDirection.Output);
            spParam.Add("PO_STATUS_MSG", dbType: DbType.String, direction: ParameterDirection.Output, size: 4000);
            spParam.Add("PO_ERROR_DETAIL", dbType: DbType.String, direction: ParameterDirection.Output, size: 4000);

            var result = await conn.QueryAsync<RegisterResponse>("USER_REGISTER_I", spParam, commandType: CommandType.StoredProcedure);

            var status = spParam.Get<int>("PO_STATUS");
            if (status != 1)
            {
                // เคสที่เจอบ่อยสุดคืออีเมลซ้ำ -> Controller จะแปลงเป็น HTTP 400
                throw new InvalidOperationException(spParam.Get<string>("PO_STATUS_MSG"));
            }

            return result.FirstOrDefault();
        }
    }
}
