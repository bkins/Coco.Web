namespace Coco.Web.Models;

public class AskResponse : HttpResponseMessage
{
    public string Prompt   { get; set; }
    public string Model    { get; set; }
    public string Response { get; set; }
}