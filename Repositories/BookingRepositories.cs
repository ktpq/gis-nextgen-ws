using NextGenCinema.Repositories.interfaces;
using NextGenCinema.Repositories.Models;

using Microsoft.Data.SqlClient;
using Dapper;
using System.Data;

using NextGenCinema.DTOs.Requests;
using NextGenCinema.DTOs.Responses;


namespace NextGenCinema.Repositories;
public class BookingRepositories: IBookingRepositories {
    private readonly string _constr;
    private readonly IConfiguration _configuration;
    public BookingRepositories(IConfiguration configuration) {
        _constr = configuration.GetConnectionString("DefaultDb") ?? throw new InvalidOperationException("Connection string 'DefaultDb' not found.");
    }

    public async Task<IEnumerable<BookingQueryModel>> BookingQueryAsync(BookingQueryRequestDto request) {
        using var conn = new SqlConnection(_constr);
        var param = new DynamicParameters();
        param.Add("@PI_KEYWORD", request.Keyword);
        return await conn.QueryAsync<BookingQueryModel>("BOOKING_Q", param, commandType: CommandType.StoredProcedure);
        // return new BookingQueryModel();
    }
}