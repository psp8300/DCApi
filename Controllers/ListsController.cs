using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using DClutterAPI.Models;
using DClutterAPI.Services;

namespace DClutterAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ListsController : ControllerBase
{
    private readonly DatabaseService _db;

    public ListsController(DatabaseService db) => _db = db;

    [HttpGet("{userId}")]
    public async Task<ActionResult<ListsResponse>> GetLists(int userId)
    {
        try
        {
            using var conn = _db.GetConnection();
            await conn.OpenAsync();

            using var cmd = new SqlCommand(@"
                SELECT TOP 100 List_ID, List_Name, Created_Date, LastUsed_Date
                FROM dbo.Tbl_List_User
                WHERE UserID_ListID = @userId
                  AND List_Is_Deleted = 0
                  AND List_is_Active = 1
                ORDER BY Created_Date DESC", conn);

            cmd.Parameters.AddWithValue("@userId", userId);

            var lists = new List<ListItem>();
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                lists.Add(new ListItem
                {
                    ListId       = Convert.ToInt64(reader["List_ID"]),
                    ListName     = reader["List_Name"]?.ToString() ?? "",
                    CreatedDate  = reader["Created_Date"] == DBNull.Value ? null : Convert.ToDateTime(reader["Created_Date"]),
                    LastUsedDate = reader["LastUsed_Date"] == DBNull.Value ? null : Convert.ToDateTime(reader["LastUsed_Date"])
                });
            }

            return Ok(new ListsResponse { Success = true, Lists = lists });
        }
        catch (Exception ex)
        {
            return Ok(new ListsResponse { Success = false, Message = ex.Message });
        }
    }
}
