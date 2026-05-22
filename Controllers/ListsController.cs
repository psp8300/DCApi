using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using DClutterAPI.Models;
using DClutterAPI.Services;

namespace DClutterAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ListsController : ControllerBase
{
    private readonly DatabaseService _db;

    public ListsController(DatabaseService db) => _db = db;

    // GET api/lists/{userId}
    [HttpGet("{userId}")]
    public async Task<ActionResult<ListsResponse>> GetLists(int userId)
    {
        try
        {
            using var conn = _db.GetConnection();
            await conn.OpenAsync();

            using var cmd = new MySqlCommand(@"
                SELECT List_ID, List_Name, Created_Date, LastUsed_Date
                FROM Tbl_List_User
                WHERE UserID_ListID = @userId
                  AND List_Is_Deleted = 0
                  AND List_is_Active = 1
                ORDER BY Created_Date DESC
                LIMIT 100", conn);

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

    // GET api/lists/{userId}/{listId}/items
    [HttpGet("{userId}/{listId}/items")]
    public async Task<ActionResult> GetListItems(int userId, long listId)
    {
        try
        {
            using var conn = _db.GetConnection();
            await conn.OpenAsync();

            using var cmd = new MySqlCommand(@"
                SELECT i.ItemID,
                       IFNULL(i.Item_ShortDescription, '') AS Item_ShortDescription,
                       IFNULL(i.Item_Description, '')      AS Item_Description,
                       i.ItemTypeID,
                       IFNULL(t.ItemType, 'Unknown')       AS ItemTypeName,
                       IFNULL(i.Item_IsActive, 0)          AS Item_IsActive,
                       i.Item_CreatedDate,
                       i.Item_LastUpdatedDate
                FROM Tbl_List_Item_User li
                INNER JOIN Tbl_Item_User i
                       ON li.ListItemID = i.ItemID
                      AND li.ListItemID_UserID = i.ItemID_UserID
                LEFT JOIN Tbl_ItemType_User t
                       ON i.ItemTypeID = t.ItemType_ID
                      AND i.ItemID_UserID = t.UserID_ItemTypeID
                WHERE li.List_ID = @listId
                  AND li.ListItemID_UserID = @userId
                  AND (i.Item_IsDeleted = 0 OR i.Item_IsDeleted IS NULL)
                ORDER BY li.ListItem_Sequence ASC, i.Item_LastUpdatedDate DESC", conn);

            cmd.Parameters.AddWithValue("@listId", listId);
            cmd.Parameters.AddWithValue("@userId", userId);

            var items = new List<object>();
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                items.Add(new
                {
                    itemId          = Convert.ToInt64(reader["ItemID"]),
                    shortDescription= reader["Item_ShortDescription"].ToString() ?? "",
                    description     = reader["Item_Description"].ToString() ?? "",
                    itemTypeId      = reader["ItemTypeID"] == DBNull.Value ? (long?)null : Convert.ToInt64(reader["ItemTypeID"]),
                    itemTypeName    = reader["ItemTypeName"].ToString() ?? "",
                    isActive        = Convert.ToBoolean(reader["Item_IsActive"]),
                    createdDate     = reader["Item_CreatedDate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["Item_CreatedDate"]),
                    lastUpdatedDate = reader["Item_LastUpdatedDate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["Item_LastUpdatedDate"]),
                });
            }

            return Ok(new { success = true, items, totalCount = items.Count });
        }
        catch (Exception ex)
        {
            return Ok(new { success = false, message = ex.Message, items = Array.Empty<object>(), totalCount = 0 });
        }
    }

    // POST api/lists
    [HttpPost]
    public async Task<ActionResult> CreateList([FromBody] CreateListRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.ListName))
            return Ok(new { success = false, message = "List name is required." });

        try
        {
            using var conn = _db.GetConnection();
            await conn.OpenAsync();

            // Allocate the next List_ID / List_Sequence (manual ID generation, as in the WinForms DB)
            long newListId = 200001;
            long seqId = 1;
            using (var mc = new MySqlCommand(
                "SELECT IFNULL(MAX(List_ID), 200000) + 1, IFNULL(MAX(List_Sequence), 0) + 1 FROM Tbl_List_User", conn))
            using (var mr = await mc.ExecuteReaderAsync())
                if (await mr.ReadAsync())
                {
                    newListId = Convert.ToInt64(mr[0]);
                    seqId = Convert.ToInt64(mr[1]);
                }

            using var ins = new MySqlCommand(@"
                INSERT INTO Tbl_List_User
                    (List_ID, List_Name, UserID_ListID,
                     Created_Date, LastUsed_Date,
                     List_Is_Deleted, List_is_Active, List_Sequence)
                VALUES
                    (@listId, @name, @userId,
                     @now, @now,
                     0, 1, @seq)", conn);

            ins.Parameters.AddWithValue("@listId", newListId);
            ins.Parameters.AddWithValue("@name", request.ListName.Trim());
            ins.Parameters.AddWithValue("@userId", request.UserId);
            ins.Parameters.AddWithValue("@now", DateTime.Now);
            ins.Parameters.AddWithValue("@seq", seqId);
            await ins.ExecuteNonQueryAsync();

            return Ok(new { success = true, listId = newListId, message = "List created" });
        }
        catch (Exception ex)
        {
            return Ok(new { success = false, message = ex.Message });
        }
    }

    // DELETE api/lists/{userId}/{listId}
    [HttpDelete("{userId}/{listId}")]
    public async Task<ActionResult> DeleteList(int userId, long listId)
    {
        try
        {
            using var conn = _db.GetConnection();
            await conn.OpenAsync();

            using var cmd = new MySqlCommand(@"
                UPDATE Tbl_List_User
                SET List_Is_Deleted = 1,
                    List_is_Active  = 0
                WHERE List_ID       = @listId
                  AND UserID_ListID = @userId", conn);

            cmd.Parameters.AddWithValue("@listId", listId);
            cmd.Parameters.AddWithValue("@userId", userId);

            int rows = await cmd.ExecuteNonQueryAsync();
            if (rows > 0)
                return Ok(new { success = true, message = "List deleted" });
            else
                return Ok(new { success = false, message = "List not found or already deleted" });
        }
        catch (Exception ex)
        {
            return Ok(new { success = false, message = ex.Message });
        }
    }
}
