using System.Text.Json.Serialization;

namespace Coco.Web.Models;

public class StatsResponse
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }
    
    [JsonPropertyName("error")]
    public string Error { get; set; }
    
    [JsonPropertyName("timestamp")]
    public string Timestamp { get; set; }
 
    [JsonPropertyName("data")]
    public StatsData Data { get; set; }
    
}

public class StatsData
{
    public int      TotalChunks { get; set; }
    public int      UniqueFiles { get; set; }
    public DateTime? LastUpdated { get; set; }
}