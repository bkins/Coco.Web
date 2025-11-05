namespace Coco.Web.Models;

public class ModelResponse<T>
{

    public bool     Success   { get; set; }
    public string?  Error     { get; set; }
    public DateTime Timestamp { get; set; }
    public T?       Data      { get; set; }

}