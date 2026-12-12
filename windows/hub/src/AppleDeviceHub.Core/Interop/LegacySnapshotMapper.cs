using AppleDeviceHub.Core.Contracts;
using Legacy = AppleDeviceHub.Core.Interop.Legacy;

namespace AppleDeviceHub.Core.Interop;

/// <summary>
/// Maps archived snapshots into Clasp device state for compatibility tests.
/// </summary>
public static class LegacySnapshotMapper
{
    private static readonly IReadOnlyList<ListeningMode> SupportedModes = new[]
    {
        ListeningMode.Off, ListeningMode.Transparency, ListeningMode.Adaptive, ListeningMode.NoiseCancellation,
    };

    /// <param name="snapshot">Parsed upstream snapshot.</param>
    /// <param name="deviceId">The app-level id of the device the user selected.</param>
    /// <param name="sequence">Strictly increasing per adapter instance.</param>
    /// <param name="receivedAt">When this process received the snapshot.</param>
    public static DeviceState ToDeviceState(Legacy.Snapshot snapshot, string deviceId, long sequence, DateTimeOffset receivedAt)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var now = receivedAt;
        var b = snapshot.Battery ?? new Legacy.Battery();

        // Legacy "connected" means the daemon holds an AAP session. "link_stale" means that
        // session went silent, so it is reported as not-up rather than trusted.
        var session = Observation<bool>.At(snapshot.Connected && !snapshot.LinkStale, now);

        // The snapshot carries no BLE-nearby or Windows-audio facts: leave them unknown.
        var link = new LinkState(Observation<bool>.Unknown, Observation<bool>.Unknown, session, Observation<bool>.Unknown);

        var battery = new BatteryState(
            BatteryComponent.From(b.Left, b.LeftCharging, now),
            BatteryComponent.From(b.Right, b.RightCharging, now),
            BatteryComponent.From(b.Case, b.CaseCharging, now));

        // anc: 0 = unknown, 1..4 = Off / NC / Transparency / Adaptive. Anything else is unknown.
        var actual = snapshot.Anc is >= 1 and <= 4
            ? Observation<ListeningMode>.At((ListeningMode)snapshot.Anc, now)
            : Observation<ListeningMode>.Unknown;

        // Feature flags are only meaningful while a session is up; otherwise they are stale defaults.
        bool live = session.Value == true;

        return new DeviceState(
            DeviceId: deviceId,
            DisplayName: string.IsNullOrWhiteSpace(snapshot.DevName) ? "AirPods" : snapshot.DevName,
            ModelName: snapshot.Model ?? "",
            Origin: DataOrigin.Hardware,
            Sequence: sequence,
            ObservedAt: now,
            // Capabilities are claimed by the engine's code paths, not validated on hardware.
            Capabilities: DeviceCapabilities.Battery | DeviceCapabilities.ListeningModes | DeviceCapabilities.ConversationAwareness,
            Link: link,
            Battery: battery,
            Listening: new ListeningState(actual, SupportedModes),
            ConversationAwareness: live ? Observation<bool>.At(snapshot.ConversationalAwareness, now) : Observation<bool>.Unknown,
            AdaptiveStrength: Observation<int>.Unknown);
    }
}
