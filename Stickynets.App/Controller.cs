using System.Diagnostics;
using System.Text.Json;
using System.Windows.Threading;
using Microsoft.Win32;
using Drawing=System.Drawing;
using Forms=System.Windows.Forms;
namespace Stickynets;
internal sealed class Controller : IDisposable
{
    public Workspace Workspace {get;}
    public bool Exiting {get;private set;}
    private readonly Store store;
    private readonly Dictionary<string,SurfaceWindow> windows=[];
    private readonly Lazy<LibraryWindow> libraryFactory;
    private readonly Lazy<ToolbarWindow> toolbarFactory;
    private LibraryWindow library=>libraryFactory.Value;
    private ToolbarWindow toolbar=>toolbarFactory.Value;
    private readonly DispatcherTimer saveTimer=new(){Interval=TimeSpan.FromMilliseconds(450)};
    private readonly DispatcherTimer libraryTimer=new(){Interval=TimeSpan.FromMilliseconds(220)};
    private readonly DispatcherTimer attachmentTimer=new(){Interval=TimeSpan.FromMilliseconds(28)};
    private readonly Native.WinEventProc eventCallback;
    private readonly List<nint> eventHooks=[];
    private readonly Forms.NotifyIcon tray;
    private readonly Drawing.Icon trayIcon;
    private readonly Hotkeys? hotkeys;
    private readonly Func<nint> getForeground;
    private bool workspaceVisible=true,showOverride,pushedBack,dirty;
    private bool suppressAttachment;
    private int restorePasses;
    private nint foreground;
    private HashSet<string>? selectedGroupNotes;
    private ColorGroup? activeGroup;
    private readonly HashSet<string> hiddenGroupNotes=[];
    private readonly HashSet<string> pendingAttachmentOffsets=[];
    private readonly bool demo;
    public bool InspectionMode=>demo;
    public void UpdateAppearance(){Theme.Apply(Workspace.State.Appearance);Changed(false);}
    internal IReadOnlyDictionary<string,SurfaceWindow> Surfaces=>windows;
    internal LibraryWindow Library=>library;
    public Controller(Store store,AppState state,bool demo,bool testing=false,bool monitorWindowEvents=false,Func<nint>? foregroundProvider=null)
    {
        this.store=store;this.demo=demo;Workspace=new(state);getForeground=foregroundProvider??Native.GetForegroundWindow;Theme.Apply(state.Appearance??=new());
        libraryFactory=new(()=>new LibraryWindow(this));toolbarFactory=new(()=>new ToolbarWindow(this));
        if(state.FirstRun){Seed();state.FirstRun=false;dirty=true;}
        if(Workspace.NormalizeIslands())dirty=true;
        saveTimer.Tick+=(_,_)=>{saveTimer.Stop();Save();};
        libraryTimer.Tick+=(_,_)=>{libraryTimer.Stop();if(libraryFactory.IsValueCreated)library.Refresh();};
        attachmentTimer.Tick+=(_,_)=>{SyncAttachments();if(restorePasses>0)restorePasses--;else attachmentTimer.Stop();};
        if(!testing)hotkeys=new Hotkeys(Command);eventCallback=OnWindowEvent;
        if(!testing||monitorWindowEvents){eventHooks.Add(Native.Listen(3,3,eventCallback));eventHooks.Add(Native.Listen(0x16,0x17,eventCallback));eventHooks.Add(Native.Listen(0x8002,0x8003,eventCallback));eventHooks.Add(Native.Listen(0x800B,0x800B,eventCallback));}
        trayIcon=CreateIcon();tray=new Forms.NotifyIcon{Icon=trayIcon,Text="Stickynets · Shift+Tab+O",Visible=!testing};
        var menu=new Forms.ContextMenuStrip();
        menu.Items.Add("Open Stickynets",null,(_,_)=>ShowAll());menu.Items.Add("New note",null,(_,_)=>NewNote());menu.Items.Add("View all notes",null,(_,_)=>ShowAll());
        menu.Items.Add("Close all to tray",null,(_,_)=>Dismiss());menu.Items.Add("Push all to back",null,(_,_)=>PushBack());menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Settings and shortcuts",null,(_,_)=>ShowSettings());menu.Items.Add("Exit Stickynets",null,(_,_)=>Exit());tray.ContextMenuStrip=menu;tray.DoubleClick+=(_,_)=>ShowAll();
    }
    public void Start(bool background)
    {
        if(background){workspaceVisible=false;Save();return;}
        ShowAll();if(dirty)Save();
    }
    public void Changed(bool updateLibrary=true)
    {
        if(Exiting)return;dirty=true;saveTimer.Stop();saveTimer.Start();
        if(updateLibrary&&libraryFactory.IsValueCreated){libraryTimer.Stop();libraryTimer.Start();}
    }
    private void Save()
    {
        if(!dirty)return;
        try{store.Save(Workspace.State);dirty=false;if(libraryFactory.IsValueCreated)library.SetStatus("Saved locally");}
        catch(Exception ex)when(ex is IOException or UnauthorizedAccessException){if(libraryFactory.IsValueCreated)library.SetStatus("Save failed · see settings");tray.ShowBalloonTip(5000,"Notes could not be saved",ex.Message,Forms.ToolTipIcon.Warning);}
    }
    public void Reconcile(bool render=true)
    {
        if(Workspace.NormalizeIslands())Changed(false);
        if(activeGroup!=null){
            selectedGroupNotes=Workspace.SelectedNotes(activeGroup).Select(n=>n.Id).ToHashSet();
            var allowed=Workspace.LiveNotes.Where(n=>selectedGroupNotes.Contains(n.Id)&&!hiddenGroupNotes.Contains(n.Id)).Select(n=>n.IslandId??n.Id).ToHashSet();
            foreach(var entity in Workspace.Entities)entity.Hidden=!allowed.Contains(entity.Id);
        }
        var entities=Workspace.Entities.ToDictionary(e=>e.Id);
        pendingAttachmentOffsets.RemoveWhere(id=>!entities.ContainsKey(id));
        foreach(var id in windows.Keys.ToList())if(!entities.ContainsKey(id)||entities[id].Hidden||!workspaceVisible){windows[id].Destroy();windows.Remove(id);}
        if(workspaceVisible)foreach(var entity in entities.Values.Where(e=>!e.Hidden)) {
            if(!windows.TryGetValue(entity.Id,out var window)) {
                window=new SurfaceWindow(this,entity);windows[entity.Id]=window;ClampSurface(window);window.ShowActivated=false;window.Show();Theme.Fade(window);
            }else if(render)window.Render();ApplyPin(window,showOverride);
        }
        if(libraryFactory.IsValueCreated)library.Refresh();
    }
    public void ShowAll()
    {
        bool filtered=ClearGroupScope();
        workspaceVisible=true;showOverride=true;pushedBack=false;foreach(var entity in Workspace.Entities)entity.Hidden=false;
        Reconcile(filtered);ClampAuxiliary(library);ClampAuxiliary(toolbar);library.Show();toolbar.Show();library.Topmost=false;toolbar.Topmost=false;
        foreach(var window in windows.Values){window.Show();Native.Raise(window);}Native.Raise(toolbar);library.Activate();Changed();
    }
    public void ShowLibrary(bool focusSearch=false)
    {
        workspaceVisible=true;ClampAuxiliary(library);ClampAuxiliary(toolbar);library.Show();toolbar.Show();library.Activate();if(focusSearch)library.FocusSearch();
    }
    public void ShowEntity(Entity entity,bool keepGroup=false)
    {
        bool filtered=!keepGroup&&ClearGroupScope();
        if(keepGroup)foreach(var id in entity is Island island?Workspace.Members(island.Id).Select(n=>n.Id):new[]{entity.Id})hiddenGroupNotes.Remove(id);
        workspaceVisible=true;entity.Hidden=false;showOverride=true;pushedBack=false;Reconcile(filtered);
        if(windows.TryGetValue(entity.Id,out var w)){w.Show();Native.Raise(w);w.Activate();}Changed();
    }
    public void OpenNote(Note note)
    {
        bool keepGroup=selectedGroupNotes?.Contains(note.Id)==true;
        Entity entity=note;
        if(note.IslandId!=null){var island=Workspace.State.Islands.First(i=>i.Id==note.IslandId);island.ActiveIndex=Workspace.Members(island.Id).Where(n=>!keepGroup||selectedGroupNotes!.Contains(n.Id)).ToList().FindIndex(n=>n.Id==note.Id);entity=island;}
        ShowEntity(entity,keepGroup);windows[entity.Id].Render();
    }
    private bool ClearGroupScope(){bool filtered=selectedGroupNotes!=null;selectedGroupNotes=null;activeGroup=null;hiddenGroupNotes.Clear();return filtered;}
    internal List<Note> VisibleMembers(string islandId)=>Workspace.Members(islandId).Where(n=>selectedGroupNotes==null||selectedGroupNotes.Contains(n.Id)&&!hiddenGroupNotes.Contains(n.Id)).ToList();
    public void HideEntity(Entity entity)
    {
        if(activeGroup!=null)foreach(var id in entity is Island island?VisibleMembers(island.Id).Select(n=>n.Id):new[]{entity.Id})hiddenGroupNotes.Add(id);
        entity.Hidden=true;if(windows.Remove(entity.Id,out var w))w.Destroy();Changed();
    }
    public void Dismiss()
    {
        workspaceVisible=false;foreach(var w in windows.Values.ToList())w.Destroy();windows.Clear();if(libraryFactory.IsValueCreated)library.Hide();if(toolbarFactory.IsValueCreated)toolbar.Hide();Save();
    }
    public void PushBack()
    {
        pushedBack=true;showOverride=false;foreach(var w in windows.Values){w.Topmost=false;Native.Bottom(w);}if(library.IsVisible)Native.Bottom(library);if(toolbar.IsVisible)Native.Bottom(toolbar);
    }
    private void Command(string command)
    {
        switch(command){case "open":if(workspaceVisible&&(library.IsVisible||windows.Values.Any(w=>w.IsVisible)))Dismiss();else ShowAll();break;
            case "view":ShowAll();break;case "new":NewNote();break;case "close":Dismiss();break;case "back":PushBack();break;case "group":GroupByColor();break;case "arrange":Arrange();break;}
    }
    public void NewNote(string? islandId=null)
    {
        ClearGroupScope();
        if(!workspaceVisible)foreach(var entity in Workspace.Entities)entity.Hidden=true;
        var note=Workspace.NewNote();var area=Native.WorkArea();var cursor=Forms.Cursor.Position;
        note.X=area.Left+area.Width*.4+(Workspace.LiveNotes.Count()%5)*18;note.Y=area.Top+area.Height*.3+(Workspace.LiveNotes.Count()%5)*18;
        note.IslandId=islandId;workspaceVisible=true;showOverride=true;pushedBack=false;
        if(islandId!=null){var island=Workspace.State.Islands.Single(i=>i.Id==islandId);island.ActiveIndex=Workspace.Members(islandId).Count-1;island.Hidden=false;}
        Reconcile();var id=islandId??note.Id;if(windows.TryGetValue(id,out var w)){w.Activate();w.BeginEdit(note.Id);}toolbar.Show();Changed();
    }
    public void CreateIsland()
    {
        PickIsland([]);
    }
    public void IslandFrom(Note note)
    {
        PickIsland([note.Id]);
    }
    private void PickIsland(IEnumerable<string> initial)
    {
        var visible=windows.Values.Where(w=>w.IsVisible).SelectMany(w=>w.ExposedNotes()).Select(n=>n.Id).ToHashSet();
        if(visible.Count<2){Dialogs.Info("An island needs two visible notes","Show or expand at least two notes first, then choose which notes to collect into an island.");return;}
        var picker=new GroupPickerWindow(Workspace,"Create an island","New island",initial,allowSplit:false,minimum:2,eligibleIds:visible);picker.ShowDialog();
        if(picker.Result is not GroupSelection selection)return;
        visible=windows.Values.Where(w=>w.IsVisible).SelectMany(w=>w.ExposedNotes()).Select(n=>n.Id).ToHashSet();
        if(selection.NoteIds.Any(id=>!visible.Contains(id))){Dialogs.Info("Show the selected notes first","All selected notes must be visible to form an island.");return;}
        ClearGroupScope();var island=Workspace.CollectNotes(selection.Name,selection.NoteIds);workspaceVisible=true;Reconcile();ShowEntity(island);Changed();
    }
    public void RenameIsland(Island island)
    {
        var name=Dialogs.Prompt("Rename island","Island name",island.Name);if(name==null)return;island.Name=name;Reconcile();Changed();
    }
    public void Move(Note note,string? islandId)
    {
        var oldIsland=Workspace.State.Islands.FirstOrDefault(i=>i.Id==note.IslandId);
        if(islandId==null&&oldIsland!=null){note.X=oldIsland.X+36;note.Y=oldIsland.Y+36;}
        Workspace.MoveToIsland(note,islandId);Reconcile();Changed();
    }
    public void Delete(Note note){Workspace.Trash(note.Id);Reconcile();Changed();}
    public void Duplicate(Entity entity)
    {
        Entity copy=entity is Island?Workspace.DuplicateIsland(entity.Id):Workspace.DuplicateNote(entity.Id);
        Reconcile();if(copy is Note n)OpenNote(n);else ShowEntity(copy);Changed();
    }
    public void OnDropped(SurfaceWindow source)
    {
        if(source.Entity is not Note note||!source.IsVisible||source.Entity.Hidden)return;
        var physical=Forms.Cursor.Position;var front=Native.WindowAtPoint(new Point(physical.X,physical.Y),Native.Handle(source));
        var target=windows.Values.FirstOrDefault(w=>w!=source&&Native.Handle(w)==front&&!w.Entity.Hidden&&w.IsVisible);
        if(target==null)return;var local=target.PointFromScreen(new Point(physical.X,physical.Y));
        if(local.X<=25||local.X>=target.ActualWidth-25||local.Y<=25||local.Y>=target.ActualHeight-25)return;
        Workspace.Collect(note.Id,target.Entity.Id);Reconcile();Changed();
    }
    public void GroupByColor()
    {
        if(!Workspace.LiveNotes.Any()){NewNote();return;}
        var picker=new GroupPickerWindow(Workspace,"Create a group","Collection "+(Workspace.State.Groups.Count+1));picker.ShowDialog();
        if(picker.Result is not GroupSelection selection)return;
        if(selection.SplitByColor)Workspace.GroupByColor(selection.Name,selection.NoteIds);else Workspace.CreateGroup(selection.Name,selection.NoteIds);
        ShowLibrary();library.Refresh();Changed();
    }
    public void EditGroup(ColorGroup group)
    {
        var picker=new GroupPickerWindow(Workspace,"Choose notes for group",group.Name,Workspace.SelectedNotes(group).Select(n=>n.Id),allowSplit:false);picker.ShowDialog();
        if(picker.Result is not GroupSelection selection)return;Workspace.UpdateGroup(group,selection.Name,selection.NoteIds);
        if(activeGroup==group)ShowGroup(group);library.Refresh();Changed();
    }
    public void ShowGroup(ColorGroup group)
    {
        activeGroup=group;hiddenGroupNotes.Clear();selectedGroupNotes=Workspace.SelectedNotes(group).Select(n=>n.Id).ToHashSet();
        var ids=Workspace.LiveNotes.Where(n=>selectedGroupNotes.Contains(n.Id)).Select(n=>n.IslandId??n.Id).ToHashSet();
        foreach(var entity in Workspace.Entities)entity.Hidden=!ids.Contains(entity.Id);
        foreach(var island in Workspace.State.Islands)island.ActiveIndex=0;
        workspaceVisible=true;showOverride=true;pushedBack=false;Reconcile();toolbar.Show();Changed();
    }
    public void Arrange()
    {
        if(!workspaceVisible)ShowAll();var area=Native.WorkArea();var current=windows.Values.Where(w=>!w.Entity.Hidden).ToList();
        var content=Layout.ContentArea(area.Left,area.Top,area.Width,area.Height,library.IsVisible);
        var cells=Layout.Grid(current.Count,content.X,content.Y,content.Width,content.Height);
        for(int i=0;i<current.Count;i++){current[i].Place(cells[i]);UpdateAttachmentOffset(current[i]);}Changed();
    }
    public void ClampSurface(SurfaceWindow window)
    {
        var area=Native.WorkArea(window);window.Place(Layout.Clamp(window.Left,window.Top,window.Width,window.Height,area.Left,area.Top,area.Width,area.Height));
    }
    private static void ClampAuxiliary(Window window)
    {
        var area=Native.WorkArea(window);var cell=Layout.Clamp(window.Left,window.Top,window.Width,window.Height,area.Left,area.Top,area.Width,area.Height);
        window.Left=cell.X;window.Top=cell.Y;window.Width=cell.Width;window.Height=cell.Height;
    }
    public ContextMenu PinMenu(Entity entity)
    {
        var menu=new ContextMenu();
        menu.Items.Add(Theme.Item("Normal window",()=>SetPin(entity,PinMode.Normal),entity.Pin.Mode==PinMode.Normal));
        menu.Items.Add(Theme.Item("Always on top",()=>SetPin(entity,PinMode.Always),entity.Pin.Mode==PinMode.Always));
        menu.Items.Add(Theme.Item("Keep with a specific window…",()=>{
            suppressAttachment=true;
            try{var target=Dialogs.PickWindow();if(target==null)return;
                entity.Pin=new PinSettings{Mode=PinMode.Application,Handle=(long)target.Handle,ProcessId=target.ProcessId,ProcessName=target.ProcessName,WindowTitle=target.Title};
                pendingAttachmentOffsets.Add(entity.Id);Native.RevealTarget(target.Handle);foreground=target.Handle;
                if(windows.TryGetValue(entity.Id,out var w))w.Render();
                showOverride=false;pushedBack=false;restorePasses=6;attachmentTimer.Start();Changed();
            }finally{suppressAttachment=false;SyncAttachments();}
        },entity.Pin.Mode==PinMode.Application));
        if(entity.Pin.Mode==PinMode.Application)menu.Items.Add(new MenuItem{Header="Attached to: "+entity.Pin.WindowTitle,IsEnabled=false});return menu;
    }
    private void SetPin(Entity entity,PinMode mode)
    {
        entity.Pin=new PinSettings{Mode=mode};pendingAttachmentOffsets.Remove(entity.Id);pushedBack=false;
        if(windows.TryGetValue(entity.Id,out var w)){w.Topmost=mode==PinMode.Always;w.Render();}Changed();
    }
    private void ApplyPin(SurfaceWindow w,bool force)
    {
        if(pushedBack){w.Topmost=false;return;}
        if(w.Entity.Pin.Mode==PinMode.Always){w.Topmost=true;return;}
        if(w.Entity.Pin.Mode==PinMode.Normal){w.Topmost=false;return;}
        if(force){w.Show();Native.RaiseTopmost(w);return;}
        SyncAttachment(w,foreground);
    }
    private nint ResolveTarget(PinSettings pin)
    {
        nint handle=(nint)pin.Handle;
        bool existing=false;
        if(Native.IsWindow(handle)){Native.GetWindowThreadProcessId(handle,out var pid);existing=pid==pin.ProcessId;if(existing&&Native.IsWindowVisible(handle))return handle;}
        var match=Native.Windows().FirstOrDefault(t=>t.ProcessName==pin.ProcessName&&t.Title==pin.WindowTitle);
        if(match!=null){pin.Handle=(long)match.Handle;pin.ProcessId=match.ProcessId;return match.Handle;}return existing?handle:0;
    }
    public void UpdateAttachmentOffset(SurfaceWindow w)
    {
        var pin=w.Entity.Pin;if(pin.Mode!=PinMode.Application)return;var target=ResolveTarget(pin);
        if(target==0||Native.IsIconic(target)||!Native.GetWindowRect(target,out var rect)||rect.Left<=-30000||rect.Top<=-30000)return;var dpi=VisualTreeHelper.GetDpi(w);
        pin.OffsetX=w.Left-rect.Left/dpi.DpiScaleX;pin.OffsetY=w.Top-rect.Top/dpi.DpiScaleY;
    }
    private void OnWindowEvent(nint hook,uint evt,nint hwnd,int obj,int child,uint thread,uint time)
    {
        if(hwnd==0||obj!=0||child!=0||Exiting)return;
        if(evt==3){
            // Notifications can arrive late; always use the window that is active now.
            var current=getForeground();if(current!=0&&!Native.IsOurWindow(current)){foreground=current;showOverride=false;}
            else if(Native.IsOurWindow(hwnd))return;
        }else {
            Native.GetWindowThreadProcessId(hwnd,out var pid);
            if(!windows.Values.Any(w=>w.Entity.Pin.Mode==PinMode.Application&&(w.Entity.Pin.Handle==(long)hwnd||evt==0x8002&&w.Entity.Pin.ProcessId==pid)))return;
            if(evt is 0x16 or 0x17){showOverride=false;if(evt==0x17)restorePasses=6;}
        }
        // Do not debounce indefinitely while a window is animating. Restore gets a short, finite settling period.
        if(!attachmentTimer.IsEnabled)attachmentTimer.Start();
    }
    private void SyncAttachments()
    {
        if(suppressAttachment||!workspaceVisible||Exiting||showOverride)return;
        var current=getForeground();
        if(current!=0&&!Native.IsOurWindow(current))foreground=current;
        else if(!Native.IsWindow(foreground))foreground=0;
        // While a picker or note owns focus, use that current window rather than a stale external foreground.
        nint active=current!=0?current:foreground;
        foreach(var w in windows.Values)if(w.Entity.Pin.Mode==PinMode.Application)SyncAttachment(w,active);
    }
    internal void SyncAttachment(SurfaceWindow w,nint active)
    {
        var pin=w.Entity.Pin;var target=ResolveTarget(pin);
        if(target==0||!Native.IsDisplayed(target)){w.Hide();return;}
        bool relevant=active==target || Native.GetAncestor(active,2)==target || Native.GetAncestor(active,3)==target || Native.IsOurWindow(active);
        if(!relevant){w.Hide();return;}
        if(Native.GetWindowRect(target,out var rect)&&rect.Left>-30000&&rect.Top>-30000&&rect.Right>rect.Left&&rect.Bottom>rect.Top){
            if(pendingAttachmentOffsets.Remove(w.Entity.Id))UpdateAttachmentOffset(w);
            var dpi=VisualTreeHelper.GetDpi(w);w.UpdatingGeometry=true;w.Left=rect.Left/dpi.DpiScaleX+pin.OffsetX;w.Top=rect.Top/dpi.DpiScaleY+pin.OffsetY;w.UpdatingGeometry=false;
            w.Entity.X=w.Left;w.Entity.Y=w.Top;
        }
        if(pushedBack){w.Topmost=false;if(w.IsVisible)Native.Bottom(w);return;}
        if(!w.IsVisible){w.ShowActivated=false;w.Show();}Native.RaiseTopmost(w);
    }
    public void CopyText(Note note)=>ClipboardAction(()=>Clipboard.SetText("# "+note.Title+"\n\n"+note.Markdown));
    public void FullMermaidPreview(Note note)=>MermaidPreview.Open(note,Path.Combine(store.DirectoryPath,"previews"));
    internal ProcessStartInfo PrepareDataFolder()=>PrepareDataFolder(store);
    internal static ProcessStartInfo PrepareDataFolder(Store targetStore)
    {
        string directory=targetStore.EnsureDirectory(),workspacePath=Path.Combine(directory,"workspace.json");
        string physical=File.Exists(workspacePath)?Path.GetDirectoryName(Native.PhysicalPath(workspacePath))!:Native.PhysicalPath(directory);
        return new(physical){UseShellExecute=true,Verb="open"};
    }
    public void OpenDataFolder()
    {
        try{Process.Start(PrepareDataFolder());}
        catch(Exception ex)when(ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception){Dialogs.Info("Could not open data folder",ex.Message);}
    }
    public void CopyNote(Note note)=>ClipboardAction(()=>{
        var data=new DataObject();data.SetData("Stickynets.Note.v1",JsonSerializer.Serialize(note));data.SetText("# "+note.Title+"\n\n"+note.Markdown);Clipboard.SetDataObject(data,true);
    });
    private record IslandTransfer(Island Island,List<Note> Notes);
    public void CopyIsland(Island island)=>ClipboardAction(()=>{
        var data=new DataObject();var notes=Workspace.Members(island.Id);data.SetData("Stickynets.Island.v1",JsonSerializer.Serialize(new IslandTransfer(island,notes)));
        data.SetText(string.Join("\n\n---\n\n",notes.Select(n=>"# "+n.Title+"\n\n"+n.Markdown)));Clipboard.SetDataObject(data,true);
    });
    public void Paste()
    {
        ClipboardAction(()=>{
            if(Clipboard.ContainsData("Stickynets.Island.v1")){
                var json=Clipboard.GetData("Stickynets.Island.v1") as string;if(json==null)return;
                var transfer=JsonSerializer.Deserialize<IslandTransfer>(json);if(transfer==null)return;
                var island=transfer.Island;island.Id=Guid.NewGuid().ToString("N");island.Name+=" copy";island.X+=30;island.Y+=30;island.Hidden=false;Workspace.State.Islands.Add(island);
                foreach(var n in transfer.Notes){n.Id=Guid.NewGuid().ToString("N");n.IslandId=island.Id;n.Deleted=false;Workspace.State.Notes.Add(n);}ShowEntity(island);
            }else if(Clipboard.ContainsData("Stickynets.Note.v1")){
                var json=Clipboard.GetData("Stickynets.Note.v1") as string;if(json==null)return;
                var note=JsonSerializer.Deserialize<Note>(json);if(note==null)return;note.Id=Guid.NewGuid().ToString("N");note.IslandId=null;note.Deleted=false;note.Hidden=false;note.X+=30;note.Y+=30;Workspace.State.Notes.Add(note);ShowEntity(note);
            }else if(Clipboard.ContainsText()){
                var note=Workspace.NewNote("Pasted note",Clipboard.GetText());ShowEntity(note);
            }
            Reconcile();Changed();
        });
    }
    public void ClipboardAction(Action action)
    {
        try{action();}catch(System.Runtime.InteropServices.ExternalException){Dialogs.Info("Clipboard is busy","Another application is using the clipboard. Try copying again in a moment.");}
        catch(JsonException){Dialogs.Info("Could not paste","The clipboard note is not valid. Copy the original note again.");}
    }
    public ContextMenu CommandsMenu()
    {
        var menu=new ContextMenu();menu.Items.Add(Theme.Item("New note   Shift+Tab+N",()=>NewNote()));menu.Items.Add(Theme.Item("New island…",CreateIsland));menu.Items.Add(Theme.Item("Paste note / island   Ctrl+V",Paste));
        menu.Items.Add(new Separator());menu.Items.Add(Theme.Item("View all notes   Shift+Tab+V",ShowAll));menu.Items.Add(Theme.Item("Arrange in grid   Shift+Tab+A",Arrange));
        menu.Items.Add(Theme.Item("Create a group…   Shift+Tab+G",GroupByColor));menu.Items.Add(Theme.Item("Push all to back   Shift+Tab+B",PushBack));menu.Items.Add(Theme.Item("Close all to tray   Shift+Tab+C",Dismiss));
        menu.Items.Add(new Separator());menu.Items.Add(Theme.Item("Settings and shortcuts",ShowSettings));return menu;
    }
    public void ShowSettings()
    {
        var w=Dialogs.Shell("Stickynets settings",530,Math.Min(740,Native.WorkArea().Height-28));var panel=new StackPanel{Margin=new Thickness(27)};
        panel.Children.Add(Theme.Text("Make room for a thought.",24));panel.Children.Add(new TextBlock{Text="Stickynets 1.2  ·  native, local, ready when you are",Foreground=Theme.Muted,Margin=new Thickness(0,8,0,20),FontSize=12});
        panel.Children.Add(new AppearancePanel(this));
        foreach(var (label,key) in new[]{("Open / dismiss workspace","O"),("View all notes","V"),("New note","N"),("Close all to tray","C"),("Push notes to back","B"),("Choose notes for a group","G"),("Arrange in a grid","A")}) {
            var row=new Grid{Margin=new Thickness(0,3,0,3)};row.ColumnDefinitions.Add(new());row.ColumnDefinitions.Add(new(){Width=GridLength.Auto});row.Children.Add(Theme.Text(label,13));var shortcut=Theme.Text("Shift + Tab + "+key,12,Theme.Muted);Grid.SetColumn(shortcut,1);row.Children.Add(shortcut);panel.Children.Add(row);
        }
        panel.Children.Add(new TextBlock{Text="Hold Shift and Tab, then press the letter.\nEdit: Ctrl+E · Done: Ctrl+Enter · Find: Ctrl+F\nDrag a title onto another note or island to collect it.",Foreground=Theme.Muted,Margin=new Thickness(0,16,0,14),FontSize=12,LineHeight=21});
        var startup=new CheckBox{Content="Start quietly with Windows",Foreground=Theme.White,IsChecked=StartupEnabled(),Margin=new Thickness(0,5,0,16)};
        startup.Click+=(_,_)=>{try{using var run=Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");if(startup.IsChecked==true)run.SetValue("Stickynets","\""+Environment.ProcessPath+"\" --background");else run.DeleteValue("Stickynets",false);}catch(UnauthorizedAccessException){startup.IsChecked=false;Dialogs.Info("Startup unavailable","Windows could not save this startup preference.");}};panel.Children.Add(startup);
        using var process=Process.GetCurrentProcess();panel.Children.Add(Theme.Text($"Memory now: {process.WorkingSet64/1048576.0:F0} MB  ·  {Workspace.LiveNotes.Count()} notes",12,Theme.Muted));
        var buttons=new WrapPanel{Margin=new Thickness(0,17,0,10)};buttons.Children.Add(Theme.TextButton("Data folder",OpenDataFolder));
        buttons.Children.Add(Theme.TextButton("Markdown & Mermaid",()=>Dialogs.Info("Write naturally","Use # headings, **bold**, *italic*, bullets, numbered lists, and - [ ] checklists. Press Enter to continue a list. Blank list items end the list.\n\nUse a fenced ```mermaid block for diagrams. Native preview supports flowchart / graph, sequenceDiagram, and stateDiagram-v2. For the complete Mermaid language, choose Complete Mermaid preview in the note menu. It renders offline in your browser using the bundled official renderer. Browser memory is separate from the native app.\n\nNotes save as you type. The app keeps a previous-good backup. Copy notes or islands, then use Paste in the toolbar menu to create independent copies.")));panel.Children.Add(buttons);
        var bottom=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,15,0,0)};bottom.Children.Add(Theme.TextButton("Exit app",()=>{w.Close();Exit();},Brushes.Transparent));bottom.Children.Add(Theme.TextButton("Done",()=>w.Close()));panel.Children.Add(bottom);
        w.Content=Theme.DarkShell(new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});w.ShowDialog();
    }
    private static bool StartupEnabled(){using var run=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");return run?.GetValue("Stickynets")!=null;}
    public void Exit()
    {
        Save();if(dirty){Dialogs.Info("Notes are not saved","Windows could not save your latest changes. Free disk space or check folder access, then try exiting again. Your notes are still open.");return;}
        Exiting=true;Application.Current.Shutdown();
    }
    public void Dispose()
    {
        Exiting=true;saveTimer.Stop();libraryTimer.Stop();attachmentTimer.Stop();Save();hotkeys?.Dispose();foreach(var hook in eventHooks)if(hook!=0)Native.UnhookWinEvent(hook);tray.Visible=false;tray.Dispose();trayIcon.Dispose();
    }
    private static Drawing.Icon CreateIcon()
    {
        using var bitmap=new Drawing.Bitmap(32,32);using(var g=Drawing.Graphics.FromImage(bitmap)){g.SmoothingMode=Drawing.Drawing2D.SmoothingMode.AntiAlias;g.Clear(Drawing.Color.Transparent);using var b=new Drawing.Drawing2D.LinearGradientBrush(new Drawing.Point(0,0),new Drawing.Point(32,32),Drawing.Color.FromArgb(255,242,165),Drawing.Color.FromArgb(245,203,73));g.FillRoundedRectangle(b,new Drawing.Rectangle(3,3,26,26),6);}
        nint handle=bitmap.GetHicon();try{return (Drawing.Icon)Drawing.Icon.FromHandle(handle).Clone();}finally{DestroyIcon(handle);}
    }
    [System.Runtime.InteropServices.DllImport("user32.dll")]private static extern bool DestroyIcon(nint icon);
    private void Seed()
    {
        var area=Native.WorkArea();double x=area.Left,y=area.Top,w=area.Width,h=area.Height;
        Workspace.State.LibraryX=x+22;Workspace.State.LibraryY=y+h*.19;
        Note Add(string title,string text,string color,double px,double py,double width=330,double height=270){var n=Workspace.NewNote(title,text,color);n.X=x+w*px;n.Y=y+h*py;n.Width=width;n.Height=height;return n;}
        Add("Finish note animation","- [ ] Smoother appear\n- [ ] Smoother dismiss\n- [x] Test on Windows\n- [ ] Test on Linux","Yellow",.29,.36);
        Add("v0.1 goals","- [x] Summon / dismiss hotkey\n- [x] Create, edit, move notes\n- [ ] Pin notes\n- [ ] Basic islands (manual)\n- [ ] Search (Ctrl+F)","Green",.73,.19,340,280);
        Add("Email Alex tomorrow","about the icons.","Pink",.22,.72,310,145);
        var ideas=Workspace.NewIsland("Project","Purple");ideas.X=x+w*.51;ideas.Y=y+h*.36;ideas.Width=370;ideas.Height=330;
        Add("Project ideas","- Note folders (stacking)\n- Canvas zoom\n- Themes\n- Plugin system?","Purple",0,0).IslandId=ideas.Id;
        Add("A small flow","```mermaid\nflowchart TD\n A[Catch a thought] --> B{Keep it?}\n B -->|Yes| C[Make a note]\n B -->|Later| D[Create an island]\n```","Purple",0,0).IslandId=ideas.Id;
        Add("Markdown, naturally","## A little structure\n**Bold ideas**, *quiet details*, and `code`.\n\n- [ ] Click a task to complete it\n- [ ] Double-click a note to edit\n\nYour notes save as you type.","Purple",0,0).IslandId=ideas.Id;
        var later=Workspace.NewIsland("Inbox","Blue");later.X=x+w*.76;later.Y=y+h*.56;later.Width=330;later.Height=300;
        Add("Later","- Sync (optional)\n- Rich text?\n- Cross-device?\n- Share / export","Blue",0,0).IslandId=later.Id;
        Add("Quick keys","**Shift + Tab + N** → new thought\n**Shift + Tab + O** → open / dismiss\n**Shift + Tab + V** → see everything\n\nPin a note to keep it nearby.","Blue",0,0).IslandId=later.Id;
        Add("A conversation","```mermaid\nsequenceDiagram\n participant U as You\n participant N as Notes\n U->>N: A new thought\n N-->>U: Saved locally\n```","Blue",0,0).IslandId=later.Id;
    }
}
internal static class GraphicsExtensions
{
    public static void FillRoundedRectangle(this Drawing.Graphics g,Drawing.Brush brush,Drawing.Rectangle rect,int radius)
    {
        using var path=new Drawing.Drawing2D.GraphicsPath();int d=radius*2;path.AddArc(rect.X,rect.Y,d,d,180,90);path.AddArc(rect.Right-d,rect.Y,d,d,270,90);path.AddArc(rect.Right-d,rect.Bottom-d,d,d,0,90);path.AddArc(rect.X,rect.Bottom-d,d,d,90,90);path.CloseFigure();g.FillPath(brush,path);
    }
}
