using System.Text.RegularExpressions;
using static Coco.Web.Avails.RegEx;
using static Coco.Web.Avails.StringConsts;

namespace Coco.Web.Services;

public class KanbanBoardService
{
    private readonly string _kanbanPath;

    public KanbanBoardService(IConfiguration config)
    {
        // TODO: move this to Settings
        _kanbanPath = @"C:\Users\benho\source\repos\Coco.API\Docs\ProjectManagement\KanbanBoard.md";
        // Auto-detect project management path
        // _kanbanPath = Path.Combine(Directory.GetCurrentDirectory(),
        //                            "ProjectManagement",
        //                            "KanbanBoard.md");
    }

    public async Task<KanbanBoard> LoadAsync()
    {
        var board = new KanbanBoard();

        if (File.Exists(_kanbanPath))
        {
            var kanbanText = await File.ReadAllTextAsync(_kanbanPath);
            board = Parse(kanbanText);
        }

        var backlogPath = Path.Combine(Path.GetDirectoryName(_kanbanPath)!, "Backlog.md");
        
        if (!File.Exists(backlogPath)) return board;
        
        var backlogText = await File.ReadAllTextAsync(backlogPath);
        board.Backlog = ParseBacklog(backlogText);

        return board;
    }
    private List<KanbanCard> ParseBacklog(string markdown)
    {
        var cards = new List<KanbanCard>();
        
        foreach (Match m in Regex.Matches(markdown, BacklogTablePattern))
        {
            cards.Add(new KanbanCard
                      {
                          Id    = m.Groups[1].Value,
                          Title = m.Groups[2].Value
                      });
        }
        return cards;
    }

    private KanbanBoard Parse(string markdown)
    {
        var board = new KanbanBoard();

        var sections = Regex.Split(markdown, KanbanStatusSeparators);
        foreach (var section in sections)
        {
            if (section.StartsWith(ToDo))
                board.ToDo = ExtractCards(section);
            else if (section.StartsWith(InProgress))
                board.InProgress = ExtractCards(section);
            else if (section.StartsWith(Done))
                board.Done = ExtractCards(section);
        }

        return board;
    }

    private List<KanbanCard> ExtractCards(string section)
    {
        var cards = new List<KanbanCard>();
        
        foreach (Match m in Regex.Matches(section, StoryCardPattern))
        {
            cards.Add(new KanbanCard
                      {
                          Id = m.Groups[1].Value
                        , Title = m.Groups[2].Value
                      });
        }
        return cards;
    }
}

public class KanbanBoard
{
    public List<KanbanCard> Backlog    { get; set; } = new();
    public List<KanbanCard> ToDo       { get; set; } = new();
    public List<KanbanCard> InProgress { get; set; } = new();
    public List<KanbanCard> Done       { get; set; } = new();
}

public class KanbanCard
{
    public string Id    { get; set; } = "";
    public string Title { get; set; } = "";
}