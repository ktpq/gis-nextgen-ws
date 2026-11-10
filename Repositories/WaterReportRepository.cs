using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;
using WaterReport.Api.Models;
using WaterReport.Api.Repositories.Interfaces;

namespace WaterReport.Api.Repositories;

public class WaterReportRepository : IWaterReportRepository
{
    private readonly string _connectionString;

    public WaterReportRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultDb")
            ?? throw new InvalidOperationException("Connection string 'DefaultDb' is not configured.");
    }

    public async Task<IReadOnlyList<WaterReportQueryModel>> GetAllWaterReportsAsync(CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(_connectionString);
        var command = new CommandDefinition(
            "dbo.WATERREPORT_Q_ALL",
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        var reports = await connection.QueryAsync<WaterReportQueryModel>(command);
        return reports.AsList();
    }

    public async Task<int> CreateWaterReportAsync(WaterReportCreateModel report, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(_connectionString);
        var parameters = new
        {
            PI_ProvinceId = report.ProvinceId,
            PI_CategoryId = report.CategoryId,
            PI_Title = report.Title,
            PI_Description = report.Description,
            PI_Latitude = report.Latitude,
            PI_Longitude = report.Longitude
        };
        var command = new CommandDefinition(
            "dbo.WATERREPORT_I",
            parameters,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        return await connection.QuerySingleAsync<int>(command);
    }
}
