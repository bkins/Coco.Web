namespace Coco.Web.Models;

public class AskProgress
{

    public string   Stage     { get; set; } = string.Empty;
    public string?  Detail    { get; set; }
    public int?     Current   { get; set; }
    public int?     Total     { get; set; }
    public string?  Response  { get; set; }
    public DateTime Timestamp { get; set; }

}