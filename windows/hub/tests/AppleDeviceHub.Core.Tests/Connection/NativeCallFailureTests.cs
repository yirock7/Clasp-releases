using System.Runtime.InteropServices;
using AppleDeviceHub.Core.Connection;

namespace AppleDeviceHub.Core.Tests.Connection;

public sealed class NativeCallFailureTests
{
    // The exception Check() would throw; -1 keeps a stale COM error info from changing it.
    private static Exception FromHResult(uint hresult) => Marshal.GetExceptionForHR(unchecked((int)hresult), new IntPtr(-1))!;

    [Theory]
    [InlineData(0x80004005)] // E_FAIL
    [InlineData(0x80070005)] // access denied
    [InlineData(0x80070002)] // file not found
    [InlineData(0x80070003)] // path not found
    [InlineData(0x80070057)] // invalid argument
    [InlineData(0x80004001)] // not implemented
    [InlineData(0x80004002)] // no interface
    [InlineData(0x80131509)] // invalid operation
    [InlineData(0x80131515)] // not supported
    [InlineData(0x80070490)] // element not found
    [InlineData(0xE0000225)] // no such device interface
    public void Ordinary_Windows_failures_are_expected(uint hresult)
        => Assert.True(NativeCallFailure.IsExpected(FromHResult(hresult)));

    [Theory]
    [InlineData(0x8007000E)] // out of memory
    [InlineData(0x80004003)] // null pointer
    public void Serious_faults_are_not(uint hresult)
        => Assert.False(NativeCallFailure.IsExpected(FromHResult(hresult)));

    [Fact]
    public void Cancellation_and_crashes_are_not_expected()
    {
        Assert.False(NativeCallFailure.IsExpected(new OperationCanceledException()));
        Assert.False(NativeCallFailure.IsExpected(new NullReferenceException()));
        Assert.False(NativeCallFailure.IsExpected(new AccessViolationException()));
    }
}
