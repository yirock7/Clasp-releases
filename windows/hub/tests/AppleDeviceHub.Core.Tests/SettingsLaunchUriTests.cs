namespace AppleDeviceHub.Core.Tests;

/// <summary>
/// "ms-settings-connectabledevices:" opens the Cast panel on current Windows 11, not Bluetooth
/// pairing, so no hub source may use it.
/// </summary>
public class SettingsLaunchUriTests
{
    [Fact]
    public void Hub_sources_never_open_the_Cast_panel()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "AppleDeviceHub.sln"))) root = root.Parent;
        Assert.NotNull(root);

        var sep = Path.DirectorySeparatorChar;
        var offenders = Directory.EnumerateFiles(Path.Combine(root.FullName, "src"), "*.*", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{sep}obj{sep}") && !file.Contains($"{sep}bin{sep}"))
            .Where(file => file.EndsWith(".cs", StringComparison.Ordinal) || file.EndsWith(".xaml", StringComparison.Ordinal))
            .Where(file => File.ReadAllText(file).Contains("ms-settings-connectabledevices", StringComparison.OrdinalIgnoreCase))
            .Select(file => Path.GetRelativePath(root.FullName, file));

        Assert.Empty(offenders);
    }
}
