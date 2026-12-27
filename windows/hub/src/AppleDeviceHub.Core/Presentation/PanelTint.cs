namespace AppleDeviceHub.Core.Presentation;

/// <summary>Strength affects the background alone. The midpoint preserves Clasp's original
/// acrylic. Light glass needs a stronger brightness floor for dark text over dark windows.</summary>
public readonly record struct PanelTint(float Tint, float Luminosity)
{
    public static PanelTint For(PanelBackground background, bool dark, int percent)
    {
        var amount = Math.Clamp(percent, 0, 100) / 100f;
        if (background == PanelBackground.Wallpaper)
            return new(0.12f + 0.83f * amount, dark ? 0.42f : 0.82f);

        float strength = Math.Max(0, amount - 0.5f) * 2;
        return dark
            ? new(0.90f * strength, 0.12f + 0.32f * amount)
            : new(0.44f * amount + 0.50f * strength, 0.68f + 0.28f * amount);
    }
}
