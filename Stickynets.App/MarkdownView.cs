using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Windows.Documents;
namespace Stickynets;
internal static class MarkdownView
{
    public static FrameworkElement Build(string markdown,Action<int> toggle)
    {
        var panel=new StackPanel();var lines=markdown.Replace("\r\n","\n").Split('\n');
        if(string.IsNullOrWhiteSpace(markdown)) {
            panel.Children.Add(new TextBlock{Text="A little space for your thoughts.\nDouble-click to write…",FontFamily=Theme.Hand,FontSize=15,Foreground=Theme.Ink,Opacity=.5,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,10,0,0)});return panel;
        }
        for(int i=0;i<lines.Length;i++) {
            var line=lines[i];
            if(line.TrimStart().StartsWith("```")) {
                string language=line.Trim()[3..].Trim();var code=new List<string>();i++;
                while(i<lines.Length&&!lines[i].TrimStart().StartsWith("```"))code.Add(lines[i++]);
                if(language.Equals("mermaid",StringComparison.OrdinalIgnoreCase))panel.Children.Add(DiagramView.Build(string.Join('\n',code)));
                else panel.Children.Add(new Border{Background=Theme.Brush("#20000000"),CornerRadius=new(8),Padding=new Thickness(10),Margin=new Thickness(0,6,0,8),Child=new TextBlock{Text=string.Join('\n',code),FontFamily=new("Cascadia Mono, Consolas"),FontSize=12,Foreground=Theme.Ink,TextWrapping=TextWrapping.Wrap}});
                continue;
            }
            if(string.IsNullOrWhiteSpace(line)){panel.Children.Add(new Border{Height=7});continue;}
            var task=Regex.Match(line,@"^(\s*)[-*+]\s+\[([ xX])\]\s*(.*)$");
            if(task.Success) {
                int index=i;var row=new Grid{Margin=new Thickness(task.Groups[1].Value.Length*5,2,0,3)};row.ColumnDefinitions.Add(new(){Width=new GridLength(30)});row.ColumnDefinitions.Add(new());
                var check=new CheckBox{IsChecked=task.Groups[2].Value!=" ",VerticalAlignment=VerticalAlignment.Center,Width=28,Height=22,Cursor=Cursors.Hand,Focusable=false,ToolTip="Toggle task"};
                System.Windows.Automation.AutomationProperties.SetName(check,task.Groups[3].Value);check.Click+=(_,e)=>{toggle(index);e.Handled=true;};
                var label=Rich(task.Groups[3].Value);if(check.IsChecked==true){label.Opacity=.62;label.TextDecorations=TextDecorations.Strikethrough;}
                Grid.SetColumn(label,1);row.Children.Add(check);row.Children.Add(label);panel.Children.Add(row);continue;
            }
            var heading=Regex.Match(line,@"^(#{1,6})\s+(.*)$");
            if(heading.Success){var t=Rich(heading.Groups[2].Value);t.FontSize=22-heading.Groups[1].Length*1.5;t.FontWeight=FontWeights.SemiBold;t.Margin=new Thickness(0,7,0,5);panel.Children.Add(t);continue;}
            var bullet=Regex.Match(line,@"^(\s*)([-*+]|\d+[.)])\s+(.*)$");
            if(bullet.Success) {
                var row=new Grid{Margin=new Thickness(bullet.Groups[1].Value.Length*5,1,0,1)};row.ColumnDefinitions.Add(new(){Width=new GridLength(22)});row.ColumnDefinitions.Add(new());
                var dot=Rich(bullet.Groups[2].Value.Length==1?"•":bullet.Groups[2].Value);row.Children.Add(dot);
                var t=Rich(bullet.Groups[3].Value);Grid.SetColumn(t,1);row.Children.Add(t);panel.Children.Add(row);continue;
            }
            if(Regex.IsMatch(line,@"^\s*([-*_])\1\1+\s*$")){panel.Children.Add(new Border{Height=1,Background=Theme.Ink,Opacity=.18,Margin=new Thickness(0,10,0,10)});continue;}
            if(line.StartsWith('>')){panel.Children.Add(new Border{BorderBrush=Theme.Ink,BorderThickness=new Thickness(3,0,0,0),Padding=new Thickness(10,3,0,3),Margin=new Thickness(0,5,0,5),Child=Rich(line[1..].TrimStart())});continue;}
            if(line.Contains('|')&&i+1<lines.Length&&Regex.IsMatch(lines[i+1],@"^\s*\|?\s*:?-{3,}")) {
                var table=new Grid{Margin=new Thickness(0,5,0,8)};var rows=new List<string[]>{Cells(line)};i+=2;
                while(i<lines.Length&&lines[i].Contains('|'))rows.Add(Cells(lines[i++]));i--;
                int cols=rows.Max(r=>r.Length);for(int c=0;c<cols;c++)table.ColumnDefinitions.Add(new());
                for(int r=0;r<rows.Count;r++){table.RowDefinitions.Add(new(){Height=GridLength.Auto});for(int c=0;c<rows[r].Length;c++){
                    var t=Rich(rows[r][c]);t.FontSize=13;t.FontWeight=r==0?FontWeights.Bold:FontWeights.Normal;
                    var cell=new Border{Padding=new Thickness(5),BorderBrush=Theme.Brush("#3020252E"),BorderThickness=new Thickness(0,0,0,1),Child=t};Grid.SetRow(cell,r);Grid.SetColumn(cell,c);table.Children.Add(cell);
                }}panel.Children.Add(table);continue;
            }
            panel.Children.Add(Rich(line));
        }
        return panel;
    }
    private static string[] Cells(string line)=>line.Trim().Trim('|').Split('|').Select(s=>s.Trim()).ToArray();
    public static TextBlock Rich(string text)
    {
        var block=new TextBlock{FontFamily=Theme.Hand,FontSize=16,Foreground=Theme.Ink,TextWrapping=TextWrapping.Wrap,LineHeight=25};
        var pattern=@"(\*\*[^*]+\*\*|__[^_]+__|`[^`]+`|~~[^~]+~~|\*[^*]+\*|\[[^\]]+\]\([^)]+\))";int offset=0;
        foreach(Match match in Regex.Matches(text,pattern)) {
            if(match.Index>offset)block.Inlines.Add(new Run(text[offset..match.Index]));string s=match.Value;
            if(s.StartsWith("**")||s.StartsWith("__"))block.Inlines.Add(new Bold(new Run(s[2..^2])));
            else if(s.StartsWith('`'))block.Inlines.Add(new Run(s[1..^1]){FontFamily=new("Consolas"),FontSize=14,Background=Theme.Brush("#15000000")});
            else if(s.StartsWith("~~"))block.Inlines.Add(new Run(s[2..^2]){TextDecorations=TextDecorations.Strikethrough});
            else if(s.StartsWith('*'))block.Inlines.Add(new Italic(new Run(s[1..^1])));
            else {
                int end=s.IndexOf("](",StringComparison.Ordinal);string url=s[(end+2)..^1];var link=new Hyperlink(new Run(s[1..end])){Foreground=Theme.Brush("#25547B")};
                link.ToolTip=url;link.Click+=(_,_)=>{if(Uri.TryCreate(url,UriKind.Absolute,out var uri)&&uri.Scheme is "https" or "http" or "mailto")Process.Start(new ProcessStartInfo(url){UseShellExecute=true});};block.Inlines.Add(link);
            }
            offset=match.Index+match.Length;
        }
        if(offset<text.Length)block.Inlines.Add(new Run(text[offset..]));return block;
    }
}
