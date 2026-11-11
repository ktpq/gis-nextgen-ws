using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;
using WaterReport.Api.Models;
using WaterReport.Api.Repositories.Interfaces;

namespace WaterReport.Api.Repositories;

public sealed class CategoryRepository : ICategoryRepository
{
    private readonly string _connectionString;

    public CategoryRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultDb")
            ?? throw new InvalidOperationException("Connection string 'DefaultDb' is not configured.");
    }

    public async Task<IReadOnlyList<CategoryQueryModel>> GetAllCategoriesAsync(CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(_connectionString);
        var command = new CommandDefinition(
            "dbo.CATEGORY_Q_ALL",
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        var categories = await connection.QueryAsync<CategoryQueryModel>(command);
        return categories.AsList();
    }
}
