namespace AppleDeviceHub.Core.Connection;

/// <summary>Where a paired-device entry belongs once containers have been recovered.</summary>
public enum RecoveredPlacement
{
    Paired = 0,
    WithoutContainer = 1,
    Dropped = 2,
}

/// <summary>
/// What the Windows device nodes of one Bluetooth address say about it, for a paired-device entry
/// that carries no ContainerId of its own.
/// </summary>
public static class DeviceNodeIdentity
{
    /// <summary>
    /// The container only when every usable one among the nodes is the same (nodes that disagree
    /// cannot say which audio is the device's), and the Apple model id from the first node with one.
    /// </summary>
    public static (string? ContainerId, ushort? ModelId) Resolve(IEnumerable<(string Id, string? ContainerId)> nodes)
    {
        ArgumentNullException.ThrowIfNull(nodes);
        var containers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        ushort? model = null;
        foreach (var (id, containerId) in nodes)
        {
            model ??= AppleBluetoothIdentity.TryParseModelId(id);
            if (ConnectionIdentity.NormalizeContainerId(containerId) is { } container) containers.Add(container);
        }
        return (containers.Count == 1 ? containers.Single() : null, model);
    }

    /// <summary>
    /// A recovered container must not make a working device ambiguous. When an entry with its own
    /// container already has it, the recovered one is dropped if it is the same device and otherwise
    /// listed without a container. Among recovered entries only, one per device is kept (the lowest
    /// id); different devices stay ambiguous. The result matches <paramref name="devices"/> by index.
    /// </summary>
    public static IReadOnlyList<RecoveredPlacement> PlaceRecovered(
        IReadOnlyList<(string Id, string ContainerId, bool Recovered)> devices)
    {
        ArgumentNullException.ThrowIfNull(devices);
        var sameDevice = PairedDeviceIdComparer.Instance;
        return devices.Select(device =>
        {
            if (!device.Recovered) return RecoveredPlacement.Paired;
            var sharing = devices.Where(other =>
                string.Equals(other.ContainerId, device.ContainerId, StringComparison.OrdinalIgnoreCase)).ToArray();
            var own = sharing.Where(other => !other.Recovered).ToArray();
            if (own.Length > 0)
                return own.Any(other => sameDevice.Equals(other.Id, device.Id))
                    ? RecoveredPlacement.Dropped
                    : RecoveredPlacement.WithoutContainer;
            return sharing.Any(other => string.CompareOrdinal(other.Id, device.Id) < 0 && sameDevice.Equals(other.Id, device.Id))
                ? RecoveredPlacement.Dropped
                : RecoveredPlacement.Paired;
        }).ToArray();
    }
}
