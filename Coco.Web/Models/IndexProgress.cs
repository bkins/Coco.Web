namespace Coco.Web.Models;

public class IndexProgress
{

    public OperationStage Status      { get; set; }
    public string         Message     { get; set; }
    public string?        CurrentFile { get; set; }
    public int?           Processed   { get; set; }
    public int?           Total       { get; set; }
    public DateTime       Timestamp   { get; set; }

}