using System.Text.RegularExpressions;
namespace Stickynets.Core;
public static class MarkdownEditing
{
    public static string ToggleTask(string text, int line)
    {
        var lines=text.Replace("\r\n","\n").Split('\n');
        if(line<0 || line>=lines.Length)return text;
        var match=Regex.Match(lines[line],@"^(\s*[-*+]\s+\[)([ xX])(\])");
        if(match.Success){int index=match.Groups[2].Index;lines[line]=lines[line][..index]+(match.Groups[2].Value==" "?"x":" ")+lines[line][(index+1)..];}
        return string.Join('\n',lines);
    }
    public static string ContinueLine(string line)
    {
        var match=Regex.Match(line,@"^(\s*)([-*+]\s+(?:\[[ xX]\]\s+)?|\d+[.)]\s+)(.*)$");
        if(!match.Success || string.IsNullOrWhiteSpace(match.Groups[3].Value))return "";
        var marker=match.Groups[2].Value;
        marker=Regex.Replace(marker,@"\[[xX]\]","[ ]");
        marker=Regex.Replace(marker,@"\d+",m=>(int.TryParse(m.Value,out var n)&&n<int.MaxValue?n+1:1).ToString());
        return match.Groups[1].Value+marker;
    }
}
