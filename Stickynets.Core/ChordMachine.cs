namespace Stickynets.Core;
public record KeyResult(bool Consume=false,string? Command=null,bool ReplayTab=false);
public sealed class ChordMachine
{
    private bool tabPending,triggered;
    private readonly HashSet<int> consumed=[];
    private static readonly Dictionary<int,string> commands=new(){[0x4F]="open",[0x56]="view",[0x4E]="new",[0x43]="close",[0x42]="back",[0x47]="group",[0x41]="arrange"};
    public KeyResult Handle(int key,bool down,bool shift)
    {
        if(key==9) {
            if(down&&(shift||tabPending)){if(!tabPending){tabPending=true;triggered=false;}return new(true);}
            if(!down&&tabPending){bool replay=!triggered;tabPending=false;triggered=false;return new(true,ReplayTab:replay);}
        }
        if(!down&&consumed.Remove(key))return new(true);
        if(down&&consumed.Contains(key))return new(true);
        if(down&&tabPending&&shift&&commands.TryGetValue(key,out var command)) {
            if(triggered)return new(true);triggered=true;consumed.Add(key);return new(true,command);
        }
        if(down&&tabPending&&key!=0x10&&key!=0xA0&&key!=0xA1&&!triggered){triggered=true;return new(ReplayTab:true);}
        return new();
    }
}
