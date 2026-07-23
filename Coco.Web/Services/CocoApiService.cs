using System.Text.Json;
using System.Text.Json.Serialization;
using Coco.Contracts.Models;
using Coco.Web.Models;

namespace Coco.Web.Services;

public class CocoApiService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly SettingsService    _settingsService;
    private static   CocoApiService?    _cocoApiServiceInstance;
    private readonly ConsoleService     _cocoConsole;
    
    //TODO: Make this configuratble from the Settings page
    public readonly string ApiBaseUrl; // = settingsService.CocoApiUrl; //"http://localhost:5000"; //"http://localhost:5292"; //

    public event Action<IndexProgress>? OnProgressReceived;
    public event Action?                OnHeartbeat; 
    
    public CocoApiService(IHttpClientFactory httpClientFactory
                        , SettingsService settingsService
        , ConsoleService cocoConsole)
    {
        _httpClientFactory = httpClientFactory;
        _settingsService   = settingsService;
        _cocoConsole       = cocoConsole;
        
        ApiBaseUrl              = _settingsService.CocoApiUrl;
        _cocoApiServiceInstance = this;
    }

    public DateTime LastHeartbeat { get; set; }

    public async Task<List<string>> GetModelsAsync()
    {
        try
        {
            var client = CreateClient();
            var result = await client.GetFromJsonAsync<List<string>>($"{ApiBaseUrl}/rag/models");
            
            return result ?? [];
        }
        catch (Exception)
        {
            // Fallback if the API is not running
            return new List<string> { "deepseek-coder:6.7b", "llama3", "mistral" };
        }
    }

    public async Task<HealthResponse> CheckHealthAsync()
    {
        try
        {
            var client   = CreateClient();
            var response = await client.GetAsync($"{ApiBaseUrl}/rag/health");
            
            if (response.IsSuccessStatusCode)
            {
                var healthStatus = await response.Content.ReadFromJsonAsync<HealthResponse>();
                return healthStatus ?? new HealthResponse { Success = false, Error = "Failed to parse health check response." };
            }

            var responseContent = await response.Content.ReadAsStringAsync();

            return new HealthResponse
                   {
                       Success = false
                     , Error   = $"API Error: {response.StatusCode}. Details: {responseContent}"
                   };
        }
        catch (Exception ex)
        {
            return new HealthResponse
                   {
                       Success = false
                     , Error   = $"Request Failed: {ex.Message}. Make sure the API is running."
                   };
        }
    }

    public async Task StreamIndexAsync (string                projectPath
                                      , Action<IndexProgress> onProgress
                                      , bool                  force = false)
    {
        var requestBody = new
                          {
                              path = projectPath
                            , force
                          };
        
        using var request = new HttpRequestMessage(HttpMethod.Post
                                                 , $"{ApiBaseUrl}/rag/index-stream")
                            {
                                Content = JsonContent.Create(requestBody)
                            };

        var client = CreateClient();
        
        using var response = await client.SendAsync(request
                                                  , HttpCompletionOption.ResponseHeadersRead);
        response.EnsureSuccessStatusCode();

        await ProcessStream<IndexProgress>(response
                                         , onProgress);
    }

    public async Task<StatsResponse> GetStats()
    {
        var client   = CreateClient();
        var response = await client.GetAsync($"{ApiBaseUrl}/rag/stats");

        if (response.IsSuccessStatusCode)
        {
            try
            {
                var statsResponse = await response.Content.ReadFromJsonAsync<StatsResponse>();

                return statsResponse
                            ?? new StatsResponse
                               {
                                   Success = false
                                 , Error   = "Failed to parse stats response."
                               };
            }
            catch(JsonException jsonException)
            {
                var json = await response.Content.ReadAsStringAsync();
                var nl   = Environment.NewLine;
                var message = $"Raw JSON: {json}{nl}{nl}Stack Trace:{nl}{jsonException}";
                await _cocoConsole.WriteLineAsync(message);
                Console.WriteLine(message);
                
                throw;
            }
            catch (Exception e)
            {
                var message = $"Message: {e.Message}{Environment.NewLine}Stack Trace:{e.StackTrace}";
                
                await _cocoConsole.WriteLineAsync(message);
                Console.WriteLine(message);
                
                throw;
            }
        }

        var responseContent = await response.Content.ReadAsStringAsync();

        return new StatsResponse
               {
                   Success = false
                 , Error   = $"API Error: {response.StatusCode}. Details: {responseContent}"
               };
    }

    public async Task StreamSubmitQueryAsync (AskRequest          askRequest
                                            , Action<AskProgress> onProgress)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post
                                                 , $"{ApiBaseUrl}/rag/ask-stream") //$"{_apiBaseUrl}/rag/conversation/ask-stream") //
                            {
                                Content = JsonContent.Create(askRequest)
                            };

        var client = CreateClient();

        using var response = await client.SendAsync(request
                                                  , HttpCompletionOption.ResponseHeadersRead);
        response.EnsureSuccessStatusCode();

        await ProcessStream(response
                          , onProgress);
    }

    public async Task<TelemetryResponse> GetTelemetryAsync (TelemetryFilterState? filter = null)
    {
        var    query = new List<string>();
        
        if (!string.IsNullOrEmpty(filter?.Operation)) query.Add($"operation={filter.Operation}");
        if (!string.IsNullOrEmpty(filter?.Level))     query.Add($"level={filter.Level}");
        if (filter?.From is { } from)                 query.Add($"from={from:o}");
        if (filter?.To is { } to)                     query.Add($"to={to:o}");

        var parameters = query.Count > 0
                                ? "?"
                                + string.Join("&", query)
                                : "";
        
        var route = $"{ApiBaseUrl}/rag/telemetry/recent{parameters}";

        var client   = CreateClient();
        var response = await client.GetAsync(route);

        if (response.IsSuccessStatusCode)
        {
            try
            {
                var telemetryResponse = await response.Content.ReadFromJsonAsync<TelemetryResponse>();

                return telemetryResponse
                            ?? new TelemetryResponse
                               {
                                   Success = false
                                 , Error   = "Failed to parse telemetry response."
                               };
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }
        }

        var responseContent = await response.Content.ReadAsStringAsync();

        return new TelemetryResponse
               {
                   Success = false
                 , Error   = $"API Error: {response.StatusCode}. Details: {responseContent}"
               };
    }
    private static async Task ProcessStream<T> (HttpResponseMessage response
                                              , Action<T>           onProgress)
    {
        using var stream = await response.Content.ReadAsStreamAsync();
        using var reader = new StreamReader(stream);

        while (!reader.EndOfStream)
        {
            var line = await reader.ReadLineAsync();
            const string data = "data: ";
            
            if (string.IsNullOrWhiteSpace(line) 
             || !line.StartsWith(data))
            {
                continue;
            }

            var json = line.Substring(data.Length);

            var progress = JsonSerializer.Deserialize<T>(json
                                                       , new JsonSerializerOptions
                                                         {
                                                             PropertyNameCaseInsensitive = true
                                                           , Converters = { new JsonStringEnumConverter() }
                                                         });
            if (progress == null) continue;

            if ((json.Contains("\"Heartbeat\"",   StringComparison.OrdinalIgnoreCase)
              || json.Contains("\"HealthCheck\"", StringComparison.OrdinalIgnoreCase))
             && _cocoApiServiceInstance is not null)
            {
                _cocoApiServiceInstance.LastHeartbeat = DateTime.UtcNow.ToLocalTime();

                Console.WriteLine($@"<3 Heartbeat received at {_cocoApiServiceInstance.LastHeartbeat}");

                _cocoApiServiceInstance.OnHeartbeat?.Invoke();
                continue;
            }

            onProgress(progress);

            if (progress is IndexProgress indexProgress 
             && _cocoApiServiceInstance != null)
            {
                _cocoApiServiceInstance.OnProgressReceived?.Invoke(indexProgress);
            }
        }
    }
    [Obsolete("Delete this method")]
    private static async Task ProcessStream_OLD<T> (HttpResponseMessage response
                                              , Action<T>           onProgress)
    {
        using var stream = await response.Content.ReadAsStreamAsync();
        using var reader = new StreamReader(stream);

        while (!reader.EndOfStream)
        {
            var line = await reader.ReadLineAsync();
            if (string.IsNullOrWhiteSpace(line) || !line.StartsWith("data: ")) continue;

            var json = line.Substring(6);
            var progress = JsonSerializer.Deserialize<T>(json
                                                       , new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (progress != null)
            {
                onProgress(progress);
            }
        }
    }

    private HttpClient CreateClient()
    {
        var client = _httpClientFactory.CreateClient("CocoApi");
        client.Timeout = TimeSpan.FromSeconds(_settingsService.TimeoutSeconds);
        
        return client;
    }

    public async Task<List<TelemetryMetricsResponse>?> GetTelemetryMetricsAsync (TelemetryFilterState? filter = null)
    {
        var query = new List<string>();

        if (!string.IsNullOrEmpty(filter?.Operation)) query.Add($"operation={filter.Operation}");
        if (!string.IsNullOrEmpty(filter?.Level))     query.Add($"level={filter.Level}");
        if (filter?.From is { } from)                 query.Add($"from={from:o}");
        if (filter?.To is { } to)                     query.Add($"to={to:o}");

        var parameters = query.Count > 0
                                ? "?"
                                + string.Join("&"
                                            , query)
                                : "";
        
        var route = $"{ApiBaseUrl}/rag/telemetry/metrics{parameters}";

        return await GetApiDataAsync<List<TelemetryMetricsResponse>>(route);
    }

    public async Task<T?> GetApiDataAsync<T> (string route)
    {
        try
        {
            var client = CreateClient();

            Models.ApiResponse<T>? response = await client.GetFromJsonAsync<Models.ApiResponse<T>>(route);

            if (response is
                {
                    Success: true
                  , Data: not null
                })
            {
                return response.Data;
            }

            Console.WriteLine($"API error: {response?.Error}");
            
            return default;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to get data: {ex.Message}");
            return default;
        }
    }

    public async Task<Models.ApiResponse<string>> DeleteTelemetryAsync()
    {
        var route    = $"{ApiBaseUrl}/rag/telemetry/recent";
        var client   = CreateClient();
        var response = await client.DeleteFromJsonAsync<Models.ApiResponse<string>>(route);

        return response
                   ?? new Models.ApiResponse<string>
                      {
                          Success = false
                        , Error   = "No response from API."
                      };
    }
}