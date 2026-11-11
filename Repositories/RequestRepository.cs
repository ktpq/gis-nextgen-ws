using System.Data;
using System.Text.Json;
using Dapper;
using Microsoft.Data.SqlClient;
using RoadReport.Api.DTOs;
using RoadReport.Api.Models;

namespace RoadReport.Api.Repositories;

// Repository = ชั้นเดียวที่คุยกับฐานข้อมูล (ไม่ใส่ business logic ที่นี่)
// SP ที่ใช้อยู่ใน Database/04_sp_requests_i.sql
public class RequestRepository : IRequestRepository
{
    private readonly string _conStr;

    public RequestRepository(IConfiguration config)
    {
        _conStr = config.GetConnectionString("DefaultDb") ?? string.Empty;
    }

    public async Task<RequestModel?> CreateAsync(int userId, CreateRequestParameter param, IReadOnlyList<string> objectKeys)
    {
        // SP รับรูปเป็น JSON array ของ string แล้วแตกเป็นแถวด้วย OPENJSON
        // เลือกวิธีนี้แทน table-valued parameter เพราะไม่ต้องสร้าง type เพิ่มใน DB
        // และ copy ค่าไปรันเองใน SSMS ตอน debug ได้เลย
        // ไม่แนบรูป -> ส่ง NULL ไม่ใช่ "[]" เพื่อให้ SP เช็คด้วย IS NOT NULL ได้ตรงไปตรงมา
        var imageKeysJson = objectKeys.Count > 0
            ? JsonSerializer.Serialize(objectKeys)
            : null;

        using (SqlConnection conn = new(_conStr))
        {
            var spParam = new DynamicParameters();
            spParam.Add("PI_USER_ID", userId, DbType.Int32, ParameterDirection.Input);
            spParam.Add("PI_TITLE", param.Title, DbType.String, ParameterDirection.Input, size: 150);
            spParam.Add("PI_DESCRIPTION", param.Description, DbType.String, ParameterDirection.Input, size: -1);
            spParam.Add("PI_LATITUDE", param.Latitude, DbType.Decimal, ParameterDirection.Input);
            spParam.Add("PI_LONGITUDE", param.Longitude, DbType.Decimal, ParameterDirection.Input);
            spParam.Add("PI_IMAGE_KEYS", imageKeysJson, DbType.String, ParameterDirection.Input, size: -1);

            spParam.Add("PO_REQUEST_ID", dbType: DbType.Int32, direction: ParameterDirection.Output);
            spParam.Add("PO_STATUS", dbType: DbType.Int32, direction: ParameterDirection.Output);
            spParam.Add("PO_STATUS_MSG", dbType: DbType.String, direction: ParameterDirection.Output, size: 4000);
            spParam.Add("PO_ERROR_DETAIL", dbType: DbType.String, direction: ParameterDirection.Output, size: 4000);

            var result = await conn.QueryAsync<RequestModel>("REQUESTS_I", spParam, commandType: CommandType.StoredProcedure);

            // output params อ่านได้หลัง result set ถูกอ่านจนครบแล้วเท่านั้น
            var status = spParam.Get<int>("PO_STATUS");
            if (status != 1)
            {
                // ส่งเฉพาะข้อความที่ปลอดภัยต่อผู้ใช้ (PO_ERROR_DETAIL เป็นรายละเอียดเทคนิค ไม่ส่งออก API)
                throw new InvalidOperationException(spParam.Get<string>("PO_STATUS_MSG"));
            }

            return result.FirstOrDefault();
        }
    }

