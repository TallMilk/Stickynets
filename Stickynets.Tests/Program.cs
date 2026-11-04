using Stickynets.Core;

var tests = new (string, Action)[] {
    ("Appearance controls preserve neutral grey and adjust note colors",()=>{
        var color=new Rgb(120,160,200);Assert(AppearanceColors.Adjust(color,new())==color);
        var grey=AppearanceColors.Adjust(color,new(){Saturation=0});Assert(grey.R==grey.G&&grey.G==grey.B);
        var dim=AppearanceColors.Adjust(color,new(){Brightness=.5});Assert(dim.R<color.R&&dim.G<color.G&&dim.B<color.B);
        var bright=AppearanceColors.Adjust(color,new(){Brightness=1.2});Assert(bright.R>color.R&&bright.G>color.G&&bright.B>color.B);
    }),
    ("Appearance preferences save, reload and clamp invalid values",()=>{
        var dir=Path.Combine(Path.GetTempPath(),"stickynets-appearance-"+Guid.NewGuid());
        try{var store=new Store(dir);var state=new AppState{Appearance=new(){DarkMode=false,Saturation=.35,Brightness=.8}};store.Save(state);
            var loaded=store.Load().State.Appearance;Assert(!loaded.DarkMode&&loaded.Saturation==.35&&loaded.Brightness==.8);
            var invalid=new AppearanceSettings{Saturation=double.NaN,Brightness=9};invalid.Normalize();Assert(invalid.Saturation==1&&invalid.Brightness==1.2);
        }finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
    }),
    ("Duplicate island creates independent notes", () => {
        var w = new Workspace(new AppState()); var island = w.NewIsland("Ideas", "Purple");
        var n = w.NewNote("Plan", "- [ ] Build", "Purple"); n.IslandId = island.Id;
        var copy = w.DuplicateIsland(island.Id);
        var cn = w.State.Notes.Single(x => x.IslandId == copy.Id);
        Assert(cn.Id != n.Id && cn.Markdown == n.Markdown && copy.Id != island.Id);
        cn.Markdown = "Changed"; Assert(n.Markdown == "- [ ] Build");
    }),
    ("Color groups keep islands intact and include loose notes", () => {
        var w = new Workspace(new AppState()); var i = w.NewIsland("Work", "Yellow");
        w.NewNote("Child", "", "Pink").IslandId = i.Id;
        var n = w.NewNote("Loose", "", "Yellow");
        var groups = w.GroupByColor("Sprint");
        Assert(groups.Count == 1 && groups[0].EntityIds.ToHashSet().SetEquals(new[]{i.Id,n.Id}));
        Assert(w.State.Islands.Count == 1 && w.State.Notes.Count == 2);
    }),
    ("Groups follow loose notes collected into an island and released", () => {
        var w=new Workspace(new AppState());var a=w.NewNote("A");var b=w.NewNote("B");
        var group=w.GroupByColor("Focus").Single();var island=w.Collect(a.Id,b.Id);
        Assert(group.EntityIds.SequenceEqual(new[]{island.Id}));
        w.Dissolve(island.Id);Assert(group.EntityIds.ToHashSet().SetEquals(new[]{a.Id,b.Id}));
    }),
    ("Moving and dissolving islands preserves notes", () => {
        var w = new Workspace(new AppState()); var a = w.NewNote("A"); var b = w.NewNote("B");
        var i = w.Collect(a.Id,b.Id); Assert(a.IslandId == i.Id && b.IslandId == i.Id);
        w.Dissolve(i.Id); Assert(a.IslandId == null && b.IslandId == null && w.State.Notes.Count == 2);
    }),
    ("A remaining island note inherits placement, pinning and group membership", () => {
        var w=new Workspace(new AppState());var a=w.NewNote("A");var b=w.NewNote("B");var i=w.Collect(a.Id,b.Id);
        i.X=234;i.Y=123;i.Pin.Mode=PinMode.Always;var group=w.GroupByColor("Focus").Single();
        w.Trash(a.Id);
        Assert(w.State.Islands.Count==0&&b.IslandId==null&&b.X==234&&b.Y==123&&b.Pin.Mode==PinMode.Always);
        Assert(group.EntityIds.SequenceEqual(new[]{b.Id}));w.Restore(a.Id);Assert(a.IslandId==null);
    }),
    ("Moving a note out also collapses the source island", () => {
        var w=new Workspace(new AppState());var a=w.NewNote("A");var b=w.NewNote("B");w.Collect(a.Id,b.Id);
        w.MoveToIsland(a,null);Assert(w.State.Islands.Count==0&&a.IslandId==null&&b.IslandId==null);
    }),
    ("Creating an island requires two notes and preserves the source container position", () => {
        var w=new Workspace(new AppState());var a=w.NewNote("A");var b=w.NewNote("B");var old=w.Collect(a.Id,b.Id);old.X=123;old.Y=456;
        bool rejected=false;try{w.CollectNotes("Only one",new[]{a.Id});}catch(ArgumentException){rejected=true;}Assert(rejected);
        var next=w.CollectNotes("Together",new[]{a.Id,b.Id});Assert(w.State.Islands.Count==1&&w.Members(next.Id).Count==2&&next.X==123&&next.Y==456);
    }),
    ("Explicit group membership includes hidden and island notes without selecting siblings", () => {
        var w=new Workspace(new AppState());var a=w.NewNote("A");var b=w.NewNote("B");var hidden=w.NewNote("Hidden");hidden.Hidden=true;
        var i=w.Collect(a.Id,b.Id);var group=w.CreateGroup("Picked",new[]{a.Id,hidden.Id});
        Assert(group.SelectNotesIndividually&&group.EntityIds.ToHashSet().SetEquals(new[]{a.Id,hidden.Id}));
        Assert(w.SelectedNotes(group).Select(n=>n.Id).ToHashSet().SetEquals(new[]{a.Id,hidden.Id}));
        var c=w.NewNote("C");w.Collect(c.Id,i.Id);Assert(!group.EntityIds.Contains(i.Id)&&!group.EntityIds.Contains(b.Id));
        w.UpdateGroup(group,"Revised",new[]{b.Id});Assert(group.Name=="Revised"&&group.EntityIds.SequenceEqual(new[]{b.Id}));
    }),
    ("Selected color grouping does not scoop up unselected notes", () => {
        var w=new Workspace(new AppState());var a=w.NewNote("A",color:"Yellow");var b=w.NewNote("B",color:"Blue");w.NewNote("Not selected");
        var groups=w.GroupByColor("Picked",new[]{a.Id,b.Id});Assert(groups.Count==2&&groups.Sum(g=>g.EntityIds.Count)==2);
    }),
    ("Data folder is created and canonicalized before opening", () => {
        var dir=Path.Combine(Path.GetTempPath(),"stickynets folder "+Guid.NewGuid(),"notes");
        try{var store=new Store(dir);var prepared=store.EnsureDirectory();Assert(Directory.Exists(prepared)&&Path.IsPathFullyQualified(prepared));}
        finally{var parent=Path.GetDirectoryName(dir)!;if(Directory.Exists(parent))Directory.Delete(parent,true);}
    }),
    ("Atomic save reloads, corrupt data recovers backup", () => {
        var dir = Path.Combine(Path.GetTempPath(), "stickynets-test-"+Guid.NewGuid());
        try { var store = new Store(dir); var s = new AppState(); s.Notes.Add(new Note{Title="Original"}); store.Save(s);
            s.Notes[0].Title="Latest"; store.Save(s); Assert(store.Load().State.Notes[0].Title=="Latest");
            File.WriteAllText(Path.Combine(dir,"workspace.json"),"{bad");
            var recovery=store.Load(); Assert(recovery.Recovered && recovery.State.Notes[0].Title=="Original");
        } finally { if(Directory.Exists(dir)) Directory.Delete(dir,true); }
    }),
    ("Corrupt data without backup is not silently seeded", () => {
        var dir=Path.Combine(Path.GetTempPath(),"stickynets-test-"+Guid.NewGuid()); Directory.CreateDirectory(dir);
        try {File.WriteAllText(Path.Combine(dir,"workspace.json"),"broken");
            bool threw=false; try {new Store(dir).Load();} catch(InvalidDataException){threw=true;} Assert(threw);
        } finally {Directory.Delete(dir,true);}
    }),
    ("Task list toggle and continuation preserve Markdown", () => {
        Assert(MarkdownEditing.ToggleTask("Intro\n- [ ] Ship\n- [x] Done",1)=="Intro\n- [x] Ship\n- [x] Done");
        Assert(MarkdownEditing.ContinueLine("- [x] Ship")=="- [ ] ");
        Assert(MarkdownEditing.ContinueLine("  9. Item")=="  10. ");
        Assert(MarkdownEditing.ContinueLine("- ")=="");
    }),
    ("Shortcut rollover fires once and suppresses the chord", () => {
        var keys=new ChordMachine();Assert(keys.Handle(9,true,true).Consume);
        Assert(keys.Handle(0x4E,true,true).Command=="new");
        Assert(keys.Handle(0x4E,true,true).Command==null);
        Assert(keys.Handle(0x4E,false,true).Consume);
        var release=keys.Handle(9,false,true);Assert(release.Consume&&!release.ReplayTab);
        Assert(!keys.Handle(0x4E,true,true).Consume);
    }),
    ("Ordinary Shift Tab is replayed and ordinary Tab passes through", () => {
        var keys=new ChordMachine();Assert(!keys.Handle(9,true,false).Consume);
        keys.Handle(9,true,true);Assert(keys.Handle(9,false,true).ReplayTab);
        keys.Handle(9,true,true);Assert(keys.Handle(0x58,true,true).ReplayTab);
    }),
    ("Structurally invalid JSON is rejected", () => {
        var dir=Path.Combine(Path.GetTempPath(),"stickynets-test-"+Guid.NewGuid());Directory.CreateDirectory(dir);
        try{File.WriteAllText(Path.Combine(dir,"workspace.json"),"{}");bool threw=false;
            try{new Store(dir).Load();}catch(InvalidDataException){threw=true;}Assert(threw);
        }finally{Directory.Delete(dir,true);}
    }),
    ("Wrong JSON value types and null groups recover backup", () => {
        var dir=Path.Combine(Path.GetTempPath(),"stickynets-test-"+Guid.NewGuid());
        try{var store=new Store(dir);var state=new AppState();state.Notes.Add(new Note{Title="Keep"});store.Save(state);store.Save(state);
            foreach(string malformed in new[]{"{\"Version\":\"1\",\"Notes\":[],\"Islands\":[],\"Groups\":[]}","{\"Version\":1,\"Notes\":[],\"Islands\":[],\"Groups\":[null]}"}){
                File.WriteAllText(Path.Combine(dir,"workspace.json"),malformed);var result=store.Load();Assert(result.Recovered&&result.State.Notes[0].Title=="Keep");}
        }finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
    }),
    ("Flowchart parses branches, quoted nodes and edge labels", () => {
        var d=Diagram.Parse("flowchart LR\n A[\"Start here\"] --> B{Ready?}\n B -->|Yes| C[Ship]\n B -->|No| A");
        Assert(d.Kind==DiagramKind.Flowchart && d.Nodes.Count==3 && d.Edges.Count==3);
        Assert(d.Nodes.Single(n=>n.Id=="A").Label=="Start here" && d.Edges[1].Label=="Yes");
        Assert(d.Direction=="LR");
    }),
    ("Sequence parses actors and messages", () => {
        var d=Diagram.Parse("sequenceDiagram\n participant U as User\n participant N as Notes\n U->>N: Create\n N-->>U: Saved");
        Assert(d.Kind==DiagramKind.Sequence && d.Nodes.Count==2 && d.Edges.Count==2);
        Assert(d.Nodes[0].Label=="User" && d.Edges[1].Dashed);
    }),
    ("Unsupported Mermaid reports a useful error", () => {
        var d=Diagram.Parse("gantt\n title Project"); Assert(d.Error!=null && d.Error.Contains("gantt"));
    }),
    ("Grid keeps cards inside screen bounds", () => {
        var cells=Layout.Grid(16,100,70,900,600);
        Assert(cells.Count==16 && cells.All(c=>c.X>=100 && c.Y>=70 && c.X+c.Width<=1000.01 && c.Y+c.Height<=670.01));
        var off=Layout.Clamp(-500,9999,350,270,100,70,900,600); Assert(off.X==100 && off.Y==400);
        var area=Layout.ContentArea(0,0,426.7,240,true);var narrow=Layout.Grid(4,area.X,area.Y,area.Width,area.Height);
        Assert(narrow.All(c=>c.X+c.Width<=426.71&&c.Y+c.Height<=240.01));
    }),
    ("Trash restores island membership and removes stale group references", () => {
        var w=new Workspace(new AppState());var n=w.NewNote("A");w.GroupByColor("All"); w.Trash(n.Id);
        Assert(n.Deleted && w.State.Groups.All(g=>!g.EntityIds.Contains(n.Id)));
        w.Restore(n.Id);Assert(!n.Deleted);
    })
};
int failures=0;
foreach(var (name,test) in tests) try{test();Console.WriteLine("PASS "+name);}catch(Exception ex){failures++;Console.WriteLine("FAIL "+name+": "+ex.Message);}
Console.WriteLine($"{tests.Length-failures}/{tests.Length} passed");return failures==0?0:1;
static void Assert(bool condition){if(!condition)throw new Exception("Assertion failed");}
