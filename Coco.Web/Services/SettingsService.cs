using System.Text.Json;
using Coco.Web.Models;

namespace Coco.Web.Services;

/// <summary>
/// A singleton service to manage and share application settings across components.
/// </summary>
public class SettingsService
{
    private readonly string      _settingsFilePath;

    private AppSettings _settings = new();

    // Backing fields for properties
    private string _projectPath    = @"C:\Users\benho\source\repos\Coco.API";
    private string _selectedModel  = "deepseek-coder:6.7b";
    private int    _timeoutSeconds = 500;
    private string _cocoApiUrl     = "http://localhost:5292"; //"http://localhost:5292"; //
    
    
    
    /// <summary>
    /// An event that is triggered whenever a setting changes.
    /// Components can subscribe to this event to update their UI.
    /// </summary>
    public event Action? OnChange;

    public string ProjectPath
    {
        get => _settings.ProjectPath;
        set
        {
            if (_settings.ProjectPath != value)
            {
                _settings.ProjectPath = value;
                SaveAsync();
            }
        }
    }

    public string SelectedModel
    {
        get => _settings.SelectedModel;
        set
        {
            if (_settings.SelectedModel != value)
            {
                _settings.SelectedModel = value;
                SaveAsync();
            }
        }
    }

    public int TimeoutSeconds
    {
        get => _settings.TimeoutSeconds;
        set
        {
            if (_settings.TimeoutSeconds != value)
            {
                _settings.TimeoutSeconds = value;
                SaveAsync();
            }
        }
    }

    public string CocoApiUrl
    {
        get => _settings.CocoApiUrl;
        set
        {
            if (_settings.CocoApiUrl != value)
            {
                _settings.CocoApiUrl = value;
                SaveAsync();
            }
        }
    }
    
    public bool AutoRefreshEnabled         
    { 
        get => _settings.AutoRefreshEnabled;
        set
        {
            if (_settings.AutoRefreshEnabled != value)
            {
                _settings.AutoRefreshEnabled = value;
                SaveAsync();
            }
        }
    }

    public int AutoRefreshIntervalSeconds
    {
        get => _settings.AutoRefreshIntervalSeconds;
        set
        {
            if (_settings.AutoRefreshIntervalSeconds != value)
            {
                _settings.AutoRefreshIntervalSeconds = value;
                SaveAsync();
            }
        }
    }

    public SettingsService(IWebHostEnvironment env)
    {
        _settingsFilePath = Path.Combine(env.ContentRootPath, "App_Data", "settings.json");
        Directory.CreateDirectory(Path.GetDirectoryName(_settingsFilePath)!);
        LoadAsync().Wait();
    }

    public async Task LoadAsync()
    {
        if (File.Exists(_settingsFilePath))
        {
            var json = await File.ReadAllTextAsync(_settingsFilePath);
            _settings = JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
        }
    }
   
    private async void SaveAsync()
    {
        var json = JsonSerializer.Serialize(_settings, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(_settingsFilePath, json);
    }
    
    /// <summary>
    /// Invokes the OnChange event to notify subscribers.
    /// </summary>
    private void NotifyStateChanged() => OnChange?.Invoke();
}