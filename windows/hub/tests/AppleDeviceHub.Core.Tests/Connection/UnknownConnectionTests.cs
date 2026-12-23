using AppleDeviceHub.Core.Ble;
using AppleDeviceHub.Core.Connection;
using AppleDeviceHub.Core.Contracts;
using AppleDeviceHub.Core.Presentation;
using Microsoft.Extensions.Time.Testing;

namespace AppleDeviceHub.Core.Tests.Connection;

/// <summary>A device with no endpoint in a read that left one out is unknown, not disconnected.</summary>
public sealed class UnknownConnectionTests
{
    private const string C1 = "0a91ec1f-5b8e-49cf-b411-e3e359b34a77";
    private const string C2 = "f6a76cac-39d4-49c8-99cb-011e272ffab0";
    private const ushort ProThree = 0x2720;
    private const ushort StudioPro = 0x1720;

    private static ConnectionDevice Device(string id, string name, string container, ushort? model = null, string? detail = null)
        => new(id, name, container, false, false, false, false, detail, model);

    private static ConnectionAudioEndpoint Endpoint(string container, bool available = false)
        => new(container + "-out", "Headphones", container, available, false, true);

    private static ConnectionSnapshot Snapshot(bool unreadable, ConnectionDevice[] devices, params ConnectionAudioEndpoint[] endpoints)
        => new(true, devices, endpoints, null) { HasUnreadableEndpoints = unreadable };

    private static async Task<CompanionConnectionViewModel> ReadAsync(HubSettings? settings, ConnectionSnapshot snapshot)
    {
        var vm = new CompanionConnectionViewModel(new Controller { Snapshot = snapshot }, settings ?? new HubSettings(), action => action());
        await vm.RefreshAsync();
        return vm;
    }

    [Theory]
    [InlineData("saved")]
    [InlineData("")]
    public async Task A_device_without_an_endpoint_cannot_be_checked(string saved)
    {
        var settings = new HubSettings { AirPodsDeviceId = saved };

        using var vm = await ReadAsync(settings, Snapshot(true, [Device("saved", "Pro", C1, ProThree)]));

        Assert.True(vm.PairedWithoutAudio);
        Assert.Equal(saved.Length > 0, vm.IsConnectionUnknown);
        Assert.Equal("Can't check your devices right now", vm.StatusText);
        Assert.Equal(AppleDeviceHub.Core.Resources.Strings.Companion_Detail_SnapshotUnreadable, vm.DetailText);
        Assert.True(vm.Snapshot.HasUnreadableEndpoints); // survives the view model's copy
    }

    [Fact]
    public async Task A_shared_container_keeps_its_own_text()
    {
        var settings = new HubSettings { AirPodsDeviceId = "a" };

        using var vm = await ReadAsync(settings, Snapshot(true, [Device("a", "Pro", C1), Device("b", "Pro", C1)]));

        Assert.Equal("Windows can't tell which device this audio belongs to.", vm.DetailText);
    }

    [Fact]
    public async Task A_device_with_an_endpoint_is_not_unknown()
    {
        var settings = new HubSettings { AirPodsDeviceId = "a" };

        using var vm = await ReadAsync(settings, Snapshot(true, [Device("a", "Pro", C1, ProThree)], Endpoint(C1)));

        Assert.False(vm.IsConnectionUnknown);
        Assert.Equal("Ready to connect", vm.StatusText);
    }

    [Fact]
    public async Task No_Beats_is_picked_while_the_AirPods_endpoint_may_be_unread()
    {
        var settings = new HubSettings();

        using var vm = await ReadAsync(settings, Snapshot(true,
            [Device("pods", "Pro", C1, ProThree), Device("beats", "Studio", C2, StudioPro)], Endpoint(C2)));

        Assert.Null(vm.SelectedDeviceId);
        Assert.Equal("", settings.AirPodsDeviceId ?? "");

        vm.SelectedDeviceId = "beats"; // an explicit choice still works
        Assert.Equal("beats", vm.SelectedDeviceId);
    }

    [Fact]
    public async Task No_Beats_is_picked_while_an_unlisted_supported_device_may_own_the_endpoint()
    {
        using var vm = await ReadAsync(null, Snapshot(true,
            [Device("pods", "Sam's AirPods", ""), Device("beats", "Studio", C2, StudioPro)], Endpoint(C2)));

        Assert.Null(vm.SelectedDeviceId);
    }

