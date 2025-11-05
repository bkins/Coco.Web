using System.Text.Json.Serialization;

namespace Coco.Web.Models;

public class TelemetryResponse
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }
    
    [JsonPropertyName("error")]
    public string Error { get; set; }
    
    [JsonPropertyName("timestamp")]
    public string Timestamp { get; set; }
 
    [JsonPropertyName("data")]
    public List<TelemetryEntry> Data { get; set; }
}