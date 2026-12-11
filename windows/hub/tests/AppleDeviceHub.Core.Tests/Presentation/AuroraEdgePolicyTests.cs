using AppleDeviceHub.Core.Presentation;

namespace AppleDeviceHub.Core.Tests.Presentation;

public sealed class AuroraEdgePolicyTests
{
    [Theory]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, true, true)]
    public void Off_in_high_contrast_or_reduced_transparency(bool contrast, bool transparency, bool motion)
        => Assert.Equal(AuroraEdgeMode.Off, AuroraEdgePolicy.Decide(contrast, transparency, motion));

    [Fact]
    public void Reduced_motion_keeps_the_resting_look_without_the_glow()
        => Assert.Equal(AuroraEdgeMode.Resting, AuroraEdgePolicy.Decide(false, false, true));

    [Fact]
    public void Full_effects_glow_on_open()
        => Assert.Equal(AuroraEdgeMode.Glowing, AuroraEdgePolicy.Decide(false, false, false));

    [Fact]
    public void The_outline_is_thin_soft_on_both_sides_and_has_no_bands()
    {
        double depth = AuroraEdgePolicy.Depth;
        Assert.InRange(depth, 2, 4); // a thin outline, not a wide glow

        // The outside of the line is soft: the very edge is below the brightest point.
        Assert.InRange(AuroraEdgePolicy.EdgeAlpha(0), 0.4, 0.8);

        // Sampled finely (as the mask is drawn), it rises to one peak about a DIP in, then only falls.
        const double Step = 0.05;
        double peakAt = 0, peak = 0, previous = AuroraEdgePolicy.EdgeAlpha(0);
        bool falling = false;
        for (double d = Step; d < depth; d += Step)
        {
            double a = AuroraEdgePolicy.EdgeAlpha(d);
            if (a > peak) { peak = a; peakAt = d; }
            if (a < previous) falling = true;
            else Assert.False(falling, $"rises again at {d:0.00} DIP");
            // Smooth: no jump between neighbouring samples (stacked rings jumped by several percent).
            Assert.True(Math.Abs(a - previous) < 0.06, $"jump at {d:0.00} DIP");
            previous = a;
        }
        Assert.InRange(peakAt, 0.5, 1.2);
        Assert.True(AuroraEdgePolicy.EdgeAlpha(depth - Step) < 0.01);
        Assert.Equal(0, AuroraEdgePolicy.EdgeAlpha(depth));
        Assert.Equal(0, AuroraEdgePolicy.EdgeAlpha(-1));
    }

    [Fact]
    public void Inside_distance_follows_the_rounded_corners()
    {
        // 100 x 60 DIP, 8 DIP corners. Middle of the left edge: 0. Centre: half the height. Outside: negative.
        Assert.Equal(0, AuroraEdgePolicy.InsideDistance(0, 30, 100, 60, 8), 6);
        Assert.Equal(30, AuroraEdgePolicy.InsideDistance(50, 30, 100, 60, 8), 6);
        Assert.True(AuroraEdgePolicy.InsideDistance(-1, 30, 100, 60, 8) < 0);
        // The very corner pixel is outside the rounded corner, though inside the square.
        Assert.True(AuroraEdgePolicy.InsideDistance(0.5, 0.5, 100, 60, 8) < 0);
        // On the corner's diagonal, the distance is measured from the arc.
        double onArc = 8 - 8 / Math.Sqrt(2);
        Assert.Equal(0, AuroraEdgePolicy.InsideDistance(onArc, onArc, 100, 60, 8), 6);
    }
}
