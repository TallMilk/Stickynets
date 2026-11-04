namespace Stickynets;
internal sealed class ToolbarWindow : Window
{
    public ToolbarWindow(Controller app)
    {
        Title="Stickynets quick bar";Width=246;Height=76;WindowStyle=WindowStyle.None;AllowsTransparency=true;Background=Brushes.Transparent;ResizeMode=ResizeMode.NoResize;ShowInTaskbar=false;
        var area=Native.WorkArea();Left=area.Right-Width-24;Top=area.Top+28;
        var panel=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(10,8,10,8)};
        panel.Children.Add(Theme.IconButton("add","New note · Shift+Tab+N",()=>app.NewNote(),size:43));
        panel.Children.Add(Theme.IconButton("layers","Library · Shift+Tab+O",()=>app.ShowLibrary(),size:43));
        panel.Children.Add(Theme.IconButton("search","Search notes · Ctrl+F",()=>app.ShowLibrary(true),size:43));
        Button? more=null;more=Theme.IconButton("more","Workspace commands",()=>{var menu=app.CommandsMenu();Theme.OpenMenu(more!,menu);},size:43);panel.Children.Add(more);
        var shell=Theme.DarkShell(panel,16);shell.Margin=new Thickness(12);Content=shell;
        shell.MouseLeftButtonDown+=(_,e)=>{if(e.OriginalSource is Border){DragMove();e.Handled=true;}};
        SourceInitialized+=(_,_)=>Native.ToolWindow(this);Closing+=(_,e)=>{if(!app.Exiting){e.Cancel=true;Hide();}};
    }
}
