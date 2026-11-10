using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;
using NextGenCinema.Api.DTOs;
using NextGenCinema.Api.Models;

namespace NextGenCinema.Api.Repositories;

public class BookingRepository : IBookingRepository
{
    private readonly IConfiguration _config;
    private readonly string _conStr;

    public BookingRepository(IConfiguration config)
    {
        _conStr = config.GetConnectionString("DefaultDb") ?? string.Empty;
    }

    public async Task<List<BookingResponse>> QueryBookingAsync(BookingParameter param)
    {
        //BookingModel
        using (SqlConnection conn = new(_conStr))
        {
            var spParam = new DynamicParameters();
            spParam.Add("PI_KEYWORD", param.keyword, DbType.String, ParameterDirection.Input);
            spParam.Add("PO_STATUS", dbType: DbType.Int32, direction: ParameterDirection.Output);
            spParam.Add("PO_STATUS_MSG", dbType: DbType.String, direction: ParameterDirection.Output, size: 4000);
            spParam.Add("PO_ERROR_DETAIL", dbType: DbType.String, direction: ParameterDirection.Output, size: 4000);

            var result = await conn.QueryAsync<BookingModel>("BOOKING_Q", spParam, commandType: CommandType.StoredProcedure);

            // output params อ่านได้หลัง result set ถูกอ่านจนครบแล้วเท่านั้น
            var status = spParam.Get<int>("PO_STATUS");
            if (status != 1)
            {
                var msg = spParam.Get<string>("PO_STATUS_MSG");
                throw new InvalidOperationException(msg);
            }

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