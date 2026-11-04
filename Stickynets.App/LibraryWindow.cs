using System.Windows.Interop;
using System.Windows.Automation;
namespace Stickynets;
internal sealed class LibraryWindow : Window
{
    private readonly Controller app;
    private readonly StackPanel list=new();
    private readonly TextBox search;
    private readonly TextBlock status;
    private readonly Button notesTab,islandsTab;
    private bool islandsOnly;
    private string? groupId;
    public LibraryWindow(Controller app)
    {
        this.app=app;Title="Stickynets library";Width=274;Height=550;MinHeight=350;
        Left=app.Workspace.State.LibraryX;Top=app.Workspace.State.LibraryY;
        WindowStyle=WindowStyle.None;AllowsTransparency=true;Background=Brushes.Transparent;ResizeMode=ResizeMode.NoResize;ShowInTaskbar=true;
        var root=new Grid{Margin=new Thickness(12)};root.RowDefinitions.Add(new(){Height=GridLength.Auto});root.RowDefinitions.Add(new(){Height=GridLength.Auto});root.RowDefinitions.Add(new(){Height=GridLength.Auto});root.RowDefinitions.Add(new());root.RowDefinitions.Add(new(){Height=GridLength.Auto});
        var head=new Grid{Margin=new Thickness(17,14,12,13)};head.ColumnDefinitions.Add(new(){Width=GridLength.Auto});head.ColumnDefinitions.Add(new());head.ColumnDefinitions.Add(new(){Width=GridLength.Auto});
        head.Children.Add(new Border{Width=22,Height=22,CornerRadius=new(6),Background=Theme.Pastel("Yellow"),Margin=new Thickness(0,0,10,0)});
        var name=Theme.Text("Stickynets",17);name.FontWeight=FontWeights.SemiBold;name.Cursor=Cursors.SizeAll;name.MouseLeftButtonDown+=(_,_)=>DragMove();Grid.SetColumn(name,1);head.Children.Add(name);
        var settings=Theme.IconButton("settings","Settings and shortcuts",()=>app.ShowSettings());Grid.SetColumn(settings,2);head.Children.Add(settings);root.Children.Add(head);
        var tabs=new Grid{Margin=new Thickness(14,0,14,13)};tabs.ColumnDefinitions.Add(new());tabs.ColumnDefinitions.Add(new());
        notesTab=Theme.TextButton("Notes",()=>{islandsOnly=false;groupId=null;Refresh();});islandsTab=Theme.TextButton("Islands",()=>{islandsOnly=true;groupId=null;Refresh();});Grid.SetColumn(islandsTab,1);tabs.Children.Add(notesTab);tabs.Children.Add(islandsTab);Grid.SetRow(tabs,1);root.Children.Add(tabs);
        var searchRoot=new Grid{Margin=new Thickness(14,0,14,14)};var searchBorder=new Border{CornerRadius=new(12),BorderBrush=Theme.BorderColor,BorderThickness=new Thickness(1),Background=Theme.Input,Padding=new Thickness(10,8,8,8)};
        var searchGrid=new Grid();searchGrid.ColumnDefinitions.Add(new(){Width=new GridLength(25)});searchGrid.ColumnDefinitions.Add(new());searchGrid.ColumnDefinitions.Add(new(){Width=GridLength.Auto});searchGrid.Children.Add(Theme.Icon("search",Theme.Muted));
        search=new TextBox{FontSize=12,Foreground=Theme.White,Background=Brushes.Transparent,BorderThickness=new Thickness(0),VerticalContentAlignment=VerticalAlignment.Center,ToolTip="Search titles, Markdown, islands, and groups · Ctrl+F"};AutomationProperties.SetName(search,"Search notes");Grid.SetColumn(search,1);searchGrid.Children.Add(search);
        var watermark=Theme.Text("Search notes…",12,Theme.Muted);watermark.IsHitTestVisible=false;Grid.SetColumn(watermark,1);searchGrid.Children.Add(watermark);
        var shortcut=Theme.Text("Ctrl+F",10,Theme.Muted);shortcut.Margin=new Thickness(4,0,0,0);Grid.SetColumn(shortcut,2);searchGrid.Children.Add(shortcut);search.TextChanged+=(_,_)=>{watermark.Visibility=search.Text.Length==0?Visibility.Visible:Visibility.Collapsed;Refresh();};
        searchBorder.Child=searchGrid;searchRoot.Children.Add(searchBorder);Grid.SetRow(searchRoot,2);root.Children.Add(searchRoot);
        var scroll=new ScrollViewer{Content=list,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Margin=new Thickness(11,0,8,0)};Grid.SetRow(scroll,3);root.Children.Add(scroll);
        var bottom=new Grid{Margin=new Thickness(16,12,14,14)};bottom.ColumnDefinitions.Add(new());bottom.ColumnDefinitions.Add(new(){Width=GridLength.Auto});
        status=Theme.Text("Saved locally",10,Theme.Muted);bottom.Children.Add(status);var add=Theme.IconButton("add","New note · Shift+Tab+N",()=>app.NewNote(),size:25);Grid.SetColumn(add,1);bottom.Children.Add(add);Grid.SetRow(bottom,4);root.Children.Add(bottom);
        var shell=Theme.DarkShell(root);shell.Margin=new Thickness(10);Content=shell;
        LocationChanged+=(_,_)=>{app.Workspace.State.LibraryX=Left;app.Workspace.State.LibraryY=Top;app.Changed(false);};
        Closing+=(_,e)=>{if(!app.Exiting){e.Cancel=true;Hide();}};
        PreviewKeyDown+=(_,e)=>{
            if(e.Key==Key.Escape){if(search.Text.Length>0)search.Clear();else Hide();e.Handled=true;}
            if(Keyboard.Modifiers==ModifierKeys.Control&&e.Key==Key.F){FocusSearch();e.Handled=true;}
            if(Keyboard.Modifiers==ModifierKeys.Control&&e.Key==Key.N){app.NewNote();e.Handled=true;}
            if(Keyboard.Modifiers==ModifierKeys.Control&&e.Key==Key.V&&!search.IsKeyboardFocusWithin){app.Paste();e.Handled=true;}
        };Refresh();
    }
    public void FocusSearch(){groupId=null;Refresh();search.Focus();search.SelectAll();}
    public void SetStatus(string message)=>status.Text=message;
    public void Refresh()
    {
        if(search==null)return;list.Children.Clear();notesTab.Background=islandsOnly?Brushes.Transparent:Theme.Selected;islandsTab.Background=islandsOnly?Theme.Selected:Brushes.Transparent;
        string q=search.Text.Trim();bool Matches(string s)=>q.Length==0||s.Contains(q,StringComparison.OrdinalIgnoreCase);
        if(groupId!=null) {
            var group=app.Workspace.State.Groups.FirstOrDefault(g=>g.Id==groupId);
            if(group!=null) {
                Header(group.Name,()=>{groupId=null;Refresh();},"back","Back to library");
                var choose=Theme.TextButton("Choose notes…",()=>app.EditGroup(group),Brushes.Transparent);choose.Margin=new Thickness(2,0,2,5);list.Children.Add(choose);
                foreach(var note in app.Workspace.SelectedNotes(group).Where(n=>Matches(n.Title+" "+n.Markdown)))NoteRow(note);
                return;
            }
        }
        Header("Islands",app.CreateIsland,"add","New island");
        foreach(var island in app.Workspace.State.Islands.Where(i=>Matches(i.Name)||app.Workspace.Members(i.Id).Any(n=>Matches(n.Title+" "+n.Markdown))))EntityRow(island);
        if(!app.Workspace.State.Islands.Any())Hint("Drag a note onto another to start an island.");
        if(!islandsOnly) {
            Header(q.Length>0?"Matching notes":"Notes",()=>app.NewNote(),"add","New note");
            var notes=app.Workspace.LiveNotes.Where(n=>(q.Length>0||n.IslandId==null)&&Matches(n.Title+" "+n.Markdown)).OrderByDescending(n=>n.Updated).ToList();
            foreach(var note in notes)NoteRow(note);
            if(notes.Count==0)Hint(q.Length>0?"No matching notes.":"Your loose notes appear here.");
        }
        if(app.Workspace.State.Groups.Any()) {
            Header("Groups",app.GroupByColor,"layers","Create a group");
            foreach(var group in app.Workspace.State.Groups.Where(g=>Matches(g.Name))) {
                var b=Row(group.Name,group.Color,app.Workspace.SelectedNotes(group).Count.ToString());b.ToolTip="Open group · right-click for options";
                b.Click+=(_,_)=>{groupId=group.Id;app.ShowGroup(group);Refresh();};
                var menu=new ContextMenu();menu.Items.Add(Theme.Item("Open group",()=>app.ShowGroup(group)));menu.Items.Add(Theme.Item("Choose notes…",()=>app.EditGroup(group)));menu.Items.Add(Theme.Item("Rename group…",()=>{var value=Dialogs.Prompt("Rename group","Group name",group.Name);if(value!=null){group.Name=value;app.Changed();Refresh();}}));
                menu.Items.Add(Theme.Item("Remove group (keep all notes)",()=>{app.Workspace.State.Groups.Remove(group);app.Changed();Refresh();}));b.ContextMenu=menu;list.Children.Add(b);
            }
        }
        int trash=app.Workspace.State.Notes.Count(n=>n.Deleted);if(trash>0) {
            var b=new Button{Content=new TextBlock{Text=$"Trash · {trash}",Foreground=Theme.Muted,Margin=new Thickness(8,12,8,8)},HorizontalAlignment=HorizontalAlignment.Left};b.Click+=(_,_)=>ShowTrash();list.Children.Add(b);
        }
    }
    private void Header(string text,Action action,string icon,string tooltip)
    {
        var row=new Grid{Margin=new Thickness(8,8,3,8)};row.ColumnDefinitions.Add(new());row.ColumnDefinitions.Add(new(){Width=GridLength.Auto});
        var label=Theme.Text(text,12,Theme.Muted);label.FontWeight=FontWeights.SemiBold;label.TextTrimming=TextTrimming.CharacterEllipsis;row.Children.Add(label);
        var b=Theme.IconButton(icon,tooltip,action,size:24);Grid.SetColumn(b,1);row.Children.Add(b);list.Children.Add(row);
    }
    private void Hint(string text)=>list.Children.Add(new TextBlock{Text=text,FontSize=12,Foreground=Theme.Muted,Margin=new Thickness(9,0,9,10),TextWrapping=TextWrapping.Wrap});
    private static Button Row(string text,string color,string count="")
    {
        var row=new Grid{Width=207,Margin=new Thickness(8,7,8,7)};row.ColumnDefinitions.Add(new(){Width=new GridLength(25)});row.ColumnDefinitions.Add(new());row.ColumnDefinitions.Add(new(){Width=GridLength.Auto});
        row.Children.Add(new Border{Width=14,Height=14,CornerRadius=new(5),Background=Theme.Dot(color),HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Center});
        var title=Theme.Text(text,14);title.TextTrimming=TextTrimming.CharacterEllipsis;Grid.SetColumn(title,1);row.Children.Add(title);
        if(count.Length>0){var badge=new Border{CornerRadius=new(10),Background=Theme.ControlFill,Padding=new Thickness(7,1,7,2),Child=Theme.Text(count,11,Theme.Muted)};Grid.SetColumn(badge,2);row.Children.Add(badge);}
        return new Button{Content=row,HorizontalAlignment=HorizontalAlignment.Stretch,ToolTip=text};
    }
    private void EntityRow(Entity entity)
    {
        var b=Row(app.Workspace.Name(entity),entity.Color,entity is Island island?app.Workspace.Members(island.Id).Count.ToString():"");
        b.Click+=(_,_)=>app.ShowEntity(entity);
        var menu=new ContextMenu();menu.Items.Add(Theme.Item("Open",()=>app.ShowEntity(entity)));menu.Items.Add(Theme.Item("Duplicate",()=>app.Duplicate(entity)));
        if(entity is Island i)menu.Items.Add(Theme.Item("Rename…",()=>app.RenameIsland(i)));menu.Items.Add(Theme.Item("Hide",()=>app.HideEntity(entity)));b.ContextMenu=menu;list.Children.Add(b);
    }
    private void NoteRow(Note note)
    {
        var b=Row(note.Title,note.Color,note.IslandId!=null?"↗":"");b.Click+=(_,_)=>app.OpenNote(note);list.Children.Add(b);
    }
    private void ShowTrash()
    {
        list.Children.Clear();Header("Trash · click to restore",Refresh,"back","Back");
        foreach(var note in app.Workspace.State.Notes.Where(n=>n.Deleted).ToList()){
            var b=Row(note.Title,note.Color,"↶");b.Click+=(_,_)=>{app.Workspace.Restore(note.Id);app.Reconcile();app.Changed();ShowTrash();};list.Children.Add(b);
        }
    }
}
