using AppleDeviceHub.Core.Connection;

namespace AppleDeviceHub.Core.Tests.Connection;

public sealed class PairedDeviceIdComparerTests
{
    private const string OldId = "Bluetooth#Bluetooth66:77:88:99:aa:bb-00:11:22:33:44:55";
    private const string NewId = "Bluetooth#Bluetooth10:20:30:40:50:60-00:11:22:33:44:55";
    private const string Other = "Bluetooth#Bluetooth66:77:88:99:aa:bb-00:11:22:33:44:66";

    [Theory]
    [InlineData(OldId, NewId, true)]
    [InlineData(OldId, Other, false)]
    [InlineData("dev", "dev", true)]
    [InlineData("dev", "DEV", false)]
    [InlineData("dev", OldId, false)]
    public void Ids_are_equal_when_they_name_the_same_device(string x, string y, bool equal)
    {
        var comparer = PairedDeviceIdComparer.Instance;

        Assert.Equal(equal, comparer.Equals(x, y));
        if (equal) Assert.Equal(comparer.GetHashCode(x), comparer.GetHashCode(y));
    }
}
