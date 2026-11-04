using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media.Animation;
namespace Stickynets;
internal sealed class SurfaceWindow : Window
{
    private readonly Controller app;
    public Entity Entity {get;}
    private readonly Grid root=new();
    public bool UpdatingGeometry;
    private bool destroying;
    public bool HasEditor=>cards.Any(c=>c.IsEditing);
    private readonly List<NoteCard> cards=[];
    public SurfaceWindow(Controller app,Entity entity)
    {
        this.app=app;Entity=entity;Title="Stickynets — "+app.Workspace.Name(entity);
        WindowStyle=WindowStyle.None;AllowsTransparency=true;Background=Brushes.Transparent;ShowInTaskbar=app.InspectionMode;
        ResizeMode=ResizeMode.NoResize;MinWidth=180;MinHeight=130;Width=entity.Width;Height=entity.Height;Left=entity.X;Top=entity.Y;
        Content=root;Render();
        LocationChanged+=(_,_)=>GeometryChanged();SizeChanged+=(_,_)=>GeometryChanged();
        SourceInitialized+=(_,_)=>{if(!app.InspectionMode)Native.ToolWindow(this);};
        Closing+=(_,e)=>{if(!app.Exiting&&!destroying){e.Cancel=true;Dispatcher.BeginInvoke(new Action(()=>{if(!destroying)app.HideEntity(Entity);}));}};
        PreviewKeyDown+=(_,e)=>{
            if(e.Key==Key.Escape&&!HasEditor){app.HideEntity(Entity);e.Handled=true;}
            if(Keyboard.Modifiers==ModifierKeys.Control&&e.Key==Key.N){app.NewNote();e.Handled=true;}
            if(Keyboard.Modifiers==ModifierKeys.Control&&e.Key==Key.F){app.ShowLibrary(true);e.Handled=true;}
            if(Keyboard.Modifiers==ModifierKeys.Control&&e.Key==Key.D&&!HasEditor){app.Duplicate(Entity);e.Handled=true;}
            if(Keyboard.Modifiers==ModifierKeys.Control&&e.Key==Key.V&&!HasEditor){app.Paste();e.Handled=true;}
        };
    }
    public void Render()
    {
        foreach(var card in cards)card.FinishEdit();cards.Clear();root.Children.Clear();
        if(Entity is Island island)RenderIsland(island);else {
            var card=new NoteCard(app,(Note)Entity,this){Margin=new Thickness(12),Effect=Theme.Shadow(.24)};cards.Add(card);root.Children.Add(card);
        }
        var resize=new Thumb{Width=32,Height=32,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(0,0,12,12),Cursor=Cursors.SizeNWSE,Opacity=.28,Template=ResizeTemplate()};
        System.Windows.Automation.AutomationProperties.SetName(resize,"Resize note");
        resize.DragDelta+=(_,e)=>{Width=Math.Clamp(Width+e.HorizontalChange,MinWidth,1600);Height=Math.Clamp(Height+e.VerticalChange,MinHeight,1200);};
        resize.DragCompleted+=(_,_)=>app.Changed();root.Children.Add(resize);
    }
    private static ControlTemplate ResizeTemplate()
    {
        var t=new ControlTemplate(typeof(Thumb));var hitArea=new FrameworkElementFactory(typeof(Border));hitArea.SetValue(Border.BackgroundProperty,Brushes.Transparent);
        var v=new FrameworkElementFactory(typeof(System.Windows.Shapes.Path));v.SetValue(System.Windows.Shapes.Path.DataProperty,Geometry.Parse("M4,15 L15,4 M10,15 L15,10"));v.SetValue(System.Windows.Shapes.Path.StrokeProperty,Theme.Ink);v.SetValue(System.Windows.Shapes.Path.StrokeThicknessProperty,1.0);
        v.SetValue(FrameworkElement.WidthProperty,19.0);v.SetValue(FrameworkElement.HeightProperty,19.0);v.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Right);v.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Bottom);v.SetValue(FrameworkElement.MarginProperty,new Thickness(0,0,5,5));
        hitArea.AppendChild(v);t.VisualTree=hitArea;return t;
    }
    private void RenderIsland(Island island)
    {
        var notes=app.VisibleMembers(island.Id);island.ActiveIndex=Math.Clamp(island.ActiveIndex,0,Math.Max(0,notes.Count-1));
        for(int k=island.Expanded?0:Math.Min(2,notes.Count-1);k>=1;k--) {
            root.Children.Add(new Border{Background=Theme.Pastel(island.Color),CornerRadius=new(19),Margin=new Thickness(12+(2-k)*12,12+(2-k)*12,12+k*12,28+k*10),Opacity=k==2?.75:.9,Effect=k==2?Theme.Shadow(.18):null});
        }
        var front=new Grid{Margin=new Thickness(notes.Count>1&&!island.Expanded?34:12,notes.Count>1&&!island.Expanded?34:12,12,12)};
        front.RowDefinitions.Add(new());front.RowDefinitions.Add(new(){Height=GridLength.Auto});
        if(island.Expanded) {
            var items=new WrapPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(8)};
            foreach(var note in notes){var card=new NoteCard(app,note,this){Width=280,Height=250,Margin=new Thickness(5)};cards.Add(card);items.Children.Add(card);}
            front.Children.Add(new Border{Background=Theme.Panel,CornerRadius=new(18,18,0,0),Child=new ScrollViewer{Content=items,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled}});
        }else if(notes.Count>0) {
            var card=new NoteCard(app,notes[island.ActiveIndex],this){CornerRadius=new(19,19,0,0)};cards.Add(card);front.Children.Add(card);
        }else {
            var add=Theme.TextButton("+ Add a note",()=>app.NewNote(island.Id));front.Children.Add(new Border{Background=Theme.Pastel(island.Color),CornerRadius=new(18,18,0,0),Padding=new Thickness(25),Child=add});
        }
        var footer=new Grid{Margin=new Thickness(12,3,9,4)};footer.ColumnDefinitions.Add(new());footer.ColumnDefinitions.Add(new(){Width=GridLength.Auto});
        int total=app.Workspace.Members(island.Id).Count;string countLabel=notes.Count==total?notes.Count.ToString():$"{notes.Count} of {total}";
        var label=Theme.Text(island.Name+"  ·  "+countLabel,12);label.TextTrimming=TextTrimming.CharacterEllipsis;label.Cursor=Cursors.SizeAll;label.ToolTip="Drag island · double-click to rename";
        label.MouseLeftButtonDown+=(_,e)=>{if(e.ClickCount==2)app.RenameIsland(island);else StartDrag();e.Handled=true;};footer.Children.Add(label);
        var tools=new StackPanel{Orientation=Orientation.Horizontal};
        if(!island.Expanded&&notes.Count>1) {
            tools.Children.Add(Theme.IconButton("left","Previous note",()=>{island.ActiveIndex=(island.ActiveIndex+notes.Count-1)%notes.Count;Render();app.Changed();},size:24));
            tools.Children.Add(Theme.IconButton("right","Next note",()=>{island.ActiveIndex=(island.ActiveIndex+1)%notes.Count;Render();app.Changed();},size:24));
        }
        tools.Children.Add(Theme.IconButton("grid",island.Expanded?"Collapse island":"Expand island",()=>ToggleExpand(island),size:24));
        Button? more=null;more=Theme.IconButton("more","Island options",()=>IslandMenu(more!,island),size:24);tools.Children.Add(more);Grid.SetColumn(tools,1);footer.Children.Add(tools);
        var bottom=new Border{Background=Theme.PanelAlt,CornerRadius=new(0,0,18,18),Child=footer};Grid.SetRow(bottom,1);front.Children.Add(bottom);root.Children.Add(front);
    }
    private void ToggleExpand(Island island)
    {
        island.Expanded=!island.Expanded;Width=island.Expanded?610:310;Height=island.Expanded?500:270;Render();app.Changed();app.ClampSurface(this);
    }
    private void IslandMenu(FrameworkElement target,Island island)
    {
        var menu=new ContextMenu();menu.Items.Add(Theme.Item("New note in island",()=>app.NewNote(island.Id)));
        menu.Items.Add(Theme.Item("Rename island…",()=>app.RenameIsland(island)));menu.Items.Add(Theme.Item("Copy island",()=>app.CopyIsland(island)));
        menu.Items.Add(Theme.Item("Duplicate island",()=>app.Duplicate(island)));
        menu.Items.Add(Theme.Item(island.Expanded?"Collapse to stack":"Expand to grid",()=>ToggleExpand(island)));
        var colors=Theme.Submenu("Island color","palette");foreach(string color in Workspace.Colors)colors.Items.Add(Theme.Item(color,()=>{island.Color=color;Render();app.Changed();},color==island.Color));menu.Items.Add(colors);
        var pin=Theme.Submenu("Pin island","pin");var pinMenu=app.PinMenu(island);foreach(var item in pinMenu.Items.Cast<object>().ToArray()){pinMenu.Items.Remove(item);pin.Items.Add(item);}menu.Items.Add(pin);
        menu.Items.Add(new Separator());menu.Items.Add(Theme.Item("Release all notes",()=>{app.Workspace.Dissolve(island.Id);app.Reconcile();app.Changed();}));
        menu.Items.Add(Theme.Item("Hide island",()=>app.HideEntity(island)));Theme.OpenMenu(target,menu);
    }
    public void BeginEdit(string? noteId=null)
    {
        if(Entity is Island island&&noteId!=null){var notes=app.VisibleMembers(island.Id);island.ActiveIndex=Math.Max(0,notes.FindIndex(n=>n.Id==noteId));Render();}
        cards.FirstOrDefault(c=>noteId==null||c.Note.Id==noteId)?.BeginEdit();
    }
    public void FinishEditing(){foreach(var c in cards)c.FinishEdit();}
    internal IEnumerable<Note> ExposedNotes()=>cards.Where(c=>{
        if(!c.IsVisible||c.ActualWidth<=24||c.ActualHeight<=24)return false;
        var bounds=new Rect(c.PointToScreen(new Point(12,12)),c.PointToScreen(new Point(c.ActualWidth-12,c.ActualHeight-12)));
        // Expanded islands can scroll: only the visible portion of a card is eligible.
        bounds.Intersect(new Rect(PointToScreen(new Point(12,12)),PointToScreen(new Point(ActualWidth-12,ActualHeight-12))));
        for(var parent=VisualTreeHelper.GetParent(c);parent!=null&&parent!=this;parent=VisualTreeHelper.GetParent(parent)){
            if(parent is ScrollContentPresenter viewport)
                bounds.Intersect(new Rect(viewport.PointToScreen(new Point()),viewport.PointToScreen(new Point(viewport.ActualWidth,viewport.ActualHeight))));
        }
        return Native.HasExposedArea(this,bounds);
    }).Select(c=>c.Note);
    public void Destroy(){FinishEditing();destroying=true;Close();}
    public void StartDrag()
    {
        if(Mouse.LeftButton!=MouseButtonState.Pressed)return;
        try{DragMove();app.OnDropped(this);}catch(InvalidOperationException){}
        app.UpdateAttachmentOffset(this);app.Changed();
    }
    private void GeometryChanged()
    {
        if(UpdatingGeometry)return;Entity.X=Left;Entity.Y=Top;Entity.Width=Width;Entity.Height=Height;app.Changed(false);
    }
    public void Place(Cell cell)
    {
        UpdatingGeometry=true;Left=cell.X;Top=cell.Y;Width=Math.Max(MinWidth,cell.Width);Height=Math.Max(MinHeight,cell.Height);UpdatingGeometry=false;
        Entity.X=Left;Entity.Y=Top;Entity.Width=Width;Entity.Height=Height;
    }
}