    [Fact]
    public async Task Auto_select_still_works_when_every_recognised_device_has_an_endpoint()
    {
        using var vm = await ReadAsync(null, Snapshot(true,
            [Device("pods", "Pro", C1, ProThree), Device("mouse", "Mouse", C2)], Endpoint(C1)));

        Assert.Equal("pods", vm.SelectedDeviceId);
    }

    [Theory]
    [InlineData(true, "old")]
    [InlineData(false, "beats")]
    public async Task A_driverless_selection_is_not_moved_while_an_endpoint_may_be_unread(bool unreadable, string expected)
    {
        var settings = new HubSettings { AirPodsDeviceId = "old" };

        using var vm = await ReadAsync(settings, Snapshot(unreadable,
            [Device("old", "Old", C1, detail: ConnectionDriverState.MissingDriverDetail), Device("beats", "Studio", C2, StudioPro), Device("pods", "Pro", "7c1b3f7e-90a1-4a57-9a51-2b0a3b1f6d11", ProThree)],
            Endpoint(C1), Endpoint(C2)));

        Assert.Equal(expected, vm.SelectedDeviceId);
    }

    [Fact]
    public async Task A_renamed_device_without_a_container_is_recognised_by_its_model()
    {
        using var vm = await ReadAsync(null, Snapshot(false, [Device("d", "Sam's buds", "", ProThree)]));

        Assert.False(vm.NeedsPairing);
        Assert.True(vm.PairedWithoutAudio);
    }

    [Fact]
    public async Task Unknown_does_not_confirm_a_disconnect()
    {
        var time = new FakeTimeProvider();
        var controller = new Controller
        {
            Snapshot = Snapshot(false, [Device("a", "Pro", C1, ProThree)], Endpoint(C1, available: true)),
        };
        using var vm = new CompanionConnectionViewModel(controller, new HubSettings { AirPodsDeviceId = "a" }, action => action(), time);
        var confirmed = 0;
        vm.UserDisconnectConfirmed += (_, _) => confirmed++;
        await vm.RefreshAsync();
        controller.Snapshot = Snapshot(true, [Device("a", "Pro", C1, ProThree)]);

        var disconnect = vm.DisconnectAsync();
        for (var i = 0; i < 100 && !disconnect.IsCompleted; i++)
        {
            time.Advance(CompanionConnectionViewModel.ConnectionConfirmationInterval);
            await Task.Delay(5);
        }
        await disconnect.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.True(vm.IsConnectionUnknown);
        Assert.Equal(0, confirmed);
    }

    // Losing a connection blocks auto-connect until a new absence; an unknown read must not hide the loss.
    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 1)]
    public async Task A_disconnect_seen_after_an_unknown_read_still_counts(bool wasConnected, int expectedRequests)
    {
        var device = Device("a", "Pro", C1, ProThree);
        var controller = new Controller { Snapshot = Snapshot(false, [device], Endpoint(C1, available: wasConnected)) };
        var settings = new HubSettings { AirPodsDeviceId = "a", ObserveNearbyAirPods = true, AutoConnectAirPods = true };
        using var vm = new CompanionConnectionViewModel(controller, settings, action => action(),
            autoConnectIdentity: () => IdentityConfidence.LikelyYours);
        await vm.RefreshAsync();
        controller.Snapshot = Snapshot(true, [device]);
        await vm.RefreshAsync();
        controller.Snapshot = Snapshot(false, [device], Endpoint(C1));
        await vm.RefreshAsync();

        vm.NotifyNearbyEpisode(true);

        Assert.Equal(expectedRequests, controller.Reconnects);
    }

    private sealed class Controller : IAirPodsConnectionController
    {
        public required ConnectionSnapshot Snapshot { get; set; }
        public int Reconnects { get; private set; }
        public event EventHandler? Changed { add { } remove { } }
        public bool IsBusy => false;
        public Task<ConnectionSnapshot> ReadSnapshotAsync(CancellationToken cancellationToken = default) => Task.FromResult(Snapshot);

        public Task<ConnectionAttemptResult> ReconnectAsync(string deviceId, string expectedContainerId, CancellationToken cancellationToken = default)
        {
            Reconnects++;
            return Task.FromResult(new ConnectionAttemptResult(ConnectionAttemptKind.Failed, "none"));
        }

        public Task<ConnectionAttemptResult> DisconnectAsync(string deviceId, string expectedContainerId, CancellationToken cancellationToken = default)
            => Task.FromResult(new ConnectionAttemptResult(ConnectionAttemptKind.Attempted, "asked"));
    }
}
