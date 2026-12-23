using System.Text;
using AppleDeviceHub.Core.Ble;
using AppleDeviceHub.Core.Battery;
using AppleDeviceHub.Core.Contracts;
using Microsoft.Extensions.Time.Testing;

namespace AppleDeviceHub.Core.Tests.Battery;

/// <summary>A new Bluetooth adapter gives the same headphones a new id; their stored data stays theirs.</summary>
public sealed class ReidentifiedDeviceTests
{
    private const string OldId = "Bluetooth#Bluetooth66:77:88:99:aa:bb-00:11:22:33:44:55";
    private const string NewId = "Bluetooth#Bluetooth10:20:30:40:50:60-00:11:22:33:44:55";
    private const string Other = "Bluetooth#Bluetooth66:77:88:99:aa:bb-00:11:22:33:44:66";
    private static readonly DateTimeOffset T0 = new(2026, 11, 3, 9, 0, 0, TimeSpan.Zero);

    private static string Section(string id, params (int Second, int Level)[] samples)
    {
        var text = new StringBuilder("D").Append(Uri.EscapeDataString(id)).Append('\n');
        foreach (var (second, level) in samples)
            text.Append(T0.ToUnixTimeSeconds() + second).Append(',').Append(level).Append(',').Append(level).Append(",,0,1\n");
        return text.ToString();
    }

    private static (BatteryHistory History, InMemoryBatteryHistoryStore Store) Load(BatteryHistoryOptions? options, params string[] sections)
    {
        var store = new InMemoryBatteryHistoryStore();
        store.Write(BatteryHistory.StoreName, "clasp-battery-history 1\n" + string.Concat(sections));
        var history = new BatteryHistory(store, options, new FakeTimeProvider(T0.AddHours(1)));
        history.Load();
        return (history, store);
    }

    private static IEnumerable<int?> Levels(BatteryHistory history, string id) => history.Samples(id).Select(s => s.Left);

    [Fact]
    public void A_new_id_sees_the_old_history_and_adds_to_it()
    {
        var (history, _) = Load(null, Section(OldId, (1, 90)));

        Assert.True(history.Record(NewId, new BatterySample(T0.AddSeconds(2), 80, 80, null, null, null, null, BatterySampleSource.Windows)));

        Assert.Equal([90, 80], Levels(history, NewId));
        Assert.Equal([90, 80], Levels(history, OldId));
        Assert.Equal(1, history.Serialize().Split('\n').Count(line => line.StartsWith('D')));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Two_stored_sections_of_one_device_are_merged_in_time_order(bool reversed)
    {
        var first = Section(OldId, (1, 91), (3, 93), (5, 95));
        var second = Section(NewId, (2, 92), (3, 93), (4, 94));

        var (history, store) = Load(null, reversed ? [second, first] : [first, second]);

        Assert.Equal([91, 92, 93, 94, 95], Levels(history, NewId));
        Assert.True(history.IsDirty);
        Assert.True(history.Flush());
        Assert.Equal(1, store.Read(BatteryHistory.StoreName)!.Split('\n').Count(line => line.StartsWith('D')));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void An_empty_second_section_does_not_drop_the_first(bool emptyFirst)
    {
        var full = Section(OldId, (1, 90));
        var empty = Section(NewId);

        var (history, _) = Load(null, emptyFirst ? [empty, full] : [full, empty]);

        Assert.Equal([90], Levels(history, NewId));
    }

    [Fact]
    public void The_caps_apply_to_the_merged_list_and_count_one_device()
    {
        var options = new BatteryHistoryOptions { MaxSamplesPerDevice = 3, MaxDevices = 2 };

        var (history, _) = Load(options, Section(Other, (1, 50)), Section(OldId, (2, 92), (4, 94)), Section(NewId, (3, 93), (5, 95)));

        Assert.Equal([93, 94, 95], Levels(history, NewId));
        Assert.Equal([50], Levels(history, Other));
    }

    [Fact]
    public void The_age_limit_applies_to_merged_samples()
    {
        var options = new BatteryHistoryOptions { MaxAge = TimeSpan.FromHours(1) };

        var (history, _) = Load(options, Section(OldId, (-60, 90)), Section(NewId, (10, 80)));

        Assert.Equal([80], Levels(history, OldId));
    }

    [Fact]
    public void Two_different_devices_are_never_merged()
    {
        var (history, _) = Load(null, Section(OldId, (1, 90)), Section(Other, (2, 80)));

        Assert.Equal([90], Levels(history, NewId));
        Assert.Equal([80], Levels(history, Other));
        Assert.False(history.IsDirty);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Last_seen_and_last_case_keep_the_newest_entry(bool newestFirst)
    {
        var at = T0.ToUnixTimeSeconds();
        string[] seen = [$"{Uri.EscapeDataString(OldId)},{at},1", $"{Uri.EscapeDataString(NewId)},{at + 60},3"];
        string[] cases = [$"{Uri.EscapeDataString(OldId)},{at},40", $"{Uri.EscapeDataString(NewId)},{at + 60},70"];
        if (newestFirst) { Array.Reverse(seen); Array.Reverse(cases); }
        var store = new InMemoryBatteryHistoryStore();
        store.Write(LastSeenTracker.StoreName, "clasp-last-seen 1\n" + string.Join('\n', seen) + "\n");
        store.Write(LastCaseMemory.StoreName, "clasp-last-case 1\n" + string.Join('\n', cases) + "\n");
        var tracker = new LastSeenTracker(store);
        var memory = new LastCaseMemory(store);

        tracker.Load();
        memory.Load();

        Assert.Equal(new LastSeen(T0.AddSeconds(60), SignalBucket.Near), tracker.Get(OldId));
        Assert.Equal(new RememberedCase(70, T0.AddSeconds(60)), memory.Get(OldId));
        Assert.Null(tracker.Get(Other));
        Assert.Null(memory.Get(Other));
    }

    [Fact]
    public void A_new_id_sees_and_replaces_the_old_sighting_and_case()
    {
        var store = new InMemoryBatteryHistoryStore();
        var tracker = new LastSeenTracker(store);
        var memory = new LastCaseMemory(store);
        tracker.Observe(OldId, IdentityConfidence.LikelyYours, -50, T0);
        memory.Observe(OldId, 40, T0);

        Assert.NotNull(tracker.Get(NewId));
        Assert.Equal(40, memory.Get(NewId)!.Percent);

        Assert.True(tracker.Observe(NewId, IdentityConfidence.LikelyYours, -50, T0.AddMinutes(5)));
        Assert.True(memory.Observe(NewId, 70, T0.AddMinutes(5)));
        Assert.Equal(T0.AddMinutes(5), tracker.Get(OldId)!.Time);
        Assert.Equal(70, memory.Get(OldId)!.Percent);
    }
}
