using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;
using WaterReport.Api.Models;
using WaterReport.Api.Repositories.Interfaces;

namespace WaterReport.Api.Repositories;

public sealed class ProvinceRepository : IProvinceRepository
{
    private readonly string _connectionString;

    public ProvinceRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultDb")
            ?? throw new InvalidOperationException("Connection string 'DefaultDb' is not configured.");
    }

    public async Task<IReadOnlyList<ProvinceQueryModel>> GetAllProvincesAsync(CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(_connectionString);
        var command = new CommandDefinition(
            "dbo.PROVINCE_Q_ALL",
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        var provinces = await connection.QueryAsync<ProvinceQueryModel>(command);
        return provinces.AsList();
    }
}
