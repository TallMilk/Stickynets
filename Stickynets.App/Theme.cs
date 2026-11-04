using System.Windows.Controls.Primitives;
using System.Windows.Media.Effects;
using System.Windows.Automation;

namespace Stickynets;
internal static partial class Theme
{
    public static readonly FontFamily Hand=new("Segoe UI");
    public static SolidColorBrush Brush(string value) {var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(value));b.Freeze();return b;}
    public static readonly Dictionary<string,(string Light,string Dark)> Palette=new(){
        ["Yellow"]=("#F9F2D9","#EEE6C9"),["Green"]=("#E7EFDF","#D9E4D0"),
        ["Purple"]=("#EDE6F3","#DFD5EA"),["Blue"]=("#E3EDF4","#D3E2EC"),["Pink"]=("#F5E7ED","#EBD9E2")};
    public static double NoteScale(double width,double height)=>Math.Clamp(Math.Min(width/286,Math.Sqrt(Math.Max(1,width*height)/(286*224))),.74,1.22);
    public static Brush Pastel(string color)
        =>AppearancePastel(color);
    public static Brush Dot(string color)=>AppearanceDot(color);
    public static DropShadowEffect Shadow(double opacity=.28)=>new(){BlurRadius=23,ShadowDepth=7,Opacity=opacity,Color=Colors.Black,RenderingBias=RenderingBias.Performance};
    public static void Install()
    {
        InstallAppearanceResources();
        var template=new ControlTemplate(typeof(Button));var border=new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.CornerRadiusProperty,new CornerRadius(9));
        border.SetBinding(Border.BackgroundProperty,new System.Windows.Data.Binding("Background"){RelativeSource=new(System.Windows.Data.RelativeSourceMode.TemplatedParent)});
        var content=new FrameworkElementFactory(typeof(ContentPresenter));
        content.SetValue(ContentPresenter.HorizontalAlignmentProperty,HorizontalAlignment.Center);content.SetValue(ContentPresenter.VerticalAlignmentProperty,VerticalAlignment.Center);
        border.AppendChild(content);template.VisualTree=border;
        var hover=new Trigger{Property=Button.IsMouseOverProperty,Value=true};hover.Setters.Add(new Setter(Border.OpacityProperty,.72));template.Triggers.Add(hover);
        var style=new Style(typeof(Button));style.Setters.Add(new Setter(Control.TemplateProperty,template));
        style.Setters.Add(new Setter(Control.BackgroundProperty,Brushes.Transparent));style.Setters.Add(new Setter(Control.ForegroundProperty,White));
        style.Setters.Add(new Setter(Control.CursorProperty,Cursors.Hand));style.Setters.Add(new Setter(Control.FontSizeProperty,13.0));
        style.Setters.Add(new Setter(Control.FontFamilyProperty,new FontFamily("Segoe UI")));
        Application.Current.Resources[typeof(Button)]=style;
        Application.Current.Resources.MergedDictionaries.Add(new ResourceDictionary{Source=new Uri("/Stickynets;component/MenuTheme.xaml",UriKind.Relative)});
        var checkTemplate=new ControlTemplate(typeof(CheckBox));var checkRoot=new FrameworkElementFactory(typeof(DockPanel));checkRoot.SetValue(DockPanel.LastChildFillProperty,true);checkRoot.SetValue(System.Windows.Controls.Panel.BackgroundProperty,Brushes.Transparent);
        var square=new FrameworkElementFactory(typeof(Border));square.Name="Square";square.SetValue(FrameworkElement.WidthProperty,20.0);square.SetValue(FrameworkElement.HeightProperty,20.0);square.SetValue(Border.CornerRadiusProperty,new CornerRadius(4));square.SetValue(Border.BorderThicknessProperty,new Thickness(1.4));square.SetValue(FrameworkElement.MarginProperty,new Thickness(0,0,8,0));square.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
        square.SetBinding(Border.BorderBrushProperty,new System.Windows.Data.Binding("Foreground"){RelativeSource=new(System.Windows.Data.RelativeSourceMode.TemplatedParent)});
        var tick=new FrameworkElementFactory(typeof(System.Windows.Shapes.Path));tick.Name="Tick";tick.SetValue(System.Windows.Shapes.Path.DataProperty,Geometry.Parse("M3,9 L7,13 L15,4"));tick.SetValue(System.Windows.Shapes.Path.StrokeProperty,OnAccent);tick.SetValue(System.Windows.Shapes.Path.StrokeThicknessProperty,2.0);tick.SetValue(UIElement.VisibilityProperty,Visibility.Collapsed);square.AppendChild(tick);checkRoot.AppendChild(square);
        var checkContent=new FrameworkElementFactory(typeof(ContentPresenter));checkContent.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);checkRoot.AppendChild(checkContent);checkTemplate.VisualTree=checkRoot;
        var checkedTrigger=new Trigger{Property=System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty,Value=true};checkedTrigger.Setters.Add(new Setter(UIElement.VisibilityProperty,Visibility.Visible,"Tick"));checkedTrigger.Setters.Add(new Setter(Border.BackgroundProperty,Ink,"Square"));checkTemplate.Triggers.Add(checkedTrigger);
        var checkStyle=new Style(typeof(CheckBox));checkStyle.Setters.Add(new Setter(Control.TemplateProperty,checkTemplate));checkStyle.Setters.Add(new Setter(Control.ForegroundProperty,Ink));Application.Current.Resources[typeof(CheckBox)]=checkStyle;
    }
    public static Border DarkShell(UIElement child,double radius=18)=>new(){Background=Panel,BorderBrush=BorderColor,BorderThickness=new Thickness(1),CornerRadius=new(radius),Child=child,Effect=Shadow(.33)};
    public static TextBlock Text(string text,double size=13,Brush? color=null)=>new(){Text=text,FontSize=size,Foreground=color??White,VerticalAlignment=VerticalAlignment.Center};
    public static Button IconButton(string icon,string tooltip,Action action,Brush? ink=null,double size=30)
    {
        var button=new Button{Content=Icon(icon,ink??White),Width=size,Height=size,ToolTip=tooltip,Focusable=false};
        AutomationProperties.SetName(button,tooltip);button.Click+=(_,_)=>action();return button;
    }
    public static Button TextButton(string text,Action action,Brush? background=null)
    {
        var b=new Button{Content=new TextBlock{Text=text,Margin=new Thickness(13,8,13,8)},Background=background??ControlFill,Margin=new Thickness(0,0,6,0)};
        b.Click+=(_,_)=>action();return b;
    }
    public static FrameworkElement Icon(string name,Brush ink)
    {
        string geometry=name switch {
            "add"=>"M10,2 L10,18 M2,10 L18,10",
            "search"=>"M14,14 L20,20 M16,9 A7,7 0 1 1 2,9 A7,7 0 1 1 16,9",
            "layers"=>"M1,7 L10,1 L19,7 L10,13 Z M2,11 L10,17 L18,11 M2,15 L10,21 L18,15",
            "pin"=>"M7,2 L14,2 L13,8 L16,12 L11,12 L11,20 M6,12 L4,12 L8,8 Z",
            "close"=>"M5,5 L16,16 M5,16 L16,5",
            "more"=>"M3,10 L3.5,10 M10,10 L10.5,10 M17,10 L17.5,10",
            "grid"=>"M2,2 L8,2 L8,8 L2,8 Z M13,2 L19,2 L19,8 L13,8 Z M2,13 L8,13 L8,19 L2,19 Z M13,13 L19,13 L19,19 L13,19 Z",
            "left"=>"M13,4 L6,10 L13,16",
            "right"=>"M7,4 L14,10 L7,16",
            "edit"=>"M3,15 L14,4 L18,8 L7,19 L2,20 Z M12,6 L16,10",
            "check"=>"M3,11 L8,16 L18,4",
            "copy"=>"M7,2 L18,2 L18,15 L7,15 Z M3,6 L3,19 L14,19",
            "back"=>"M3,5 L17,5 L17,19 L3,19 Z M7,1 L21,1 L21,15",
            "settings"=>"M10,2 L12,5 L16,4 L17,8 L20,10 L17,12 L16,16 L12,15 L10,18 L8,15 L4,16 L3,12 L0,10 L3,8 L4,4 L8,5 Z M13,10 A3,3 0 1 1 7,10 A3,3 0 1 1 13,10",
            "folder"=>"M2,5 L8,5 L10,8 L19,8 L19,18 L2,18 Z",
            "trash"=>"M3,5 L18,5 M7,5 L7,2 L14,2 L14,5 M5,5 L6,19 L15,19 L17,5 M9,8 L9,16 M13,8 L13,16",
            "image"=>"M2,3 L19,3 L19,18 L2,18 Z M3,15 L8,10 L12,14 L15,11 L19,16 M13,7 L14,7",
            "text"=>"M2,4 L19,4 M10,4 L10,19 M6,19 L14,19",
            "eye"=>"M1,10 C5,2 15,2 20,10 C15,18 5,18 1,10 Z M14,10 A4,4 0 1 1 6,10 A4,4 0 1 1 14,10",
            "palette"=>"M17,14 C23,6 15,0 8,2 C0,4 0,14 5,18 C9,21 12,17 10,15 C9,12 14,15 17,14 Z M6,7 L6.3,7 M11,5 L11.3,5 M16,8 L16.3,8",
            _=>"M12,10 A2,2 0 1 1 8,10 A2,2 0 1 1 12,10"};
        return new Viewbox{Width=18,Height=18,Child=new System.Windows.Shapes.Path{Data=Geometry.Parse(geometry),Stroke=ink,StrokeThickness=name=="more"?3:1.65,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round,Width=22,Height=22}};
    }
    public static MenuItem Item(string text,Action action,bool check=false)
    {
        FrameworkElement icon=Workspace.Colors.Contains(text)?new Border{Width=13,Height=13,CornerRadius=new(4),Background=Dot(text)}:Icon(MenuIcon(text),White);
        var item=new MenuItem{Header=text,IsCheckable=check,IsChecked=check,Icon=icon};item.Click+=(_,_)=>action();return item;
    }
    public static MenuItem Submenu(string text,string icon)=>new(){Header=text,Icon=Icon(icon,White)};
    private static string MenuIcon(string text)
    {
        var t=text.ToLowerInvariant();
        if(t.StartsWith("new"))return "add";if(t.Contains("trash")||t.StartsWith("remove"))return "trash";
        if(t.Contains("image"))return "image";if(t.StartsWith("copy text"))return "text";
        if(t.StartsWith("copy")||t.StartsWith("duplicate"))return "copy";
        if(t.StartsWith("edit")||t.StartsWith("rename")||t.StartsWith("choose"))return "edit";
        if(t.StartsWith("done"))return "check";if(t.Contains("grid"))return "grid";
        if(t.Contains("pin")||t.Contains("window")||t.StartsWith("always"))return "pin";
        if(t.Contains("group")||t.Contains("collapse"))return "layers";
        if(t.StartsWith("hide")||t.StartsWith("close")||t.StartsWith("exit"))return "close";
        if(t.StartsWith("release")||t.StartsWith("detach")||t.StartsWith("push"))return "back";
        if(t.StartsWith("move")||t.StartsWith("paste"))return "folder";
        if(t.StartsWith("settings"))return "settings";if(t.StartsWith("open")||t.StartsWith("view"))return "eye";
        return "text";
    }
    public static void OpenMenu(FrameworkElement target,ContextMenu menu){menu.MaxHeight=Math.Max(140,Native.WorkArea().Height-32);menu.PlacementTarget=target;menu.Placement=PlacementMode.Bottom;menu.IsOpen=true;}
    public static void Fade(Window window)
    {
        window.BeginAnimation(UIElement.OpacityProperty,new System.Windows.Media.Animation.DoubleAnimation(.0,1,TimeSpan.FromMilliseconds(120)));
    }
}
