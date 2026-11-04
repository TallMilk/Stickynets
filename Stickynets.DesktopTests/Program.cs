using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Stickynets;
using Stickynets.Core;

internal static class Program
{
 [STAThread]static int Main(string[] args)
 {
  if(args.Length>0&&args[0]=="--attachment-host")return AttachmentRestoreTests.RunHost(args[1]);
  var application=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};Theme.Install();
  var dir=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"stickynets-ui-"+Guid.NewGuid());
  int failures=0;Controller? controller=null;
  try {
   controller=new Controller(new Store(dir),new AppState{FirstRun=false},true,testing:true,monitorWindowEvents:true,foregroundProvider:AttachmentRestoreTests.CurrentForeground);
   Run("Background listener defers library creation",()=>Assert(application.Windows.Count==0));
   var note=controller.Workspace.NewNote("Lifecycle","- [ ] Test native editing");controller.Start(false);Pump();
   var surface=controller.Surfaces[note.Id];
   Run("Native note renders",()=>Assert(surface.IsVisible&&surface.ActualWidth>=180));
   Run("Unchecked task interiors and padding receive input",InteractionTests.CheckboxInterior);
   Run("Resize grip padding receives drags",InteractionTests.ResizePadding);
   Run("Pinned drags cannot collect covered notes",InteractionTests.CoveredDropDoesNotCollect);
   Run("Island picker excludes hidden notes",InteractionTests.IslandPickerExcludesHiddenNotes);
   Run("Scrolled-out island cards are not visible collection candidates",InteractionTests.ScrolledCardsAreNotExposed);
   Run("Pinned notes stay above their target through Show All and reordering",InteractionTests.PinShowAllKeepsNoteAboveTarget);
   Run("Typography becomes smaller when the note is resized",()=>{
    var card=Descendants<NoteCard>(surface).Single();double initial=card.Child!.RenderSize.Width;
    surface.Width=390;surface.Height=310;Pump();double large=((FrameworkElement)card.Child).LayoutTransform.Value.M11;
    if(args.Length>0){System.IO.Directory.CreateDirectory(args[0]);SaveVisual(surface,System.IO.Path.Combine(args[0],"note-large.png"));}
    surface.Width=210;surface.Height=160;Pump();double small=((FrameworkElement)card.Child).LayoutTransform.Value.M11;
    Assert(small<large&&small>=.7);var title=Descendants<TextBlock>(card).First(t=>t.Text==note.Title);Assert(title.FontWeight<FontWeights.Bold);
    if(args.Length>0)SaveVisual(surface,System.IO.Path.Combine(args[0],"note-small.png"));
    surface.Width=280;surface.Height=220;Pump();
   });
   Run("Data-folder action creates a real directory and uses shell opening",()=>{var start=controller.PrepareDataFolder();Assert(System.IO.Directory.Exists(start.FileName)&&start.UseShellExecute&&start.Arguments.Length==0);});
   Run("Data folder resolves redirected Windows storage to its physical path",FolderRedirectionTests.Run);
   Run("Options menu uses action icons and a dark gutter",()=>{
    var menu=Descendants<NoteCard>(surface).Single().BuildOptionsMenu();Assert(menu.Items.OfType<MenuItem>().All(i=>i.Icon!=null));
    menu.PlacementTarget=surface;menu.IsOpen=true;Pump();menu.ApplyTemplate();menu.UpdateLayout();
    Assert(menu.Template.FindName("MenuShell",menu) is Border shell&&shell.Background is SolidColorBrush brush&&brush.Color.R<100);
    if(args.Length>0){System.IO.Directory.CreateDirectory(args[0]);SaveVisual(menu,System.IO.Path.Combine(args[0],"options-menu.png"));}
    var submenu=menu.Items.OfType<MenuItem>().First(i=>i.HasItems);submenu.IsSubmenuOpen=true;Pump();
    Assert(submenu.Template.FindName("PART_Popup",submenu) is System.Windows.Controls.Primitives.Popup popup&&popup.IsOpen&&popup.Child.IsVisible);menu.IsOpen=false;
   });
   Run("Appearance sliders and modes update open notes without ending editing",()=>{
    var card=Descendants<NoteCard>(surface).Single();card.BeginEdit();Pump();var editor=Descendants<TextBox>(card).Single(t=>System.Windows.Automation.AutomationProperties.GetName(t)=="Note markdown");editor.CaretIndex=5;
    var window=Dialogs.Shell("Appearance test",480,330);window.Content=Theme.DarkShell(new AppearancePanel(controller));
    try{
     window.Show();Pump();var saturation=Descendants<Slider>(window).Single(s=>System.Windows.Automation.AutomationProperties.GetName(s)=="Saturation");var brightness=Descendants<Slider>(window).Single(s=>System.Windows.Automation.AutomationProperties.GetName(s)=="Brightness");
     saturation.Value=0;Pump();var shade=((LinearGradientBrush)card.Background).GradientStops[0].Color;Assert(shade.R==shade.G&&shade.G==shade.B&&controller.Workspace.State.Appearance.Saturation==0);
     var light=Descendants<Button>(window).Single(b=>System.Windows.Automation.AutomationProperties.GetName(b)=="Light mode");light.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));Pump();
     var panel=(Border)controller.Library.Content;Assert(panel.Background is SolidColorBrush neutral&&neutral.Color.R>200&&neutral.Color.R==neutral.Color.G&&neutral.Color.G==neutral.Color.B);
     if(args.Length>0){SaveVisual(controller.Library,System.IO.Path.Combine(args[0],"library-light.png"));SaveVisual(window,System.IO.Path.Combine(args[0],"appearance-controls.png"));}
     brightness.Value=80;Pump();Assert(controller.Workspace.State.Appearance.Brightness==.8&&card.IsEditing&&ReferenceEquals(editor,Descendants<TextBox>(card).Single(t=>System.Windows.Automation.AutomationProperties.GetName(t)=="Note markdown"))&&editor.CaretIndex==5);
    }finally{window.Close();controller.Workspace.State.Appearance=new();controller.UpdateAppearance();card.FinishEdit();Pump();}
   });
   Run("Selected note text remains readable in Dark and Light modes",()=>{
    var card=Descendants<NoteCard>(surface).Single();card.BeginEdit();Pump();
    try{
     foreach(bool darkMode in new[]{true,false})foreach(double level in new[]{.5,1.0,1.2}){
      controller.Workspace.State.Appearance=new(){DarkMode=darkMode,Brightness=level};controller.UpdateAppearance();Pump();
      foreach(var field in Descendants<TextBox>(card)){
       field.SelectAll();var foreground=(field.SelectionTextBrush as SolidColorBrush??Theme.White).Color;var tint=((SolidColorBrush)field.SelectionBrush).Color;var background=((LinearGradientBrush)card.Background).GradientStops[0].Color;
       double alpha=tint.A/255.0;var blended=Color.FromRgb((byte)(tint.R*alpha+background.R*(1-alpha)),(byte)(tint.G*alpha+background.G*(1-alpha)),(byte)(tint.B*alpha+background.B*(1-alpha)));
       Assert(Contrast(foreground,blended)>=4.5);
      }
     }
    }finally{controller.Workspace.State.Appearance=new();controller.UpdateAppearance();card.FinishEdit();Pump();}
   });
   Run("Note closing does not recursively close",()=>{surface.Close();Pump();Assert(note.Hidden&&!controller.Surfaces.ContainsKey(note.Id));});
   controller.ShowAll();Pump();surface=controller.Surfaces[note.Id];
   Run("Markdown editor saves through model",()=>{
    surface.BeginEdit();Pump();var fields=Descendants<TextBox>(surface).ToArray();
    var body=fields.Single(f=>System.Windows.Automation.AutomationProperties.GetName(f)=="Note markdown");body.Text="## Edited\n- [ ] Ready\n**Native** preview";
    surface.FinishEditing();Assert(note.Markdown==body.Text);Pump();
   });
   Run("Checklist preview toggles source",()=>{
    var check=Descendants<CheckBox>(surface).Single();check.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
    Assert(note.Markdown.Contains("- [x] Ready"));
   });
   Run("Always-on-top pin and push-back restore",()=>{
    note.Pin.Mode=PinMode.Always;controller.Reconcile(false);Assert(surface.Topmost);
    controller.PushBack();Assert(!surface.Topmost);controller.ShowAll();Assert(surface.Topmost);note.Pin.Mode=PinMode.Normal;
   });
   Run("Attached note follows, hides, restores, and survives a closed target",()=>{
    var target=new Window{Title="Stickynets component test target",Width=240,Height=160,Left=100,Top=100,ShowActivated=false};target.Show();Pump();
    try {
     nint handle=Native.Handle(target);note.Pin=new PinSettings{Mode=PinMode.Application,Handle=(long)handle,ProcessId=Environment.ProcessId};controller.UpdateAttachmentOffset(surface);
     double initial=surface.Left;target.Left+=40;Pump();controller.SyncAttachment(surface,handle);Assert(Math.Abs(surface.Left-initial-40)<2&&surface.IsVisible);
     controller.SyncAttachment(surface,0);Assert(!surface.IsVisible);
     controller.SyncAttachment(surface,handle);Assert(surface.IsVisible);
     target.WindowState=WindowState.Minimized;Pump();controller.SyncAttachment(surface,handle);Assert(!surface.IsVisible);
     target.WindowState=WindowState.Normal;Pump();controller.SyncAttachment(surface,handle);Assert(surface.IsVisible);
     target.Close();controller.SyncAttachment(surface,handle);Assert(!surface.IsVisible);
    }finally{if(target.IsVisible)target.Close();note.Pin=new();controller.ShowAll();}
   });
   Run("Real Windows events restore attached notes after minimizing",()=>AttachmentRestoreTests.Run(controller,note));
   Run("External target reordering automatically raises its pinned note",()=>AttachmentRestoreTests.Run(controller,note,checkReorder:true));
   Run("Pin picker includes taskbar windows and excludes background utilities",()=>AttachmentRestoreTests.Run(controller,note,checkPicker:true));
   Run("Choosing a minimized target restores it with the pinned note in front",()=>AttachmentRestoreTests.Run(controller,note,chooseMinimized:true));
   Run("Island stack and expanded grid render",()=>{
    var island=controller.Workspace.CreateIslandFrom(note,"Native island");controller.Workspace.NewNote("Other","```mermaid\nflowchart LR\n A[Think] --> B[Write]\n```","Purple").IslandId=island.Id;
    controller.Reconcile();Pump();Assert(controller.Surfaces[island.Id].IsVisible);
    island.Expanded=true;controller.Surfaces[island.Id].Render();Pump();Assert(Descendants<CheckBox>(controller.Surfaces[island.Id]).Any());
   });
   Run("Group picker lists hidden and island notes and preserves choices while searching",()=>{
    var hidden=controller.Workspace.NewNote("Hidden choice");hidden.Hidden=true;
    var picker=new GroupPickerWindow(controller.Workspace,"Test group","Selected",new[]{note.Id});
    try{
     Assert(picker.AllNoteIds.Count==3&&picker.AllNoteIds.Contains(hidden.Id));picker.Show();Pump();
     var search=Descendants<TextBox>(picker).Single(t=>System.Windows.Automation.AutomationProperties.GetName(t)=="Search all notes");search.Text="Hidden choice";Pump();
     Assert(picker.CurrentSelection.NoteIds.SequenceEqual(new[]{note.Id}));
     var checkbox=Descendants<CheckBox>(picker).Single(c=>System.Windows.Automation.AutomationProperties.GetName(c)==hidden.Title);checkbox.IsChecked=true;Pump();
     Assert(picker.CurrentSelection.NoteIds.ToHashSet().SetEquals(new[]{note.Id,hidden.Id}));search.Clear();Pump();
     if(args.Length>0)SaveVisual(picker,System.IO.Path.Combine(args[0],"group-picker.png"));
     var save=Descendants<Button>(picker).Single(b=>System.Windows.Automation.AutomationProperties.GetName(b)=="Save selection");save.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));Assert(picker.Result?.NoteIds.Count==2);
    }finally{if(picker.IsVisible)picker.Close();controller.Workspace.State.Notes.Remove(hidden);}
   });
   Run("Groups show only selected island cards without detaching siblings",()=>{
    var island=controller.Workspace.State.Islands.Single();var group=controller.Workspace.CreateGroup("Selected note",new[]{note.Id});
    controller.ShowGroup(group);Pump();Assert(controller.Workspace.Members(island.Id).Count==2&&controller.VisibleMembers(island.Id).Count==1);
    var shown=Descendants<NoteCard>(controller.Surfaces[island.Id]).ToArray();Assert(shown.Length==1&&shown[0].Note.Id==note.Id);
    controller.ShowAll();Pump();Assert(controller.VisibleMembers(island.Id).Count==2);
   });
   Run("Moving a grouped note reveals its previously excluded destination",GroupTransitionTests.MoveIntoHiddenIsland);
   Run("Search and Show All remove old group filters from every island",GroupTransitionTests.SearchLeavesGroupCleanly);
   Run("Hidden group islands stay hidden until a specific note is reopened",GroupTransitionTests.HiddenGroupCanOpenSpecificNote);
   Run("Dismiss keeps data and Show All restores windows",()=>{controller.Dismiss();Assert(controller.Surfaces.Count==0);controller.ShowAll();Pump();Assert(controller.Surfaces.Count==1&&controller.Workspace.LiveNotes.Count()==2);});
   Run("Offscreen library is brought back into the work area",()=>{controller.Library.Left=-100000;controller.Library.Top=-100000;controller.ShowLibrary();var area=Native.WorkArea(controller.Library);Assert(controller.Library.Left>=area.Left&&controller.Library.Top>=area.Top);});
   Run("Full Mermaid preview bundles renderer and escapes source",()=>{
    var mermaid=new Note{Title="<Test>",Markdown="```mermaid\npie title Test\n  \"Work\" : 60\n  \"Play\" : 40\n```\n\n```mermaid\nflowchart LR\n A[\"</script><script>alert(1)</script>\"] --> B\n```"};
    var file=MermaidPreview.Write(mermaid,dir);var html=System.IO.File.ReadAllText(file);Assert(html.Contains("&lt;Test&gt;")&&!html.Contains("<script>alert(1)</script>"));Assert(new System.IO.FileInfo(System.IO.Path.Combine(dir,"mermaid-12.3.0.min.js")).Length>1000000);
    if(args.Length>0){System.IO.Directory.CreateDirectory(args[0]);System.IO.File.Copy(file,System.IO.Path.Combine(args[0],"mermaid-test.html"),true);System.IO.File.Copy(System.IO.Path.Combine(dir,"mermaid-12.3.0.min.js"),System.IO.Path.Combine(args[0],"mermaid-12.3.0.min.js"),true);}
   });
   if(args.Length>0) {
    System.IO.Directory.CreateDirectory(args[0]);
    var window=controller.Surfaces.Values.Single();window.Width=680;window.Height=380;window.UpdateLayout();Pump();
    var bitmap=new RenderTargetBitmap((int)window.ActualWidth,(int)window.ActualHeight,96,96,PixelFormats.Pbgra32);bitmap.Render(window);
    var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));using var stream=System.IO.File.Create(System.IO.Path.Combine(args[0],"native-component-check.png"));encoder.Save(stream);
   }
   Run("New note from tray opens only the new note",()=>{controller.Dismiss();controller.NewNote();Pump();Assert(controller.Surfaces.Count==1&&controller.Workspace.LiveNotes.Count()==3);});
   Run("Removing an island member converts its actual window to a single note",()=>{
    controller.ShowAll();var island=controller.Workspace.State.Islands.Single();var other=controller.Workspace.Members(island.Id).Single(n=>n.Id!=note.Id);
    controller.Delete(other);Pump();Assert(controller.Workspace.State.Islands.Count==0&&note.IslandId==null&&controller.Surfaces.ContainsKey(note.Id)&&!controller.Surfaces.ContainsKey(island.Id));
   });
  }catch(Exception ex){failures++;Console.WriteLine("FAIL setup: "+ex);}
  finally{controller?.Dispose();foreach(Window window in application.Windows.Cast<Window>().ToList())window.Close();if(System.IO.Directory.Exists(dir))System.IO.Directory.Delete(dir,true);}
  Console.WriteLine(failures==0?"All desktop checks passed":$"{failures} desktop checks failed");return failures==0?0:1;
  void Run(string name,Action check){try{check();Console.WriteLine("PASS "+name);}catch(Exception ex){failures++;Console.WriteLine("FAIL "+name+": "+ex);}}
 }
 static IEnumerable<T> Descendants<T>(DependencyObject parent)where T:DependencyObject{for(int i=0;i<VisualTreeHelper.GetChildrenCount(parent);i++){var child=VisualTreeHelper.GetChild(parent,i);if(child is T match)yield return match;foreach(var item in Descendants<T>(child))yield return item;}}
 static void Pump(){var frame=new DispatcherFrame();Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>frame.Continue=false));Dispatcher.PushFrame(frame);}
 static void Assert(bool condition){if(!condition)throw new Exception("Assertion failed");}
 static double Contrast(Color a,Color b){double L(Color c){double F(byte x){double v=x/255.0;return v<=.04045?v/12.92:Math.Pow((v+.055)/1.055,2.4);}return .2126*F(c.R)+.7152*F(c.G)+.0722*F(c.B);}double x=L(a),y=L(b);return (Math.Max(x,y)+.05)/(Math.Min(x,y)+.05);}
 static void SaveVisual(FrameworkElement visual,string path){visual.UpdateLayout();var bitmap=new RenderTargetBitmap((int)Math.Ceiling(visual.ActualWidth),(int)Math.Ceiling(visual.ActualHeight),96,96,PixelFormats.Pbgra32);bitmap.Render(visual);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));using var stream=System.IO.File.Create(path);png.Save(stream);}
}
