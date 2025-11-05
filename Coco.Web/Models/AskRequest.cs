namespace Coco.Web.Models;

public class AskRequest
{
    public string  Prompt   { get; set; } = string.Empty;
    public string? Provider { get; set; }
    public string? Model    { get; set; }

    // New: short-term memory
    public List<Message>? Conversation { get; set; }
}