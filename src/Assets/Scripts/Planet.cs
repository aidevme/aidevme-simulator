/// <summary>The world under a map: how hard it pulls, how much air it has, and how it looks from above.</summary>
public class Planet
{
    public string Name;
    /// <summary>m/s².</summary>
    public float Gravity;
    /// <summary>Air at the datum, where the Earth at sea level has 1, and the height in metres over which it thins to 37 %.</summary>
    public float Air, AirScale;
    /// <summary>Metres: the curve of the horizon seen from high up.</summary>
    public float Radius;
    /// <summary>1 for a world of dust: butterscotch sky, orange haze, rust-coloured ground. The shaders read it as _Mars.</summary>
    public float Dust;
    /// <summary>
    /// A world without airports and without air to carry a wing. A spacecraft hangs on its engines there:
    /// it does not stall, slows down to a hover, and may set down on any flat ground.
    /// </summary>
    public bool Hover;

    public static readonly Planet Earth = new Planet { Name = "the Earth", Gravity = 9.81f, Air = 1, AirScale = 8000, Radius = 6371000 };
    public static readonly Planet Mars = new Planet
    {
        Name = "Mars", Gravity = 3.71f, Air = 0.01f, AirScale = 11000, Radius = 3389500, Dust = 1, Hover = true,
    };
}
