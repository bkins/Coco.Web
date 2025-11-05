using System.Text.Json.Serialization;

namespace Coco.Web.Models;

public class HealthResponse
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }
    
    [JsonPropertyName("error")]
    public string Error { get; set; }
    
    [JsonPropertyName("timestamp")]
    public string Timestamp { get; set; }
 
    [JsonPropertyName("data")]
    public HealthData Data { get; set; }
    
}

public class HealthData
{
    public bool    ApiAvailable      { get; set; }
    public bool    OllamaAvailable   { get; set; }
    public bool    StorageAvailable  { get; set; }
    public bool    IndexingAvailable { get; set; }
    public string? Message           { get; set; }
}