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

    public async Task<IReadOnlyList<WaterReportQueryModel>> SearchWaterReportsAsync(
        string? keyword,
        int? provinceId,
        int? categoryId,
        string? status,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(_connectionString);
        var command = new CommandDefinition(
            "dbo.WATERREPORT_Q_SEARCH",
            new
            {
                PI_KEYWORD = keyword,
                PI_ProvinceId = provinceId,
                PI_CategoryId = categoryId,
                PI_Status = status
            },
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
            PI_Longitude = report.Longitude,
            PI_WaterLevelCentimeters = report.WaterLevelCentimeters
        };
        var command = new CommandDefinition(
            "dbo.WATERREPORT_I",
            parameters,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        try
        {
            return await connection.QuerySingleAsync<int>(command);
        }
        catch (SqlException exception) when (exception.Number == 50001)
        {
            throw new ArgumentException("Title is required.", nameof(report.Title), exception);
        }
        catch (SqlException exception) when (exception.Number == 50002)
        {
            throw new ArgumentException("Invalid latitude.", nameof(report.Latitude), exception);
        }
        catch (SqlException exception) when (exception.Number == 50003)
        {
            throw new ArgumentException("Invalid longitude.", nameof(report.Longitude), exception);
        }
        catch (SqlException exception) when (exception.Number == 50004)
        {
            throw new ArgumentException("ProvinceId was not found.", nameof(report.ProvinceId), exception);
        }
        catch (SqlException exception) when (exception.Number == 50005)
        {
            throw new ArgumentException("CategoryId was not found.", nameof(report.CategoryId), exception);
        }
        catch (SqlException exception) when (exception.Number == 50008)
        {
            throw new ArgumentException("Water level is required.", nameof(report.WaterLevelCentimeters), exception);
        }
    }

    public async Task<WaterReportUpdateModel?> UpdateWaterReportAsync(
        WaterReportUpdateModel report,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(_connectionString);
        var parameters = new
        {
            PI_ReportId = report.ReportId,
            PI_ProvinceId = report.ProvinceId,
            PI_CategoryId = report.CategoryId,
            PI_Title = report.Title,
            PI_Description = report.Description,
            PI_Latitude = report.Latitude,
            PI_Longitude = report.Longitude,
            PI_Status = report.Status,
            PI_WaterLevelCentimeters = report.WaterLevelCentimeters
        };
        var command = new CommandDefinition(
            "dbo.WATERREPORT_U",
            parameters,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        try
        {
            return await connection.QuerySingleAsync<WaterReportUpdateModel>(command);
        }
        catch (SqlException exception) when (exception.Number == 50007)
        {
            return null;
        }
        catch (SqlException exception) when (exception.Number == 50004)
        {
            throw new ArgumentException("ProvinceId was not found.", nameof(report.ProvinceId), exception);
        }
        catch (SqlException exception) when (exception.Number == 50005)
        {
            throw new ArgumentException("CategoryId was not found.", nameof(report.CategoryId), exception);
        }
        catch (SqlException exception) when (exception.Number == 50008)
        {
            throw new ArgumentException("Water level is required.", nameof(report.WaterLevelCentimeters), exception);
        }
    }

    public async Task<bool> DeleteWaterReportByIdAsync(int reportId, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(_connectionString);
        var command = new CommandDefinition(
            "dbo.WATERREPORT_D_BYID",
            new { PI_ReportId = reportId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        try
        {
            await connection.ExecuteAsync(command);
            return true;
        }
        catch (SqlException exception) when (exception.Number == 50007)
        {
            return false;
        }
    }
}
