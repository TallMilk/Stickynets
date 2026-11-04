using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using Stickynets;
using Stickynets.Core;

internal static class InteractionTests
{
 public static void CheckboxInterior()=>InWorkspace((app,a,b)=>{
  var surface=app.Surfaces[a.Id];var check=Descendants<CheckBox>(surface).Single();
  if(check.InputHitTest(new Point(10,11))==null)throw new Exception("The empty checkbox interior does not receive input");
  if(check.InputHitTest(new Point(25,11))==null)throw new Exception("Checkbox padding does not receive input");
  check.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
  if(!a.Markdown.Contains("- [x] Click me"))throw new Exception("Checkbox did not toggle its saved task");
 });
 public static void ResizePadding()=>InWorkspace((app,a,b)=>{
  var surface=app.Surfaces[a.Id];var grip=Descendants<Thumb>(surface).Single();
  foreach(var point in new[]{new Point(2,2),new Point(12,8),new Point(grip.ActualWidth-2,grip.ActualHeight-2)})
   if(grip.InputHitTest(point)==null)throw new Exception("Resize padding is not draggable at "+point);
  double width=surface.Width,height=surface.Height;grip.RaiseEvent(new DragDeltaEventArgs(20,15){RoutedEvent=Thumb.DragDeltaEvent});
  if(Math.Abs(surface.Width-width-20)>1||Math.Abs(surface.Height-height-15)>1)throw new Exception($"Grip drag did not resize the note: {width}/{height} -> {surface.Width}/{surface.Height}");
 });
 internal static void InWorkspace(Action<Controller,Note,Note> test)
 {
  var previous=Application.Current.Windows.Cast<Window>().ToHashSet();string dir=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"stickynets-input-"+Guid.NewGuid());Controller? app=null;
  try{
   var state=new AppState{FirstRun=false};var workspace=new Workspace(state);var a=workspace.NewNote("Drag source","- [ ] Click me");var b=workspace.NewNote("Drop target");
   a.X=360;a.Y=300;b.X=720;b.Y=300;
   app=new Controller(new Store(dir),state,true,testing:true);app.Start(false);Pump();test(app,a,b);
  }finally{app?.Dispose();foreach(var window in Application.Current.Windows.Cast<Window>().Where(w=>!previous.Contains(w)).ToList())window.Close();if(System.IO.Directory.Exists(dir))System.IO.Directory.Delete(dir,true);}
 }
 internal static IEnumerable<T> Descendants<T>(DependencyObject parent)where T:DependencyObject{for(int i=0;i<VisualTreeHelper.GetChildrenCount(parent);i++){var child=VisualTreeHelper.GetChild(parent,i);if(child is T match)yield return match;foreach(var item in Descendants<T>(child))yield return item;}}
 internal static void Pump(){var frame=new DispatcherFrame();Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>frame.Continue=false));Dispatcher.PushFrame(frame);}
}
