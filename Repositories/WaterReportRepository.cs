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

    public async Task<IReadOnlyList<WaterReportModel>> GetAllWaterReportsAsync(CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(_connectionString);
        var command = new CommandDefinition(
            "dbo.WATERREPORT_Q_ALL",
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        var reports = await connection.QueryAsync<WaterReportModel>(command);
        return reports.AsList();
    }
}
