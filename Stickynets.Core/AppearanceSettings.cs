namespace Stickynets.Core;
public sealed class AppearanceSettings
{
    public bool DarkMode {get;set;}=true;
    public double Saturation {get;set;}=1;
    public double Brightness {get;set;}=1;
    public void Normalize(){Saturation=double.IsFinite(Saturation)?Math.Clamp(Saturation,0,2):1;Brightness=double.IsFinite(Brightness)?Math.Clamp(Brightness,.5,1.2):1;}
}
public readonly record struct Rgb(byte R,byte G,byte B);
public static class AppearanceColors
{
    public static Rgb Adjust(Rgb color,AppearanceSettings settings)
    {
        double saturation=double.IsFinite(settings.Saturation)?Math.Clamp(settings.Saturation,0,2):1;
        double brightness=double.IsFinite(settings.Brightness)?Math.Clamp(settings.Brightness,.5,1.2):1;
        double r=Linear(color.R),g=Linear(color.G),b=Linear(color.B),grey=.2126*r+.7152*g+.0722*b;
        return new(Encode((grey+(r-grey)*saturation)*brightness),Encode((grey+(g-grey)*saturation)*brightness),Encode((grey+(b-grey)*saturation)*brightness));
    }
    private static double Linear(byte value){double s=value/255.0;return s<=.04045?s/12.92:Math.Pow((s+.055)/1.055,2.4);}
    private static byte Encode(double value){value=Math.Clamp(value,0,1);double s=value<=.0031308?12.92*value:1.055*Math.Pow(value,1/2.4)-.055;return (byte)Math.Clamp((int)Math.Round(s*255),0,255);}
}
