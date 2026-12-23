using AppleDeviceHub.Core.Connection;

namespace AppleDeviceHub.Core.Tests.Connection;

public sealed class DeviceNodeIdentityTests
{
    private const string C1 = "0a91ec1f-5b8e-49cf-b411-e3e359b34a77";
    private const string C2 = "f6a76cac-39d4-49c8-99cb-011e272ffab0";
    private const string Machine = "00000000-0000-0000-ffff-ffffffffffff";
    private const string AppleNode = @"BTHENUM\{0000110B-0000-1000-8000-00805F9B34FB}_VID&0001004C_PID&2027\7&1&0&001122334455_C00000000";
    private const string PlainNode = @"BTHENUM\DEV_001122334455\7&1&0&BLUETOOTHDEVICE_001122334455";

    [Fact]
    public void Nodes_that_agree_give_their_container_and_the_model()
    {
        var result = DeviceNodeIdentity.Resolve([(PlainNode, C1.ToUpperInvariant()), (AppleNode, "{" + C1 + "}")]);

        Assert.Equal((C1, (ushort?)0x2720), result);
    }

    [Fact]
    public void Conflicting_containers_give_none_but_keep_the_model()
        => Assert.Equal(((string?)null, (ushort?)0x2720), DeviceNodeIdentity.Resolve([(PlainNode, C1), (AppleNode, C2)]));

    [Fact]
    public void No_nodes_give_nothing()
        => Assert.Equal(((string?)null, (ushort?)null), DeviceNodeIdentity.Resolve([]));

    [Theory]
    [InlineData(Machine)]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    [InlineData(null)]
    public void An_unusable_container_is_ignored(string? unusable)
    {
        Assert.Null(DeviceNodeIdentity.Resolve([(PlainNode, unusable)]).ContainerId);
        Assert.Equal(C1, DeviceNodeIdentity.Resolve([(PlainNode, unusable), (PlainNode, C1)]).ContainerId);
    }
}
