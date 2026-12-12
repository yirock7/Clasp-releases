using System.Numerics;
using AppleDeviceHub.App.Shell;
using AppleDeviceHub.Core.Presentation;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace AppleDeviceHub.App.Design;

/// <summary>
/// The app icon's colours as a thin, soft outline around a window (about 3 DIP, brightest 1 DIP in), whose colours drift
/// slowly around the window. Put one as the LAST child of a
/// window's root Grid (it takes no space and no clicks) and give it the window's corner radius (the default is
/// <c>GlassWindowRadius</c>, 8 DIP, the Windows 11 window corner and the flyout's glass corner).
/// <list type="bullet">
/// <item>The fade is one smooth alpha mask, not stacked rings, so there are no bands: the aurora gradient
/// (<c>AuroraEdgeBrush</c> in GlassTokens.xaml, read through a hidden probe) is drawn through a nine-grid mask that is
/// rendered once at <see cref="MaskScale"/> pixels per DIP from <see cref="AuroraEdgePolicy.EdgeAlpha"/>, following the
/// rounded corners. The resting and peak opacities are the <c>AuroraEdge*</c> tokens (Light is softer).</item>
/// <item>The gradient turns once every <see cref="DriftPeriod"/> about the window's centre, compositor only, so the
/// colours slowly move around the outline. Reduced motion holds it still.</item>
/// <item>It is drawn unless <see cref="AuroraEdgePolicy"/> says Off (High Contrast, reduced transparency) or the user
/// turned it off (<see cref="EffectsPolicy.ColoredWindowEdge"/>, Settings &gt; General); the window then shows its plain
/// glass edge, as before 0.6.0. It follows <see cref="EffectsPolicy.Changed"/> live.</item>
/// <item><see cref="PlayOpenGlow"/> (called from <see cref="GlassLens.Materialise"/> when a window opens) brightens the
/// glow to the peak and eases it back to rest over about 850 ms, once, compositor only. Reduced motion shows the resting
/// look with no animation.</item>
/// </list>
/// </summary>
[TemplatePart(Name = "Root", Type = typeof(Grid))]
[TemplatePart(Name = "RingsHost", Type = typeof(Grid))]
[TemplatePart(Name = "GlowProbe", Type = typeof(Border))]
[TemplatePart(Name = "ColorProbe", Type = typeof(Border))]
public sealed partial class AuroraEdge : Control
{
    private static readonly TimeSpan GlowDuration = TimeSpan.FromMilliseconds(850);

    /// <summary>Mask pixels per DIP: enough that the fade stays smooth on a 300% display.</summary>
    private const int MaskScale = 8;

    /// <summary>One full turn of the outline's colours: slow enough to read as a drift, not a spinner.</summary>
    private static readonly TimeSpan DriftPeriod = TimeSpan.FromSeconds(16);

    private bool _drifting;

    private Grid? _root;
    private Grid? _glowHost;
    private Border? _glowProbe;
    private Border? _colorProbe;
    private bool _subscribed;
    private XamlRoot? _host;
    private bool _cornerWatched;

    private SpriteVisual? _sprite;
    private CompositionLinearGradientBrush? _gradient;
    private CompositionNineGridBrush? _nineGrid;
    private LoadedImageSurface? _maskSurface;
    private double _maskRadius = double.NaN;