    public async Task<(List<RequestListModel> Rows, int TotalCount)> ListAsync(int userId, string role, ListRequestParameter param)
    {
        using (SqlConnection conn = new(_conStr))
        {
            var spParam = new DynamicParameters();
            spParam.Add("PI_USER_ID", userId, DbType.Int32, ParameterDirection.Input);
            spParam.Add("PI_ROLE", role, DbType.String, ParameterDirection.Input, size: 20);
            spParam.Add("PI_STATUSES", param.Status, DbType.String, ParameterDirection.Input, size: 200);
            spParam.Add("PI_PRIORITY", param.Priority, DbType.String, ParameterDirection.Input, size: 20);

            // DbType.Date (ไม่ใช่ DateTime) เพราะพารามิเตอร์ฝั่ง SP เป็นชนิด date
            // DateOnly แปลงเป็น DateTime ที่เวลา 00:00 ก่อนส่ง เพราะ Dapper รุ่นนี้ยังไม่รู้จัก DateOnly
            spParam.Add("PI_FROM", param.From?.ToDateTime(TimeOnly.MinValue), DbType.Date, ParameterDirection.Input);
            spParam.Add("PI_TO", param.To?.ToDateTime(TimeOnly.MinValue), DbType.Date, ParameterDirection.Input);

            spParam.Add("PI_PAGE", param.Page, DbType.Int32, ParameterDirection.Input);
            spParam.Add("PI_PAGE_SIZE", param.PageSize, DbType.Int32, ParameterDirection.Input);

            spParam.Add("PO_TOTAL_COUNT", dbType: DbType.Int32, direction: ParameterDirection.Output);
            spParam.Add("PO_STATUS", dbType: DbType.Int32, direction: ParameterDirection.Output);
            spParam.Add("PO_STATUS_MSG", dbType: DbType.String, direction: ParameterDirection.Output, size: 4000);
            spParam.Add("PO_ERROR_DETAIL", dbType: DbType.String, direction: ParameterDirection.Output, size: 4000);

            var result = await conn.QueryAsync<RequestListModel>("REQUESTS_Q", spParam, commandType: CommandType.StoredProcedure);

            var status = spParam.Get<int>("PO_STATUS");
            if (status != 1)
            {
                throw new InvalidOperationException(spParam.Get<string>("PO_STATUS_MSG"));
            }

            return ([.. result], spParam.Get<int>("PO_TOTAL_COUNT"));
        }
    }

    public async Task<(RequestDetailModel? Detail, List<RequestImageModel> Images, List<StatusHistoryModel> History)>
        GetByIdAsync(int requestId, int userId, string role)
    {
        using (SqlConnection conn = new(_conStr))
        {
            var spParam = new DynamicParameters();
            spParam.Add("PI_REQUEST_ID", requestId, DbType.Int32, ParameterDirection.Input);
            spParam.Add("PI_USER_ID", userId, DbType.Int32, ParameterDirection.Input);
            spParam.Add("PI_ROLE", role, DbType.String, ParameterDirection.Input, size: 20);

            spParam.Add("PO_STATUS", dbType: DbType.Int32, direction: ParameterDirection.Output);
            spParam.Add("PO_STATUS_MSG", dbType: DbType.String, direction: ParameterDirection.Output, size: 4000);
            spParam.Add("PO_ERROR_DETAIL", dbType: DbType.String, direction: ParameterDirection.Output, size: 4000);

            // SP คืน 3 result set (คำร้อง / รูป / ประวัติ) จึงต้องใช้ QueryMultipleAsync
            // ยัดเป็นชุดเดียวไม่ได้เพราะถ้า join รูปกับประวัติเข้าด้วยกัน แถวจะคูณกัน
            using var grid = await conn.QueryMultipleAsync("REQUESTS_DETAIL_Q", spParam, commandType: CommandType.StoredProcedure);

            // ต้องอ่านให้ครบทั้ง 3 ชุดตามลำดับ ก่อนจะแตะ output param
            // ถ้าอ่าน PO_STATUS ก่อน จะได้ null เงียบ ๆ โดยไม่มี error
            var detail = (await grid.ReadAsync<RequestDetailModel>()).FirstOrDefault();
            var images = (await grid.ReadAsync<RequestImageModel>()).ToList();
            var history = (await grid.ReadAsync<StatusHistoryModel>()).ToList();

            var status = spParam.Get<int>("PO_STATUS");
            if (status != 1)
            {
                throw new InvalidOperationException(spParam.Get<string>("PO_STATUS_MSG"));
            }

            return (detail, images, history);
        }
    }

    public async Task<(List<RequestListModel> Rows, int TotalCount)> ListQueueAsync(int userId, string role, QueueRequestParameter param)
    {
        using (SqlConnection conn = new(_conStr))
        {
            var spParam = new DynamicParameters();
            spParam.Add("PI_USER_ID", userId, DbType.Int32, ParameterDirection.Input);
            spParam.Add("PI_ROLE", role, DbType.String, ParameterDirection.Input, size: 20);
            spParam.Add("PI_PAGE", param.Page, DbType.Int32, ParameterDirection.Input);
            spParam.Add("PI_PAGE_SIZE", param.PageSize, DbType.Int32, ParameterDirection.Input);

            spParam.Add("PO_TOTAL_COUNT", dbType: DbType.Int32, direction: ParameterDirection.Output);
            spParam.Add("PO_STATUS", dbType: DbType.Int32, direction: ParameterDirection.Output);
            spParam.Add("PO_STATUS_MSG", dbType: DbType.String, direction: ParameterDirection.Output, size: 4000);
            spParam.Add("PO_ERROR_DETAIL", dbType: DbType.String, direction: ParameterDirection.Output, size: 4000);

            var result = await conn.QueryAsync<RequestListModel>("REQUESTS_QUEUE_Q", spParam, commandType: CommandType.StoredProcedure);

            var status = spParam.Get<int>("PO_STATUS");
            if (status != 1)
            {
                throw new InvalidOperationException(spParam.Get<string>("PO_STATUS_MSG"));
            }

            return ([.. result], spParam.Get<int>("PO_TOTAL_COUNT"));
        }
    }

