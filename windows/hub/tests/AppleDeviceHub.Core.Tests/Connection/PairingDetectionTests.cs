using AppleDeviceHub.Core.Connection;
using AppleDeviceHub.Core.Presentation;

namespace AppleDeviceHub.Core.Tests.Connection;

/// <summary>"Pair" is only offered after Windows has really been read and lists no supported device.</summary>
public sealed class PairingDetectionTests
{
    private const string C1 = "0a91ec1f-5b8e-49cf-b411-e3e359b34a77";
    private const string C2 = "f6a76cac-39d4-49c8-99cb-011e272ffab0";
    private const ushort ProThree = 0x2720;
    private const ushort StudioPro = 0x1720;
    private const string OldId = "Bluetooth#Bluetooth66:77:88:99:aa:bb-00:11:22:33:44:55";
    private const string NewId = "Bluetooth#Bluetooth10:20:30:40:50:60-00:11:22:33:44:55";

    private static ConnectionDevice Device(string id, string name, string container, ushort? model = null, bool endpoint = true)
        => new(id, name, container, endpoint, false, false, true, null, model);

    private static ConnectionSnapshot Snapshot(params ConnectionDevice[] devices)
        => new(true, devices, devices.Where(d => d.HasAvailableAudioEndpoint)
            .Select(d => new ConnectionAudioEndpoint(d.Id + "-out", "Headphones", d.ContainerId, false, false, true)).ToArray(), null);

    private static CompanionConnectionViewModel ViewModel(Controller controller, HubSettings? settings = null)
        => new(controller, settings ?? new HubSettings(), action => action());

    private static async Task<CompanionConnectionViewModel> ReadAsync(HubSettings? settings, params ConnectionDevice[] devices)
    {
        var vm = ViewModel(new Controller { Read = () => Task.FromResult(Snapshot(devices)) }, settings);
        await vm.RefreshAsync();
        return vm;
    }

