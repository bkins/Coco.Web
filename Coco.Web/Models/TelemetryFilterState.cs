namespace Coco.Web.Models;

//TODO: this will be passed to API calls and to child components.
public class TelemetryFilterState
{
    public string?   Operation { get; set; }
    public DateTime? From      { get; set; }
    public DateTime? To        { get; set; }
    public string?   Level     { get; set; } // e.g. "Error", "Telemetry", "Info"
}