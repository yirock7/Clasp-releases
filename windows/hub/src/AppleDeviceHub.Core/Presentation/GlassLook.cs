namespace AppleDeviceHub.Core.Presentation;

/// <summary>
/// Which glass look the app draws. A pure preference: both looks use the same materials and both obey reduced
/// motion and reduced transparency. Stored by name in settings.json under "GlassLookChoice". Not "GlassStyle" (0.1.16,
/// other values) and not "GlassLook" (0.7.0 saved Classic there for everyone, before Enhanced became the default).
/// </summary>
public enum GlassLook
{
    /// <summary>The look Clasp has always had. Quiet buttons, a rim light only on the flyout and Settings window.</summary>
    Classic,

    /// <summary>
    /// A livelier look on the same glass: buttons squash and wobble like a drop of liquid when pressed, every glass
    /// surface gets the pointer-following rim light, and the button highlight is wider. No new graphics code.
    /// </summary>
    Enhanced,
}
