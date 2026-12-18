using AppleDeviceHub.Core.Presentation;

namespace AppleDeviceHub.Core.Tests.Media;

public class EarMediaSettingTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void New_profiles_default_to_either_and_save_the_selected_rule(int index)
    {
        var path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        try
        {
            var settings = HubSettingsStore.Load(path);
            Assert.False(settings.PauseMediaOnEarRemoval);
            Assert.True(settings.PauseOnEitherAirPod);
            Assert.Equal(0, settings.EarPauseTriggerIndex);
            settings.EarPauseTriggerIndex = index;
            settings.EarPauseTriggerIndex = -1; // transient deselection during binding
            Assert.True(HubSettingsStore.Save(settings, path));
            var saved = HubSettingsStore.Load(path);
            Assert.Equal(index, saved.EarPauseTriggerIndex);
            Assert.Equal(index == 0, saved.PauseOnEitherAirPod);
        }
        finally { File.Delete(path); }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Legacy_profiles_keep_both_and_their_pause_preference(bool enabled)
    {
        var path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        try
        {
            File.WriteAllText(path, enabled ? "{\"PauseMediaOnEarRemoval\":true}" : "{\"PauseMediaOnEarRemoval\":false}");
            var settings = HubSettingsStore.Load(path);
            Assert.Equal(enabled, settings.PauseMediaOnEarRemoval);
            Assert.False(settings.PauseOnEitherAirPod);
            Assert.Equal(1, settings.EarPauseTriggerIndex);
            Assert.True(HubSettingsStore.Save(settings, path));
            Assert.False(HubSettingsStore.Load(path).PauseOnEitherAirPod);
        }
        finally
        {
            File.Delete(path);
            File.Delete(path + ".bak");
        }
    }

    [Fact]
    public void Pause_on_removal_is_off_by_default_and_round_trips()
    {
        var path = Path.Combine(Path.GetTempPath(), "clasp-settings-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            Assert.False(new HubSettings().PauseMediaOnEarRemoval);
            Assert.True(HubSettingsStore.Save(new HubSettings { PauseMediaOnEarRemoval = true }, path));
            Assert.True(HubSettingsStore.Load(path).PauseMediaOnEarRemoval);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void A_settings_file_from_before_the_option_loads_it_as_off()
    {
        var path = Path.Combine(Path.GetTempPath(), "clasp-settings-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            File.WriteAllText(path, """{"Theme":0,"ReduceMotion":true,"ReduceTransparency":false,"AutoShowCaseCard":true,"CaseCardSeconds":6}""");
            var loaded = HubSettingsStore.Load(path);
            Assert.True(loaded.ReduceMotion); // the file was really read
            Assert.False(loaded.PauseMediaOnEarRemoval);
        }
        finally { File.Delete(path); }
    }
}
