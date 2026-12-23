namespace AppleDeviceHub.Core.Connection;

/// <summary>
/// Decides when an audio endpoint whose identity cannot be read may be left out of a complete
/// device read. Only when it also failed in the read attempt just before (so a passing fault never
/// looks like a disconnect) and it is not known to belong to a paired device. An endpoint that does
/// not fail in an attempt is forgotten. The snapshot reports a left-out endpoint through
/// <see cref="ConnectionSnapshot.HasUnreadableEndpoints"/>.
/// </summary>
public sealed class UnreadableEndpointTracker
{
    private readonly object _gate = new();
    private HashSet<string> _previous = new(StringComparer.OrdinalIgnoreCase);
    private HashSet<string> _current = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Call once at the start of every read attempt.</summary>
    public void BeginRead()
    {
        lock (_gate)
        {
            _previous = _current;
            _current = new(StringComparer.OrdinalIgnoreCase);
        }
    }

    /// <summary>Notes a failed endpoint; true when this attempt may go on without it.</summary>
    public bool RecordFailure(string endpointId, bool knownAndPaired)
    {
        lock (_gate)
        {
            _current.Add(endpointId);
            return !knownAndPaired && _previous.Contains(endpointId);
        }
    }
}
