using System.Net.Http.Json;
using System.Text.Json;
using Coco.Web.Components.Pages;
using Coco.Web.Models;

namespace Coco.Web.Services;

public class CocoApiService(IHttpClientFactory httpClientFactory, SettingsService settingsService)
{

    //TODO: Make this configuratble from the Settings page
    public readonly string ApiBaseUrl = settingsService.CocoApiUrl; //"http://localhost:5000"; //"http://localhost:5292"; //

    
    public async Task<List<string>> GetModelsAsync()
    {
        try
        {
            var client = CreateClient();
            var result = await client.GetFromJsonAsync<ModelResponse<List<string>>>($"{ApiBaseUrl}/rag/models");
            return result?.Data ?? [];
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
            var client = CreateClient();
            var response = await client.GetAsync($"{ApiBaseUrl}/rag/health");
            if (response.IsSuccessStatusCode)
            {
                var healthStatus = await response.Content.ReadFromJsonAsync<HealthResponse>();
                return healthStatus ?? new HealthResponse { Success = false, Error = "Failed to parse health check response." };
            }

            var responseContent = await response.Content.ReadAsStringAsync();
            return new HealthResponse { Success = false, Error = $"API Error: {response.StatusCode}. Details: {responseContent}" };
        }
        catch (Exception ex)
        {
            return new HealthResponse { Success = false, Error = $"Request Failed: {ex.Message}. Make sure the API is running." };
        }
    }
    
    public async Task StreamIndexAsync(string projectPath
                                     , Action<IndexProgress> onProgress
                                     , bool force = false)
    {
        var requestBody = new { path = projectPath, force };
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{ApiBaseUrl}/rag/index-stream")
                            {
                                Content = JsonContent.Create(requestBody)
                            };

        var       client   = CreateClient();
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
        response.EnsureSuccessStatusCode();

        await ProcessStream(response, onProgress);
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
                return statsResponse ?? new StatsResponse { Success = false, Error = "Failed to parse stats response." };
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }
        }

        var responseContent = await response.Content.ReadAsStringAsync();
        return new StatsResponse { Success = false, Error = $"API Error: {response.StatusCode}. Details: {responseContent}" };
    }

    public async Task StreamSubmitQueryAsync(AskRequest askRequest, Action<AskProgress> onProgress)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{ApiBaseUrl}/rag/ask-stream") //$"{_apiBaseUrl}/rag/conversation/ask-stream") //
        {
            Content = JsonContent.Create(askRequest)
        };

        var client = CreateClient();
        
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
        response.EnsureSuccessStatusCode();

        await ProcessStream(response, onProgress);
    }

    public async Task<TelemetryResponse> GetTelemetryAsync()
    {
        var client = CreateClient();
        var response = await client.GetAsync($"{ApiBaseUrl}/rag/telemetry/recent");
        if (response.IsSuccessStatusCode)
        {
            try
            {
                var telemetryResponse = await response.Content.ReadFromJsonAsync<TelemetryResponse>();
                return telemetryResponse
                    ?? new TelemetryResponse
                       {
                           Success = false, Error = "Failed to parse telemetry response."
                       };
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }
        }
        
        var responseContent = await response.Content.ReadAsStringAsync();
        return new TelemetryResponse { Success = false, Error = $"API Error: {response.StatusCode}. Details: {responseContent}" };
    }
    
    private static async Task ProcessStream<T>(HttpResponseMessage response, Action<T> onProgress)
    {
        using var stream = await response.Content.ReadAsStreamAsync();
        using var reader = new StreamReader(stream);
        
        while (!reader.EndOfStream)
        {
            var line = await reader.ReadLineAsync();
            if (string.IsNullOrWhiteSpace(line) || !line.StartsWith("data: ")) continue;

            var json = line.Substring(6);
            var progress = JsonSerializer.Deserialize<T>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (progress != null)
            {
                onProgress(progress);
            }
        }
    }
    
    private HttpClient CreateClient()
    {
        var client = httpClientFactory.CreateClient("CocoApi");
        client.Timeout = TimeSpan.FromSeconds(settingsService.TimeoutSeconds);
        return client;
    }
    public async Task<List<TelemetryMetricsResponse>?> GetTelemetryMetricsAsync()
    {
        return await GetApiDataAsync<List<TelemetryMetricsResponse>>("/rag/telemetry/metrics");
    }
    public async Task<T?> GetApiDataAsync<T>(string route)
    {
        try
        {
            var client = CreateClient();
            
            if ( ! route.StartsWith(ApiBaseUrl))
            {
                route = $"{ApiBaseUrl}{route}";
            }
            
            var response = await client.GetFromJsonAsync<ApiResponse<T>>(route);
            
            if (response is { Success: true, Data: not null })
                return response.Data;

            Console.WriteLine($"API error: {response?.Error}");
            return default;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to get data: {ex.Message}");
            return default;
        }
    }

}