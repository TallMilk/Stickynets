using System.ComponentModel;
using System.Windows.Automation;
using System.Windows.Data;
using System.Windows.Markup;
namespace Stickynets;
internal sealed class GroupPickerWindow : Window
{
    private readonly List<Choice> choices;
    private readonly TextBox nameInput=new(),search=new();
    private readonly ListBox list=new();
    private readonly TextBlock count=new();
    private readonly CheckBox split=new(){Content="Create a separate group for each color",Foreground=Theme.White};
    private readonly Button submit=new();
    private readonly int minimum;
    private bool batch;
    public GroupSelection? Result {get;private set;}
    internal IReadOnlyList<string> AllNoteIds=>choices.Select(c=>c.Note.Id).ToArray();
    internal GroupSelection CurrentSelection=>new(nameInput.Text.Trim(),choices.Where(c=>c.IsSelected).Select(c=>c.Note.Id).ToList(),split.IsChecked==true);
    public GroupPickerWindow(Workspace workspace,string title,string name,IEnumerable<string>? initialIds=null,bool allowSplit=true,int minimum=1,IEnumerable<string>? eligibleIds=null)
    {
        this.minimum=minimum;var selected=(initialIds??[]).ToHashSet();
        var eligible=eligibleIds?.ToHashSet();
        choices=workspace.LiveNotes.Where(n=>eligible==null||eligible.Contains(n.Id)).OrderBy(n=>n.Title,StringComparer.CurrentCultureIgnoreCase).Select(n=>{
            var island=workspace.State.Islands.FirstOrDefault(i=>i.Id==n.IslandId);
            string detail=island==null?"Single note":"In "+island.Name;
            if(n.Hidden||island?.Hidden==true)detail+=" · hidden";
            var choice=new Choice(n,detail,selected.Contains(n.Id));choice.PropertyChanged+=(_,_)=>{if(!batch)UpdateCount();};return choice;
        }).ToList();
        Title=title;Width=540;Height=610;WindowStartupLocation=WindowStartupLocation.CenterScreen;WindowStyle=WindowStyle.None;AllowsTransparency=true;Background=Brushes.Transparent;ResizeMode=ResizeMode.NoResize;ShowInTaskbar=false;Topmost=true;FontFamily=new("Segoe UI");
        var root=new Grid{Margin=new Thickness(25)};
        foreach(var height in new[]{GridLength.Auto,GridLength.Auto,GridLength.Auto,GridLength.Auto,new GridLength(1,GridUnitType.Star),GridLength.Auto,GridLength.Auto})root.RowDefinitions.Add(new(){Height=height});
        var heading=new DockPanel{Margin=new Thickness(0,0,0,14)};var close=Theme.IconButton("close","Cancel",Close);DockPanel.SetDock(close,Dock.Right);heading.Children.Add(close);heading.Children.Add(Theme.Text(title,22));root.Children.Add(heading);
        nameInput.Text=name;nameInput.FontSize=15;nameInput.Padding=new Thickness(10,7,10,7);nameInput.Foreground=Theme.White;nameInput.Background=Theme.Input;nameInput.BorderBrush=Theme.BorderColor;nameInput.Margin=new Thickness(0,0,0,10);AutomationProperties.SetName(nameInput,"Collection name");nameInput.TextChanged+=(_,_)=>UpdateCount();Grid.SetRow(nameInput,1);root.Children.Add(nameInput);
        var searchShell=new Border{CornerRadius=new(9),BorderBrush=Theme.BorderColor,BorderThickness=new Thickness(1),Padding=new Thickness(10,7,10,7),Margin=new Thickness(0,0,0,8)};
        var searchRow=new Grid();searchRow.ColumnDefinitions.Add(new(){Width=new GridLength(27)});searchRow.ColumnDefinitions.Add(new());searchRow.Children.Add(Theme.Icon("search",Theme.Muted));
        search.Foreground=Theme.White;search.Background=Brushes.Transparent;search.BorderThickness=new Thickness(0);search.FontSize=13;search.ToolTip="Search every saved note, including hidden notes and island members";AutomationProperties.SetName(search,"Search all notes");Grid.SetColumn(search,1);searchRow.Children.Add(search);
        var watermark=Theme.Text("Search all notes…",13,Theme.Muted);watermark.IsHitTestVisible=false;Grid.SetColumn(watermark,1);searchRow.Children.Add(watermark);search.TextChanged+=(_,_)=>{watermark.Visibility=search.Text.Length==0?Visibility.Visible:Visibility.Collapsed;Filter();};searchShell.Child=searchRow;Grid.SetRow(searchShell,2);root.Children.Add(searchShell);
        var selectionRow=new DockPanel{Margin=new Thickness(0,0,0,6)};count.Foreground=Theme.Muted;count.FontSize=12;count.VerticalAlignment=VerticalAlignment.Center;selectionRow.Children.Add(count);
        var clear=Theme.TextButton("Clear",()=>SetVisible(false,all:true),Brushes.Transparent);clear.HorizontalAlignment=HorizontalAlignment.Right;DockPanel.SetDock(clear,Dock.Right);selectionRow.Children.Add(clear);
        var all=Theme.TextButton("Select shown",()=>SetVisible(true),Brushes.Transparent);all.HorizontalAlignment=HorizontalAlignment.Right;DockPanel.SetDock(all,Dock.Right);selectionRow.Children.Add(all);Grid.SetRow(selectionRow,3);root.Children.Add(selectionRow);
        list.Background=Brushes.Transparent;list.BorderThickness=new Thickness(0);list.Foreground=Theme.White;list.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty,ScrollBarVisibility.Disabled);list.SetValue(ScrollViewer.CanContentScrollProperty,true);VirtualizingStackPanel.SetIsVirtualizing(list,true);VirtualizingStackPanel.SetVirtualizationMode(list,VirtualizationMode.Recycling);
        var itemStyle=new Style(typeof(ListBoxItem));itemStyle.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty,HorizontalAlignment.Stretch));itemStyle.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(0)));var itemTemplate=new ControlTemplate(typeof(ListBoxItem));itemTemplate.VisualTree=new FrameworkElementFactory(typeof(ContentPresenter));itemStyle.Setters.Add(new Setter(Control.TemplateProperty,itemTemplate));list.ItemContainerStyle=itemStyle;
        list.ItemTemplate=(DataTemplate)XamlReader.Parse("""
<DataTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
 <CheckBox IsChecked="{Binding IsSelected, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}" Foreground="{DynamicResource App.Text}" Margin="5,8,10,8" HorizontalContentAlignment="Stretch" AutomationProperties.Name="{Binding Title}">
  <Grid><Grid.ColumnDefinitions><ColumnDefinition Width="24"/><ColumnDefinition Width="*"/></Grid.ColumnDefinitions>
   <Border Width="12" Height="12" CornerRadius="4" Background="{Binding Swatch}" HorizontalAlignment="Left" VerticalAlignment="Center"/>
   <StackPanel Grid.Column="1"><TextBlock Text="{Binding Title}" FontSize="14" Foreground="{DynamicResource App.Text}" TextTrimming="CharacterEllipsis"/><TextBlock Text="{Binding Detail}" Foreground="{DynamicResource App.Muted}" FontSize="11" Margin="0,3,0,0" TextTrimming="CharacterEllipsis"/></StackPanel>
  </Grid>
 </CheckBox>
</DataTemplate>
""");
        Grid.SetRow(list,4);root.Children.Add(list);
        if(allowSplit){split.Margin=new Thickness(0,12,0,4);Grid.SetRow(split,5);root.Children.Add(split);}
        var bottom=new DockPanel{Margin=new Thickness(0,16,0,0)};var hint=new TextBlock{Text=minimum>1?"Choose at least two visible notes.\nShow or expand notes first to include them.":"Only checked notes will be included.\nIslands keep their existing organization.",Foreground=Theme.Muted,FontSize=11,LineHeight=17};bottom.Children.Add(hint);
        submit.Content=new TextBlock{Text=minimum>1?"Create island":"Save group",Margin=new Thickness(15,9,15,9)};submit.Background=Theme.Selected;submit.HorizontalAlignment=HorizontalAlignment.Right;submit.Click+=(_,_)=>{if(submit.IsEnabled){Result=CurrentSelection;Close();}};AutomationProperties.SetName(submit,"Save selection");DockPanel.SetDock(submit,Dock.Right);bottom.Children.Add(submit);Grid.SetRow(bottom,6);root.Children.Add(bottom);
        var shell=Theme.DarkShell(root);shell.Margin=new Thickness(10);Content=shell;Filter();
        PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Escape){Close();e.Handled=true;}else if(e.Key==Key.F&&Keyboard.Modifiers==ModifierKeys.Control){search.Focus();e.Handled=true;}};
        Loaded+=(_,_)=>{var area=Native.WorkArea(this);MaxHeight=Math.Max(300,area.Height-24);MaxWidth=Math.Max(280,area.Width-24);nameInput.Focus();nameInput.SelectAll();};
    }
    private void Filter(){string q=search.Text.Trim();list.ItemsSource=choices.Where(c=>q.Length==0||(c.Title+" "+c.Detail+" "+c.Note.Markdown).Contains(q,StringComparison.OrdinalIgnoreCase)).ToList();UpdateCount();}
    private void UpdateCount(){int selected=choices.Count(c=>c.IsSelected);count.Text=$"{selected} selected · {choices.Count} notes";submit.IsEnabled=selected>=minimum&&!string.IsNullOrWhiteSpace(nameInput.Text);submit.Opacity=submit.IsEnabled?1:.4;}
    private void SetVisible(bool selected,bool all=false){batch=true;foreach(var item in all?choices:list.Items.Cast<Choice>().ToList())item.IsSelected=selected;batch=false;UpdateCount();}
    private sealed class Choice(Note note,string detail,bool selected):INotifyPropertyChanged
    {
        public Note Note=>note;public string Title=>note.Title;public string Detail=>detail;public Brush Swatch=>Theme.Dot(note.Color);
        public bool IsSelected{get=>selected;set{if(selected==value)return;selected=value;PropertyChanged?.Invoke(this,new(nameof(IsSelected)));}}
        public event PropertyChangedEventHandler? PropertyChanged;
    }
}
