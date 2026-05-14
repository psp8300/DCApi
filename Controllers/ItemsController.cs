using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using DClutterAPI.Models;
using DClutterAPI.Services;

namespace DClutterAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ItemsController : ControllerBase
{
    private readonly DatabaseService _db;

    public ItemsController(DatabaseService db) => _db = db;

    [HttpGet("{userId}")]
    public async Task<ActionResult<ItemsResponse>> GetItems(
        int userId,
        [FromQuery] string? search = null,
        [FromQuery] long? itemTypeId = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        try
        {
            using var conn = _db.GetConnection();
            await conn.OpenAsync();

            var whereClause = @"
                i.ItemID_UserID = @userId
                AND (i.Item_IsDeleted = 0 OR i.Item_IsDeleted IS NULL)
                AND (i.Item_IsActive = 1 OR i.Item_IsActive IS NULL)";

            if (!string.IsNullOrWhiteSpace(search))
                whereClause += " AND (i.Item_Description LIKE @search OR i.Item_ShortDescription LIKE @search)";

            if (itemTypeId.HasValue)
                whereClause += " AND i.ItemTypeID = @itemTypeId";

            var countSql = $"SELECT COUNT(*) FROM dbo.Tbl_Item_User i WHERE {whereClause}";
            using var countCmd = new SqlCommand(countSql, conn);
            countCmd.Parameters.AddWithValue("@userId", userId);
            if (!string.IsNullOrWhiteSpace(search))
                countCmd.Parameters.AddWithValue("@search", $"%{search}%");
            if (itemTypeId.HasValue)
                countCmd.Parameters.AddWithValue("@itemTypeId", itemTypeId.Value);

            var totalCount = (int)(await countCmd.ExecuteScalarAsync() ?? 0);

            var offset = (page - 1) * pageSize;
            var dataSql = $@"
                SELECT i.ItemID,
                       ISNULL(i.Item_ShortDescription, '') AS Item_ShortDescription,
                       ISNULL(i.Item_Description, '')      AS Item_Description,
                       i.ItemTypeID,
                       ISNULL(t.ItemType, 'Unknown')       AS ItemTypeName,
                       ISNULL(i.Item_IsActive, 0)          AS Item_IsActive,
                       i.Item_CreatedDate,
                       i.Item_LastUpdatedDate
                FROM dbo.Tbl_Item_User i
                LEFT JOIN dbo.Tbl_ItemType_User t
                       ON i.ItemTypeID = t.ItemType_ID
                      AND i.ItemID_UserID = t.UserID_ItemTypeID
                WHERE {whereClause}
                ORDER BY i.Item_LastUpdatedDate DESC, i.Item_CreatedDate DESC
                OFFSET {offset} ROWS FETCH NEXT {pageSize} ROWS ONLY";

            using var cmd = new SqlCommand(dataSql, conn);
            cmd.Parameters.AddWithValue("@userId", userId);
            if (!string.IsNullOrWhiteSpace(search))
                cmd.Parameters.AddWithValue("@search", $"%{search}%");
            if (itemTypeId.HasValue)
                cmd.Parameters.AddWithValue("@itemTypeId", itemTypeId.Value);

            var items = new List<ItemModel>();
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                items.Add(new ItemModel
                {
                    ItemId           = Convert.ToInt64(reader["ItemID"]),
                    ShortDescription = reader["Item_ShortDescription"].ToString() ?? "",
                    Description      = reader["Item_Description"].ToString() ?? "",
                    ItemTypeId       = reader["ItemTypeID"] == DBNull.Value ? null : Convert.ToInt64(reader["ItemTypeID"]),
                    ItemTypeName     = reader["ItemTypeName"].ToString() ?? "",
                    IsActive         = Convert.ToBoolean(reader["Item_IsActive"]),
                    CreatedDate      = reader["Item_CreatedDate"] == DBNull.Value ? null : Convert.ToDateTime(reader["Item_CreatedDate"]),
                    LastUpdatedDate  = reader["Item_LastUpdatedDate"] == DBNull.Value ? null : Convert.ToDateTime(reader["Item_LastUpdatedDate"])
                });
            }

            return Ok(new ItemsResponse { Success = true, Items = items, TotalCount = totalCount });
        }
        catch (Exception ex)
        {
            return Ok(new ItemsResponse { Success = false, Message = ex.Message });
        }
    }

    [HttpGet("{userId}/phones/{contactItemId}")]
    public async Task<ActionResult> GetContactPhones(int userId, long contactItemId)
    {
        try
        {
            using var conn = _db.GetConnection();
            await conn.OpenAsync();

            using var cmd = new SqlCommand(@"
                SELECT PhoneNumberID, PhoneNumber, PhoneNumber_IsWork, PhoneNumber_IsPrimary
                FROM dbo.Tbl_ItemExt_Resource_PhoneNumber_User
                WHERE ItemID = @itemId AND ItemID_UserID = @userId
                  AND (PhoneNumber_IsActive = 1 OR PhoneNumber_IsActive IS NULL)
                ORDER BY PhoneNumber_IsPrimary DESC, PhoneNumber_IsWork ASC", conn);

            cmd.Parameters.AddWithValue("@itemId", contactItemId);
            cmd.Parameters.AddWithValue("@userId", userId);

            var phones = new List<object>();
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                phones.Add(new
                {
                    phoneNumberId = Convert.ToInt64(reader["PhoneNumberID"]),
                    phoneNumber   = reader["PhoneNumber"].ToString(),
                    isWork        = reader["PhoneNumber_IsWork"] != DBNull.Value && Convert.ToBoolean(reader["PhoneNumber_IsWork"]),
                    isPrimary     = reader["PhoneNumber_IsPrimary"] != DBNull.Value && Convert.ToBoolean(reader["PhoneNumber_IsPrimary"])
                });
            }

            return Ok(new { success = true, phones });
        }
        catch (Exception ex)
        {
            return Ok(new { success = false, message = ex.Message });
        }
    }

    [HttpGet("{userId}/contacts")]
    public async Task<ActionResult> GetContacts(int userId, [FromQuery] string? search = null)
    {
        try
        {
            using var conn = _db.GetConnection();
            await conn.OpenAsync();

            var where = "i.ItemID_UserID = @userId AND i.ItemTypeID = 3 AND (i.Item_IsDeleted = 0 OR i.Item_IsDeleted IS NULL)";
            if (!string.IsNullOrWhiteSpace(search))
                where += " AND i.Item_Description LIKE @search";

            using var cmd = new SqlCommand($@"
                SELECT TOP 100
                    i.ItemID,
                    ISNULL(i.Item_Description, '') AS Name,
                    p.PhoneNumberID,
                    ISNULL(p.PhoneNumber, '') AS PhoneNumber
                FROM dbo.Tbl_Item_User i
                LEFT JOIN dbo.Tbl_ItemExt_Resource_PhoneNumber_User p
                       ON p.ItemID = i.ItemID AND p.ItemID_UserID = i.ItemID_UserID
                      AND p.PhoneNumber_IsActive = 1
                WHERE {where}
                ORDER BY i.Item_Description", conn);

            cmd.Parameters.AddWithValue("@userId", userId);
            if (!string.IsNullOrWhiteSpace(search))
                cmd.Parameters.AddWithValue("@search", $"%{search}%");

            var contacts = new List<ContactModel>();
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                contacts.Add(new ContactModel
                {
                    ItemId       = Convert.ToInt64(reader["ItemID"]),
                    Name         = reader["Name"].ToString() ?? "",
                    PhoneNumberId = reader["PhoneNumberID"] == DBNull.Value ? null : Convert.ToInt64(reader["PhoneNumberID"]),
                    PhoneNumber  = reader["PhoneNumber"].ToString() ?? ""
                });
            }

            return Ok(new { success = true, contacts });
        }
        catch (Exception ex)
        {
            return Ok(new { success = false, message = ex.Message });
        }
    }

    [HttpPost]
    public async Task<ActionResult<CreateItemResponse>> CreateItem([FromBody] CreateItemRequest req)
    {
        try
        {
            using var conn = _db.GetConnection();
            await conn.OpenAsync();
            using var tx = conn.BeginTransaction();

            // Get next ItemID
            var maxIdCmd = new SqlCommand("SELECT ISNULL(MAX(ItemID), 0) + 1 FROM dbo.Tbl_Item_User", conn, tx);
            var newItemId = Convert.ToInt64(await maxIdCmd.ExecuteScalarAsync());

            var now = DateTime.Now;

            // Insert base item
            var insertCmd = new SqlCommand(@"
                INSERT INTO dbo.Tbl_Item_User
                    (ItemID, ItemID_UserID, Item_Description, ItemTypeID, ItemTypeVariantID,
                     Item_IsActive, Item_IsDeleted, Item_CreatedDate, Item_LastUpdatedDate)
                VALUES
                    (@itemId, @userId, @desc, @typeId, @variantId,
                     1, 0, @now, @now)", conn, tx);

            insertCmd.Parameters.AddWithValue("@itemId", newItemId);
            insertCmd.Parameters.AddWithValue("@userId", req.UserId);
            insertCmd.Parameters.AddWithValue("@desc", req.Description);
            insertCmd.Parameters.AddWithValue("@typeId", req.ItemTypeId);
            insertCmd.Parameters.AddWithValue("@variantId", req.VariantId);
            insertCmd.Parameters.AddWithValue("@now", now);
            await insertCmd.ExecuteNonQueryAsync();

            // Variant 1 = Phone Call
            if (req.VariantId == 1 && req.PhoneNumberId.HasValue)
            {
                var maxPcCmd = new SqlCommand("SELECT ISNULL(MAX(PhoneCallID), 0) + 1 FROM dbo.Tbl_ItemExt_Activity_PhoneCall_User", conn, tx);
                var newPcId = Convert.ToInt64(await maxPcCmd.ExecuteScalarAsync());

                var pcCmd = new SqlCommand(@"
                    INSERT INTO dbo.Tbl_ItemExt_Activity_PhoneCall_User
                        (PhoneCallID, PhoneCallID_UserID, ItemID, ItemID_UserID,
                         PhoneNumberID, PhoneNumberID_UserID, PhoneCall_CreatedDate, PhoneCall_LastUpdatedDate)
                    VALUES (@id, @uid, @itemId, @uid, @phoneId, @uid, @now, @now)", conn, tx);

                pcCmd.Parameters.AddWithValue("@id", newPcId);
                pcCmd.Parameters.AddWithValue("@uid", req.UserId);
                pcCmd.Parameters.AddWithValue("@itemId", newItemId);
                pcCmd.Parameters.AddWithValue("@phoneId", req.PhoneNumberId.Value);
                pcCmd.Parameters.AddWithValue("@now", now);
                await pcCmd.ExecuteNonQueryAsync();
            }

            // Variant 5 = Online Meeting
            if (req.VariantId == 5)
            {
                var maxMtgCmd = new SqlCommand("SELECT ISNULL(MAX(MeetingID), 0) + 1 FROM dbo.Tbl_ItemExt_Activity_OnlineMeeting_User", conn, tx);
                var newMtgId = Convert.ToInt64(await maxMtgCmd.ExecuteScalarAsync());

                var mtgCmd = new SqlCommand(@"
                    INSERT INTO dbo.Tbl_ItemExt_Activity_OnlineMeeting_User
                        (MeetingID, MeetingID_UserID, ItemID, ItemID_UserID,
                         Meeting_Platform, Meeting_Link, Meeting_IDNumber, Meeting_Password,
                         Meeting_CreatedDate, Meeting_LastUpdatedDate)
                    VALUES (@id, @uid, @itemId, @uid,
                            @platform, @link, @mtgid, @pwd, @now, @now)", conn, tx);

                mtgCmd.Parameters.AddWithValue("@id", newMtgId);
                mtgCmd.Parameters.AddWithValue("@uid", req.UserId);
                mtgCmd.Parameters.AddWithValue("@itemId", newItemId);
                mtgCmd.Parameters.AddWithValue("@platform", (object?)req.MeetingPlatform ?? DBNull.Value);
                mtgCmd.Parameters.AddWithValue("@link", (object?)req.MeetingLink ?? DBNull.Value);
                mtgCmd.Parameters.AddWithValue("@mtgid", (object?)req.MeetingIdNumber ?? DBNull.Value);
                mtgCmd.Parameters.AddWithValue("@pwd", (object?)req.MeetingPassword ?? DBNull.Value);
                mtgCmd.Parameters.AddWithValue("@now", now);
                await mtgCmd.ExecuteNonQueryAsync();
            }

            // Save schedule if provided (Activity types)
            if (req.ScheduleFrom.HasValue)
            {
                var maxSchCmd = new SqlCommand("SELECT ISNULL(MAX(ActivityScheduleID), 0) + 1 FROM dbo.Tbl_ItemExt_Activity_Schedule_User", conn, tx);
                var newSchId = Convert.ToInt64(await maxSchCmd.ExecuteScalarAsync());

                var schCmd = new SqlCommand(@"
                    INSERT INTO dbo.Tbl_ItemExt_Activity_Schedule_User
                        (ActivityScheduleID, ActivityScheduleID_UserID, ItemID, ItemID_UserID,
                         Schedule_FromDateTime, Schedule_ToDateTime,
                         Schedule_IsFullDayEvent, Schedule_IsRange, Schedule_IsTimePresent,
                         Schedule_CreatedDate, Schedule_LastUpdatedDate)
                    VALUES (@id, @uid, @itemId, @uid,
                            @from, @to,
                            @fullDay, @isRange, @timePresent,
                            @now, @now)", conn, tx);

                schCmd.Parameters.AddWithValue("@id", newSchId);
                schCmd.Parameters.AddWithValue("@uid", req.UserId);
                schCmd.Parameters.AddWithValue("@itemId", newItemId);
                schCmd.Parameters.AddWithValue("@from", req.ScheduleFrom.Value);
                schCmd.Parameters.AddWithValue("@to", (object?)(req.ScheduleTo ?? req.ScheduleFrom) ?? DBNull.Value);
                schCmd.Parameters.AddWithValue("@fullDay", req.IsFullDay);
                schCmd.Parameters.AddWithValue("@isRange", req.ScheduleTo.HasValue && req.ScheduleTo != req.ScheduleFrom);
                schCmd.Parameters.AddWithValue("@timePresent", !req.IsFullDay);
                schCmd.Parameters.AddWithValue("@now", now);
                await schCmd.ExecuteNonQueryAsync();
            }

            // Note (ItemTypeId = 6)
            if (req.ItemTypeId == 6 && !string.IsNullOrWhiteSpace(req.NoteContent))
            {
                var maxNoteCmd = new SqlCommand("SELECT ISNULL(MAX(NoteID), 0) + 1 FROM dbo.Tbl_ItemExt_Generic_Note_User", conn, tx);
                var newNoteId = Convert.ToInt64(await maxNoteCmd.ExecuteScalarAsync());

                // Combine title + content into Notes column (table has no separate title column)
                var noteText = string.IsNullOrWhiteSpace(req.NoteTitle)
                    ? req.NoteContent
                    : $"{req.NoteTitle}\n\n{req.NoteContent}";

                var noteCmd = new SqlCommand(@"
                    INSERT INTO dbo.Tbl_ItemExt_Generic_Note_User
                        (NoteID, NoteID_UserID, ItemID, ItemID_UserID,
                         Notes, Note_CreatedDate, Note_LastUpdatedDate)
                    VALUES (@id, @uid, @itemId, @uid,
                            @notes, @now, @now)", conn, tx);

                noteCmd.Parameters.AddWithValue("@id", newNoteId);
                noteCmd.Parameters.AddWithValue("@uid", req.UserId);
                noteCmd.Parameters.AddWithValue("@itemId", newItemId);
                noteCmd.Parameters.AddWithValue("@notes", noteText);
                noteCmd.Parameters.AddWithValue("@now", now);
                await noteCmd.ExecuteNonQueryAsync();
            }

            // HyperLink (ItemTypeId = 7)
            if (req.ItemTypeId == 7 && !string.IsNullOrWhiteSpace(req.HyperlinkUrl))
            {
                var maxHlCmd = new SqlCommand("SELECT ISNULL(MAX(HyperLinkID), 0) + 1 FROM dbo.Tbl_ItemExt_Resource_Hyperlink_User", conn, tx);
                var newHlId = Convert.ToInt64(await maxHlCmd.ExecuteScalarAsync());

                var hlCmd = new SqlCommand(@"
                    INSERT INTO dbo.Tbl_ItemExt_Resource_Hyperlink_User
                        (HyperLinkID, HyperLinkID_UserID, ItemID, ItemID_UserID,
                         Hyperlink_URL, Hyperlink_Description,
                         Hyperlink_CreatedDate, Hyperlink_LastUpdatedDate)
                    VALUES (@id, @uid, @itemId, @uid,
                            @url, @desc, @now, @now)", conn, tx);

                hlCmd.Parameters.AddWithValue("@id", newHlId);
                hlCmd.Parameters.AddWithValue("@uid", req.UserId);
                hlCmd.Parameters.AddWithValue("@itemId", newItemId);
                hlCmd.Parameters.AddWithValue("@url", req.HyperlinkUrl);
                hlCmd.Parameters.AddWithValue("@desc", (object?)req.HyperlinkDescription ?? DBNull.Value);
                hlCmd.Parameters.AddWithValue("@now", now);
                await hlCmd.ExecuteNonQueryAsync();
            }

            // Contact (ItemTypeId = 3) — write contact ext + optional phone + optional email
            if (req.ItemTypeId == 3)
            {
                var maxCtCmd = new SqlCommand("SELECT ISNULL(MAX(ContactID), 0) + 1 FROM dbo.Tbl_ItemExt_Resource_Contact_User", conn, tx);
                var newCtId = Convert.ToInt64(await maxCtCmd.ExecuteScalarAsync());

                var ctCmd = new SqlCommand(@"
                    INSERT INTO dbo.Tbl_ItemExt_Resource_Contact_User
                        (ContactID, ContactID_UserID, ItemID, ItemID_UserID,
                         Contact_IsEmergencyContact, Contact_IsPersonal,
                         Contact_CreatedDate, Contact_LastUpdatedDate)
                    VALUES (@id, @uid, @itemId, @uid,
                            @isEmergency, @isPersonal, @now, @now)", conn, tx);

                ctCmd.Parameters.AddWithValue("@id", newCtId);
                ctCmd.Parameters.AddWithValue("@uid", req.UserId);
                ctCmd.Parameters.AddWithValue("@itemId", newItemId);
                ctCmd.Parameters.AddWithValue("@isEmergency", req.ContactIsEmergency);
                ctCmd.Parameters.AddWithValue("@isPersonal", req.ContactIsPersonal);
                ctCmd.Parameters.AddWithValue("@now", now);
                await ctCmd.ExecuteNonQueryAsync();

                // Optional phone number
                if (!string.IsNullOrWhiteSpace(req.ContactPhone))
                {
                    var maxPhCmd = new SqlCommand("SELECT ISNULL(MAX(PhoneNumberID), 0) + 1 FROM dbo.Tbl_ItemExt_Resource_PhoneNumber_User", conn, tx);
                    var newPhId = Convert.ToInt64(await maxPhCmd.ExecuteScalarAsync());

                    var phCmd = new SqlCommand(@"
                        INSERT INTO dbo.Tbl_ItemExt_Resource_PhoneNumber_User
                            (PhoneNumberID, PhoneNumberID_UserID, ItemID, ItemID_UserID,
                             PhoneNumber, CountryID, PhoneNumber_IsPrimary, PhoneNumber_IsWork,
                             PhoneNumber_IsActive,
                             PhoneNumber_CreatedDate, PhoneNumber_LastUpdatedDate)
                        VALUES (@id, @uid, @itemId, @uid,
                                @phone, 1, @isPrimary, @isWork, 1, @now, @now)", conn, tx);

                    phCmd.Parameters.AddWithValue("@id", newPhId);
                    phCmd.Parameters.AddWithValue("@uid", req.UserId);
                    phCmd.Parameters.AddWithValue("@itemId", newItemId);
                    phCmd.Parameters.AddWithValue("@phone", req.ContactPhone);
                    phCmd.Parameters.AddWithValue("@isPrimary", req.ContactPhoneIsPrimary);
                    phCmd.Parameters.AddWithValue("@isWork", req.ContactPhoneIsWork);
                    phCmd.Parameters.AddWithValue("@now", now);
                    await phCmd.ExecuteNonQueryAsync();
                }

                // Optional email
                if (!string.IsNullOrWhiteSpace(req.ContactEmail))
                {
                    var maxEmCmd = new SqlCommand("SELECT ISNULL(MAX(EmailID), 0) + 1 FROM dbo.Tbl_ItemExt_Resource_Email_User", conn, tx);
                    var newEmId = Convert.ToInt64(await maxEmCmd.ExecuteScalarAsync());

                    var emCmd = new SqlCommand(@"
                        INSERT INTO dbo.Tbl_ItemExt_Resource_Email_User
                            (EmailID, EmailID_UserID, ItemID, ItemID_UserID,
                             Email_Address, Email_IsPrimary, Email_Sequence, Email_IsActive, Email_IsWork,
                             Email_CreatedDate, Email_LastUpdatedDate)
                        VALUES (@id, @uid, @itemId, @uid,
                                @email, @isPrimary, 1, 1, @isWork, @now, @now)", conn, tx);

                    emCmd.Parameters.AddWithValue("@id", newEmId);
                    emCmd.Parameters.AddWithValue("@uid", req.UserId);
                    emCmd.Parameters.AddWithValue("@itemId", newItemId);
                    emCmd.Parameters.AddWithValue("@email", req.ContactEmail);
                    emCmd.Parameters.AddWithValue("@isPrimary", true);
                    emCmd.Parameters.AddWithValue("@isWork", req.ContactEmailIsWork);
                    emCmd.Parameters.AddWithValue("@now", now);
                    await emCmd.ExecuteNonQueryAsync();
                }
            }

            // Credentials (ItemTypeId = 5)
            if (req.ItemTypeId == 5)
            {
                var maxCrCmd = new SqlCommand("SELECT ISNULL(MAX(CredentialID), 0) + 1 FROM dbo.Tbl_ItemExt_Resource_Credential_User", conn, tx);
                var newCrId = Convert.ToInt64(await maxCrCmd.ExecuteScalarAsync());

                var crCmd = new SqlCommand(@"
                    INSERT INTO dbo.Tbl_ItemExt_Resource_Credential_User
                        (CredentialID, CredentialID_UserID, ItemID, ItemID_UserID,
                         Username, Password_Encrypted, Email, PIN_Encrypted, MobileNumber,
                         Credential_CreatedDate, Credential_LastUpdatedDate)
                    VALUES (@id, @uid, @itemId, @uid,
                            @user, @pwd, @email, @pin, @mobile, @now, @now)", conn, tx);

                // Password_Encrypted, Email, PIN_Encrypted are all varbinary — store as UTF-8 bytes locally
                static byte[]? ToBytes(string? s) =>
                    string.IsNullOrEmpty(s) ? null : System.Text.Encoding.UTF8.GetBytes(s);

                crCmd.Parameters.AddWithValue("@id", newCrId);
                crCmd.Parameters.AddWithValue("@uid", req.UserId);
                crCmd.Parameters.AddWithValue("@itemId", newItemId);
                crCmd.Parameters.AddWithValue("@user", (object?)req.CredUsername ?? DBNull.Value);
                crCmd.Parameters.Add("@pwd",   System.Data.SqlDbType.VarBinary, -1).Value = (object?)ToBytes(req.CredPassword) ?? DBNull.Value;
                crCmd.Parameters.Add("@email", System.Data.SqlDbType.VarBinary, -1).Value = (object?)ToBytes(req.CredEmail)    ?? DBNull.Value;
                crCmd.Parameters.Add("@pin",   System.Data.SqlDbType.VarBinary, -1).Value = (object?)ToBytes(req.CredPin)      ?? DBNull.Value;
                crCmd.Parameters.AddWithValue("@mobile", (object?)req.CredMobile ?? DBNull.Value);
                crCmd.Parameters.AddWithValue("@now", now);
                await crCmd.ExecuteNonQueryAsync();
            }

            // Entity (ItemTypeId = 8)
            if (req.ItemTypeId == 8)
            {
                var maxEntCmd = new SqlCommand("SELECT ISNULL(MAX(EntityID), 0) + 1 FROM dbo.Tbl_ItemExt_Resource_Entity_User", conn, tx);
                var newEntId = Convert.ToInt64(await maxEntCmd.ExecuteScalarAsync());

                var entCmd = new SqlCommand(@"
                    INSERT INTO dbo.Tbl_ItemExt_Resource_Entity_User
                        (EntityID, EntityID_UserID, ItemID, ItemID_UserID,
                         Website_URL, Availability_Hours,
                         Entity_CreatedDate, Entity_LastUpdatedDate)
                    VALUES (@id, @uid, @itemId, @uid,
                            @website, @hours, @now, @now)", conn, tx);

                entCmd.Parameters.AddWithValue("@id", newEntId);
                entCmd.Parameters.AddWithValue("@uid", req.UserId);
                entCmd.Parameters.AddWithValue("@itemId", newItemId);
                entCmd.Parameters.AddWithValue("@website", (object?)req.EntityWebsiteUrl ?? DBNull.Value);
                entCmd.Parameters.AddWithValue("@hours", (object?)req.EntityAvailabilityHours ?? DBNull.Value);
                entCmd.Parameters.AddWithValue("@now", now);
                await entCmd.ExecuteNonQueryAsync();
            }

            // Location (ItemTypeId = 9, Variant 30)
            if (req.ItemTypeId == 9 && req.VariantId == 30)
            {
                var maxLocCmd = new SqlCommand("SELECT ISNULL(MAX(LocationID), 0) + 1 FROM dbo.Tbl_ItemExt_Resource_Location_User", conn, tx);
                var newLocId = Convert.ToInt64(await maxLocCmd.ExecuteScalarAsync());

                var locCmd = new SqlCommand(@"
                    INSERT INTO dbo.Tbl_ItemExt_Resource_Location_User
                        (LocationID, LocationID_UserID, ItemID, ItemID_UserID,
                         Location_MapsLink, Location_Latitude, Location_Longitude,
                         Location_Directions, Location_Keywords,
                         Location_CreatedDate, Location_LastUpDatedDate)
                    VALUES (@id, @uid, @itemId, @uid,
                            @maps, @lat, @lng, @dir, @kw, @now, @now)", conn, tx);

                locCmd.Parameters.AddWithValue("@id", newLocId);
                locCmd.Parameters.AddWithValue("@uid", req.UserId);
                locCmd.Parameters.AddWithValue("@itemId", newItemId);
                locCmd.Parameters.AddWithValue("@maps", (object?)req.LocationMapsLink ?? DBNull.Value);
                locCmd.Parameters.AddWithValue("@lat", (object?)req.LocationLatitude ?? DBNull.Value);
                locCmd.Parameters.AddWithValue("@lng", (object?)req.LocationLongitude ?? DBNull.Value);
                locCmd.Parameters.AddWithValue("@dir", (object?)req.LocationDirections ?? DBNull.Value);
                locCmd.Parameters.AddWithValue("@kw", (object?)req.LocationKeywords ?? DBNull.Value);
                locCmd.Parameters.AddWithValue("@now", now);
                await locCmd.ExecuteNonQueryAsync();
            }

            // Address (ItemTypeId = 9, Variant 35)
            if (req.ItemTypeId == 9 && req.VariantId == 35)
            {
                var maxAdrCmd = new SqlCommand("SELECT ISNULL(MAX(AddressID), 0) + 1 FROM dbo.Tbl_ItemExt_Resource_Address_User", conn, tx);
                var newAdrId = Convert.ToInt64(await maxAdrCmd.ExecuteScalarAsync());

                var adrCmd = new SqlCommand(@"
                    INSERT INTO dbo.Tbl_ItemExt_Resource_Address_User
                        (AddressID, AddressID_UserID, ItemID, ItemID_UserID,
                         HouseFlat_Number, BuildingName, Area, Street,
                         City, State, PostalCode, Country,
                         Address_IsPrimary, Address_IsActive, Address_Sequence,
                         Address_CreatedDate, Address_LastUpdatedDate)
                    VALUES (@id, @uid, @itemId, @uid,
                            @house, @bldg, @area, @street,
                            @city, @state, @postal, @country,
                            1, 1, 1, @now, @now)", conn, tx);

                adrCmd.Parameters.AddWithValue("@id", newAdrId);
                adrCmd.Parameters.AddWithValue("@uid", req.UserId);
                adrCmd.Parameters.AddWithValue("@itemId", newItemId);
                adrCmd.Parameters.AddWithValue("@house", (object?)req.AddressHouseFlat ?? DBNull.Value);
                adrCmd.Parameters.AddWithValue("@bldg", (object?)req.AddressBuilding ?? DBNull.Value);
                adrCmd.Parameters.AddWithValue("@area", (object?)req.AddressArea ?? DBNull.Value);
                adrCmd.Parameters.AddWithValue("@street", (object?)req.AddressStreet ?? DBNull.Value);
                adrCmd.Parameters.AddWithValue("@city", (object?)req.AddressCity ?? DBNull.Value);
                adrCmd.Parameters.AddWithValue("@state", (object?)req.AddressState ?? DBNull.Value);
                adrCmd.Parameters.AddWithValue("@postal", (object?)req.AddressPostalCode ?? DBNull.Value);
                adrCmd.Parameters.AddWithValue("@country", (object?)req.AddressCountry ?? DBNull.Value);
                adrCmd.Parameters.AddWithValue("@now", now);
                await adrCmd.ExecuteNonQueryAsync();
            }

            tx.Commit();
            return Ok(new CreateItemResponse { Success = true, ItemId = newItemId });
        }
        catch (Exception ex)
        {
            return Ok(new CreateItemResponse { Success = false, Message = ex.Message });
        }
    }

    [HttpGet("countries")]
    public async Task<ActionResult> GetCountries()
    {
        try
        {
            using var conn = _db.GetConnection();
            await conn.OpenAsync();
            using var cmd = new SqlCommand("SELECT DISTINCT TOP 5 CountryID FROM dbo.Tbl_ItemExt_Resource_PhoneNumber_User", conn);
            var rows = new List<object>();
            using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync()) rows.Add(new { countryId = r[0] == DBNull.Value ? 0 : Convert.ToInt64(r[0]) });
            return Ok(new { success = true, countries = rows });
        }
        catch (Exception ex) { return Ok(new { success = false, message = ex.Message }); }
    }

    [HttpGet("schema/{tableName}")]
    public async Task<ActionResult> GetTableSchema(string tableName)
    {
        try
        {
            using var conn = _db.GetConnection();
            await conn.OpenAsync();
            using var cmd = new SqlCommand(
                "SELECT COLUMN_NAME, DATA_TYPE FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = @t ORDER BY ORDINAL_POSITION", conn);
            cmd.Parameters.AddWithValue("@t", tableName);
            var cols = new List<object>();
            using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync()) cols.Add(new { col = r[0].ToString(), type = r[1].ToString() });
            return Ok(new { success = true, cols });
        }
        catch (Exception ex) { return Ok(new { success = false, message = ex.Message }); }
    }

    [HttpGet("{userId}/variants")]
    public async Task<ActionResult> GetVariants(int userId)
    {
        try
        {
            using var conn = _db.GetConnection();
            await conn.OpenAsync();

            using var cmd = new SqlCommand(@"
                SELECT v.ItemType_Variant_ID, v.Variant_Name,
                       v.ItemType_ID, t.ItemType
                FROM dbo.Tbl_ItemType_Variant_User v
                INNER JOIN dbo.Tbl_ItemType_User t
                        ON t.ItemType_ID = v.ItemType_ID
                       AND t.UserID_ItemTypeID = v.UserID_ItemType_VariantID
                WHERE v.UserID_ItemType_VariantID = @userId
                  AND (v.Variant_IsActive = 1 OR v.Variant_IsActive IS NULL)
                  AND (v.Variant_IsDeleted = 0 OR v.Variant_IsDeleted IS NULL)
                ORDER BY v.ItemType_ID, v.ItemType_Variant_ID", conn);

            cmd.Parameters.AddWithValue("@userId", userId);

            var variants = new List<object>();
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                variants.Add(new
                {
                    variantId   = Convert.ToInt64(reader["ItemType_Variant_ID"]),
                    variantName = reader["Variant_Name"].ToString(),
                    itemTypeId  = Convert.ToInt64(reader["ItemType_ID"]),
                    itemType    = reader["ItemType"].ToString()
                });
            }
            return Ok(new { success = true, variants });
        }
        catch (Exception ex)
        {
            return Ok(new { success = false, message = ex.Message });
        }
    }

    [HttpGet("{userId}/types")]
    public async Task<ActionResult> GetItemTypes(int userId)
    {
        try
        {
            using var conn = _db.GetConnection();
            await conn.OpenAsync();

            using var cmd = new SqlCommand(@"
                SELECT DISTINCT t.ItemType_ID, t.ItemType,
                       COUNT(i.ItemID) AS ItemCount
                FROM dbo.Tbl_ItemType_User t
                INNER JOIN dbo.Tbl_Item_User i
                        ON i.ItemTypeID = t.ItemType_ID
                       AND i.ItemID_UserID = t.UserID_ItemTypeID
                WHERE t.UserID_ItemTypeID = @userId
                  AND t.ItemType_isActive = 1
                  AND (i.Item_IsDeleted = 0 OR i.Item_IsDeleted IS NULL)
                GROUP BY t.ItemType_ID, t.ItemType
                ORDER BY ItemCount DESC", conn);

            cmd.Parameters.AddWithValue("@userId", userId);

            var types = new List<object>();
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                types.Add(new
                {
                    itemTypeId = Convert.ToInt64(reader["ItemType_ID"]),
                    itemType = reader["ItemType"].ToString(),
                    count = Convert.ToInt32(reader["ItemCount"])
                });
            }

            return Ok(new { success = true, types });
        }
        catch (Exception ex)
        {
            return Ok(new { success = false, message = ex.Message });
        }
    }
}
