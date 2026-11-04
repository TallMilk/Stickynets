using System.Runtime.InteropServices;
namespace Stickynets;
internal sealed class Hotkeys : IDisposable
{
    private delegate nint HookProc(int code,nint wParam,nint lParam);
    private readonly HookProc callback;
    private readonly nint hook;
    private readonly Action<string> dispatch;
    private readonly ChordMachine keys=new();
    private const nuint ReplayTag=0x534E4554;
    [StructLayout(LayoutKind.Sequential)]private struct KeyboardData{public uint Key,Scan,Flags,Time;public nuint Extra;}
    [StructLayout(LayoutKind.Sequential)]private struct INPUT{public uint Type;public InputUnion Data;}
    [StructLayout(LayoutKind.Explicit)]private struct InputUnion{[FieldOffset(0)]public KEYBDINPUT Keyboard;[FieldOffset(0)]public MOUSEINPUT Mouse;}
    [StructLayout(LayoutKind.Sequential)]private struct KEYBDINPUT{public ushort Key,Scan;public uint Flags,Time;public nuint Extra;}
    [StructLayout(LayoutKind.Sequential)]private struct MOUSEINPUT{public int X,Y;public uint Data,Flags,Time;public nuint Extra;}
    [DllImport("user32.dll",SetLastError=true)]private static extern nint SetWindowsHookEx(int id,HookProc callback,nint module,uint thread);
    [DllImport("user32.dll")]private static extern bool UnhookWindowsHookEx(nint hook);
    [DllImport("user32.dll")]private static extern nint CallNextHookEx(nint hook,int code,nint wParam,nint lParam);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]private static extern nint GetModuleHandle(string? name);
    [DllImport("user32.dll")]private static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll",SetLastError=true)]private static extern uint SendInput(uint count,INPUT[] inputs,int size);
    public Hotkeys(Action<string> dispatch)
    {
        this.dispatch=dispatch;callback=Handle;hook=SetWindowsHookEx(13,callback,GetModuleHandle(null),0);
        if(hook==0)throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error(),"Could not listen for shortcuts");
    }
    private nint Handle(int code,nint wParam,nint lParam)
    {
        if(code<0)return CallNextHookEx(hook,code,wParam,lParam);
        var data=Marshal.PtrToStructure<KeyboardData>(lParam);if(data.Extra==ReplayTag)return CallNextHookEx(hook,code,wParam,lParam);
        bool down=wParam==0x100||wParam==0x104;bool up=wParam==0x101||wParam==0x105;int key=(int)data.Key;
        bool shift=(GetAsyncKeyState(0x10)&0x8000)!=0;
        if(!down&&!up)return CallNextHookEx(hook,code,wParam,lParam);
        var result=keys.Handle(key,down,shift);
        if(result.ReplayTab)ReplayTab(shift);
        if(result.Command is string command)Application.Current.Dispatcher.BeginInvoke(new Action(()=>dispatch(command)));
        if(result.Consume)return 1;
        return CallNextHookEx(hook,code,wParam,lParam);
    }
    private static void ReplayTab(bool shift)
    {
        var inputs=new List<INPUT>();void Add(ushort key,bool release=false)=>inputs.Add(new INPUT{Type=1,Data=new InputUnion{Keyboard=new KEYBDINPUT{Key=key,Flags=release?2u:0u,Extra=ReplayTag}}});
        if(!shift)Add(0x10);Add(9);Add(9,true);if(!shift)Add(0x10,true);SendInput((uint)inputs.Count,inputs.ToArray(),Marshal.SizeOf<INPUT>());
    }
    public void Dispose(){if(hook!=0)UnhookWindowsHookEx(hook);}
}
