namespace AppleDeviceHub.Core.Connection;

/// <summary>
/// Compares paired-device ids by the device they name. Windows' id contains this PC's radio address
/// as well as the device's, so a new adapter gives the same headphones a new id. Ids with no
/// Bluetooth address in them are compared as they are.
/// </summary>
public sealed class PairedDeviceIdComparer : IEqualityComparer<string>
{
    public static PairedDeviceIdComparer Instance { get; } = new();

    public bool Equals(string? x, string? y)
        => string.Equals(x, y, StringComparison.Ordinal)
            || (BluetoothAddressParser.TryParse(x) is ulong address && BluetoothAddressParser.TryParse(y) == address);

    public int GetHashCode(string obj)
        => BluetoothAddressParser.TryParse(obj) is ulong address ? address.GetHashCode() : obj.GetHashCode(StringComparison.Ordinal);
}
