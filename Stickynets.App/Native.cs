using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Interop;
using Microsoft.Win32.SafeHandles;
namespace Stickynets;
internal static class Native
{
    internal record TargetWindow(nint Handle,int ProcessId,string ProcessName,string Title);
    [StructLayout(LayoutKind.Sequential)] internal struct RECT {public int Left,Top,Right,Bottom;}
    internal delegate bool EnumProc(nint hwnd,nint lParam);
    internal delegate void WinEventProc(nint hook,uint evt,nint hwnd,int obj,int child,uint thread,uint time);
    [DllImport("kernel32.dll",EntryPoint="CreateFileW",CharSet=CharSet.Unicode,SetLastError=true)]private static extern SafeFileHandle OpenPathHandle(string path,uint access,uint share,nint security,uint creation,uint flags,nint template);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]private static extern uint GetFinalPathNameByHandle(SafeFileHandle handle,StringBuilder path,uint size,uint flags);
    public static string PhysicalPath(string path)
    {
        // Packaged hosts may redirect AppData. Shell applications need the path behind that redirection.
        using var handle=OpenPathHandle(Path.GetFullPath(path),0x80,7,0,3,0x02000000,0);
        if(handle.IsInvalid)throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        var buffer=new StringBuilder(1024);uint length=GetFinalPathNameByHandle(handle,buffer,(uint)buffer.Capacity,0);
        if(length>=buffer.Capacity){buffer=new StringBuilder(checked((int)length+1));length=GetFinalPathNameByHandle(handle,buffer,(uint)buffer.Capacity,0);}
        if(length==0)throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        string resolved=buffer.ToString();
        if(resolved.StartsWith(@"\\?\UNC\",StringComparison.OrdinalIgnoreCase))return @"\\"+resolved[8..];
        return resolved.StartsWith(@"\\?\",StringComparison.Ordinal)?resolved[4..]:resolved;
    }
    [DllImport("user32.dll")] internal static extern bool EnumWindows(EnumProc callback,nint lParam);
    [DllImport("user32.dll")] internal static extern bool IsWindowVisible(nint hwnd);
    [DllImport("user32.dll")] internal static extern bool IsIconic(nint hwnd);
    [DllImport("user32.dll")] internal static extern bool IsWindow(nint hwnd);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] private static extern int GetWindowText(nint hwnd,StringBuilder title,int length);
    [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(nint hwnd,out uint processId);
    [DllImport("user32.dll")] internal static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] internal static extern bool GetWindowRect(nint hwnd,out RECT rect);
    [DllImport("user32.dll")] internal static extern nint GetAncestor(nint hwnd,uint flags);
    [DllImport("user32.dll")]private static extern nint GetWindow(nint hwnd,uint command);
    [DllImport("user32.dll")] internal static extern bool SetWindowPos(nint hwnd,nint after,int x,int y,int cx,int cy,uint flags);
    [DllImport("user32.dll")] private static extern nint SetWinEventHook(uint min,uint max,nint module,WinEventProc callback,uint process,uint thread,uint flags);
    [DllImport("user32.dll")] internal static extern bool UnhookWinEvent(nint hook);
    [DllImport("user32.dll",EntryPoint="GetWindowLongPtrW")] private static extern nint GetWindowLongPtr(nint hwnd,int index);
    [DllImport("user32.dll",EntryPoint="SetWindowLongPtrW")] private static extern nint SetWindowLongPtr(nint hwnd,int index,nint value);
    [DllImport("user32.dll")] internal static extern bool SetForegroundWindow(nint hwnd);
    [DllImport("user32.dll")]private static extern bool ShowWindowAsync(nint hwnd,int command);
    internal static void RevealTarget(nint hwnd){if(IsIconic(hwnd))ShowWindowAsync(hwnd,9);SetForegroundWindow(hwnd);}
    [DllImport("dwmapi.dll")]private static extern int DwmGetWindowAttribute(nint hwnd,uint attribute,out uint value,int size);
    internal static bool IsDisplayed(nint hwnd)=>IsWindowVisible(hwnd)&&!IsIconic(hwnd)&&!IsCloaked(hwnd);
    private static bool IsCloaked(nint hwnd)=>DwmGetWindowAttribute(hwnd,14,out uint cloak,sizeof(uint))==0&&cloak!=0;
    internal static nint WindowAtPoint(Point physicalPoint,nint excluded)
    {
        nint found=0;EnumWindows((hwnd,_)=>{
            if(hwnd==excluded||!IsDisplayed(hwnd)||!GetWindowRect(hwnd,out var rect))return true;
            if(physicalPoint.X<rect.Left||physicalPoint.X>=rect.Right||physicalPoint.Y<rect.Top||physicalPoint.Y>=rect.Bottom)return true;
            found=hwnd;return false;
        },0);return found;
    }
    internal static bool HasExposedArea(Window window,Rect physicalBounds)
    {
        nint target=Handle(window);if(!IsDisplayed(target)||physicalBounds.IsEmpty)return false;
        var remaining=new List<Rect>{physicalBounds};bool reached=false;
        EnumWindows((hwnd,_)=>{
            if(hwnd==target){reached=true;return false;}
            if(!IsDisplayed(hwnd)||!GetWindowRect(hwnd,out var nativeRect))return true;
            var cover=new Rect(nativeRect.Left,nativeRect.Top,Math.Max(0,nativeRect.Right-nativeRect.Left),Math.Max(0,nativeRect.Bottom-nativeRect.Top));
            var pieces=new List<Rect>();foreach(var area in remaining){
                var overlap=Rect.Intersect(area,cover);if(overlap.IsEmpty||overlap.Width==0||overlap.Height==0){pieces.Add(area);continue;}
                if(overlap.Top>area.Top)pieces.Add(new Rect(area.Left,area.Top,area.Width,overlap.Top-area.Top));
                if(overlap.Bottom<area.Bottom)pieces.Add(new Rect(area.Left,overlap.Bottom,area.Width,area.Bottom-overlap.Bottom));
                if(overlap.Left>area.Left)pieces.Add(new Rect(area.Left,overlap.Top,overlap.Left-area.Left,overlap.Height));
                if(overlap.Right<area.Right)pieces.Add(new Rect(overlap.Right,overlap.Top,area.Right-overlap.Right,overlap.Height));
            }remaining=pieces;return remaining.Count>0;
        },0);return reached&&remaining.Any(r=>r.Width>=8&&r.Height>=8);
    }
    public static List<TargetWindow> Windows(bool taskbarOnly=false)
    {
        var list=new List<TargetWindow>();
        EnumWindows((hwnd,_)=>{
            if(!IsWindowVisible(hwnd)||IsCloaked(hwnd))return true;GetWindowThreadProcessId(hwnd,out var pid);if(pid==Environment.ProcessId)return true;
            if(taskbarOnly){
                long style=(long)GetWindowLongPtr(hwnd,-20);
                // Taskbar candidates: unowned app windows, or windows explicitly opting into the taskbar.
                // Minimized windows keep taskbar buttons. APPWINDOW can explicitly opt a no-activate window in.
                bool explicitTaskbar=(style&0x40000)!=0;
                if((style&0x80)!=0||!explicitTaskbar&&((style&0x08000000)!=0||GetWindow(hwnd,4)!=0))return true;
            }
            var title=new StringBuilder(512);GetWindowText(hwnd,title,title.Capacity);if(title.Length==0)return true;
            try{using var p=Process.GetProcessById((int)pid);list.Add(new(hwnd,(int)pid,p.ProcessName,title.ToString()));}catch(ArgumentException){}catch(System.ComponentModel.Win32Exception){}
            return true;
        },0);return list;
    }
    public static nint Listen(uint min,uint max,WinEventProc callback)=>SetWinEventHook(min,max,0,callback,0,0,2);
    public static nint Handle(Window window)=>new WindowInteropHelper(window).Handle;
    public static void ToolWindow(Window window)
    {
        nint hwnd=Handle(window);nint style=GetWindowLongPtr(hwnd,-20);SetWindowLongPtr(hwnd,-20,(nint)(((long)style|0x80)&~0x40000));
    }
    public static bool IsOurWindow(nint hwnd){GetWindowThreadProcessId(hwnd,out var pid);return pid==Environment.ProcessId;}
    public static void Bottom(Window window)=>SetWindowPos(Handle(window),1,0,0,0,0,0x13);
    public static void Raise(Window window)=>SetWindowPos(Handle(window),0,0,0,0,0,0x53);
    public static void RaiseTopmost(Window window){window.Topmost=true;SetWindowPos(Handle(window),-1,0,0,0,0,0x53);}
    public static Rect WorkArea(Window? window=null)
    {
        // Create the HWND at its requested coordinates first, so monitor selection and DPI reflect the restored window.
        var screen=window==null?System.Windows.Forms.Screen.FromPoint(System.Windows.Forms.Cursor.Position):System.Windows.Forms.Screen.FromHandle(new WindowInteropHelper(window).EnsureHandle());
        var rect=screen.WorkingArea;double scale=window==null?DpiAtCursor():VisualTreeHelper.GetDpi(window).DpiScaleX;
        return new Rect(rect.Left/scale,rect.Top/scale,rect.Width/scale,rect.Height/scale);
    }
    [DllImport("user32.dll")] private static extern nint MonitorFromPoint(POINT point,uint flags);
    [DllImport("shcore.dll")] private static extern int GetDpiForMonitor(nint monitor,int type,out uint x,out uint y);
    [StructLayout(LayoutKind.Sequential)] private struct POINT{public int X,Y;}
    private static double DpiAtCursor(){var p=System.Windows.Forms.Cursor.Position;try{GetDpiForMonitor(MonitorFromPoint(new POINT{X=p.X,Y=p.Y},2),0,out var x,out _);return x/96.0;}catch(DllNotFoundException){return 1;}}
    public static Point Cursor(Window window)
    {
        var p=System.Windows.Forms.Cursor.Position;var dpi=VisualTreeHelper.GetDpi(window);return new(p.X/dpi.DpiScaleX,p.Y/dpi.DpiScaleY);
    }
}
