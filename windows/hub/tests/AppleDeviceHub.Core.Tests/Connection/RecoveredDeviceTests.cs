using AppleDeviceHub.Core.Connection;

namespace AppleDeviceHub.Core.Tests.Connection;

public sealed class RecoveredDeviceTests
{
    private const string C1 = "0a91ec1f-5b8e-49cf-b411-e3e359b34a77";
    private const string C2 = "f6a76cac-39d4-49c8-99cb-011e272ffab0";
    private const string OldId = "Bluetooth#Bluetooth66:77:88:99:aa:bb-00:11:22:33:44:55";
    private const string NewId = "Bluetooth#Bluetooth10:20:30:40:50:60-00:11:22:33:44:55";
    private const string Other = "Bluetooth#Bluetooth66:77:88:99:aa:bb-00:11:22:33:44:66";

    [Fact]
    public void A_bad_lookup_uses_the_last_good_one_and_a_good_one_replaces_it()
    {
        var memory = new NodeIdentityMemory();
        Assert.Equal(((string?)null, (ushort?)null), memory.Remember(1, (null, null)));
        Assert.Equal((C1, (ushort?)0x2720), memory.Remember(1, (C1, 0x2720)));

        Assert.Equal((C1, (ushort?)0x2720), memory.Remember(1, (null, null)));
        Assert.Equal((C2, (ushort?)0x2720), memory.Remember(1, (C2, null)));
        Assert.Equal((C2, (ushort?)0x2720), memory.Remember(1, (null, null)));
        Assert.Equal(((string?)null, (ushort?)null), memory.Remember(2, (null, null)));
    }

    [Theory]
    [InlineData(NewId, RecoveredPlacement.Dropped)]
    [InlineData(Other, RecoveredPlacement.WithoutContainer)]
    public void An_entry_with_its_own_container_wins_in_either_order(string recoveredId, RecoveredPlacement expected)
    {
        var own = (OldId, C1, false);
        var recovered = (recoveredId, C1.ToUpperInvariant(), true);

        Assert.Equal([RecoveredPlacement.Paired, expected], DeviceNodeIdentity.PlaceRecovered([own, recovered]));
        Assert.Equal([expected, RecoveredPlacement.Paired], DeviceNodeIdentity.PlaceRecovered([recovered, own]));
    }

    [Fact]
    public void Two_recovered_entries_of_one_device_keep_one_in_either_order()
    {
        var first = (NewId, C1, true); // the lower id
        var second = (OldId, C1, true);

        Assert.Equal([RecoveredPlacement.Paired, RecoveredPlacement.Dropped], DeviceNodeIdentity.PlaceRecovered([first, second]));
        Assert.Equal([RecoveredPlacement.Dropped, RecoveredPlacement.Paired], DeviceNodeIdentity.PlaceRecovered([second, first]));
    }

    [Fact]
    public void Different_devices_sharing_only_recovered_containers_stay_ambiguous()
        => Assert.Equal([RecoveredPlacement.Paired, RecoveredPlacement.Paired],
            DeviceNodeIdentity.PlaceRecovered([(OldId, C1, true), (Other, C1, true)]));

    [Fact]
    public void Entries_with_their_own_containers_and_unshared_recovered_ones_are_untouched()
        => Assert.Equal([RecoveredPlacement.Paired, RecoveredPlacement.Paired, RecoveredPlacement.Paired],
            DeviceNodeIdentity.PlaceRecovered([(OldId, C1, false), (NewId, C1, false), (Other, C2, true)]));
}
