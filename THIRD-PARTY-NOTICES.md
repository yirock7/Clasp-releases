# Third-party notices

Clasp is distributed under the [GNU General Public License v3.0](LICENSE). This page separates research references and source credits from the libraries included in the Windows installer.

If I have got something wrong here, please [open an issue](https://github.com/yirock7/Clasp-releases/issues/new/choose) and I will fix it.

## Research and reference material

- [LibrePods](https://github.com/kavishdevar/librepods), Kavish Devar and contributors. Clasp’s Bluetooth decoder and model catalogue use the frame layout and model identifiers documented in `linux/ble/blemanager.cpp` at revision `4589176f7b7943a6091d5c6907c74f441bcf7780` (GPL-3.0). Other references include issue #617, PRs #655 and #702, and a heart-rate frame shared by the maintainer on 2026-08-13.
- The [archived protocol notes](docs/README.md#research-archive) include four reference documents from that project. Copyright (C) 2025 LibrePods contributors. The original licence notices remain in the documents.
- [CAPod](https://github.com/d4rken-org/capod) and [MagicPodsCore](https://github.com/steam3d/MagicPodsCore), both GPL-3.0. These projects informed the model identifiers, wear rules and battery layouts. The model layout and display tests use reference bytes from their test suites alongside synthetic frames.
- The [EarTrumpet](https://github.com/File-New-Project/EarTrumpet) project documented the Windows audio routing interface. The experimental driver also references Microsoft’s `bthecho` sample and [BthPS3](https://github.com/nefarius/BthPS3) for architecture. The heart-rate experiments compared Android’s Fluoride stack and Bumble.

## Source credits

[NTPods](https://github.com/arctumn/ntpods) · Copyright arctumn and NTPods contributors · GPL-3.0

The following files retain material from that project. Clasp uses its own names for the transport and driver.

- [Legacy message definitions](windows/hub/src/AppleDeviceHub.Core/Interop/Legacy/LegacyMessages.cs) from `windows/winui/NTPods.WinUI/Ipc/Messages.cs`, adapted for snapshot compatibility tests.
- [Reference packets and parsers](windows/daemon/src/aap.rs) used only by Rust tests.
- [Experimental Windows driver](windows/drivers/aap/), modified for Clasp. The standard installer excludes the driver and the Rust engine.

## Tools used to build Clasp

### Inno Setup

The installer is built with [Inno Setup](https://jrsoftware.org/isinfo.php) by Jordan Russell and Martijn Laan, and the setup program contains parts of its runtime. Inno Setup is free to use and distribute under its own permissive licence ([Inno Setup License](https://jrsoftware.org/files/is/license.txt)), which asks that the copyright notice is kept.

### Python (icon generator)

`windows/hub/tools/make-logo.py` draws the app icon and logo, and `windows/hub/tools/make-icons.py` draws the tray glyph shapes. It is a developer tool and is not shipped.

## Libraries and runtimes inside the app

| Component | Used for | Licence |
|---|---|---|
| .NET runtime (Microsoft) | Compiled into the self-contained app | MIT |
| [Microsoft.WindowsAppSDK.WinUI](https://www.nuget.org/packages/Microsoft.WindowsAppSDK.WinUI) 2.3.9 | The user interface (WinUI 3), shipped beside the app | Microsoft Software License Terms for the package; see the package. Its dependencies (other `Microsoft.WindowsAppSDK.*` packages) are listed with their own terms on NuGet |
| [Microsoft.Windows.SDK.BuildTools](https://www.nuget.org/packages/Microsoft.Windows.SDK.BuildTools) 10.0.26100.9169 | Build time only | Microsoft Software License Terms; see the package |
| Microsoft WebView2 loader | Comes with the Windows App SDK runtime | BSD-style licence from Microsoft; see the package |

The in-app page **Settings > About > Open-source licenses** shows a short version of this list.

## Libraries used only for testing and development

These are not part of the installer.

| Package | Licence |
|---|---|
| [xunit](https://www.nuget.org/packages/xunit) 2.9.2 | Apache-2.0 |
| [xunit.runner.visualstudio](https://www.nuget.org/packages/xunit.runner.visualstudio) 2.8.2 | Apache-2.0 |
| [Microsoft.NET.Test.Sdk](https://www.nuget.org/packages/Microsoft.NET.Test.Sdk) 17.12.0 | MIT |
| [Microsoft.Extensions.TimeProvider.Testing](https://www.nuget.org/packages/Microsoft.Extensions.TimeProvider.Testing) 9.0.0 | MIT |

## The optional Rust engine (not shipped)

`windows/daemon` uses the Rust crates `serde`, `serde_json` and `windows-sys`, each under MIT OR Apache-2.0, plus their own dependencies (see `windows/daemon/Cargo.lock`). The app does not include or start the engine.

## Trademarks and artwork

AirPods, Beats, Apple and related names are trademarks of Apple Inc. Clasp is not affiliated with or endorsed by Apple or Beats; the names are used only to say which devices Clasp works with. Clasp's artwork, including the device pictures, is original and does not use Apple's product images.
