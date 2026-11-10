using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;
using NextGenCinema.DTOs.Request;
using NextGenCinema.Repositories.Interfaces;
using NextGenCinema.Repositories.Models;

namespace NextGenCinema.Repositories;

public class BookingRepositories : IBookingRepositories
{
    private readonly string _constr;
    public BookingRepositories(IConfiguration configuration)
    {
        _constr = configuration.GetConnectionString("DefaultDb") ?? throw new InvalidOperationException("Missing DefaultDb connection string");
    }

    public async Task<IEnumerable<BookingQueryModel>> BookingQueryAsync(BookingQueryRequestDto request)
    {
        using var conn = new SqlConnection(_constr);

        var param = new DynamicParameters();
        param.Add("@PI_KEYWORD", request.Keyword);

        return await conn.QueryAsync<BookingQueryModel>("BOOKING_Q", param, commandType: CommandType.StoredProcedure);
    }
}
