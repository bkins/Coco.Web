using Markdig;

namespace Coco.Web.Services;

public class MarkdownService
{
    private readonly string _storiesPath;

    public MarkdownService()
    {
        _storiesPath = @"C:\Users\benho\source\repos\Coco.API\Docs\ProjectManagement\stories";
        
        // _storiesPath = Path.Combine(
        //     Directory.GetCurrentDirectory(),
        //     "ProjectManagement",
        //     "stories");
    }

    public async Task<string> RenderStoryAsync(string storyId)
    {
        var file = FindFile(storyId);

        if (file == null)
            return $"<p><em>Story file not found for {storyId}.</em></p>";

        var markdown = await File.ReadAllTextAsync(file);
        var pipeline = new MarkdownPipelineBuilder()
                       .UseAdvancedExtensions()
                       .Build();

        return Markdown.ToHtml(markdown, pipeline);
    }

    private string? FindFile (string storyId)
    {
        var file = Directory
                   .EnumerateFiles(_storiesPath, $"{storyId}.md", SearchOption.TopDirectoryOnly)
                   .FirstOrDefault();
        return file;
    }

    public async Task<string> LoadStoryRawAsync(string storyId)
    {
        var path = FindFile(storyId);
        
        return await File.ReadAllTextAsync(path);
    }

    public async Task SaveStoryAsync(string storyId, string content)
    {
        var path = FindFile(storyId);
        
        await File.WriteAllTextAsync(path, content);
    }
}