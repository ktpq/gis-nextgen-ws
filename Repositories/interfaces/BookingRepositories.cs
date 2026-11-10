using NextGenCinema.Api.DTOs.Request;
using NextGenCinema.Repositories.Models;
using NextGenCinema.Repositories.interfaces;
using Dapper;
using System.Data;
using Microsoft.Data.SqlClient;

namespace NextGenCinema.Service;
public class BookingRepositories : IBookingRepositories
{
    private readonly string _constr;
    private readonly IConfiguration _configuration;
    public BookingRepositories(IConfiguration configuration)
    {
        _constr = configuration.GetConnectionString("DefaultDb") ?? throw new InvalidOperationException();
    }

    public async Task<IEnumerable<BookingQueryModel>> BookingQueryAsync(BookingQueryRequest request)
    {
        using var conn = new SqlConnection(_constr);
        var param = new DynamicParameters();

        param.Add("@PI_KEYWORD", request.Keyword);
        
        return await conn.QueryAsync<BookingQueryModel>("BOOKING_Q", param, commandType: CommandType.StoredProcedure);

        // return new BookingQueryModel();
    }
}