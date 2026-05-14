namespace DClutterAPI.Models;

public class ContactModel
{
    public long ItemId { get; set; }
    public string Name { get; set; } = "";
    public long? PhoneNumberId { get; set; }
    public string PhoneNumber { get; set; } = "";
}

public class CreateItemRequest
{
    public int UserId { get; set; }
    public int ItemTypeId { get; set; } = 1;
    public long VariantId { get; set; }
    public string Description { get; set; } = "";
    // Activity – contact/phone
    public long? ContactItemId { get; set; }
    public long? PhoneNumberId { get; set; }
    // Activity – online meeting
    public string? MeetingPlatform { get; set; }
    public string? MeetingLink { get; set; }
    public string? MeetingIdNumber { get; set; }
    public string? MeetingPassword { get; set; }
    // Activity – schedule
    public DateTime? ScheduleFrom { get; set; }
    public DateTime? ScheduleTo { get; set; }
    public bool IsFullDay { get; set; }
    // Note (itemTypeId=6)
    public string? NoteTitle { get; set; }
    public string? NoteContent { get; set; }
    // HyperLink (itemTypeId=7)
    public string? HyperlinkUrl { get; set; }
    public string? HyperlinkDescription { get; set; }
    // Contact (itemTypeId=3)
    public bool ContactIsPersonal { get; set; } = true;
    public bool ContactIsEmergency { get; set; } = false;
    public string? ContactPhone { get; set; }
    public bool ContactPhoneIsWork { get; set; } = false;
    public bool ContactPhoneIsPrimary { get; set; } = true;
    public string? ContactEmail { get; set; }
    public bool ContactEmailIsWork { get; set; } = false;
    // Credentials (itemTypeId=5) → Tbl_ItemExt_Resource_Credential_User
    public string? CredUsername { get; set; }
    public string? CredPassword { get; set; }
    public string? CredEmail { get; set; }
    public string? CredPin { get; set; }
    public string? CredMobile { get; set; }
    public string? CredWebsite { get; set; }
    // Entity (itemTypeId=8) → Tbl_ItemExt_Resource_Entity_User
    public string? EntityWebsiteUrl { get; set; }
    public string? EntityAvailabilityHours { get; set; }
    // Location (variant 30) → Tbl_ItemExt_Resource_Location_User
    public string? LocationMapsLink { get; set; }
    public decimal? LocationLatitude { get; set; }
    public decimal? LocationLongitude { get; set; }
    public string? LocationDirections { get; set; }
    public string? LocationKeywords { get; set; }
    // Address (variant 35) → Tbl_ItemExt_Resource_Address_User
    public string? AddressHouseFlat { get; set; }
    public string? AddressBuilding { get; set; }
    public string? AddressArea { get; set; }
    public string? AddressStreet { get; set; }
    public string? AddressCity { get; set; }
    public string? AddressState { get; set; }
    public string? AddressPostalCode { get; set; }
    public string? AddressCountry { get; set; }
}

public class CreateItemResponse
{
    public bool Success { get; set; }
    public long? ItemId { get; set; }
    public string? Message { get; set; }
}

public class ItemModel
{
    public long ItemId { get; set; }
    public string Description { get; set; } = "";
    public string ShortDescription { get; set; } = "";
    public long? ItemTypeId { get; set; }
    public string ItemTypeName { get; set; } = "";
    public bool IsActive { get; set; }
    public DateTime? CreatedDate { get; set; }
    public DateTime? LastUpdatedDate { get; set; }
}

public class ItemsResponse
{
    public bool Success { get; set; }
    public List<ItemModel> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public string? Message { get; set; }
}
