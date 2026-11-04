using System.Diagnostics;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using Stickynets;
using Stickynets.Core;
internal static class AttachmentRestoreTests
{
 private static nint? foregroundOverride;
 public static nint CurrentForeground()=>foregroundOverride??Native.GetForegroundWindow();
 public static int RunHost(string prefix)
 {
  var app=new Application{ShutdownMode=ShutdownMode.OnMainWindowClose};var window=new Window{Title="Stickynets attachment test "+prefix,Width=360,Height=230,Left=120,Top=130,ShowActivated=false};
  var inactive=new Window{Title="Stickynets inactive test "+prefix,Width=220,Height=140,Left=520,Top=130,ShowActivated=false};
  using var ready=EventWaitHandle.OpenExisting(prefix+"-ready");
  using var minimize=EventWaitHandle.OpenExisting(prefix+"-min");using var restore=EventWaitHandle.OpenExisting(prefix+"-restore");using var quit=EventWaitHandle.OpenExisting(prefix+"-quit");
  window.Loaded+=(_,_)=>{inactive.Show();ready.Set();};
  ThreadPool.QueueUserWorkItem(_=>{while(true){int command=WaitHandle.WaitAny(new[]{minimize,restore,quit});if(command==2){app.Dispatcher.BeginInvoke(window.Close);return;}app.Dispatcher.BeginInvoke(new Action(()=>{window.WindowState=command==0?WindowState.Minimized:WindowState.Normal;if(command==1)window.Show();}));}});
  app.Run(window);return 0;
 }
 public static void Run(Controller controller,Note note)
 {
  string prefix=@"Local\Stickynets-attachment-"+Guid.NewGuid().ToString("N");
  using var ready=new EventWaitHandle(false,EventResetMode.ManualReset,prefix+"-ready");
  using var minimize=new EventWaitHandle(false,EventResetMode.AutoReset,prefix+"-min");using var restore=new EventWaitHandle(false,EventResetMode.AutoReset,prefix+"-restore");using var quit=new EventWaitHandle(false,EventResetMode.AutoReset,prefix+"-quit");
  var start=new ProcessStartInfo(Environment.ProcessPath!){UseShellExecute=false};start.ArgumentList.Add("--attachment-host");start.ArgumentList.Add(prefix);
  using var process=Process.Start(start)!;var trace=new List<string>();
  Native.WinEventProc observer=(_,evt,hwnd,obj,child,_,_)=>{Native.GetWindowThreadProcessId(hwnd,out var pid);if(pid==process.Id)trace.Add($"{evt:X}:{obj}/{child} minimized={Native.IsIconic(hwnd)}");};
  nint hook=Native.Listen(3,0x800B,observer);
  try {
   Wait(()=>ready.WaitOne(0),4000,"Host did not open");var target=Native.Windows().Single(w=>w.ProcessId==process.Id&&w.Title.StartsWith("Stickynets attachment test "));
   // Isolate the active-window snapshot from desktop focus locks while using real minimize/restore WinEvents.
   foregroundOverride=target.Handle;
   note.Pin=new PinSettings{Mode=PinMode.Application,Handle=(long)target.Handle,ProcessId=process.Id,ProcessName=target.ProcessName,WindowTitle=target.Title};
   var surface=controller.Surfaces[note.Id];controller.UpdateAttachmentOffset(surface);
   for(int cycle=0;cycle<3;cycle++){
    restore.Set();Wait(()=>!Native.IsIconic(target.Handle),3000,"Test target did not restore");
    minimize.Set();Wait(()=>Native.IsIconic(target.Handle)&&!surface.IsVisible,3000,"Pinned note did not hide");
    restore.Set();Wait(()=>!Native.IsIconic(target.Handle)&&surface.IsVisible,3000,"Pinned note did not return after restore");
    if(surface.Left < -1000||surface.Top < -1000)throw new Exception("Pinned note returned offscreen");
   }
   // WinEvents are asynchronous: an older foreground notification must not overrule the actual foreground at restore time.
   var stale=Native.Windows().Single(w=>w.ProcessId==process.Id&&w.Title.StartsWith("Stickynets inactive test "));
   typeof(Controller).GetMethod("OnWindowEvent",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!.Invoke(controller,new object[]{(nint)0,(uint)3,stale.Handle,0,0,(uint)0,(uint)0});
   Wait(()=>surface.IsVisible,3000,"A late foreground event hid the restored note");
   // Let the scheduled reconciliation run before asserting that it did not hide the note again.
   var settle=Stopwatch.StartNew();Wait(()=>settle.ElapsedMilliseconds>=120,1000,"Could not settle events");
   if(!surface.IsVisible)throw new Exception("A late foreground notification overruled the active restored window");
  }catch(Exception ex){
   string flags=string.Join(",",new[]{"foreground","workspaceVisible","showOverride","pushedBack","suppressAttachment"}.Select(name=>name+"="+typeof(Controller).GetField(name,System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!.GetValue(controller)));
   string state=controller.Surfaces.TryGetValue(note.Id,out var failed)?$"visible={failed.IsVisible},state={failed.WindowState},hidden={note.Hidden},target={note.Pin.Handle},actualForeground={Native.GetForegroundWindow()},geometry={failed.Left}/{failed.Top}":"surface missing";
   throw new Exception(ex.Message+"; "+flags+"; "+state+"; events: "+string.Join(",",trace.TakeLast(35)),ex);
  }
  finally{foregroundOverride=null;Native.UnhookWinEvent(hook);note.Pin=new();quit.Set();if(!process.WaitForExit(2000))process.Kill();controller.ShowAll();}
 }
 private static void Wait(Func<bool> condition,int milliseconds,string message)
 {
  var watch=Stopwatch.StartNew();while(!condition()){
   if(watch.ElapsedMilliseconds>milliseconds)throw new Exception(message);
   var frame=new DispatcherFrame();var timer=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(20)};
   timer.Tick+=(_,_)=>{timer.Stop();frame.Continue=false;};timer.Start();Dispatcher.PushFrame(frame);
  }
 }
}
