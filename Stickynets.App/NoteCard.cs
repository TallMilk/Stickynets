using System.Text.RegularExpressions;
using System.Windows.Automation;
using System.Windows.Media.Imaging;
namespace Stickynets;
internal sealed class NoteCard : Border
{
    private readonly Controller app;
    public readonly Note Note;
    private readonly SurfaceWindow surface;
    private readonly Grid layout=new();
    private readonly ContentControl body=new();
    private readonly Grid header=new();
    private readonly TextBlock title;
    private readonly Button editButton;
    private TextBox? editor,titleEditor;
    private bool editing;
    private readonly ScaleTransform contentScale=new(1,1);
    public bool IsEditing=>editing;
    public NoteCard(Controller app,Note note,SurfaceWindow surface)
    {
        this.app=app;Note=note;this.surface=surface;
        Background=Theme.Pastel(note.Color);CornerRadius=new(14);Padding=new Thickness(16);
        BorderThickness=new Thickness(1);BorderBrush=Theme.Brush("#60FFFFFF");
        layout.LayoutTransform=contentScale;layout.RowDefinitions.Add(new(){Height=GridLength.Auto});layout.RowDefinitions.Add(new());
        header.ColumnDefinitions.Add(new());header.ColumnDefinitions.Add(new(){Width=GridLength.Auto});
        title=new TextBlock{Text=note.Title,FontFamily=Theme.Hand,FontWeight=FontWeights.SemiBold,FontSize=18,Foreground=Theme.Ink,TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center,Cursor=Cursors.SizeAll,ToolTip="Drag to move · double-click to edit"};
        title.MouseLeftButtonDown+=(_,e)=>{if(e.ClickCount==2){BeginEdit(true);e.Handled=true;}else {surface.StartDrag();e.Handled=true;}};
        header.Children.Add(title);
        var buttons=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(4,-3,-9,0)};
        editButton=Theme.IconButton("edit","Edit note · Ctrl+E",()=>{if(editing)FinishEdit();else BeginEdit();},Theme.Ink,25);
        buttons.Children.Add(editButton);
        var pin=Theme.IconButton("pin","Pin note or island",()=>ShowPinMenu(pinTarget!),Theme.Ink,25);pinTarget=pin;
        if(surface.Entity.Pin.Mode!=PinMode.Normal)pin.Background=Theme.Brush("#25000000");buttons.Children.Add(pin);
        Button? more=null;more=Theme.IconButton("more","Note options",()=>ShowMenu(more!),Theme.Ink,25);buttons.Children.Add(more);
        Grid.SetColumn(buttons,1);header.Children.Add(buttons);layout.Children.Add(header);
        buttons.Visibility=Visibility.Collapsed;
        MouseEnter+=(_,_)=>buttons.Visibility=Visibility.Visible;
        MouseLeave+=(_,_)=>{if(!editing)buttons.Visibility=Visibility.Collapsed;};
        body.Margin=new Thickness(0,12,0,0);Grid.SetRow(body,1);layout.Children.Add(body);Child=layout;
        PreviewMouseLeftButtonDown+=(_,e)=>{if(e.ClickCount==2&&!editing&&e.OriginalSource is not System.Windows.Controls.Primitives.ButtonBase){BeginEdit();e.Handled=true;}};
        PreviewKeyDown+=OnKey;Render();
        SizeChanged+=(_,_)=>{
            double scale=Theme.NoteScale(ActualWidth,ActualHeight);if(Math.Abs(contentScale.ScaleX-scale)<.005)return;
            bool joined=CornerRadius.BottomLeft==0&&CornerRadius.BottomRight==0;
            contentScale.ScaleX=scale;contentScale.ScaleY=scale;Padding=new Thickness(16*scale);CornerRadius=new(14*scale,14*scale,joined?0:14*scale,joined?0:14*scale);
        };
    }
    private readonly Button? pinTarget;
    private void Render()
    {
        title.Text=Note.Title;
        body.Content=new ScrollViewer{Content=MarkdownView.Build(Note.Markdown,line=>{Note.Markdown=MarkdownEditing.ToggleTask(Note.Markdown,line);Note.Updated=DateTime.UtcNow;app.Changed();Render();}),VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Padding=new Thickness(0,0,3,0)};
    }
    public void BeginEdit(bool focusTitle=false)
    {
        if(editing)return;editing=true;
        title.Visibility=Visibility.Collapsed;
        titleEditor=new TextBox{Text=Note.Title,FontFamily=Theme.Hand,FontSize=18,FontWeight=FontWeights.SemiBold,Background=Brushes.Transparent,Foreground=Theme.Ink,SelectionBrush=Theme.Brush("#60808080"),SelectionTextBrush=Theme.Ink,BorderThickness=new Thickness(0,0,0,1),BorderBrush=Theme.Brush("#3020252E"),Margin=new Thickness(0,0,4,0)};
        AutomationProperties.SetName(titleEditor,"Note title");titleEditor.TextChanged+=(_,_)=>{Note.Title=titleEditor.Text;app.Changed();};header.Children.Add(titleEditor);
        editor=new TextBox{Text=Note.Markdown,AcceptsReturn=true,AcceptsTab=true,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,FontFamily=new("Cascadia Mono, Consolas"),FontSize=14,Background=Brushes.Transparent,Foreground=Theme.Ink,BorderThickness=new Thickness(0),Padding=new Thickness(0),IsUndoEnabled=true,SelectionBrush=Theme.Brush("#60808080"),SelectionTextBrush=Theme.Ink};
        AutomationProperties.SetName(editor,"Note markdown");editor.TextChanged+=(_,_)=>{Note.Markdown=editor.Text;Note.Updated=DateTime.UtcNow;app.Changed();};editor.PreviewKeyDown+=EditKey;
        body.Content=editor;editButton.Content=Theme.Icon("check",Theme.Ink);editButton.ToolTip="Done · Ctrl+Enter";
        Dispatcher.BeginInvoke(new Action(()=>{if(focusTitle){titleEditor.Focus();titleEditor.SelectAll();}else{editor.Focus();editor.CaretIndex=editor.Text.Length;}}));
    }
    public void FinishEdit()
    {
        if(!editing)return;editing=false;if(titleEditor!=null)header.Children.Remove(titleEditor);
        title.Visibility=Visibility.Visible;editor=null;titleEditor=null;editButton.Content=Theme.Icon("edit",Theme.Ink);editButton.ToolTip="Edit note · Ctrl+E";
        if(string.IsNullOrWhiteSpace(Note.Title))Note.Title="Untitled";app.Changed();Render();
    }
    private void OnKey(object sender,KeyEventArgs e)
    {
        if(e.Key==Key.E && Keyboard.Modifiers.HasFlag(ModifierKeys.Control)){if(editing)FinishEdit();else BeginEdit();e.Handled=true;}
        if(editing && (e.Key==Key.Escape || e.Key==Key.Enter&&Keyboard.Modifiers.HasFlag(ModifierKeys.Control))){FinishEdit();e.Handled=true;}
    }
    private void EditKey(object sender,KeyEventArgs e)
    {
        if(editor==null)return;
        if(e.Key==Key.Enter && Keyboard.Modifiers==ModifierKeys.None) {
            int caret=editor.CaretIndex;int start=caret==0?0:editor.Text.LastIndexOf('\n',Math.Max(0,caret-1))+1;
            string current=editor.Text[start..caret].TrimEnd('\r');string prefix=MarkdownEditing.ContinueLine(current);
            if(prefix.Length>0){editor.SelectedText=Environment.NewLine+prefix;editor.CaretIndex=caret+Environment.NewLine.Length+prefix.Length;e.Handled=true;}
            else if(Regex.IsMatch(current,@"^\s*([-*+]\s+(\[[ xX]\]\s*)?|\d+[.)]\s*)$")) {editor.Select(start,caret-start);editor.SelectedText="";e.Handled=true;}
        }
        else if(e.Key==Key.Tab) {
            int start=editor.SelectionStart,len=editor.SelectionLength;
            if(Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)){
                int lineStart=editor.Text.LastIndexOf('\n',Math.Max(0,start-1))+1;
                if(editor.Text[lineStart..].StartsWith("  ")){editor.Select(lineStart,2);editor.SelectedText="";editor.CaretIndex=Math.Max(lineStart,start-2);}
            }else{editor.SelectedText="  ";editor.CaretIndex=start+2;}e.Handled=true;
        }
        else if(Keyboard.Modifiers.HasFlag(ModifierKeys.Control)&&e.Key is Key.B or Key.I) {
            string marker=e.Key==Key.B?"**":"*";int start=editor.SelectionStart;string selected=editor.SelectedText;
            editor.SelectedText=marker+selected+marker;editor.Select(start+marker.Length,selected.Length);e.Handled=true;
        }
    }
    private void ShowPinMenu(FrameworkElement target)=>Theme.OpenMenu(target,app.PinMenu(surface.Entity));
    private void ShowMenu(FrameworkElement target)
        =>Theme.OpenMenu(target,BuildOptionsMenu());
    internal ContextMenu BuildOptionsMenu()
    {
        var menu=new ContextMenu();menu.Items.Add(Theme.Item(editing?"Done editing  Ctrl+Enter":"Edit Markdown  Ctrl+E",()=>{if(editing)FinishEdit();else BeginEdit();}));
        menu.Items.Add(Theme.Item("Copy text (Markdown)",()=>app.CopyText(Note)));
        menu.Items.Add(Theme.Item("Copy note",()=>app.CopyNote(Note)));
        menu.Items.Add(Theme.Item("Duplicate note",()=>app.Duplicate(Note)));
        menu.Items.Add(Theme.Item("Copy as image",CopyImage));menu.Items.Add(new Separator());
        menu.Items.Add(Theme.Item("App appearance…",app.ShowSettings));
        if(MermaidPreview.ContainsDiagram(Note.Markdown))menu.Items.Add(Theme.Item("Complete Mermaid preview (browser)",()=>app.FullMermaidPreview(Note)));
        var colors=Theme.Submenu("Note color","palette");foreach(string color in Workspace.Colors)colors.Items.Add(Theme.Item(color,()=>{Note.Color=color;Background=Theme.Pastel(color);app.Changed();},color==Note.Color));menu.Items.Add(colors);
        var move=Theme.Submenu("Move to island","folder");
        move.Items.Add(Theme.Item("New island…",()=>app.IslandFrom(Note)));
        foreach(var island in app.Workspace.State.Islands.ToList()){var i=island;move.Items.Add(Theme.Item(i.Name,()=>app.Move(Note,i.Id)));}menu.Items.Add(move);
        if(Note.IslandId!=null)menu.Items.Add(Theme.Item("Detach from island",()=>app.Move(Note,null)));
        menu.Items.Add(new Separator());menu.Items.Add(Theme.Item("Hide until Show All",()=>app.HideEntity(surface.Entity)));
        menu.Items.Add(Theme.Item("Move to trash",()=>app.Delete(Note)));return menu;
    }
    private void CopyImage()
    {
        FinishEdit();UpdateLayout();var bitmap=new RenderTargetBitmap((int)Math.Ceiling(ActualWidth*1.5),(int)Math.Ceiling(ActualHeight*1.5),144,144,PixelFormats.Pbgra32);bitmap.Render(this);bitmap.Freeze();
        app.ClipboardAction(()=>Clipboard.SetImage(bitmap));
    }
}
