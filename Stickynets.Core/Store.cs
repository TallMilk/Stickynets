using System.Text.Json;
namespace Stickynets.Core;
public sealed class Store(string directory)
{
    private readonly string path = Path.Combine(directory,"workspace.json");
    private static readonly JsonSerializerOptions options = new() { WriteIndented = true };
    public string DirectoryPath => directory;
    public string EnsureDirectory(){var fullPath=Path.GetFullPath(directory);Directory.CreateDirectory(fullPath);return fullPath;}
    public void Save(AppState state)
    {
        Directory.CreateDirectory(directory);
        var temporary = path + ".tmp";
        using(var stream = new FileStream(temporary,FileMode.Create,FileAccess.Write,FileShare.None,4096,FileOptions.WriteThrough)) {
            JsonSerializer.Serialize(stream,state,options); stream.Flush(true);
        }
        if(File.Exists(path)) File.Replace(temporary,path,path+".bak",true);
        else File.Move(temporary,path);
    }
    public LoadResult Load()
    {
        if(!File.Exists(path)) {
            if(File.Exists(path+".bak")) return Recover();
            return new(new AppState());
        }
        try{return new(Read(path));}
        catch(Exception ex) when(ex is JsonException or InvalidDataException) {
            if(File.Exists(path+".bak")) return Recover();
            throw new InvalidDataException("Your notes file could not be read. It has been left untouched. Restore workspace.json from a backup in: "+directory,ex);
        }
    }
    private LoadResult Recover()
    {
        AppState state;
        try{state=Read(path+".bak");}
        catch(Exception ex) when(ex is JsonException or InvalidDataException){throw new InvalidDataException("Both notes files could not be read. They have been left untouched in "+directory,ex);}
        if(File.Exists(path)) File.Copy(path,path+".corrupt-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff"),true);
        File.Copy(path+".bak",path,true);return new(state,true);
    }
    private static AppState Read(string file)
    {
        using var stream=File.OpenRead(file);
        using var document=JsonDocument.Parse(stream);var root=document.RootElement;
        if(root.ValueKind!=JsonValueKind.Object||!root.TryGetProperty("Version",out var version)||version.ValueKind!=JsonValueKind.Number||!version.TryGetInt32(out int number)||number!=1 ||
           !root.TryGetProperty("Notes",out var notes)||notes.ValueKind!=JsonValueKind.Array ||
           !root.TryGetProperty("Islands",out var islands)||islands.ValueKind!=JsonValueKind.Array ||
           !root.TryGetProperty("Groups",out var groups)||groups.ValueKind!=JsonValueKind.Array)throw new InvalidDataException("Unsupported workspace shape");
        var state=root.Deserialize<AppState>() ?? throw new InvalidDataException("Empty workspace");
        if(state.Version!=1 || state.Notes==null || state.Islands==null || state.Groups==null || state.Groups.Any(g=>g==null)) throw new InvalidDataException("Unsupported workspace");
        state.Appearance??=new();state.Appearance.Normalize();
        var ids=new HashSet<string>();
        foreach(var entity in state.Notes.Cast<Entity>().Concat(state.Islands)) {
            if(entity==null || string.IsNullOrWhiteSpace(entity.Id) || !ids.Add(entity.Id)) throw new InvalidDataException("Invalid entity IDs");
            if(!Workspace.Colors.Contains(entity.Color)) entity.Color="Yellow";
            if(!double.IsFinite(entity.X))entity.X=420;if(!double.IsFinite(entity.Y))entity.Y=260;
            entity.Width=double.IsFinite(entity.Width)?Math.Clamp(entity.Width,180,1800):330;
            entity.Height=double.IsFinite(entity.Height)?Math.Clamp(entity.Height,130,1400):270;
            entity.Pin ??=new();
            if(entity is Note n){n.Title??="Untitled";n.Markdown??="";}
        }
        foreach(var note in state.Notes) if(!state.Islands.Any(i=>i.Id==note.IslandId))note.IslandId=null;
        foreach(var group in state.Groups) {group.EntityIds??=[];group.EntityIds.RemoveAll(id=>!ids.Contains(id));}
        return state;
    }
}
