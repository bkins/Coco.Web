using System.Diagnostics;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Coco.Web.Services;

public class CocoApiMonitorService : BackgroundService
{
    private readonly ILogger<CocoApiMonitorService> _logger;
    private readonly IConfiguration                 _config;
    private readonly ConsoleService                 _console;
    private readonly SettingsService                _settingsService;
    private readonly HttpClient                     _httpClient;
    private readonly string                         _apiUrl;
    private readonly string                         _projectPath;
    private readonly int                            _startupTimeoutSeconds;

    private Process? _apiProcess;

    public CocoApiMonitorService(ILogger<CocoApiMonitorService> logger
                               , IConfiguration                 config
                               , ConsoleService                 console
                               , SettingsService                settingsService)
    {
        _logger          = logger;
        _config          = config;
        _console         = console;
        _settingsService = settingsService;

        _apiUrl                = _settingsService.CocoApiUrl; //_config["CocoApi:BaseUrl"] ?? "http://localhost:5292";
        _projectPath           = _config["CocoApi:ProjectPath"] ?? "../Coco.API/Coco.API.csproj";
        _startupTimeoutSeconds = _settingsService.TimeoutSeconds;

        // Initialize HttpClient with proper timeout
        _httpClient = new HttpClient
                      {
                          Timeout = TimeSpan.FromSeconds(5) // Short timeout for health checks
                      };
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await _console.WriteLineAsync($"🔍 Checking Coco.API health at {_apiUrl}/rag/health...");
        await _console.WriteLineAsync($"📁 Project path: {_projectPath}");

        if (await ApiIsAvailable())
        {
            await _console.WriteLineAsync("✅ Coco.API is already running.");
            return;
        }

        await _console.WriteLineAsync("🚀 Coco.API not found — starting process...");

        if (!TryStartApi())
        {
            await _console.WriteLineAsync("❌ Failed to start Coco.API process.");
            return;
        }

        await _console.WriteLineAsync($"⏳ Waiting for Coco.API to start (timeout: {_startupTimeoutSeconds}s)...");

        var started = await WaitForStartup(stoppingToken);
        
        if (started)
        {
            await _console.WriteLineAsync("✅ Coco.API started successfully and is now available!");
            _logger.LogInformation("Coco.API started successfully");
        }
        else
        {
            await _console.WriteLineAsync($"⚠️ Coco.API failed to start within {_startupTimeoutSeconds} seconds timeout.");
            await _console.WriteLineAsync("💡 Try manually running: dotnet run --project \"{_projectPath}\"");
            _logger.LogWarning("Coco.API failed to start within timeout period");
        }

        // Listen for app shutdown to terminate API
        stoppingToken.Register(() => OnShutdown().Wait());
    }

    private bool TryStartApi()
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = $"run --project \"{_projectPath}\" --configuration Release",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            _apiProcess = new Process { StartInfo = psi, EnableRaisingEvents = true };
            
            _apiProcess.OutputDataReceived += (_, e) =>
            {
                if (e.Data != null)
                {
                    _logger.LogDebug("[API] {Output}", e.Data);
                    // Optionally log to console if you want to see API output
                    // _console.WriteLineAsync($"[API] {e.Data}").Wait();
                }
            };

            _apiProcess.ErrorDataReceived += (_, e) =>
            {
                if (e.Data != null)
                {
                    _logger.LogError("[API ERROR] {Error}", e.Data);
                    _console.WriteLineAsync($"[API ERROR] {e.Data}").Wait();
                }
            };
            
            _apiProcess.Exited += (_, _) =>
            {
                _logger.LogWarning("Coco.API process exited");
                _console.WriteLineAsync("💀 Coco.API process exited.").Wait();
            };

            _apiProcess.Start();
            _apiProcess.BeginOutputReadLine();
            _apiProcess.BeginErrorReadLine();

