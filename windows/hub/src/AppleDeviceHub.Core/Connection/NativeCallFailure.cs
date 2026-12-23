using System.Runtime.InteropServices;

namespace AppleDeviceHub.Core.Connection;

/// <summary>
/// Tells an ordinary failed Windows call apart from a fault that must not be swallowed.
/// <see cref="Marshal.ThrowExceptionForHR(int)"/> turns many common HRESULTs into types other than
/// <see cref="COMException"/> (access denied, file not found, invalid argument, not implemented),
/// so catching COMException alone misses them.
/// </summary>
public static class NativeCallFailure
{
    public static bool IsExpected(Exception exception) => exception
        is ExternalException // includes COMException and Win32Exception
        or InvalidCastException
        or IOException
        or UnauthorizedAccessException
        or ArgumentException
        or NotImplementedException
        or NotSupportedException
        or InvalidOperationException;
}
