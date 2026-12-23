namespace AppleDeviceHub.Core.Connection;

/// <summary>
/// The last container and model id found per Bluetooth address, so one bad node lookup does not make
/// a listed device with a recovered container vanish. Thread-safe.
/// </summary>
public sealed class NodeIdentityMemory
{
    private readonly object _gate = new();
    private readonly Dictionary<ulong, (string? ContainerId, ushort? ModelId)> _found = new();

    /// <summary>
    /// Takes one lookup's result and returns what to use: each value the lookup found, else the one
    /// remembered for this address.
    /// </summary>
    public (string? ContainerId, ushort? ModelId) Remember(ulong address, (string? ContainerId, ushort? ModelId) lookup)
    {
        lock (_gate)
        {
            var before = _found.GetValueOrDefault(address);
            var now = (lookup.ContainerId ?? before.ContainerId, lookup.ModelId ?? before.ModelId);
            _found[address] = now;
            return now;
        }
    }
}
