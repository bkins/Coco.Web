namespace Coco.Web.Models;

public class AppSettings
{
    public string ProjectPath                { get; set; } = string.Empty;
    public string SelectedModel              { get; set; } = string.Empty;
    public int    TimeoutSeconds             { get; set; } = 30;
    public string CocoApiUrl                 { get; set; } = string.Empty;
    public bool   AutoRefreshEnabled         { get; set; } = true;
    public int    AutoRefreshIntervalSeconds { get; set; } = 10;


}