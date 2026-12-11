namespace AppleDeviceHub.Core.Presentation;

/// <summary>How the aurora edge around a window is shown.</summary>
public enum AuroraEdgeMode
{
    /// <summary>Not drawn at all: the window keeps its plain glass edge.</summary>
    Off,

    /// <summary>Drawn at its resting look, with no opening glow.</summary>
    Resting,

    /// <summary>Drawn at its resting look, and brighter for a moment each time the window opens.</summary>
    Glowing,
}

/// <summary>
/// Decides whether the aurora edge is shown. (The user can also turn it off in Settings, <c>HubSettings.ColoredWindowEdge</c>;
/// the window then keeps its plain glass edge.) It is off in High Contrast and whenever the app is drawing
/// opaque surfaces (Windows transparency effects off, or the app's own reduced-transparency override);
/// reduced motion keeps the resting look but skips the opening glow.
/// </summary>
public static class AuroraEdgePolicy
{
    public static AuroraEdgeMode Decide(bool highContrast, bool reduceTransparency, bool reduceMotion)
    {
        if (highContrast || reduceTransparency) return AuroraEdgeMode.Off;
        return reduceMotion ? AuroraEdgeMode.Resting : AuroraEdgeMode.Glowing;
    }

    /// <summary>How far (in DIP) the outline reaches into the window: a thin line with a soft inner side.</summary>
    public const double Depth = 3;

    /// <summary>Opacity at the very outer pixel, relative to the brightest point, so the outside of the line is soft too.</summary>
    public const double OuterOpacity = 0.6;

    /// <summary>DIP in from the outer edge where the outline is brightest.</summary>
    public const double Rise = 0.8;

    /// <summary>
    /// Opacity of the outline <paramref name="depth"/> DIP in from the window's outer edge (0 at the edge). It eases up
    /// from <see cref="OuterOpacity"/> to full at <see cref="Rise"/>, then fades with a smoothstep to exactly 0 at
    /// <see cref="Depth"/>. The value is continuous with no corners in its slope past the peak, so the drawn mask
    /// (sampled at several pixels per DIP) is a soft line with no bands.
    /// </summary>
    public static double EdgeAlpha(double depth)
    {
        if (double.IsNaN(depth) || depth < 0 || depth >= Depth) return 0;
        if (depth < Rise)
        {
            double x = depth / Rise;
            return 1 - (1 - OuterOpacity) * (1 - x) * (1 - x); // ease-out up to the peak
        }
        double t = (depth - Rise) / (Depth - Rise);
        return 1 - t * t * (3 - 2 * t); // smoothstep down to nothing
    }

    /// <summary>
    /// Signed distance (DIP) from point (<paramref name="x"/>, <paramref name="y"/>) to the edge of a rounded rectangle
    /// at the origin, <paramref name="width"/> by <paramref name="height"/>, corner radius <paramref name="radius"/>.
    /// Positive inside. Used to draw the mask so the fade follows the rounded window corners.
    /// </summary>
    public static double InsideDistance(double x, double y, double width, double height, double radius)
    {
        double hx = width / 2, hy = height / 2;
        radius = Math.Clamp(radius, 0, Math.Min(hx, hy));
        double qx = Math.Abs(x - hx) - (hx - radius);
        double qy = Math.Abs(y - hy) - (hy - radius);
        double outside = Math.Sqrt(Math.Max(qx, 0) * Math.Max(qx, 0) + Math.Max(qy, 0) * Math.Max(qy, 0));
        double inside = Math.Min(Math.Max(qx, qy), 0);
        return -(outside + inside - radius);
    }
}
