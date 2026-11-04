namespace Stickynets;
internal static class DiagramView
{
    public static FrameworkElement Build(string source)
    {
        var diagram=Diagram.Parse(source);
        if(diagram.Error!=null)return new Border{Background=Theme.Brush("#18000000"),CornerRadius=new(9),Padding=new Thickness(10),Margin=new Thickness(0,5,0,8),Child=new TextBlock{Text="Mermaid\n"+diagram.Error,Foreground=Theme.Ink,FontSize=12,TextWrapping=TextWrapping.Wrap}};
        return diagram.Kind==DiagramKind.Sequence?Sequence(diagram):Flow(diagram);
    }
    private static FrameworkElement Flow(Diagram d)
    {
        bool horizontal=d.Direction is "LR" or "RL";bool reverse=d.Direction is "RL" or "BT";
        var levels=d.Nodes.ToDictionary(n=>n.Id,_=>0);var indegrees=d.Nodes.ToDictionary(n=>n.Id,n=>d.Edges.Count(e=>e.To==n.Id && e.From!=n.Id));
        var queue=new Queue<string>(indegrees.Where(k=>k.Value==0).Select(k=>k.Key));var seen=new HashSet<string>();
        if(queue.Count==0&&d.Nodes.Count>0)queue.Enqueue(d.Nodes[0].Id);
        while(queue.Count>0){var id=queue.Dequeue();if(!seen.Add(id))continue;foreach(var edge in d.Edges.Where(e=>e.From==id&&e.To!=id)){if(!seen.Contains(edge.To))levels[edge.To]=Math.Max(levels[edge.To],levels[id]+1);if(--indegrees[edge.To]<=0)queue.Enqueue(edge.To);}}
        // Give cycles a stable bounded position instead of walking them indefinitely.
        foreach(var n in d.Nodes.Where(n=>!seen.Contains(n.Id)))levels[n.Id]=Math.Min(levels[n.Id],d.Nodes.Count);
        int max=levels.Values.DefaultIfEmpty().Max();var locations=new Dictionary<string,Point>();
        const double nodeW=132,nodeH=54,along=190,across=82;
        int maxSiblings=levels.GroupBy(x=>x.Value).Max(g=>g.Count());
        double width=horizontal?(max+1)*along:maxSiblings*(nodeW+24);double height=horizontal?maxSiblings*across:(max+1)*110;
        var canvas=new Canvas{Width=width+12,Height=height+12,Margin=new Thickness(4,8,4,8)};
        foreach(var group in d.Nodes.GroupBy(n=>levels[n.Id])) {
            int j=0;foreach(var n in group){int level=reverse?max-group.Key:group.Key;locations[n.Id]=horizontal?new Point(level*along+10,j*across+12):new Point(j*(nodeW+24)+12,level*110+12);j++;}
        }
        foreach(var edge in d.Edges) {
            var a=locations[edge.From];var b=locations[edge.To];
            Point start=horizontal?new(a.X+nodeW,a.Y+nodeH/2):new(a.X+nodeW/2,a.Y+nodeH);
            Point end=horizontal?new(b.X,b.Y+nodeH/2):new(b.X+nodeW/2,b.Y);
            if(reverse){start=horizontal?new(a.X,a.Y+nodeH/2):new(a.X+nodeW/2,a.Y);end=horizontal?new(b.X+nodeW,b.Y+nodeH/2):new(b.X+nodeW/2,b.Y+nodeH);}
            Arrow(canvas,start,end,edge.Dashed);
            if(edge.Label.Length>0){var label=new TextBlock{Text=edge.Label,FontSize=12,Foreground=Theme.Ink,Background=Theme.Brush("#DAFFFFFF"),Padding=new Thickness(3,1,3,1),MaxWidth=110,TextWrapping=TextWrapping.Wrap};Canvas.SetLeft(label,(start.X+end.X)/2+4);Canvas.SetTop(label,(start.Y+end.Y)/2-13);canvas.Children.Add(label);}
        }
        foreach(var node in d.Nodes) {
            var p=locations[node.Id];
            if(node.Shape=="diamond") {
                var diamond=new Polygon{Points=new PointCollection{new(nodeW/2,0),new(nodeW,nodeH/2),new(nodeW/2,nodeH),new(0,nodeH/2)},Fill=Theme.DiagramFill,Stroke=Theme.Ink,StrokeThickness=1.1};Canvas.SetLeft(diamond,p.X);Canvas.SetTop(diamond,p.Y);canvas.Children.Add(diamond);
            }
            var box=new Border{Width=nodeW,Height=nodeH,CornerRadius=new(node.Shape=="round"?25:8),Background=node.Shape=="diamond"?Brushes.Transparent:Theme.DiagramFill,BorderBrush=Theme.Ink,BorderThickness=new(node.Shape=="diamond"?0:1),Child=new TextBlock{Text=node.Label,FontSize=13,Foreground=Theme.Ink,TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(8)}};
            Canvas.SetLeft(box,p.X);Canvas.SetTop(box,p.Y);canvas.Children.Add(box);
        }
        return new Viewbox{Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly,HorizontalAlignment=HorizontalAlignment.Center,Child=canvas};
    }
    private static FrameworkElement Sequence(Diagram d)
    {
        double w=d.Nodes.Count*150+20,h=d.Edges.Count*64+95;var canvas=new Canvas{Width=w,Height=h,Margin=new Thickness(0,6,0,10)};
        var centers=new Dictionary<string,double>();
        for(int i=0;i<d.Nodes.Count;i++) {
            var n=d.Nodes[i];double x=i*150+22;centers[n.Id]=x+56;
            var lifeline=new Line{X1=x+56,X2=x+56,Y1=48,Y2=h-10,Stroke=Theme.Ink,StrokeThickness=1,StrokeDashArray=new DoubleCollection{3,4},Opacity=.4};canvas.Children.Add(lifeline);
            var box=new Border{Width=112,Height=42,CornerRadius=new(7),Background=Theme.DiagramFill,BorderBrush=Theme.Ink,BorderThickness=new(1),Child=new TextBlock{Text=n.Label,TextAlignment=TextAlignment.Center,VerticalAlignment=VerticalAlignment.Center,Foreground=Theme.Ink,FontSize=13,TextWrapping=TextWrapping.Wrap}};
            Canvas.SetLeft(box,x);canvas.Children.Add(box);
        }
        for(int i=0;i<d.Edges.Count;i++) {
            var edge=d.Edges[i];double y=92+i*64;double a=centers[edge.From],b=centers[edge.To];
            if(a==b){var loop=new Polyline{Points=new PointCollection{new(a,y),new(a+36,y),new(a+36,y+22),new(a,y+22)},Stroke=Theme.Ink,StrokeThickness=1.4};canvas.Children.Add(loop);}
            else Arrow(canvas,new(a,y),new(b,y),edge.Dashed);
            var label=new TextBlock{Text=edge.Label,Foreground=Theme.Ink,FontSize=12,TextWrapping=TextWrapping.Wrap,MaxWidth=Math.Max(100,Math.Abs(b-a)-12)};Canvas.SetLeft(label,Math.Min(a,b)+7);Canvas.SetTop(label,y-25);canvas.Children.Add(label);
        }
        return new Viewbox{Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly,Child=canvas};
    }
    private static void Arrow(Canvas canvas,Point start,Point end,bool dashed)
    {
        var line=new Line{X1=start.X,Y1=start.Y,X2=end.X,Y2=end.Y,Stroke=Theme.Ink,StrokeThickness=1.35};if(dashed)line.StrokeDashArray=new DoubleCollection{4,3};canvas.Children.Add(line);
        var vector=start-end;if(vector.Length<.1)return;vector.Normalize();var cross=new Vector(-vector.Y,vector.X);
        canvas.Children.Add(new Polygon{Points=new PointCollection{end,end+vector*7+cross*3,end+vector*7-cross*3},Fill=Theme.Ink});
    }
}