    public async Task<(string ResultCode, string? Message)> AcceptAsync(int requestId, int userId)
    {
        var spParam = BuildActionParams(requestId, userId);

        using (SqlConnection conn = new(_conStr))
        {
            await conn.ExecuteAsync("REQUESTS_ACCEPT_U", spParam, commandType: CommandType.StoredProcedure);
            return ReadActionResult(spParam);
        }
    }

    public async Task<(string ResultCode, string? Message)> ApproveAsync(int requestId, int userId, string priority, string? comment)
    {
        var spParam = BuildActionParams(requestId, userId);
        spParam.Add("PI_PRIORITY", priority, DbType.AnsiString, ParameterDirection.Input, size: 20);
        spParam.Add("PI_COMMENT", comment, DbType.String, ParameterDirection.Input, size: -1);

        using (SqlConnection conn = new(_conStr))
        {
            await conn.ExecuteAsync("REQUESTS_APPROVE_U", spParam, commandType: CommandType.StoredProcedure);
            return ReadActionResult(spParam);
        }
    }

    public async Task<(string ResultCode, string? Message)> StartAsync(int requestId, int userId, string? comment)
    {
        var spParam = BuildActionParams(requestId, userId);
        spParam.Add("PI_COMMENT", comment, DbType.String, ParameterDirection.Input, size: -1);

        using (SqlConnection conn = new(_conStr))
        {
            await conn.ExecuteAsync("REQUESTS_START_U", spParam, commandType: CommandType.StoredProcedure);
            return ReadActionResult(spParam);
        }
    }

    public async Task<(string ResultCode, string? Message)> CompleteAsync(int requestId, int userId, string? summary, IReadOnlyList<string> objectKeys)
    {
        var spParam = BuildActionParams(requestId, userId);
        spParam.Add("PI_SUMMARY", summary, DbType.String, ParameterDirection.Input, size: -1);

        // ส่งรูปเป็น JSON array ของ string แล้ว SP แตกเป็นแถวด้วย OPENJSON เหมือน REQUESTS_I
        spParam.Add("PI_IMAGE_KEYS", JsonSerializer.Serialize(objectKeys), DbType.String, ParameterDirection.Input, size: -1);

        using (SqlConnection conn = new(_conStr))
        {
            await conn.ExecuteAsync("REQUESTS_COMPLETE_U", spParam, commandType: CommandType.StoredProcedure);
            return ReadActionResult(spParam);
        }
    }

    // SP ฝั่ง action ใช้พารามิเตอร์ชุดเดียวกันหมด เลยรวมไว้ที่เดียว
    private static DynamicParameters BuildActionParams(int requestId, int userId)
    {
        var spParam = new DynamicParameters();
        spParam.Add("PI_REQUEST_ID", requestId, DbType.Int32, ParameterDirection.Input);
        spParam.Add("PI_USER_ID", userId, DbType.Int32, ParameterDirection.Input);

        spParam.Add("PO_RESULT_CODE", dbType: DbType.String, direction: ParameterDirection.Output, size: 20);
        spParam.Add("PO_STATUS", dbType: DbType.Int32, direction: ParameterDirection.Output);
        spParam.Add("PO_STATUS_MSG", dbType: DbType.String, direction: ParameterDirection.Output, size: 4000);
        spParam.Add("PO_ERROR_DETAIL", dbType: DbType.String, direction: ParameterDirection.Output, size: 4000);

        return spParam;
    }

    private static (string ResultCode, string? Message) ReadActionResult(DynamicParameters spParam)
    {
        // ไม่ throw เมื่อ PO_STATUS = 0 เหมือน SP ตัวอื่น
        // เพราะเคสล้มเหลวของ action เป็นเรื่องปกติที่ต้องตอบ HTTP ต่างกัน (404 / 409)
        // ไม่ใช่ error ที่ควรโยน exception
        return (spParam.Get<string>("PO_RESULT_CODE") ?? string.Empty,
                spParam.Get<string>("PO_STATUS_MSG"));
    }
}