    public AuroraEdge()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        // The probe's theme brush swaps after the theme change is raised; read it once the swap has happened.
        ActualThemeChanged += (_, _) => DispatcherQueue?.TryEnqueue(ApplyColors);
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _root = GetTemplateChild("Root") as Grid;
        _glowHost = GetTemplateChild("RingsHost") as Grid;
        _glowProbe = GetTemplateChild("GlowProbe") as Border;
        _colorProbe = GetTemplateChild("ColorProbe") as Border;
        if (_glowHost is not null) _glowHost.SizeChanged += (_, _) => SizeSprite();
        ApplyRadii();
        if (!_cornerWatched)
        {
            RegisterPropertyChangedCallback(CornerRadiusProperty, (_, _) => ApplyRadii());
            _cornerWatched = true;
        }
        UpdateMode();
    }

    /// <summary>The edge is currently drawn.</summary>
    public static bool IsShown => CurrentMode != AuroraEdgeMode.Off && EffectsPolicy.ColoredWindowEdge;

    private static AuroraEdgeMode CurrentMode =>
        AuroraEdgePolicy.Decide(EffectsPolicy.HighContrast, EffectsPolicy.ReduceTransparency, EffectsPolicy.ReduceMotion);

    /// <summary>
    /// Opening glow: brighter for a moment, then eased back to the resting level. Does nothing while the edge is off or
    /// under reduced motion (the resting look is already showing). Safe to call repeatedly: it restarts.
    /// </summary>
    public void PlayOpenGlow()
    {
        if (!IsShown || CurrentMode != AuroraEdgeMode.Glowing || _glowHost is null || _glowProbe is null) return;
        float rest = (float)_glowHost.Opacity;
        float peak = Math.Max((float)_glowProbe.Opacity, rest);
        if (peak <= rest) return;

        var visual = Motion.VisualOf(_glowHost);
        var c = visual.Compositor;
        visual.StopAnimation("Opacity");
        var k = c.CreateScalarKeyFrameAnimation();
        k.InsertKeyFrame(0f, peak);
        k.InsertKeyFrame(1f, rest, Motion.EaseOut(c));
        k.Duration = GlowDuration;
        visual.StartAnimation("Opacity", k);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (!_subscribed)
        {
            EffectsPolicy.Changed += OnEffectsChanged;
            _host = XamlRoot;
            if (_host is not null) _host.Changed += OnRootChanged;
            _subscribed = true;
        }
        ApplyTemplate();
        UpdateMode();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (_subscribed)
        {
            EffectsPolicy.Changed -= OnEffectsChanged;
            if (_host is not null) _host.Changed -= OnRootChanged;
            _host = null;
            _subscribed = false;
        }
        if (_glowHost is not null) Motion.VisualOf(_glowHost).StopAnimation("Opacity");
        UpdateDrift(false);
    }

    private void OnEffectsChanged(object? sender, EventArgs e) => UpdateMode();

    // Tray windows stay loaded when hidden. Pause the continuous gradient until the host returns.
    private void OnRootChanged(XamlRoot sender, XamlRootChangedEventArgs args) => UpdateAnimation();

    private void UpdateAnimation()
    {
        if (Motion.IsShuttingDown) return;
        bool active = _host?.IsHostVisible == true && IsShown && CurrentMode == AuroraEdgeMode.Glowing;
        if (!active && _glowHost is not null) Motion.VisualOf(_glowHost).StopAnimation("Opacity");
        UpdateDrift(active);
    }

    private void UpdateMode()
    {
        if (_root is null) return;
        bool on = IsShown;
        _root.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
        if (on)
        {
            EnsureSprite();
            ApplyColors();
        }
        UpdateAnimation();
    }

    /// <summary>The gradient, drawn through the edge mask, as a child visual of the glow host.</summary>
    private void EnsureSprite()
    {
        if (_sprite is not null || _glowHost is null) return;
        var c = Motion.VisualOf(_glowHost).Compositor;

        _gradient = c.CreateLinearGradientBrush();
        _gradient.StartPoint = Vector2.Zero; // relative to the window: top-left to bottom-right, like the XAML brush
        _gradient.EndPoint = Vector2.One;

        _nineGrid = c.CreateNineGridBrush();
        var mask = c.CreateMaskBrush();
        mask.Source = _gradient;
        mask.Mask = _nineGrid;

        _sprite = c.CreateSpriteVisual();
        _sprite.Brush = mask;
        ElementCompositionPreview.SetElementChildVisual(_glowHost, _sprite);
        SizeSprite();
        BuildMask();
    }

    /// <summary>Turn the gradient endlessly while the outline shows and motion is allowed; otherwise hold it still.</summary>
    private void UpdateDrift(bool wanted)
    {
        if (_gradient is null || wanted == _drifting) return;
        _drifting = wanted;
        if (!wanted)
        {
            _gradient.StopAnimation("RotationAngleInDegrees");
            return;
        }
        var c = _gradient.Compositor;
        var turn = c.CreateScalarKeyFrameAnimation();
        turn.InsertKeyFrame(0f, (float)_gradient.RotationAngleInDegrees % 360f);
        turn.InsertKeyFrame(1f, (float)_gradient.RotationAngleInDegrees % 360f + 360f, c.CreateLinearEasingFunction());
        turn.Duration = DriftPeriod;
        turn.IterationBehavior = AnimationIterationBehavior.Forever;
        _gradient.StartAnimation("RotationAngleInDegrees", turn);
    }

    private void SizeSprite()
    {
        if (_sprite is null || _glowHost is null) return;
        var size = new Vector2((float)_glowHost.ActualWidth, (float)_glowHost.ActualHeight);
        _sprite.Size = size;
        // The turn pivots on the window's centre. CenterPoint is in DIP even though the stops are relative.
        if (_gradient is not null) _gradient.CenterPoint = size / 2;
    }

    /// <summary>Copy the theme's aurora stops (from the hidden probe) into the composition gradient.</summary>
    private void ApplyColors()
    {
        if (_gradient is null || _colorProbe?.BorderBrush is not GradientBrush source) return;
        var c = _gradient.Compositor;
        _gradient.ColorStops.Clear();
        foreach (var stop in source.GradientStops)
            _gradient.ColorStops.Add(c.CreateColorGradientStop((float)stop.Offset, stop.Color));
    }

    /// <summary>
    /// Render the fade once per corner radius: a square alpha image whose border holds the fade along each edge and the
    /// rounded corners, stretched over the window as a nine-grid (corners stay put, edges stretch).
    /// </summary>
    private async void BuildMask()
    {
        if (_nineGrid is null) return;
        double radius = Math.Max(CornerRadius.TopLeft, 0);
        if (radius == _maskRadius) return;
        _maskRadius = radius;

        // Each inset covers the whole fade (or the corner, whichever is deeper) plus one DIP of flat inside.
        double insetDip = Math.Ceiling(Math.Max(AuroraEdgePolicy.Depth, radius)) + 1;
        int inset = (int)insetDip * MaskScale;
        int size = inset * 2 + 2;
        double sizeDip = (double)size / MaskScale;
        var pixels = new byte[size * size * 4];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                double depth = AuroraEdgePolicy.InsideDistance((x + 0.5) / MaskScale, (y + 0.5) / MaskScale, sizeDip, sizeDip, radius);
                double alpha = depth <= 0 ? 0 : AuroraEdgePolicy.EdgeAlpha(depth) * Math.Min(depth * MaskScale, 1); // soft first pixel
                byte a = (byte)Math.Round(Math.Clamp(alpha, 0, 1) * 255);
                int i = (y * size + x) * 4;
                pixels[i] = a; pixels[i + 1] = a; pixels[i + 2] = a; pixels[i + 3] = a; // premultiplied white
            }
        }

        try
        {
            var stream = new InMemoryRandomAccessStream();
            var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, stream);
            encoder.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied, (uint)size, (uint)size, 96, 96, pixels);
            await encoder.FlushAsync();
            stream.Seek(0);
            if (_nineGrid is null) return;

            _maskSurface?.Dispose();
            _maskSurface = LoadedImageSurface.StartLoadFromStream(stream);
            var c = _nineGrid.Compositor;
            var surfaceBrush = c.CreateSurfaceBrush(_maskSurface);
            surfaceBrush.Stretch = CompositionStretch.Fill;
            _nineGrid.Source = surfaceBrush;
            _nineGrid.SetInsets(inset);
            _nineGrid.SetInsetScales(1f / MaskScale);
        }
        catch (Exception ex)
        {
            // Without the mask the edge is simply not drawn; the window keeps its plain glass edge.
            LocalLog.Write("Window edge mask could not be built: " + ex.GetType().Name);
        }
    }

    /// <summary>The outline mask follows the window corner: rebuild it for a new radius.</summary>
    private void ApplyRadii()
    {
        if (_nineGrid is not null) BuildMask();
    }
}
