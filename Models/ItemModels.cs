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
    // Phone Call / Visit / Offline Meeting
    public long? ContactItemId { get; set; }
    public long? PhoneNumberId { get; set; }
    // Online Meeting
    public string? MeetingPlatform { get; set; }
    public string? MeetingLink { get; set; }
    public string? MeetingIdNumber { get; set; }
    public string? MeetingPassword { get; set; }
    // Schedule (Activities)
    public DateTime? ScheduleFrom { get; set; }
    public DateTime? ScheduleTo { get; set; }
    public bool IsFullDay { get; set; }
    // Note (ItemTypeId=6)
    public string? NoteTitle { get; set; }
    public string? NoteContent { get; set; }
    // HyperLink (ItemTypeId=7)
    public string? HyperlinkUrl { get; set; }
    public string? HyperlinkDescription { get; set; }
    // Contact (ItemTypeId=3)
    public bool ContactIsPersonal { get; set; } = true;
    public bool ContactIsEmergency { get; set; } = false;
    public string? ContactPhone { get; set; }
    public bool ContactPhoneIsWork { get; set; } = false;
    public bool ContactPhoneIsPrimary { get; set; } = true;
    public string? ContactEmail { get; set; }
    public bool ContactEmailIsWork { get; set; } = false;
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
