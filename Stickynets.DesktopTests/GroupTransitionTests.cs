using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using Stickynets;
using Stickynets.Core;
internal static class GroupTransitionTests
{
 public static void MoveIntoHiddenIsland()=>InWorkspace((app,a,b,c,d,loose,first,second)=>{
  var group=app.Workspace.CreateGroup("One note",new[]{loose.Id});app.ShowGroup(group);Pump();
  if(!first.Hidden)throw new Exception("Test setup: destination must start hidden");
  app.Move(loose,first.Id);Pump();
  if(!app.Surfaces.TryGetValue(first.Id,out var surface)||!surface.IsVisible||app.VisibleMembers(first.Id).Single().Id!=loose.Id)throw new Exception("Selected note disappeared in its previously excluded destination");
 });
 public static void SearchLeavesGroupCleanly()=>InWorkspace((app,a,b,c,d,loose,first,second)=>{
  first.Expanded=true;second.Expanded=true;app.Reconcile();
  var group=app.Workspace.CreateGroup("Two notes",new[]{a.Id,c.Id});app.ShowGroup(group);Pump();
  if(Cards(app.Surfaces[first.Id])!=1||Cards(app.Surfaces[second.Id])!=1)throw new Exception("Test setup: islands must be filtered");
  app.OpenNote(loose);app.ShowAll();Pump();
  if(Cards(app.Surfaces[first.Id])!=2||Cards(app.Surfaces[second.Id])!=2)throw new Exception("Old filtered cards remained after leaving the group through search");
 });
 public static void HiddenGroupCanOpenSpecificNote()=>InWorkspace((app,a,b,c,d,loose,first,second)=>{
  var group=app.Workspace.CreateGroup("Both notes",new[]{a.Id,b.Id});app.ShowGroup(group);app.HideEntity(first);app.Reconcile();
  if(app.Surfaces.ContainsKey(first.Id))throw new Exception("Hidden group island reappeared during reconciliation");
  app.OpenNote(b);Pump();if(first.ActiveIndex!=1)throw new Exception("Opening a hidden selected note showed the wrong island member");
 });
 private static void InWorkspace(Action<Controller,Note,Note,Note,Note,Note,Island,Island> check)
 {
  var previous=Application.Current.Windows.Cast<Window>().ToHashSet();var dir=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"stickynets-groups-"+Guid.NewGuid());
  Controller? app=null;
  try{
   var w=new Workspace(new AppState{FirstRun=false});var a=w.NewNote("A");var b=w.NewNote("B");var c=w.NewNote("C");var d=w.NewNote("D");var loose=w.NewNote("Loose");
   var first=w.Collect(a.Id,b.Id);var second=w.Collect(c.Id,d.Id);app=new Controller(new Store(dir),w.State,true,testing:true);app.Start(false);Pump();check(app,a,b,c,d,loose,first,second);
  }finally{app?.Dispose();foreach(var window in Application.Current.Windows.Cast<Window>().Where(w=>!previous.Contains(w)).ToList())window.Close();if(System.IO.Directory.Exists(dir))System.IO.Directory.Delete(dir,true);}
 }
 private static int Cards(DependencyObject parent){int count=parent is NoteCard?1:0;for(int i=0;i<VisualTreeHelper.GetChildrenCount(parent);i++)count+=Cards(VisualTreeHelper.GetChild(parent,i));return count;}
 private static void Pump(){var frame=new DispatcherFrame();Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>frame.Continue=false));Dispatcher.PushFrame(frame);}
}
