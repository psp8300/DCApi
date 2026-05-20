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

    // GET api/lists/{userId}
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

    // GET api/lists/{userId}/{listId}/items
    [HttpGet("{userId}/{listId}/items")]
    public async Task<ActionResult> GetListItems(int userId, long listId)
    {
        try
        {
            using var conn = _db.GetConnection();
            await conn.OpenAsync();

            using var cmd = new SqlCommand(@"
                SELECT i.ItemID,
                       ISNULL(i.Item_ShortDescription, '') AS Item_ShortDescription,
                       ISNULL(i.Item_Description, '')      AS Item_Description,
                       i.ItemTypeID,
                       ISNULL(t.ItemType, 'Unknown')       AS ItemTypeName,
                       ISNULL(i.Item_IsActive, 0)          AS Item_IsActive,
                       i.Item_CreatedDate,
                       i.Item_LastUpdatedDate
                FROM dbo.Tbl_List_Item_User li
                INNER JOIN dbo.Tbl_Item_User i
                       ON li.ListItemID = i.ItemID
                      AND li.ListItemID_UserID = i.ItemID_UserID
                LEFT JOIN dbo.Tbl_ItemType_User t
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

            // Try the stored procedure first (exists in production WinForms DB)
            using var cmd = new SqlCommand("dbo.Sp_List_Insert_Sample1", conn);
            cmd.CommandType = System.Data.CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@UserID_ListID", request.UserId);
            cmd.Parameters.AddWithValue("@ListName", request.ListName.Trim());
            cmd.Parameters.AddWithValue("@List_Behaviour_ID", 1);
            cmd.Parameters.AddWithValue("@List_ItemType_ID", 0);

            var result = await cmd.ExecuteScalarAsync();
            if (result == null)
                return Ok(new { success = false, message = "List creation failed." });

            long newListId = Convert.ToInt64(result);
            return Ok(new { success = true, listId = newListId, message = "List created" });
        }
        catch
        {
            // SP doesn't exist — use self-discovering direct INSERT.
            // Queries INFORMATION_SCHEMA to find all NOT NULL / no-default columns
            // beyond those we supply manually, then copies sample values from an existing row.
            try
            {
                using var conn2 = _db.GetConnection();
                await conn2.OpenAsync();

                // Columns we always supply ourselves
                var manualCols = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "List_ID", "List_Name", "UserID_ListID",
                    "Created_Date", "LastUsed_Date",
                    "List_Is_Deleted", "List_is_Active", "List_Sequence"
                };

                // Discover any extra NOT NULL / no-default columns the table has
                var extraCols = new List<string>();
                using (var sc = new SqlCommand(@"
                    SELECT COLUMN_NAME
                    FROM INFORMATION_SCHEMA.COLUMNS
                    WHERE TABLE_SCHEMA = 'dbo'
                      AND TABLE_NAME   = 'Tbl_List_User'
                      AND IS_NULLABLE  = 'NO'
                      AND COLUMN_DEFAULT IS NULL
                    ORDER BY ORDINAL_POSITION", conn2))
                using (var sr = await sc.ExecuteReaderAsync())
                    while (await sr.ReadAsync())
                    {
                        var col = sr.GetString(0);
                        if (!manualCols.Contains(col)) extraCols.Add(col);
                    }

                // Get next List_ID and List_Sequence
                long newListId = 200001; long seqId = 1;
                using (var mc = new SqlCommand(
                    "SELECT ISNULL(MAX(List_ID),200000)+1, ISNULL(MAX(List_Sequence),0)+1 FROM dbo.Tbl_List_User", conn2))
                using (var mr = await mc.ExecuteReaderAsync())
                    if (await mr.ReadAsync()) { newListId = Convert.ToInt64(mr[0]); seqId = Convert.ToInt64(mr[1]); }

                // Copy values for extra columns from the user's most recent list row
                var extraVals = new List<object>();
                if (extraCols.Count > 0)
                {
                    var sel = string.Join(",", extraCols.Select(c => $"[{c}]"));
                    using var rc = new SqlCommand(
                        $"SELECT TOP 1 {sel} FROM dbo.Tbl_List_User WHERE UserID_ListID=@uid ORDER BY List_ID DESC", conn2);
                    rc.Parameters.AddWithValue("@uid", request.UserId);
                    using var rr = await rc.ExecuteReaderAsync();
                    if (await rr.ReadAsync())
                        for (int i = 0; i < extraCols.Count; i++)
                            // If the existing row has null (e.g. column added WITH NOCHECK), use 1 as safe default
                            extraVals.Add(rr.IsDBNull(i) ? (object)1 : rr.GetValue(i));
                    else
                        // No existing row — fall back to integer 1 for each unknown column
                        extraVals.AddRange(Enumerable.Repeat<object>(1, extraCols.Count));
                }

                // Build the INSERT dynamically
                var allCols = new List<string>
                {
                    "List_ID", "List_Name", "UserID_ListID",
                    "Created_Date", "LastUsed_Date",
                    "List_Is_Deleted", "List_is_Active", "List_Sequence"
                };
                allCols.AddRange(extraCols);

                var pNames    = allCols.Select((_, i) => $"@p{i}").ToList();
                var colList   = string.Join(",", allCols.Select(c => $"[{c}]"));
                var paramList = string.Join(",", pNames);
                var insertSql = $"INSERT INTO dbo.Tbl_List_User ({colList}) VALUES ({paramList})";

                using var ins = new SqlCommand(insertSql, conn2);
                ins.Parameters.AddWithValue("@p0", newListId);
                ins.Parameters.AddWithValue("@p1", request.ListName.Trim());
                ins.Parameters.AddWithValue("@p2", request.UserId);
                ins.Parameters.AddWithValue("@p3", DateTime.Now);
                ins.Parameters.AddWithValue("@p4", DateTime.Now);
                ins.Parameters.AddWithValue("@p5", 0);
                ins.Parameters.AddWithValue("@p6", 1);
                ins.Parameters.AddWithValue("@p7", seqId);
                for (int i = 0; i < extraVals.Count; i++)
                    ins.Parameters.AddWithValue($"@p{8 + i}", extraVals[i]);

                await ins.ExecuteNonQueryAsync();
                return Ok(new { success = true, listId = newListId, message = "List created" });
            }
            catch (Exception ex2)
            {
                return Ok(new { success = false, message = ex2.Message });
            }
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

            using var cmd = new SqlCommand(@"
                UPDATE dbo.Tbl_List_User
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
