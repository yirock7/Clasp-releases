<p align="center"><img src="assets/clasp-icon.png" alt="" width="92"></p>
<h1 align="center">Clasp</h1>
<p align="center"><strong>AirPods and Beats in your Windows 11 tray</strong><br>
Check battery estimates, reconnect your headphones and see where sound is playing.</p>
<p align="center"><a href="https://github.com/yirock7/Clasp-releases/releases/latest"><strong>Download for Windows 11 x64</strong></a> · <a href="docs/INSTALLING-AND-UPDATING.md#check-the-download-first">Verify the installer</a> · <a href="docs/README.md">Guides</a> · <a href="windows/hub/src">Source code</a></p>

<p align="center">
  <img src="assets/screenshots/ready.png" width="315" alt="Light theme. Windows remembers the AirPods, but the battery rings are still waiting for a reading.">
  &nbsp;
  <img src="assets/screenshots/flyout.png" width="315" alt="Dark theme. Nearby battery estimates are visible while the Connect button is available and sound still goes to Speakers.">
</p>

<p align="center"><strong>Waiting for a reading</strong> &nbsp; · &nbsp; <strong>Case opened nearby</strong></p>

These examples show the previous panel styling, captured in [Demo mode](docs/BUILDING.md#demo-mode) with sample readings. The purple **Demo** badge doesn't appear with your own devices. The first shows a paired device before a battery signal arrives. The second shows a nearby estimate.

## What it does

Open your case next to your laptop. You can see a battery estimate even while sound is still playing through the speakers. Select **Connect** to ask Windows to reconnect, then check **Sound output** before moving the volume slider.

- **See what needs charging.** The panel shows separate earbud and case readings when available. Headphones with one battery get one ring.
- **Switch between headphones and speakers.** Click the name under **Sound output** in the tray panel to pick any Windows output. You can also choose whether Clasp should switch outputs when your headphones connect and restore the previous output when they disconnect.
- **Control playback.** Show media buttons in the panel, set up shortcuts or choose whether playback pauses when you remove either AirPod or take both out. Support depends on the media app.
- **Look back at a charge.** The clock opens battery history for the last 24 hours or seven days. Long gaps are compressed.
- **Make it yours.** Choose a device finish, switch themes and adjust the panel tint. Use wallpaper colours or blur the windows behind Clasp. You can also reduce motion and transparency.

[Everyday controls and troubleshooting](docs/USING-CLASP.md) · [What's new](CHANGELOG.md)

### How accurate is the battery?

Nearby Bluetooth estimates come in **10 percentage point steps**. A dash means Clasp is waiting for data. The case can stop reporting when the lid closes. If several pairs are nearby, check the source before relying on a reading. Windows may also provide a single battery level.

### What it can't do yet

The regular installer needs **no extra driver**. Use your headphones to change noise cancellation, transparency or adaptive listening. Clasp can estimate ear removal from broadcasts if you opt in, but it cannot read the ear sensors directly or toggle Conversation Awareness. The [experimental driver source](windows/drivers/aap/) is unsigned and outside the release. Leave Windows security settings as they are.

## Download and install

1. On **Windows 11 x64** with Bluetooth, download the [latest installer](https://github.com/yirock7/Clasp-releases/releases/latest) and its matching `.exe.sig` file. Keep both in the same folder.
2. [Verify the download](docs/INSTALLING-AND-UPDATING.md#check-the-download-first) before opening Setup. Clasp signs updates with its own key. Windows may still show an unknown publisher.
3. Run Setup for your Windows account. You won’t need administrator rights. [Pair your headphones](docs/PAIRING-MODES.md) or select a pair Windows already knows.

**Already installed?** Choose **Settings > About > Check now**. Run a verified newer installer over your existing copy and you keep your settings and battery history. [Update and recovery guide](docs/INSTALLING-AND-UPDATING.md#updating)

## Supported devices

I’ve tested **AirPods Pro 3** on physical hardware. A [community report](https://github.com/yirock7/Clasp-releases/issues/27) found working battery estimates on AirPods 5 with a wireless charging case. Automatic pause on that pair still needs confirmation. The other entries describe what Clasp recognises in software. A recognised model can still have missing or incorrect readings.

| Coverage | Models |
| --- | --- |
| Tested on hardware | AirPods Pro 3 |
| Recognised AirPods | AirPods 1–3, AirPods 4 with or without ANC, AirPods 5, AirPods Pro, AirPods Pro 2 (Lightning and USB-C), AirPods Max (Lightning and USB-C), AirPods Max 2 |
| Recognised Beats | Powerbeats Pro, Powerbeats Pro 2, Beats Fit Pro, Studio Buds+, Solo Buds, Solo 4, Studio Pro, Flex, Beats 360 and BeatsX |
| Battery layout needs confirmation | Powerbeats 3, Powerbeats 4, Powerbeats Fit, Beats Solo 3, Solo Pro, Studio 3 and original Studio Buds |

[Share a hardware report](https://github.com/yirock7/Clasp-releases/issues/new?template=hardware-report.yml) even if everything worked. The most helpful detail is which readings matched your device.

## Privacy

Clasp has no accounts or telemetry. Settings, battery history and a small diagnostic log stay under `%LOCALAPPDATA%\Clasp`. The local log can explain why Clasp skipped an automatic pause. The app can listen for nearby Bluetooth broadcasts. You can turn this off in Settings. Pairing starts when you choose a device and press **Pair**.

Update checks contact GitHub, which can see your IP address. You choose how often to check and when to install. Clasp verifies each update against its built-in public key. [Storage, verification and uninstall details](docs/INSTALLING-AND-UPDATING.md) · [Report a vulnerability privately](SECURITY.md)

## Building from source

This repository contains the Windows app, its tests and the installer. Despite the repository name, you can work directly from this checkout. [Download the current source ZIP](https://github.com/yirock7/Clasp-releases/archive/refs/heads/main.zip) or [browse the exact 0.11.0 source](https://github.com/yirock7/Clasp-releases/tree/clasp-v0.11.0).

With Git and the .NET 10 SDK on Windows 11, open PowerShell and run

```powershell
git clone https://github.com/yirock7/Clasp-releases.git Clasp
cd Clasp
dotnet test windows/hub/tests/AppleDeviceHub.Core.Tests -c Release
dotnet build windows/hub/src/AppleDeviceHub.App/AppleDeviceHub.App.csproj -c Release -p:Platform=x64
.\Start-Clasp.ps1
```

| Explore | Where to start |
| --- | --- |
| Tray panel, Settings and Windows integration | [C# and WinUI 3 app](windows/hub/src/AppleDeviceHub.App/) |
| Battery interpretation, device models and update checks | [.NET Core library](windows/hub/src/AppleDeviceHub.Core/) |
| Hardware-free tests and sample data | [Test projects](windows/hub/tests/) |
| Packaging and release checks | [Installer](windows/hub/installer/) |

[Build and preview without headphones](docs/BUILDING.md) · [Architecture](docs/ARCHITECTURE.md) · [Contribute](CONTRIBUTING.md)

## Who makes this

I’m [yirock7](https://github.com/yirock7). I built Clasp because I wanted to check the case battery and reconnect my AirPods without digging through Windows Settings. It’s a free, independent preview project I maintain in my spare time with help from AI coding tools.

[Ask a question](https://github.com/yirock7/Clasp-releases/discussions) · [Report a bug](https://github.com/yirock7/Clasp-releases/issues/new?template=bug_report.yml) · [Suggest a feature](https://github.com/yirock7/Clasp-releases/issues/new?template=feature_request.yml)

## Credits and licence

Clasp is available under the [GNU GPL v3](LICENSE), without warranty. The artwork is original. [Third-party credits and licences](THIRD-PARTY-NOTICES.md)

Clasp is independent of Apple and Beats. Product names and trademarks belong to their respective owners.