    [Fact]
    public void Before_the_first_read_nothing_is_said_about_pairing()
    {
        using var vm = ViewModel(new Controller());

        Assert.False(vm.HasReadDevices);
        Assert.False(vm.NeedsPairing);
        Assert.False(vm.PairedWithoutAudio);
        Assert.Equal("Checking your devices…", vm.StatusText);
        Assert.Equal("", vm.DetailText);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_failed_first_read_is_not_a_pairing_problem_and_recovers(bool throws)
    {
        var controller = new Controller
        {
            Read = () => throws
                ? throw new InvalidOperationException("boom")
                : Task.FromResult(ConnectionSnapshot.Incomplete("Windows is busy")),
        };
        using var vm = ViewModel(controller);
        var raised = new List<string?>();
        vm.PropertyChanged += (_, e) => raised.Add(e.PropertyName);

        await vm.RefreshAsync();

        Assert.False(vm.HasReadDevices);
        Assert.False(vm.NeedsPairing);
        Assert.Equal("Can't check your devices right now", vm.StatusText);
        Assert.NotEqual("", vm.DetailText);
        Assert.Contains(nameof(vm.StatusText), raised);

        controller.Read = () => Task.FromResult(Snapshot());
        await vm.RefreshAsync();

        Assert.True(vm.HasReadDevices);
        Assert.True(vm.NeedsPairing);
        Assert.Equal("No paired devices found", vm.StatusText);
        Assert.Contains(nameof(vm.HasReadDevices), raised);
        Assert.Equal("", vm.DetailText);
    }

    [Theory]
    [InlineData("Pro", ProThree)]
    [InlineData("Studio", StudioPro)]
    public async Task A_paired_device_without_audio_is_not_a_pairing_problem(string name, int model)
    {
        using var vm = await ReadAsync(null, Device("d", name, C1, (ushort)model, endpoint: false));

        Assert.False(vm.NeedsPairing);
        Assert.True(vm.PairedWithoutAudio);
        Assert.Null(vm.SelectedDeviceId);
        Assert.Equal("Paired, but not ready for audio yet", vm.StatusText);
        Assert.Equal("Windows has no audio output for this device.", vm.DetailText);
    }

    [Fact]
    public async Task One_recognised_device_with_audio_is_enough()
    {
        using var vm = await ReadAsync(null,
            Device("a", "Pro", C1, ProThree), Device("b", "Studio", C2, StudioPro, endpoint: false));

        Assert.False(vm.PairedWithoutAudio);
    }

    [Fact]
    public async Task A_selected_device_without_audio_offers_no_connect_even_next_to_others()
    {
        var settings = new HubSettings { AirPodsDeviceId = "saved" };

        using var vm = await ReadAsync(settings,
            Device("saved", "Pro", C1, ProThree, endpoint: false), Device("other", "Studio", C2, StudioPro));

        Assert.True(vm.PairedWithoutAudio);
        Assert.False(vm.NeedsPairing);
        Assert.Equal("Paired, but not ready for audio yet", vm.StatusText);
        Assert.Equal("Windows has no audio output for this device.", vm.DetailText);
    }

    [Fact]
    public async Task A_shared_container_with_an_endpoint_is_not_paired_without_audio()
    {
        var settings = new HubSettings { AirPodsDeviceId = "a" };

        using var vm = await ReadAsync(settings, Device("a", "Pro", C1, ProThree), Device("b", "Pro", C1, ProThree));

        Assert.False(vm.PairedWithoutAudio);
        Assert.Equal("Windows can't tell which device this audio belongs to.", vm.DetailText);
    }

    [Fact]
    public async Task A_supported_device_without_a_container_is_paired_but_not_listed()
    {
        using var vm = await ReadAsync(null, Device("d", "Sam's AirPods", "", endpoint: false));

        Assert.Empty(vm.Devices);
        Assert.Null(vm.SelectedDeviceId);
        Assert.False(vm.NeedsPairing);
        Assert.True(vm.PairedWithoutAudio);
        Assert.Equal("Paired, but not ready for audio yet", vm.StatusText);
        Assert.Equal("Windows has no audio output for this device.", vm.DetailText);
    }

    [Fact]
    public async Task A_listed_device_with_audio_outweighs_one_without_a_container()
    {
        using var vm = await ReadAsync(null,
            Device("d", "Sam's AirPods", "", endpoint: false), Device("ok", "Pro", C1, ProThree));

        Assert.Equal("ok", vm.SelectedDeviceId);
        Assert.False(vm.PairedWithoutAudio);
    }

    [Fact]
    public async Task An_unrecognised_device_without_a_container_changes_nothing()
    {
        using var vm = await ReadAsync(null, Device("d", "Keyboard", "", endpoint: false));

        Assert.True(vm.NeedsPairing);
        Assert.False(vm.PairedWithoutAudio);
        Assert.Equal("No paired devices found", vm.StatusText);
        Assert.Equal("", vm.DetailText);
    }

    [Theory]
    [InlineData("Beats Pill")]
    [InlineData("Beats Studio Pro")]
    public async Task A_listed_Beats_wins_over_a_name_only_match(string other)
    {
        using var vm = await ReadAsync(null, Device("buds", "Buds", C1, StudioPro), Device("other", other, C2));

        Assert.Equal("buds", vm.SelectedDeviceId);
    }

    [Fact]
    public async Task A_Beats_Pill_speaker_is_not_headphones()
    {
        using var vm = await ReadAsync(null, Device("pill", "Beats Pill", C1));

        Assert.Null(vm.SelectedDeviceId);
        Assert.True(vm.NeedsPairing);
    }

    [Fact]
    public async Task Beats_are_recognised_by_name_without_a_model_id()
    {
        using var vm = await ReadAsync(null, Device("beats", "Beats Studio Pro", C1));

        Assert.Equal("beats", vm.SelectedDeviceId);
        Assert.False(vm.NeedsPairing);
        Assert.Equal("Beats", vm.SelectedDeviceNoun);
    }

    [Fact]
    public void The_model_id_wins_over_the_name()
    {
        var beats = Device("b", "Sam's AirPods", C1, StudioPro);
        var pods = Device("p", "Beats", C2, ProThree);

        Assert.False(CompanionConnectionViewModel.IsLikelyAirPods(beats));
        Assert.True(CompanionConnectionViewModel.IsLikelyBeats(beats));
        Assert.True(CompanionConnectionViewModel.IsLikelyAirPods(pods));
        Assert.False(CompanionConnectionViewModel.IsLikelyBeats(pods));
    }

    [Fact]
    public async Task An_unrecognised_device_with_audio_gets_the_already_paired_hint()
    {
        using var vm = await ReadAsync(null, Device("d", "Sam's buds", C1));

        Assert.True(vm.NeedsPairing);
        Assert.Equal("Already paired? Choose your headphones in Clasp's Settings.", vm.DetailText);
    }

    [Fact]
    public async Task An_explicitly_selected_unrecognised_device_counts()
    {
        using var vm = await ReadAsync(null, Device("d", "Sam's buds", C1));

        vm.SelectedDeviceId = "d";

        Assert.False(vm.NeedsPairing);
        Assert.Equal("Ready to connect", vm.StatusText);
    }

    [Fact]
    public async Task A_saved_device_with_a_new_id_is_followed_by_its_address()
    {
        var settings = new HubSettings { AirPodsDeviceId = OldId };

        using var vm = await ReadAsync(settings, Device(NewId, "Sam's buds", C1), Device("other", "Pro", C2, ProThree));

        Assert.Equal(NewId, vm.SelectedDeviceId);
        Assert.Equal(NewId, settings.AirPodsDeviceId);
    }

    [Theory]
    [InlineData("Bluetooth#Bluetooth10:20:30:40:50:60-00:11:22:33:44:66", null)] // another device
    [InlineData(NewId, "Bluetooth#Bluetooth70:80:90:a0:b0:c0-00:11:22:33:44:55")] // two matches
    [InlineData(NewId, OldId)] // the saved id is still listed
    public async Task A_saved_id_is_not_moved_without_exactly_one_match(string first, string? second)
    {
        var settings = new HubSettings { AirPodsDeviceId = OldId };
        var devices = new List<ConnectionDevice> { Device(first, "Pro", C1, ProThree) };
        if (second is not null) devices.Add(Device(second, "Pro", C2, ProThree));

        using var vm = await ReadAsync(settings, devices.ToArray());

        Assert.Equal(OldId, vm.SelectedDeviceId);
        Assert.Equal(OldId, settings.AirPodsDeviceId);
    }

    private sealed class Controller : IAirPodsConnectionController
    {
        public Func<Task<ConnectionSnapshot>> Read { get; set; } = () => Task.FromResult(Snapshot());
        public event EventHandler? Changed { add { } remove { } }
        public bool IsBusy => false;
        public Task<ConnectionSnapshot> ReadSnapshotAsync(CancellationToken cancellationToken = default) => Read();
        public Task<ConnectionAttemptResult> ReconnectAsync(string deviceId, string expectedContainerId, CancellationToken cancellationToken = default)
            => Task.FromResult(new ConnectionAttemptResult(ConnectionAttemptKind.Failed, "none"));
        public Task<ConnectionAttemptResult> DisconnectAsync(string deviceId, string expectedContainerId, CancellationToken cancellationToken = default)
            => Task.FromResult(new ConnectionAttemptResult(ConnectionAttemptKind.Failed, "none"));
    }
}
