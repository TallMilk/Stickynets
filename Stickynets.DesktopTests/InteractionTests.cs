using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using Stickynets;
using Stickynets.Core;

internal static class InteractionTests
{
 public static void CoveredDropDoesNotCollect()=>InWorkspace((app,a,b)=>{
  var source=app.Surfaces[a.Id];var target=app.Surfaces[b.Id];var cursor=Native.Cursor(source);
  target.Place(new Cell(cursor.X-70,cursor.Y-70,280,220));source.Place(new Cell(cursor.X-60,cursor.Y-60,280,220));
  var cover=new Window{Title="Collection blocker",Left=target.Left,Top=target.Top,Width=320,Height=260,WindowStyle=WindowStyle.None,ShowActivated=false,Topmost=true};
  try{
   cover.Show();source.Topmost=true;Native.Raise(source);Pump();app.OnDropped(source);
   if(app.Workspace.State.Islands.Count!=0)throw new Exception("A pinned note collected an unseen note behind another window");
   cover.Hide();target.Topmost=true;Native.Raise(target);Native.Raise(source);Pump();app.OnDropped(source);
   if(app.Workspace.State.Islands.Count!=1)throw new Exception("Two exposed notes could not form an island");
  }finally{cover.Close();}
 });
 public static void IslandPickerExcludesHiddenNotes()=>InWorkspace((app,a,b)=>{
  var c=app.Workspace.NewNote("Visible third note");c.X=1080;c.Y=300;b.Hidden=true;app.Reconcile();Pump();
  foreach(var surface in app.Surfaces.Values){surface.Topmost=true;Native.Raise(surface);}Pump();
  Exception? failure=null;Application.Current.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>{
   var picker=Application.Current.Windows.OfType<GroupPickerWindow>().Single();
   try{if(picker.AllNoteIds.Contains(b.Id)||!picker.AllNoteIds.Contains(a.Id)||!picker.AllNoteIds.Contains(c.Id))throw new Exception("Island choices include hidden notes or omit visible ones");}
   catch(Exception ex){failure=ex;}finally{picker.Close();}
  }));app.CreateIsland();if(failure!=null)throw failure;
 });
 public static void PinShowAllKeepsNoteAboveTarget()=>InWorkspace((app,a,b)=>{
  var surface=app.Surfaces[a.Id];var target=new Window{Title="Topmost attachment target",Width=440,Height=320,Left=surface.Left,Top=surface.Top,Topmost=true,ShowActivated=false};
  try{
   target.Show();Pump();a.Pin=new PinSettings{Mode=PinMode.Application,Handle=(long)Native.Handle(target),ProcessId=Environment.ProcessId};app.UpdateAttachmentOffset(surface);
   app.ShowAll();Pump();AssertAbove(surface,target,"Show All put the note behind its pinned window");
   // Already-topmost windows can reorder within that band; setting Topmost=true again is not sufficient.
   Native.Raise(target);Pump();app.SyncAttachment(surface,Native.Handle(target));Pump();AssertAbove(surface,target,"Attachment sync left an already-topmost target in front");
  }finally{target.Close();}
 });
 public static void ScrolledCardsAreNotExposed()=>InWorkspace((app,a,b)=>{
  var island=app.Workspace.Collect(a.Id,b.Id);island.Expanded=true;app.Reconcile();Pump();var surface=app.Surfaces[island.Id];
  surface.Width=400;surface.Height=280;surface.Topmost=true;Native.Raise(surface);Pump();
  var scroll=Descendants<ScrollViewer>(surface).Single(s=>s.Content is WrapPanel);var viewport=Descendants<ScrollContentPresenter>(scroll).First();
  var second=Descendants<NoteCard>(surface).Single(c=>c.Note==b);
  double top=second.TranslatePoint(new Point(),surface).Y,bottom=viewport.TranslatePoint(new Point(0,viewport.ActualHeight),surface).Y;
  scroll.ScrollToVerticalOffset(top-bottom-2);Pump();
  if(second.TranslatePoint(new Point(),surface).Y<bottom)throw new Exception("Setup did not scroll the card entirely below the viewport");
  if(surface.ExposedNotes().Any(n=>n.Id==b.Id))throw new Exception("A card clipped behind the island footer is considered exposed");
 });
 private static void AssertAbove(Window note,Window target,string error){
  bool found=false,above=false;Native.EnumWindows((hwnd,_)=>{if(hwnd==Native.Handle(note)){found=true;above=true;return false;}if(hwnd==Native.Handle(target)){found=true;return false;}return true;},0);
  if(!note.IsVisible||!found||!above)throw new Exception(error);
 }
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
