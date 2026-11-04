using System.Diagnostics;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using Stickynets;
using Stickynets.Core;
internal static class AttachmentRestoreTests
{
 [System.Runtime.InteropServices.DllImport("user32.dll",EntryPoint="GetWindowLongPtrW")]private static extern nint GetStyle(nint hwnd,int index);
 [System.Runtime.InteropServices.DllImport("user32.dll",EntryPoint="SetWindowLongPtrW")]private static extern nint SetStyle(nint hwnd,int index,nint value);
 private static nint? foregroundOverride;
 public static nint CurrentForeground()=>foregroundOverride??Native.GetForegroundWindow();
 public static int RunHost(string prefix)
 {
  var app=new Application{ShutdownMode=ShutdownMode.OnMainWindowClose};var window=new Window{Title="Stickynets attachment test "+prefix,Width=360,Height=230,Left=120,Top=130,ShowActivated=false};
  var inactive=new Window{Title="Stickynets inactive test "+prefix,Width=220,Height=140,Left=520,Top=130,ShowActivated=false};
  var utility=new Window{Title="Stickynets utility test "+prefix,Width=180,Height=120,Left=520,Top=400,ShowInTaskbar=false,ShowActivated=false,WindowStyle=WindowStyle.ToolWindow};
  var owned=new Window{Title="Stickynets owned test "+prefix,Width=180,Height=120,Left=730,Top=400,ShowInTaskbar=false,ShowActivated=false};
  var noActivate=new Window{Title="Stickynets noactivate taskbar test "+prefix,Width=180,Height=120,Left=930,Top=400,ShowInTaskbar=true,ShowActivated=false};
  using var ready=EventWaitHandle.OpenExisting(prefix+"-ready");
  using var minimize=EventWaitHandle.OpenExisting(prefix+"-min");using var restore=EventWaitHandle.OpenExisting(prefix+"-restore");using var quit=EventWaitHandle.OpenExisting(prefix+"-quit");
  using var raise=EventWaitHandle.OpenExisting(prefix+"-raise");using var raised=EventWaitHandle.OpenExisting(prefix+"-raised");
  window.Loaded+=(_,_)=>{inactive.Show();utility.Show();owned.Owner=window;owned.Show();noActivate.Show();var handle=Native.Handle(noActivate);SetStyle(handle,-20,(nint)((long)GetStyle(handle,-20)|0x08040000));ready.Set();};
  ThreadPool.QueueUserWorkItem(_=>{while(true){int command=WaitHandle.WaitAny(new[]{minimize,restore,quit,raise});if(command==2){app.Dispatcher.BeginInvoke(window.Close);return;}app.Dispatcher.BeginInvoke(new Action(()=>{
   if(command==3){Native.SetWindowPos(Native.Handle(window),-1,0,0,0,0,0x13);raised.Set();return;}
   window.WindowState=command==0?WindowState.Minimized:WindowState.Normal;if(command==1)window.Show();
  }));}});
  app.Run(window);return 0;
 }
 public static void Run(Controller controller,Note note,bool checkPicker=false,bool chooseMinimized=false,bool checkReorder=false)
 {
  string prefix=@"Local\Stickynets-attachment-"+Guid.NewGuid().ToString("N");
  using var ready=new EventWaitHandle(false,EventResetMode.ManualReset,prefix+"-ready");
  using var minimize=new EventWaitHandle(false,EventResetMode.AutoReset,prefix+"-min");using var restore=new EventWaitHandle(false,EventResetMode.AutoReset,prefix+"-restore");using var quit=new EventWaitHandle(false,EventResetMode.AutoReset,prefix+"-quit");
  using var raise=new EventWaitHandle(false,EventResetMode.AutoReset,prefix+"-raise");using var raised=new EventWaitHandle(false,EventResetMode.AutoReset,prefix+"-raised");
  var start=new ProcessStartInfo(Environment.ProcessPath!){UseShellExecute=false};start.ArgumentList.Add("--attachment-host");start.ArgumentList.Add(prefix);
  using var process=Process.Start(start)!;var trace=new List<string>();
  Native.WinEventProc observer=(_,evt,hwnd,obj,child,_,_)=>{Native.GetWindowThreadProcessId(hwnd,out var pid);if(pid==process.Id)trace.Add($"{evt:X}:{obj}/{child} minimized={Native.IsIconic(hwnd)}");};
  nint hook=Native.Listen(3,0x800B,observer);
  try {
   Wait(()=>ready.WaitOne(0),4000,"Host did not open");var target=Native.Windows().Single(w=>w.ProcessId==process.Id&&w.Title.StartsWith("Stickynets attachment test "));
   if(chooseMinimized){
    minimize.Set();Wait(()=>Native.IsIconic(target.Handle),3000,"Test target did not minimize");
    foregroundOverride=Native.Handle(controller.Library);
    Application.Current.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>{
     var picker=Application.Current.Windows.Cast<Window>().Single(w=>w.Title=="Attach to a window");
     var button=InteractionTests.Descendants<System.Windows.Controls.Button>(picker).Single(b=>(b.Content as System.Windows.Controls.TextBlock)?.Text.StartsWith(target.Title+"\n")==true);
     button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
    }));
    var command=(System.Windows.Controls.MenuItem)controller.PinMenu(note).Items[2];command.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.MenuItem.ClickEvent));
    var selectedSurface=controller.Surfaces[note.Id];
    Wait(()=>!Native.IsIconic(target.Handle)&&selectedSurface.IsVisible,3000,"Selecting a minimized target did not reveal its pinned note and restore the target");
    bool above=false;Native.EnumWindows((hwnd,_)=>{if(hwnd==Native.Handle(selectedSurface)){above=true;return false;}return hwnd!=target.Handle;},0);
    if(!above)throw new Exception("A newly pinned note is behind its target");return;
   }
   if(checkPicker){
    minimize.Set();Wait(()=>Native.IsIconic(target.Handle),3000,"Test target did not minimize");Exception? failure=null;
    Application.Current.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>{
     var picker=Application.Current.Windows.Cast<Window>().Single(w=>w.Title=="Attach to a window");
     try{
      var rows=InteractionTests.Descendants<System.Windows.Controls.Button>(picker).Select(b=>(b.Content as System.Windows.Controls.TextBlock)?.Text??"").ToList();
      if(!rows.Any(t=>t.StartsWith(target.Title+"\n")))throw new Exception("Minimized taskbar window is missing");
      if(!rows.Any(t=>t.StartsWith("Stickynets noactivate taskbar test ")))throw new Exception("An explicit taskbar window with no-activate style is missing");
      if(rows.Any(t=>t.StartsWith("Stickynets utility test ")||t.StartsWith("Stickynets owned test ")))throw new Exception("Pin picker includes background utility or owned windows");
     }catch(Exception ex){failure=ex;}finally{picker.Close();}
    }));Dialogs.PickWindow();if(failure!=null)throw failure;return;
   }
   // Isolate the active-window snapshot from desktop focus locks while using real minimize/restore WinEvents.
   foregroundOverride=target.Handle;
   note.Pin=new PinSettings{Mode=PinMode.Application,Handle=(long)target.Handle,ProcessId=process.Id,ProcessName=target.ProcessName,WindowTitle=target.Title};
   var surface=controller.Surfaces[note.Id];controller.UpdateAttachmentOffset(surface);
   if(checkReorder){
    typeof(Controller).GetMethod("OnWindowEvent",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!.Invoke(controller,new object[]{(nint)0,(uint)3,target.Handle,0,0,(uint)0,(uint)0});
    controller.SyncAttachment(surface,target.Handle);var before=Stopwatch.StartNew();Wait(()=>before.ElapsedMilliseconds>=150,1000,"Could not settle attachment");
    raise.Set();Wait(()=>raised.WaitOne(0),3000,"External target did not reorder");var after=Stopwatch.StartNew();Wait(()=>after.ElapsedMilliseconds>=200,1000,"Could not settle z-order events");
    bool above=false;Native.EnumWindows((hwnd,_)=>{if(hwnd==Native.Handle(surface)){above=true;return false;}return hwnd!=target.Handle;},0);
    if(!above)throw new Exception("An external no-activate z-order change put the target above its pinned note");return;
   }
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


