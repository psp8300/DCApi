using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using DClutterAPI.Models;
using DClutterAPI.Services;

namespace DClutterAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ActivityController : ControllerBase
{
    private readonly DatabaseService _db;

    public ActivityController(DatabaseService db) => _db = db;

    [HttpGet("{userId}")]
    public async Task<ActionResult<ActivityResponse>> GetActivity(int userId)
    {
        try
        {
            using var conn = _db.GetConnection();
            await conn.OpenAsync();

            using var cmd = new SqlCommand(@"
                SELECT TOP 50 log_id, activity_id, date, duration_minutes, notes, created_at
                FROM dbo.Tbl_ActivityLog_2
                WHERE user_id = @userId
                ORDER BY created_at DESC", conn);

            cmd.Parameters.AddWithValue("@userId", userId);

            var activities = new List<ActivityItem>();
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                activities.Add(new ActivityItem
                {
                    LogId           = Convert.ToInt32(reader["log_id"]),
                    ActivityId      = Convert.ToInt32(reader["activity_id"]),
                    Date            = reader["date"] == DBNull.Value ? null : Convert.ToDateTime(reader["date"]),
                    DurationMinutes = reader["duration_minutes"] == DBNull.Value ? null : Convert.ToInt32(reader["duration_minutes"]),
                    Notes           = reader["notes"]?.ToString(),
                    CreatedAt       = reader["created_at"] == DBNull.Value ? null : Convert.ToDateTime(reader["created_at"])
                });
            }

            return Ok(new ActivityResponse { Success = true, Activities = activities });
        }
        catch (Exception ex)
        {
            return Ok(new ActivityResponse { Success = false, Message = ex.Message });
        }
    }
}
