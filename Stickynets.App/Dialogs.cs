using System.Windows.Automation;
namespace Stickynets;
internal static class Dialogs
{
    public static Window Shell(string title,double width=420,double height=240)
    {
        var w=new Window{Title=title,Width=width,Height=height,WindowStartupLocation=WindowStartupLocation.CenterScreen,WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=Brushes.Transparent,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,Topmost=true,Foreground=Theme.White,FontFamily=new("Segoe UI")};
        w.PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Escape){w.Close();e.Handled=true;}};return w;
    }
    public static string? Prompt(string title,string label,string value="")
    {
        string? result=null;var w=Shell(title);var p=new StackPanel{Margin=new Thickness(26)};
        p.Children.Add(Theme.Text(title,20));p.Children.Add(new TextBlock{Text=label,Foreground=Theme.Muted,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,10,0,12)});
        var input=new TextBox{Text=value,FontSize=15,Padding=new Thickness(9,6,9,6),Background=Theme.Input,Foreground=Theme.White,BorderBrush=Theme.BorderColor};
        AutomationProperties.SetName(input,label);p.Children.Add(input);
        void Submit(){if(!string.IsNullOrWhiteSpace(input.Text)){result=input.Text.Trim();w.Close();}}
        var row=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,18,0,0)};
        row.Children.Add(Theme.TextButton("Cancel",()=>w.Close(),Brushes.Transparent));row.Children.Add(Theme.TextButton("Save",Submit));p.Children.Add(row);
        input.KeyDown+=(_,e)=>{if(e.Key==Key.Enter)Submit();};w.Content=Theme.DarkShell(p);w.Loaded+=(_,_)=>{input.Focus();input.SelectAll();};w.ShowDialog();return result;
    }
    public static void Info(string title,string text)
    {
        var w=Shell(title,510,440);var p=new DockPanel{Margin=new Thickness(26)};
        var heading=Theme.Text(title,22);heading.Margin=new Thickness(0,0,0,16);DockPanel.SetDock(heading,Dock.Top);p.Children.Add(heading);
        var done=Theme.TextButton("Got it",()=>w.Close());done.HorizontalAlignment=HorizontalAlignment.Right;done.Margin=new Thickness(0,16,0,0);DockPanel.SetDock(done,Dock.Bottom);p.Children.Add(done);
        p.Children.Add(new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Content=new TextBlock{Text=text,TextWrapping=TextWrapping.Wrap,Foreground=Theme.White,FontSize=14,LineHeight=24}});w.Content=Theme.DarkShell(p);w.ShowDialog();
    }
    public static Native.TargetWindow? PickWindow()
    {
        Native.TargetWindow? result=null;var w=Shell("Attach to a window",530,460);var p=new DockPanel{Margin=new Thickness(24)};
        var title=Theme.Text("Keep this note with…",21);title.Margin=new Thickness(0,0,0,10);DockPanel.SetDock(title,Dock.Top);p.Children.Add(title);
        var hint=new TextBlock{Text="It follows the selected window and appears when that window is active.",Foreground=Theme.Muted,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,12)};DockPanel.SetDock(hint,Dock.Top);p.Children.Add(hint);
        var cancel=Theme.TextButton("Cancel",()=>w.Close());cancel.HorizontalAlignment=HorizontalAlignment.Right;DockPanel.SetDock(cancel,Dock.Bottom);p.Children.Add(cancel);
        var list=new StackPanel();
        foreach(var target in Native.Windows(taskbarOnly:true)) {
            var b=new Button{HorizontalContentAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,2,0,2),Background=Theme.ControlFill,Content=new TextBlock{Text=target.Title+"\n"+target.ProcessName,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(12,8,12,8),MaxWidth=430}};
            b.Click+=(_,_)=>{result=target;w.Close();};list.Children.Add(b);
        }
        if(list.Children.Count==0)list.Children.Add(Theme.Text("Open another application window first.",14,Theme.Muted));
        p.Children.Add(new ScrollViewer{Content=list,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});w.Content=Theme.DarkShell(p);w.ShowDialog();return result;
    }
}
