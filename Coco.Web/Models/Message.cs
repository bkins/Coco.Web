namespace Coco.Web.Models;

public class Message
{
    public string Role              { get; set; } = "user"; // "user" | "assistant" | "system"
    public string Content           { get; set; } = string.Empty;
    public bool   IsTypingIndicator { get; set; }
    public string LoadingText       { get; set; } = string.Empty;

}