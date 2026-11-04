namespace Stickynets.Core;
public sealed class Workspace(AppState state)
{
    public AppState State { get; } = state;
    public static readonly string[] Colors = ["Yellow", "Green", "Purple", "Blue", "Pink"];
    public IEnumerable<Note> LiveNotes => State.Notes.Where(n => !n.Deleted);
    public IEnumerable<Entity> Entities => LiveNotes.Where(n => n.IslandId == null).Cast<Entity>().Concat(State.Islands);
    public Entity? Find(string id) => Entities.FirstOrDefault(e => e.Id == id);
    public string Name(Entity entity) => entity is Note n ? n.Title : ((Island)entity).Name;
    public List<Note> Members(string id) => LiveNotes.Where(n => n.IslandId == id).ToList();
    public Note NewNote(string title = "Untitled", string markdown = "", string color = "Yellow")
    {
        var note = new Note { Title = title, Markdown = markdown, Color = color };
        State.Notes.Add(note); return note;
    }
    public Island NewIsland(string name, string color)
    {
        var island = new Island { Name = name, Color = color, Width = 310, Height = 270 };
        State.Islands.Add(island); return island;
    }
    public Note DuplicateNote(string id)
    {
        var original = State.Notes.Single(n => n.Id == id);
        var note = Clone(original); note.Id = Guid.NewGuid().ToString("N");
        note.X += 30; note.Y += 30; note.Deleted = false; note.Hidden = false;
        State.Notes.Add(note); return note;
    }
    public Island DuplicateIsland(string id)
    {
        var original = State.Islands.Single(i => i.Id == id);
        var copy = Clone(original); copy.Id = Guid.NewGuid().ToString("N"); copy.Name += " copy";
        copy.X += 35; copy.Y += 35; copy.Hidden = false; State.Islands.Add(copy);
        foreach(var member in Members(id)) { var note = DuplicateNote(member.Id); note.IslandId = copy.Id; }
        return copy;
    }
    public List<ColorGroup> GroupByColor(string prefix)
    {
        var groups = Entities.GroupBy(e => e.Color).Select(g => new ColorGroup {
            Name = $"{prefix.Trim()} · {g.Key}", Color = g.Key, EntityIds = g.Select(e => e.Id).ToList()
        }).ToList(); State.Groups.AddRange(groups); return groups;
    }
    public ColorGroup CreateGroup(string name,IEnumerable<string> noteIds)
    {
        var group=new ColorGroup();UpdateGroup(group,name,noteIds);State.Groups.Add(group);return group;
    }
    public void UpdateGroup(ColorGroup group,string name,IEnumerable<string> noteIds)
    {
        var ids=noteIds.ToHashSet();var notes=LiveNotes.Where(n=>ids.Contains(n.Id)).ToList();
        if(string.IsNullOrWhiteSpace(name)||notes.Count==0)throw new ArgumentException("Choose a name and at least one note.");
        group.Name=name.Trim();group.EntityIds=notes.Select(n=>n.Id).ToList();group.SelectNotesIndividually=true;group.Color=notes[0].Color;
    }
    public List<Note> SelectedNotes(ColorGroup group)
    {
        var ids=group.EntityIds.ToHashSet();
        return LiveNotes.Where(n=>ids.Contains(n.Id)||!group.SelectNotesIndividually&&n.IslandId!=null&&ids.Contains(n.IslandId)).ToList();
    }
    public List<ColorGroup> GroupByColor(string prefix,IEnumerable<string> noteIds)
    {
        var ids=noteIds.ToHashSet();return LiveNotes.Where(n=>ids.Contains(n.Id)).GroupBy(n=>n.Color)
            .Select(g=>CreateGroup($"{prefix.Trim()} · {g.Key}",g.Select(n=>n.Id))).ToList();
    }
    public Island Collect(string a, string b)
    {
        var first = State.Notes.Single(n => n.Id == a && !n.Deleted);
        var target = State.Islands.FirstOrDefault(i => i.Id == b);
        if(target == null) {
            var other = State.Notes.Single(n => n.Id == b && !n.Deleted);
            if(other.Id == first.Id) throw new ArgumentException("Cannot collect a note with itself.");
            target = other.IslandId == null ? NewIsland("New island", other.Color) : State.Islands.Single(i => i.Id == other.IslandId);
            target.X=other.X;target.Y=other.Y;
            if(other.IslandId==null)ReplaceInGroups(other.Id,[target.Id]);
            other.IslandId=target.Id;
        }
        var oldParent=first.IslandId;first.IslandId = target.Id;
        ReplaceInGroups(a,[target.Id]);
        if(oldParent!=null&&oldParent!=target.Id&&!Members(oldParent).Any())ReplaceInGroups(oldParent,[target.Id]);
        PruneEmptyIslands(target.Id); return target;
    }
    public Island CreateIslandFrom(Note note,string name)
    {
        var island=NewIsland(name,note.Color);island.X=note.X;island.Y=note.Y;
        MoveToIsland(note,island.Id);return island;
    }
    public Island CollectNotes(string name,IEnumerable<string> noteIds)
    {
        var ids=noteIds.ToHashSet();var notes=LiveNotes.Where(n=>ids.Contains(n.Id)).ToList();
        if(notes.Count<2||string.IsNullOrWhiteSpace(name))throw new ArgumentException("An island needs a name and at least two notes.");
        Entity origin=notes[0].IslandId is string parent?State.Islands.Single(i=>i.Id==parent):notes[0];
        var island=NewIsland(name.Trim(),origin.Color);island.X=origin.X;island.Y=origin.Y;island.Pin=Clone(origin.Pin);
        foreach(var note in notes)MoveToIsland(note,island.Id);return island;
    }
    public void MoveToIsland(Note note, string? islandId)
    {
        if(islandId != null && !State.Islands.Any(i => i.Id == islandId)) throw new ArgumentException("Island not found");
        var oldParent=note.IslandId;note.IslandId = islandId; note.Hidden=false;
        if(islandId!=null)ReplaceInGroups(note.Id,[islandId]);
        if(oldParent!=null&&oldParent!=islandId&&!Members(oldParent).Any())ReplaceInGroups(oldParent,[islandId??note.Id]);
        PruneEmptyIslands(islandId);
    }
    public void Dissolve(string id)
    {
        var island = State.Islands.Single(i => i.Id == id); int offset=0;
        var members=Members(id);
        foreach(var note in members) {note.IslandId=null;note.X=island.X+offset;note.Y=island.Y+offset;offset+=28;}
        State.Islands.Remove(island); ReplaceInGroups(id,members.Select(n=>n.Id));
    }
    public void Trash(string id)
    {
        var note = State.Notes.Single(n => n.Id == id); note.Deleted=true; RemoveFromGroups(id); PruneEmptyIslands();
    }
    public void Restore(string id)
    {
        var note=State.Notes.Single(n=>n.Id==id);note.Deleted=false;note.Hidden=false;
        if(!State.Islands.Any(i=>i.Id==note.IslandId)) note.IslandId=null;
    }
    public void PruneEmptyIslands(string? except = null)
    {
        NormalizeIslands(except);
    }
    public bool NormalizeIslands(string? except=null)
    {
        bool changed=false;
        foreach(var island in State.Islands.Where(i=>i.Id!=except).ToList()) {
            var notes=Members(island.Id);if(notes.Count>1)continue;
            if(notes.Count==1){
                var note=notes[0];note.IslandId=null;note.X=island.X;note.Y=island.Y;
                note.Width=island.Expanded?Math.Min(note.Width,320):Math.Max(180,island.Width-24);
                note.Height=island.Expanded?Math.Min(note.Height,250):Math.Max(130,island.Height-40);
                note.Pin=Clone(island.Pin);note.Hidden=island.Hidden;ReplaceInGroups(island.Id,[note.Id]);
            }else RemoveFromGroups(island.Id);
            State.Islands.Remove(island);changed=true;
        }
        return changed;
    }
    private void RemoveFromGroups(string id) {foreach(var group in State.Groups) group.EntityIds.Remove(id);}
    private void ReplaceInGroups(string id,IEnumerable<string> replacements)
    {
        var next=replacements.ToArray();foreach(var group in State.Groups.Where(g=>!g.SelectNotesIndividually))if(group.EntityIds.Remove(id)){group.EntityIds.AddRange(next);group.EntityIds=group.EntityIds.Distinct().ToList();}
    }
    private static T Clone<T>(T value) => System.Text.Json.JsonSerializer.Deserialize<T>(System.Text.Json.JsonSerializer.Serialize(value))!;
}