            _logger.LogInformation("Coco.API process started with PID {ProcessId}", _apiProcess.Id);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error starting Coco.API");
            return false;
        }
    }

    private async Task<bool> WaitForStartup(CancellationToken token)
    {
        var start = DateTime.UtcNow;
        var checkCount = 0;
        
        while (DateTime.UtcNow - start < TimeSpan.FromSeconds(_startupTimeoutSeconds))
        {
            if (token.IsCancellationRequested)
                return false;

            checkCount++;
            var elapsed = (DateTime.UtcNow - start).TotalSeconds;
            
            // Log to console every few attempts so user sees progress
            if (checkCount % 3 == 0)
            {
                await _console.WriteLineAsync($"⏳ Still waiting... (attempt {checkCount}, {elapsed:F0}s elapsed)");
            }
            
            _logger.LogDebug("Health check attempt {Attempt} at {Url}...", checkCount, $"{_apiUrl}/health");

            if (await ApiIsAvailable())
            {
                _logger.LogInformation("API became available after {Attempts} attempts ({Seconds}s)", 
                    checkCount, elapsed);
                return true;
            }

            await Task.Delay(2000, token);
        }
        
        var totalElapsed = (DateTime.UtcNow - start).TotalSeconds;
        _logger.LogWarning("API did not become available after {Attempts} attempts over {Elapsed}s (timeout: {Timeout}s)", 
            checkCount, totalElapsed, _startupTimeoutSeconds);
        return false;
    }

    private async Task<bool> ApiIsAvailable()
    {
        try
        {
            _logger.LogTrace("Attempting health check at {Url}", $"{_apiUrl}/rag/health");
            var response = await _httpClient.GetAsync($"{_apiUrl}/rag/health", HttpCompletionOption.ResponseHeadersRead);
            var isSuccess = response.IsSuccessStatusCode;
            
            if (isSuccess)
            {
                _logger.LogDebug("Health check succeeded: {StatusCode}", response.StatusCode);
            }
            else
            {
                _logger.LogDebug("Health check returned non-success: {StatusCode}", response.StatusCode);
            }
            
            return isSuccess;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogTrace("Health check failed (connection): {Message}", ex.Message);
            return false;
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogTrace("Health check timed out: {Message}", ex.Message);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogTrace("Health check failed (unexpected): {Type} - {Message}", ex.GetType().Name, ex.Message);
            return false;
        }
    }

    private async Task OnShutdown()
    {
        try
        {
            if (_apiProcess != null && !_apiProcess.HasExited)
            {
                _logger.LogInformation("Shutting down Coco.API process...");
                _apiProcess.Kill(entireProcessTree: true);
                _apiProcess.Dispose();
                await _console.WriteLineAsync("🧹 Coco.API shut down.");
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error shutting down Coco.API");
        }
    }
}
// using System.Diagnostics;
// using Microsoft.Extensions.Hosting;
// using Microsoft.Extensions.Logging;
//
// namespace Coco.Web.Services;
//
// public class CocoApiMonitorService : BackgroundService
// {
//     private readonly ILogger<CocoApiMonitorService> _logger;
//     private readonly IConfiguration                 _config;
//     private readonly ConsoleService                 _console;
//     private readonly SettingsService                _settingsService;
//     private readonly HttpClient                     _httpClient = new();
//     private readonly string                         _apiUrl;
//     private readonly string                         _projectPath;
//     private readonly int                            _startupTimeoutSeconds;
//
//     private Process? _apiProcess;
//     
//     public CocoApiMonitorService(ILogger<CocoApiMonitorService> logger
//                                , IConfiguration                 config
//                                , ConsoleService                 console
//         , SettingsService settingsService)
//     {
//         _logger     = logger;
//         _config     = config;
//         _console    = console;
//         _settingsService = settingsService;
//         
//         _apiUrl      = _config["CocoApi:BaseUrl"] ?? "http://localhost:5001";
//         _projectPath = _config["CocoApi:ProjectPath"] ?? "../Coco.API/Coco.API.csproj";
//
//         _startupTimeoutSeconds = _settingsService.TimeoutSeconds;
//         
//         //int.TryParse(_config["CocoApi:StartupTimeoutSeconds"]
//         //                                     , out var seconds)
//         //                                 ? seconds
//         //                                 : 15;
//     }
//
//     protected override async Task ExecuteAsync(CancellationToken stoppingToken)
//     {
//         await _console.WriteLineAsync("🔍 Checking Coco.API health...");
//
//         if (await ApiIsAvailable())
//         {
//             await _console.WriteLineAsync("✅ Coco.API is already running.");
//             return;
//         }
//
//         await _console.WriteLineAsync("🚀 Coco.API not found — starting process...");
//
//         if (!TryStartApi())
//         {
//             await _console.WriteLineAsync("❌ Failed to start Coco.API process.");
//             return;
//         }
//
//         var started = await WaitForStartup(stoppingToken);
//         if (started)
//             await _console.WriteLineAsync("✅ Coco.API is now available.");
//         else
//             await _console.WriteLineAsync("⚠️ Coco.API failed to start within the timeout period.");
//
//         // Listen for app shutdown to terminate API
//         stoppingToken.Register(OnShutdown);
//     }
//
//     private bool TryStartApi()
//     {
//         try
//         {
//             var psi = new ProcessStartInfo
//             {
//                 FileName = "dotnet",
//                 Arguments = $"run --project \"{_projectPath}\" --configuration Release",
//                 RedirectStandardOutput = true,
//                 RedirectStandardError = true,
//                 UseShellExecute = false,
//                 CreateNoWindow = true
//             };
//
//             _apiProcess = new Process { StartInfo = psi, EnableRaisingEvents = true };
//             _apiProcess.OutputDataReceived += async (_, e) =>
//             {
//                 //if (e.Data != null) await _console.WriteLineAsync($"[API] {e.Data}");
//             };
//
//             _apiProcess.ErrorDataReceived += async (_, e) =>
//             {
//                 if (e.Data != null) await _console.WriteLineAsync($"[API ERROR] {e.Data}");
//             };
//             
//             _apiProcess.Exited += async (_, _) => await _console.WriteLineAsync("💀 Coco.API process exited.");
//
//             _apiProcess.Start();
//             _apiProcess.BeginOutputReadLine();
//             _apiProcess.BeginErrorReadLine();
//
//             _logger.LogInformation("Coco.API process started.");
//             return true;
//         }
//         catch (Exception ex)
//         {
//             _logger.LogError(ex, "Error starting Coco.API");
//             return false;
//         }
//     }
//
//     private async Task<bool> WaitForStartup(CancellationToken token)
//     {
//         var start = DateTime.UtcNow;
//         while (DateTime.UtcNow - start < TimeSpan.FromSeconds(_startupTimeoutSeconds))
//         {
//             if (await ApiIsAvailable())
//                 return true;
//
//             await Task.Delay(2000, token);
//         }
//         return false;
//     }
//
//     private async Task<bool> ApiIsAvailable()
//     {
//         try
//         {
//             var response = await _httpClient.GetAsync($"{_apiUrl}/health");
//             return response.IsSuccessStatusCode;
//         }
//         catch
//         {
//             return false;
//         }
//     }
//
//     private void OnShutdown()
//     {
//         try
//         {
//             if (_apiProcess != null && !_apiProcess.HasExited)
//             {
//                 _apiProcess.Kill(entireProcessTree: true);
//                 _apiProcess.Dispose();
//                 _console.WriteLineAsync("🧹 Coco.API shut down.").Wait();
//             }
//         }
//         catch (Exception ex)
//         {
//             _logger.LogWarning(ex, "Error shutting down Coco.API.");
//         }
//     }
// }
