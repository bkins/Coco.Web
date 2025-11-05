namespace Coco.Web.Models;

public class TelemetryEntry
{
    public int      Id            { get; set; }
    public string   CorrelationId { get; set; } = string.Empty;
    public string   OperationName { get; set; } = string.Empty;
    public string?  Message       { get; set; }
    public string   Level         { get; set; } = "Info";
    public long     DurationMs    { get; set; }
    public DateTime Timestamp     { get; set; } = DateTime.UtcNow;
}
