namespace Stickynets;
internal sealed class AppearancePanel : StackPanel
{
    public AppearancePanel(Controller app)
    {
        var settings=app.Workspace.State.Appearance;Margin=new Thickness(0,0,0,20);
        var heading=Theme.Text("Appearance",15);heading.FontWeight=FontWeights.SemiBold;heading.Margin=new Thickness(0,0,0,10);Children.Add(heading);
        var modes=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,0,14)};
        Button? dark=null,light=null;
        void Mode(bool darkMode){settings.DarkMode=darkMode;app.UpdateAppearance();RefreshModes();}
        void RefreshModes(){dark!.Background=settings.DarkMode?Theme.Selected:Theme.ControlFill;light!.Background=settings.DarkMode?Theme.ControlFill:Theme.Selected;}
        dark=Theme.TextButton("Dark",()=>Mode(true));light=Theme.TextButton("Light",()=>Mode(false));System.Windows.Automation.AutomationProperties.SetName(dark,"Dark mode");System.Windows.Automation.AutomationProperties.SetName(light,"Light mode");modes.Children.Add(dark);modes.Children.Add(light);Children.Add(modes);RefreshModes();
        var saturation=new Slider{Minimum=0,Maximum=200,Value=settings.Saturation*100,SmallChange=1,LargeChange=10,IsMoveToPointEnabled=true,ToolTip="Note color saturation"};
        var brightness=new Slider{Minimum=50,Maximum=120,Value=settings.Brightness*100,SmallChange=1,LargeChange=5,IsMoveToPointEnabled=true,ToolTip="Overall app brightness"};
        System.Windows.Automation.AutomationProperties.SetName(saturation,"Saturation");System.Windows.Automation.AutomationProperties.SetName(brightness,"Brightness");
        var satValue=AddSlider("Saturation",saturation);var brightValue=AddSlider("Brightness",brightness);
        void Labels(){satValue.Text=$"{saturation.Value:F0}%";brightValue.Text=$"{brightness.Value:F0}%";}
        void Apply(){settings.Saturation=saturation.Value/100;settings.Brightness=brightness.Value/100;Labels();app.UpdateAppearance();}
        saturation.ValueChanged+=(_,_)=>Apply();brightness.ValueChanged+=(_,_)=>Apply();Labels();
        var bottom=new DockPanel{Margin=new Thickness(0,3,0,0)};
        var reset=Theme.TextButton("Reset colors",()=>{saturation.Value=100;brightness.Value=100;},Brushes.Transparent);DockPanel.SetDock(reset,Dock.Right);bottom.Children.Add(reset);
        bottom.Children.Add(new TextBlock{Text="Changes apply live and save automatically.",Foreground=Theme.Muted,FontSize=11,VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap});Children.Add(bottom);
    }
    private TextBlock AddSlider(string label,Slider slider)
    {
        var row=new Grid{Margin=new Thickness(0,0,0,2)};row.ColumnDefinitions.Add(new());row.ColumnDefinitions.Add(new(){Width=GridLength.Auto});row.Children.Add(Theme.Text(label,13));var value=Theme.Text("",12,Theme.Muted);Grid.SetColumn(value,1);row.Children.Add(value);Children.Add(row);slider.Margin=new Thickness(0,0,0,10);Children.Add(slider);return value;
    }
}
