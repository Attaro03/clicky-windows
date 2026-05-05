namespace Clicky.Core.Models;

/// <summary>
/// Stellt ein Rechteck in device-independent pixels dar.
/// </summary>
public readonly record struct RectDto(double X, double Y, double Width, double Height)
{
    public double CenterX => X + Width / 2;
    public double CenterY => Y + Height / 2;
    
    public double Area => Width * Height;
    
    public bool IsValid => Width > 0 && Height > 0;
}
