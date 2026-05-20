namespace DClutterAPI.Models;

public class ListItem
{
    public long ListId { get; set; }
    public string ListName { get; set; } = "";
    public DateTime? CreatedDate { get; set; }
    public DateTime? LastUsedDate { get; set; }
}

public class ListsResponse
{
    public bool Success { get; set; }
    public List<ListItem> Lists { get; set; } = new();
    public string Message { get; set; } = "";
}

public class CreateListRequest
{
    public int UserId { get; set; }
    public string ListName { get; set; } = "";
}
