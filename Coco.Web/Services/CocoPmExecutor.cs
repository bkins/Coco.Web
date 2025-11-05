using System.Diagnostics;

namespace Coco.Web.Services;

public class CocoPmExecutor
{
    private readonly ILogger<CocoPmExecutor> _logger;
    private readonly IConfiguration          _config;
    
    public CocoPmExecutor(ILogger<CocoPmExecutor> logger
                        , IConfiguration          config)
    {
        _logger = logger;
        _config = config;
    }

    public async IAsyncEnumerable<string> RunCommandAsync(string command)
    {
        // ⚙️ Adjust this to wherever your CLI .exe or .dll lives
        var toolPath = _config["CocoPM:ExePath"];

        if (!File.Exists(toolPath))
        {
            yield return $"❌ CocoPM not found at {toolPath}";
            yield break;
        }

        var psi = new ProcessStartInfo
                  {
                      FileName               = toolPath
                    , Arguments              = command
                    , RedirectStandardOutput = true
                    , RedirectStandardError  = true
                    , UseShellExecute        = false
                    , CreateNoWindow         = true
                    , WorkingDirectory       = Path.GetDirectoryName(toolPath)!
                  };

        using var process = Process.Start(psi)!;
        if (process is null)
        {
            yield return "❌ Failed to start CocoPM process.";
            yield break;
        }

        // stream stdout
        while (!process.StandardOutput.EndOfStream)
        {
            var line = await process.StandardOutput.ReadLineAsync();
            if (line != null)
                yield return line;
        }

        // stream stderr
        while (!process.StandardError.EndOfStream)
        {
            var line = await process.StandardError.ReadLineAsync();
            if (line != null)
                yield return $"<span class='text-danger'>{line}</span>";
        }

        await process.WaitForExitAsync();

        yield return $"🟩 Exit code: {process.ExitCode}";
    }
}