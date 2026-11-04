using System.Text.RegularExpressions;
namespace Stickynets.Core;

internal static class DiagramParser
{
    private static readonly Regex nodePattern=new(@"^(?<id>[\w.-]+|\[\*\])\s*(?<shape>\[\[.*?\]\]|\(\(.*?\)\)|\[.*?\]|\(.*?\)|\{.*?\})?",RegexOptions.Compiled);
    private static readonly Regex arrows=new(@"(?<arrow>-->|---|-.->|==>|-->>|->>|-->|->|-->)\s*(?:\|(?<label>[^|]+)\|)?",RegexOptions.Compiled);
    public static Diagram Parse(string source)
    {
        var d=new Diagram();
        var lines=source.Replace("\r","").Split('\n').SelectMany(SplitStatements).Select(l=>l.Trim()).Where(l=>l.Length>0 && !l.StartsWith("%%")).ToArray();
        if(lines.Length==0){d.Error="Write a Mermaid diagram here.";return d;}
        string header=lines[0];
        if(header.StartsWith("sequenceDiagram"))d.Kind=DiagramKind.Sequence;
        else if(header.StartsWith("flowchart ") || header.StartsWith("graph ")){d.Kind=DiagramKind.Flowchart;d.Direction=header.Split(' ',StringSplitOptions.RemoveEmptyEntries).Last();}
        else if(header.StartsWith("stateDiagram"))d.Kind=DiagramKind.State;
        else {d.Kind=DiagramKind.Unsupported;d.Error=$"Native preview does not yet support {header.Split(' ')[0]}. Supported: flowchart, sequenceDiagram, stateDiagram-v2. Your source is preserved.";return d;}
        foreach(var line in lines.Skip(1)) {
            if(line.StartsWith("%%"))continue;
            if(d.Kind==DiagramKind.Sequence)ParseSequence(d,line);
            else ParseFlow(d,line);
        }
        if(d.Nodes.Count==0 && d.Error==null)d.Error="No diagram nodes found. Check the Mermaid syntax.";
        if(d.Nodes.Count>80 || d.Edges.Count>160)d.Error="This diagram is too large for a note preview (80 nodes / 160 connections). Split it into smaller diagrams.";
        return d;
    }
    private static IEnumerable<string> SplitStatements(string line)
    {
        bool quoted=false;int start=0;
        for(int i=0;i<line.Length;i++){if(line[i]=='"')quoted=!quoted;if(line[i]==';'&&!quoted){yield return line[start..i];start=i+1;}}
        yield return line[start..];
    }
    private static void Add(Diagram d,string id,string label,string shape="box",bool explicitLabel=false)
    {
        var existing=d.Nodes.FindIndex(n=>n.Id==id);
        var node=new DiagramNode(id, label.Trim('"').Replace("<br/>","\n").Replace("<br>","\n"),shape);
        if(existing<0)d.Nodes.Add(node);else if(explicitLabel)d.Nodes[existing]=node;
    }
    private static string? Node(Diagram d,string raw)
    {
        var match=nodePattern.Match(raw.Trim());if(!match.Success)return null;
        string id=match.Groups["id"].Value, shape=match.Groups["shape"].Value,label=id;
        if(shape.Length>0) {
            int trim=shape.StartsWith("[[")||shape.StartsWith("((")?2:1;label=shape[trim..^trim];
        }
        Add(d,id,id=="[*]"?"●":label,shape.StartsWith('{')?"diamond":shape.StartsWith('(')?"round":"box",shape.Length>0);
        return id;
    }
    private static void ParseFlow(Diagram d,string line)
    {
        if(Regex.IsMatch(line,@"^(subgraph|end|style|classDef|class |linkStyle|direction )")) {d.Error="This native preview does not support subgraphs or custom style directives. Simplify the diagram to nodes and connections.";return;}
        if(d.Kind==DiagramKind.State) {
            var alias=Regex.Match(line,"^state\\s+\"(.+?)\"\\s+as\\s+(\\w+)$");
            if(alias.Success){Add(d,alias.Groups[2].Value,alias.Groups[1].Value,explicitLabel:true);return;}
        }
        var matches=arrows.Matches(line);
        if(matches.Count==0){Node(d,line);return;}
        var from=Node(d,line[..matches[0].Index]);
        for(int i=0;i<matches.Count;i++) {
            var arrow=matches[i];int start=arrow.Index+arrow.Length;int end=i+1<matches.Count?matches[i+1].Index:line.Length;
            var right=line[start..end];string label=arrow.Groups["label"].Value;
            if(d.Kind==DiagramKind.State && right.Contains(':')) {int colon=right.IndexOf(':');label=right[(colon+1)..].Trim();right=right[..colon];}
            var to=Node(d,right);
            if(from!=null&&to!=null)d.Edges.Add(new(from,to,label,arrow.Value.Contains('.')));
            else d.Error="A connection is missing a valid node. Use A[Title] --> B[Title].";
            from=to;
        }
    }
    private static void ParseSequence(Diagram d,string line)
    {
        var participant=Regex.Match(line,@"^(?:participant|actor)\s+(\w+)(?:\s+as\s+(.+))?$");
        if(participant.Success){Add(d,participant.Groups[1].Value,participant.Groups[2].Success?participant.Groups[2].Value:participant.Groups[1].Value,explicitLabel:true);return;}
        var message=Regex.Match(line,@"^(\w+)\s*(-->>|->>|-->|->|--x|-x|--\)|-\))\s*[+-]?(\w+)\s*:\s*(.*)$");
        if(message.Success) {
            string a=message.Groups[1].Value,b=message.Groups[3].Value;Add(d,a,a);Add(d,b,b);
            d.Edges.Add(new(a,b,message.Groups[4].Value,message.Groups[2].Value.StartsWith("--")));return;
        }
        if(Regex.IsMatch(line,@"^(activate |deactivate |autonumber)"))return;
        d.Error="Native sequence preview supports participants, actors, and messages. Blocks and annotations are preserved as source.";
    }
}
