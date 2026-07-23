namespace Coco.Web.Avails;

public static class RegEx
{
    public static readonly string KanbanStatusSeparators = @"##\s+";
    
    /// <summary>
    /// Matches KanbanBoard.md list items like:
    /// [COC-036a](./stories/COC-036a.md): Add Unit Tests for Telemetry Aggregation
    /// </summary>
    public static readonly string StoryCardPattern =
        MarkdownLinkTextPattern + MarkdownLinkPattern + StoryTitlePattern;
    
    /// <summary>
    /// Matches Backlog.md table rows like:
    /// | [COC-036a](./stories/COC-036a.md) | Add Unit Tests for Telemetry Aggregation | 
    /// </summary>
    public static readonly string BacklogTablePattern =
        MarkdownLinkTextPattern + MarkdownLinkPattern + TableColumnSeparator + CaptureAllTextUntilTheNextBar;

    // Match story IDs like COC-036 or COC-036a
    private const string StoryIdPattern = @"(COC-\d+[a-z]?)";

    // Match a Markdown link target in parentheses: (./stories/COC-036a.md)
    private const string MarkdownLinkPattern = @"\([^)]+\)";

    // Match a Markdown link text wrapper: [COC-036a]
    private const string MarkdownLinkTextPattern = @"\[" + StoryIdPattern + @"\]";

    // Match colon separator and story title after it
    private const string StoryTitlePattern = @"\s*:\s*(.+)";

    // Match table column separator used in Backlog.md rows
    private const string TableColumnSeparator = @"\s*\|\s*";

    private const string CaptureAllTextUntilTheNextBar = @"([^|]+)\|";
   
}