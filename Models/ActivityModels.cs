namespace DClutterAPI.Models;

public class ActivityItem
{
    public int LogId { get; set; }
    public int ActivityId { get; set; }
    public DateTime? Date { get; set; }
    public int? DurationMinutes { get; set; }
    public string? Notes { get; set; }
    public DateTime? CreatedAt { get; set; }
}

public class ActivityResponse
{
    public bool Success { get; set; }
    public List<ActivityItem> Activities { get; set; } = new();
    public string Message { get; set; } = "";
}
