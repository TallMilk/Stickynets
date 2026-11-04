namespace Stickynets.Core;
public static class Layout
{
    public static Cell ContentArea(double x,double y,double width,double height,bool libraryVisible)
    {
        double pad=Math.Min(24,width*.04),gutter=libraryVisible&&width>=800?300:pad,top=Math.Min(110,height*.18);
        return new(x+gutter,y+top,Math.Max(1,width-gutter-pad),Math.Max(1,height-top-Math.Min(30,height*.04)));
    }
    public static List<Cell> Grid(int count, double x, double y, double width, double height)
    {
        if(count<=0)return [];
        const double gap=16;
        int columns=Math.Max(1,(int)Math.Ceiling(Math.Sqrt(count*width/height/1.25)));
        int rows=(int)Math.Ceiling((double)count/columns);
        double w=Math.Min(350,Math.Max(1,(width-(columns-1)*gap)/columns));
        double h=Math.Min(290,Math.Max(1,(height-(rows-1)*gap)/rows));
        // Once the screen is full, overlap in bounded cascade slots rather than placing inaccessible windows off screen.
        if(w<180 || h<130) {
            columns=Math.Max(1,(int)(width/196));rows=Math.Max(1,(int)(height/146));
            w=Math.Min(330,(width-(columns-1)*gap)/columns);h=Math.Min(270,(height-(rows-1)*gap)/rows);
        }
        return Enumerable.Range(0,count).Select(i=>new Cell(x+(i%(columns*rows)%columns)*(w+gap),y+(i%(columns*rows)/columns)*(h+gap),w,h)).ToList();
    }
    public static Cell Clamp(double x, double y, double width, double height, double left, double top, double screenWidth, double screenHeight)
    {
        width=Math.Min(width,screenWidth);height=Math.Min(height,screenHeight);
        return new(Math.Clamp(x,left,left+screenWidth-width),Math.Clamp(y,top,top+screenHeight-height),width,height);
    }
}
