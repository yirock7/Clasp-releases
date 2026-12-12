using System.ComponentModel;
using System.Numerics;
using AppleDeviceHub.App.Design;
using AppleDeviceHub.Core.Presentation;
using AppleDeviceHub.Core.Resources;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

namespace AppleDeviceHub.App.Views;

/// <summary>
/// The compositor draws the battery sweep. The reported text updates immediately, even during
/// a sweep. Hidden rings and reduced motion use the final reading without any animation.
/// </summary>
public sealed partial class BatteryRing : UserControl
{
    public static readonly DependencyProperty ItemProperty = DependencyProperty.Register(
        nameof(Item), typeof(object), typeof(BatteryRing),
        new PropertyMetadata(null, (d, _) => ((BatteryRing)d).OnItemChanged()));

    private const double RingSize = 64;
    private const double RingStroke = 5;
    private static readonly TimeSpan FillDuration = TimeSpan.FromMilliseconds(420);

    private CompositionEllipseGeometry? _geometry;
    private CompositionColorBrush? _stroke;
    private BatteryItemViewModel? _subscribed;
    private float _target = -1;
    private bool _active;

    public BatteryRing()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            EnsureGeometry();
            Attach();
            EffectsPolicy.Changed += OnEffectsChanged;
        };
        Arc.RegisterPropertyChangedCallback(Microsoft.UI.Xaml.Shapes.Shape.StrokeProperty, (_, _) => UpdateColor());
        ActualThemeChanged += (_, _) => DispatcherQueue.TryEnqueue(UpdateColor);
        Unloaded += (_, _) =>
        {
            EffectsPolicy.Changed -= OnEffectsChanged;
            Detach();
            SetActive(false);
        };
    }

    public BatteryItemViewModel? Item
    {
        get => GetValue(ItemProperty) as BatteryItemViewModel;
        set => SetValue(ItemProperty, value);
    }

    public void SetActive(bool active)
    {
        _active = active;
        if (!active) Settle();
    }

    public void PlayFill(int delayMs = 0) => SetLevel(replay: true, delayMs);

    private void OnEffectsChanged(object? sender, EventArgs e)
    {
        UpdateColor();
        if (EffectsPolicy.ReduceMotion) Settle();
    }

    private void EnsureGeometry()
    {
        if (_geometry is not null || Motion.IsShuttingDown) return;
        try
        {
            var c = Motion.VisualOf(RingHost).Compositor;
            var geometry = c.CreateEllipseGeometry();
            geometry.Center = new Vector2((float)RingSize / 2);
            geometry.Radius = new Vector2((float)(RingSize - RingStroke) / 2);
            geometry.TrimEnd = TargetLevel();
            var arc = c.CreateSpriteShape(geometry);
            // Composition ellipses already start at twelve o'clock and wind clockwise.
            arc.StrokeThickness = (float)RingStroke;
            arc.StrokeStartCap = arc.StrokeEndCap = CompositionStrokeCap.Round;
            _stroke = c.CreateColorBrush();
            arc.StrokeBrush = _stroke;
            UpdateColor();
            var visual = c.CreateShapeVisual();
            visual.Size = new Vector2((float)RingSize);
            visual.Shapes.Add(arc);
            ElementCompositionPreview.SetElementChildVisual(RingHost, visual);
            _geometry = geometry;
            Arc.Data = null;
        }
        catch (Exception ex)
        {
            Shell.LocalLog.Write($"Using static battery arc ({LogText.ExceptionKind(ex)}).");
            _stroke = null;
            DrawArc(TargetLevel());
        }
    }

    private void UpdateColor()
    {
        if (!Motion.IsShuttingDown && _stroke is not null && Arc.Stroke is SolidColorBrush brush)
            _stroke.Color = brush.Color;
    }

    private void Settle()
    {
        if (_geometry is null || Motion.IsShuttingDown) return;
        _geometry.StopAnimation("TrimEnd");
        _geometry.TrimEnd = TargetLevel();
    }

    private float TargetLevel() => Item is { IsKnown: true } item ? (float)Math.Clamp(item.Level01, 0, 1) : 0;

    private void SetLevel(bool replay = false, int delayMs = 0)
    {
        float level = TargetLevel();
        if (!replay && _target == level) return;
        _target = level;
        if (_geometry is null)
        {
            if (IsLoaded) DrawArc(level);
            return;
        }
        if (!_active || level <= 0 || EffectsPolicy.ReduceMotion || !Motion.CanAnimate(RingHost))
        {
            Settle();
            return;
        }

        var c = _geometry.Compositor;
        var sweep = c.CreateScalarKeyFrameAnimation();
        if (replay)
        {
            sweep.InsertKeyFrame(0f, 0f);
            sweep.DelayTime = TimeSpan.FromMilliseconds(delayMs);
            sweep.DelayBehavior = AnimationDelayBehavior.SetInitialValueBeforeDelay;
        }
        sweep.InsertKeyFrame(1f, level, Motion.EaseOut(c));
        sweep.Duration = replay ? FillDuration : MotionTokens.Navigate;
        _geometry.StartAnimation("TrimEnd", sweep);
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new RingPeer(this);

    private void OnItemChanged()
    {
        Detach();
        if (IsLoaded) Attach();
        Bindings.Update();
        UpdateVisuals();
    }

    private void Attach()
    {
        var item = Item;
        if (!ReferenceEquals(_subscribed, item))
        {
            Detach();
            if (item is not null)
            {
                item.PropertyChanged += OnItemPropertyChanged;
                _subscribed = item;
            }
        }
        UpdateVisuals();
    }

    private void Detach()
    {
        if (_subscribed is not null)
        {
            _subscribed.PropertyChanged -= OnItemPropertyChanged;
            _subscribed = null;
        }
    }

    private void OnItemPropertyChanged(object? sender, PropertyChangedEventArgs e) => UpdateVisuals();

    private void UpdateVisuals()
    {
        var item = Item;
        string state = item is null || !item.IsKnown ? "Unknown"
            : item.IsStale ? "Stale"
            : item.IsLow ? "Low"
            : "Normal";
        VisualStateManager.GoToState(this, state, false);
        AutomationProperties.SetName(this, item?.AutomationName ?? Strings.BatteryTile_AutomationNameUnknown);
        UpdateColor();
        SetLevel();
    }

    /// <summary>Clockwise arc from 12 o'clock covering <paramref name="level"/> of the circle.</summary>
    private void DrawArc(double level)
    {
        if (level <= 0.001)
        {
            Arc.Data = null;
            return;
        }

        double r = (RingSize - RingStroke) / 2;
        double c = RingSize / 2;
        double sweep = Math.Min(level, 0.9999) * 2 * Math.PI;
        var start = new Point(c, c - r);
        var end = new Point(c + r * Math.Sin(sweep), c - r * Math.Cos(sweep));

        var segment = new ArcSegment
        {
            Point = end,
            Size = new Size(r, r),
            SweepDirection = SweepDirection.Clockwise,
            IsLargeArc = sweep > Math.PI,
            RotationAngle = 0,
        };
        var figure = new PathFigure { StartPoint = start, IsClosed = false, IsFilled = false };
        figure.Segments.Add(segment);
        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        Arc.Data = geometry;
    }

    private sealed partial class RingPeer : FrameworkElementAutomationPeer
    {
        public RingPeer(BatteryRing owner) : base(owner) { }

        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Text;

        protected override string GetClassNameCore() => nameof(BatteryRing);
    }
}
