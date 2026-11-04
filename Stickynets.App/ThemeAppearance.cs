using System.ComponentModel;
using System.Globalization;
using System.Windows.Data;
namespace Stickynets;
internal static partial class Theme
{
    private static AppearanceSettings? appearance;
    private static ColorSource? colorSource;
    private static ColorSource Source=>colorSource??=new();
    private static AppearanceSettings Appearance=>appearance??=new();
    private static Dictionary<string,Brush>? noteBrushes,dotBrushes;
    public static readonly SolidColorBrush Ink=LiveBrush("ink"),White=LiveBrush("text"),Muted=LiveBrush("muted");
    public static readonly SolidColorBrush Panel=LiveBrush("panel"),PanelAlt=LiveBrush("panelAlt"),ControlFill=LiveBrush("control"),Selected=LiveBrush("selected"),Hover=LiveBrush("hover"),Input=LiveBrush("input"),BorderColor=LiveBrush("border"),OnAccent=LiveBrush("onAccent"),DiagramFill=LiveBrush("diagram");
    public static void Apply(AppearanceSettings settings)
    {
        settings.Normalize();appearance=new(){DarkMode=settings.DarkMode,Saturation=settings.Saturation,Brightness=settings.Brightness};Source.Refresh();
    }
    private static void InstallAppearanceResources()
    {
        foreach(var (key,value) in new (string,Brush)[]{("Text",White),("Muted",Muted),("Panel",Panel),("PanelAlt",PanelAlt),("Control",ControlFill),("Selected",Selected),("Hover",Hover),("Input",Input),("Border",BorderColor)})Application.Current.Resources["App."+key]=value;
        Application.Current.Resources[SystemColors.HighlightBrushKey]=Selected;Application.Current.Resources[SystemColors.HighlightTextBrushKey]=White;
    }
    private static SolidColorBrush LiveBrush(string role)
    {
        var brush=new SolidColorBrush();BindingOperations.SetBinding(brush,SolidColorBrush.ColorProperty,ColorBinding(new LiveColor(role)));return brush;
    }
    private static Binding ColorBinding(IValueConverter converter)=>new(nameof(ColorSource.Revision)){Source=Source,Converter=converter,Mode=BindingMode.OneWay};
    private static Brush AppearancePastel(string color)
    {
        noteBrushes??=[];if(noteBrushes.TryGetValue(color,out var cached))return cached;
        var shades=Palette.GetValueOrDefault(color,Palette["Yellow"]);var brush=new LinearGradientBrush{StartPoint=new(0,0),EndPoint=new(1,1)};
        foreach(string shade in new[]{shades.Light,shades.Dark}){var stop=new GradientStop{Offset=brush.GradientStops.Count};BindingOperations.SetBinding(stop,GradientStop.ColorProperty,ColorBinding(new LiveColor(null,(Color)ColorConverter.ConvertFromString(shade))));brush.GradientStops.Add(stop);}
        noteBrushes[color]=brush;return brush;
    }
    private static Brush AppearanceDot(string color)
    {
        dotBrushes??=[];if(dotBrushes.TryGetValue(color,out var cached))return cached;
        var brush=new SolidColorBrush();BindingOperations.SetBinding(brush,SolidColorBrush.ColorProperty,ColorBinding(new LiveColor(null,(Color)ColorConverter.ConvertFromString(Palette.GetValueOrDefault(color,Palette["Yellow"]).Dark))));dotBrushes[color]=brush;return brush;
    }
    private static Color RoleColor(string role)
    {
        bool dark=Appearance.DarkMode;byte level=role switch {
            "text"=>(byte)(dark?244:32),"muted"=>(byte)(dark?170:100),"panel"=>(byte)(dark?43:246),"panelAlt"=>(byte)(dark?37:236),
            "input"=>(byte)(dark?33:255),"control"=>(byte)(dark?60:228),"selected"=>(byte)(dark?89:210),"hover"=>(byte)(dark?76:220),"border"=>(byte)(dark?86:195),"ink"=>52,_=>250};
        return Color.FromArgb(role=="diagram"?(byte)191:(byte)255,level,level,level);
    }
    private sealed class ColorSource:INotifyPropertyChanged
    {
        public int Revision{get;private set;}
        public void Refresh(){Revision++;PropertyChanged?.Invoke(this,new(nameof(Revision)));}
        public event PropertyChangedEventHandler? PropertyChanged;
    }
    private sealed class LiveColor(string? role,Color? literal=null):IValueConverter
    {
        public object Convert(object value,Type type,object parameter,CultureInfo culture)
        {
            var original=literal??RoleColor(role!);var color=AppearanceColors.Adjust(new(original.R,original.G,original.B),Appearance);return Color.FromArgb(original.A,color.R,color.G,color.B);
        }
        public object ConvertBack(object value,Type type,object parameter,CultureInfo culture)=>Binding.DoNothing;
    }
}
