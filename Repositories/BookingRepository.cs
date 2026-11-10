using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;
using NextGenCinema.Api.DTOs;
using NextGenCinema.Api.Models;

namespace NextGenCinema.Api.Repositories;

// Repository = ชั้นเดียวที่คุยกับฐานข้อมูล (ไม่ใส่ business logic ที่นี่)
public class BookingRepository : IBookingRepository
{
    private readonly IConfiguration _config;
    private readonly string _conStr;

    public BookingRepository(IConfiguration config)
    {
        // อ่าน connection string จาก appsettings.json ครั้งเดียวตอนสร้าง object
        _conStr = config.GetConnectionString("DefaultDb") ?? string.Empty;
    }

    public async Task<List<BookingResponse>> QueryBookingAsync(BookingParameter param)
    {
        // using = ปิด connection ให้อัตโนมัติเมื่อจบ block (connection จริงถูกเก็บใน pool ไม่ได้ปิดทิ้ง)
        using (SqlConnection conn = new(_conStr))
        {
            // ชื่อ parameter ไม่ต้องใส่ @ และต้องตรงกับชื่อใน SP
            var spParam = new DynamicParameters();
            spParam.Add("PI_KEYWORD", param.keyword, DbType.String, ParameterDirection.Input);

            // Output ไม่ต้องส่งค่าเข้า; ชนิด string ต้องกำหนด size ไม่งั้นค่าที่ได้กลับมาอาจถูกตัด
            spParam.Add("PO_STATUS", dbType: DbType.Int32, direction: ParameterDirection.Output);
            spParam.Add("PO_STATUS_MSG", dbType: DbType.String, direction: ParameterDirection.Output, size: 4000);
            spParam.Add("PO_ERROR_DETAIL", dbType: DbType.String, direction: ParameterDirection.Output, size: 4000);

            // map คอลัมน์จาก SP -> BookingModel ตามชื่อ (ชื่อคอลัมน์ต้องตรงกับ property)
            // Dapper เปิด connection ให้เองถ้ายังไม่ได้เปิด
            var result = await conn.QueryAsync<BookingModel>("BOOKING_Q", spParam, commandType: CommandType.StoredProcedure);

            // output params อ่านได้หลัง result set ถูกอ่านจนครบแล้วเท่านั้น
            // ทีมเราใช้สัญญา: PO_STATUS 1 = สำเร็จ, 0 = ไม่สำเร็จ (SP ไม่ throw แต่ส่งสถานะกลับมาทาง output)
            var status = spParam.Get<int>("PO_STATUS");
            if (status != 1)
            {
                // ส่งเฉพาะข้อความที่ปลอดภัยต่อผู้ใช้ (PO_ERROR_DETAIL เป็นรายละเอียดเทคนิค เก็บไว้ log ไม่ส่งออก API)
                var msg = spParam.Get<string>("PO_STATUS_MSG");
                throw new InvalidOperationException(msg);
            }

            // แปลง Model (หน้าตาตาม DB) -> Response (หน้าตาที่ API ส่งให้ client)
            // แยกกันเพื่อไม่ให้โครงสร้างตารางหลุดออกไปถึงภายนอก
            var response = result.Select(f => new BookingResponse() { MovieName = f.TitleName, Genre = f.Genre });

            return [.. response];
        }
    }
}

/*
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO


create proc [dbo].[BOOKING_Q]
    @PI_KEYWORD nvarchar(max) = null,

    @PO_STATUS int OUTPUT,
    @PO_STATUS_MSG nvarchar(max) OUTPUT,
    @PO_ERROR_DETAIL nvarchar(max) OUTPUT
AS
begin
    SET @PO_STATUS = 1; 
    
    IF LEN(LTRIM(RTRIM(ISNULL(@PI_KEYWORD, N'')))) <= 2
    BEGIN
        SET @PO_STATUS       = 0;
        SET @PO_STATUS_MSG   = N'Keyword รองรับ 3 ตัวอักษรขึ้นไป';
        SET @PO_ERROR_DETAIL = N'Validation: @PI_KEYWORD ต้องมีความยาวอย่างน้อย 3 ตัวอักษร';
        RETURN;
    END

    select 
        b.BookingId,
        b.BookingStatus,
        CONVERT(varchar,b.BookedAt,120) as BookingAt,
        b.CustomerName,
        m.TitleName,
        m.Genre
    from Bookings b
        inner join Showtimes s on b.ShowtimeId = s.ShowtimeId
        left join Movies m on s.MovieId = m.MovieId
    where 1=1
        and (
            (b.CustomerName like CONCAT('%', @PI_KEYWORD ,'%'))
            or (m.TitleName like CONCAT('%', @PI_KEYWORD ,'%'))
            or (m.Genre like CONCAT('%', @PI_KEYWORD ,'%'))
        )
end
GO

*/