namespace Stickynets.Core;

public enum PinMode { Normal, Always, Application }
public class PinSettings
{
    public PinMode Mode { get; set; }
    public string ProcessName { get; set; } = "";
    public string WindowTitle { get; set; } = "";
    public long Handle { get; set; }
    public int ProcessId { get; set; }
    public double OffsetX { get; set; }
    public double OffsetY { get; set; }
}
public abstract class Entity
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Color { get; set; } = "Yellow";
    public double X { get; set; } = 420;
    public double Y { get; set; } = 260;
    public double Width { get; set; } = 280;
    public double Height { get; set; } = 220;
    public PinSettings Pin { get; set; } = new();
    public bool Hidden { get; set; }
}
public sealed class Note : Entity
{
    public string Title { get; set; } = "Untitled";
    public string Markdown { get; set; } = "";
    public string? IslandId { get; set; }
    public bool Deleted { get; set; }
    public DateTime Updated { get; set; } = DateTime.UtcNow;
}
public sealed class Island : Entity
{
    public string Name { get; set; } = "New island";
    public int ActiveIndex { get; set; }
    public bool Expanded { get; set; }
}
public sealed class ColorGroup
{
    public bool SelectNotesIndividually {get;set;}
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "Collection";
    public string Color { get; set; } = "Yellow";
    public List<string> EntityIds { get; set; } = [];
}
public sealed class AppState
{
    public AppearanceSettings Appearance {get;set;}=new();
    public int Version { get; set; } = 1;
    public List<Note> Notes { get; set; } = [];
    public List<Island> Islands { get; set; } = [];
    public List<ColorGroup> Groups { get; set; } = [];
    public double LibraryX { get; set; } = 34;
    public double LibraryY { get; set; } = 170;
    public bool FirstRun { get; set; } = true;
}
public record LoadResult(AppState State, bool Recovered = false);
public record Cell(double X, double Y, double Width, double Height);
public enum DiagramKind { Flowchart, Sequence, State, Unsupported }
public record DiagramNode(string Id, string Label, string Shape = "box");
public record DiagramEdge(string From, string To, string Label = "", bool Dashed = false);
public sealed class Diagram
{
    public DiagramKind Kind { get; set; }
    public string Direction { get; set; } = "TD";
    public List<DiagramNode> Nodes { get; } = [];
    public List<DiagramEdge> Edges { get; } = [];
    public string? Error { get; set; }
    public static Diagram Parse(string source) => DiagramParser.Parse(source);
}
