# Building Clasp from source

## Get the code

[Download the current source](https://github.com/yirock7/Clasp-releases/archive/refs/heads/main.zip) and extract it, or use Git.

```powershell
git clone https://github.com/yirock7/Clasp-releases.git Clasp
cd Clasp
```

Work from the folder containing `Start-Clasp.ps1`. If you’re investigating a bug in the published installer, use the [0.10.1 source archive](https://github.com/yirock7/Clasp-releases/archive/refs/tags/clasp-v0.10.1.zip) to match that release.

## Set up Windows

Use Windows 11 x64 and install the .NET 10 SDK. You can leave the experimental driver and Rust engine alone.

```powershell
winget install --id Microsoft.DotNet.SDK.10 --exact
```

Open a new terminal afterwards so `dotnet` is on your PATH. The exact SDK version Clasp expects is pinned in `windows/hub/global.json`.

The tests and the normal `dotnet build` below need only the SDK. Building the installer is different: it compiles the app to native code (Native AOT), which needs the Visual Studio C++ build tools. [TOOLCHAIN.md](TOOLCHAIN.md) lists everything, including Inno Setup and Python.

## Run the tests

From the repository root:

```powershell
dotnet test windows/hub/tests/AppleDeviceHub.Core.Tests -c Release
```

These cover the logic in `AppleDeviceHub.Core`: battery parsing, model data, settings, update checking and signature verification, and so on. They need no Bluetooth and no hardware.

## Build and run the app

```powershell
dotnet build windows/hub/src/AppleDeviceHub.App/AppleDeviceHub.App.csproj -c Release -p:Platform=x64
.\Start-Clasp.ps1
```

`Start-Clasp.ps1` starts the Release build in the tray. If Clasp is already running it leaves that copy alone. Add `-Settings` to open the Settings window.

## Demo mode

The current source previews the regular tray panel with sample readings. Try disconnecting, reconnecting and adjusting the volume. These actions only affect the preview. The purple **Demo** badge distinguishes it from your own devices.

<img src="../assets/screenshots/demo.png" width="300" alt="Demo panel with sample battery rings, Disconnect button and simulated volume slider">

To try Demo with Clasp already installed, run this in PowerShell. Close any other isolated preview first.

```powershell
& "$env:LOCALAPPDATA\Programs\Clasp\Clasp.exe" --transport=demo --isolated-demo --show=flyout
```

For a local build, run the executable from the repository instead.

```powershell
$exe = 'windows\hub\src\AppleDeviceHub.App\bin\x64\Release\net10.0-windows10.0.19041.0\win-x64\Clasp.exe'
& $exe --transport=demo --isolated-demo --show=flyout
```

Some useful arguments (the `--demo-...` ones only apply together with `--transport=demo`):

| Argument | Effect |
| --- | --- |
| `--show=flyout`, `--show=card`, `--show=settings`, `--show=welcome` | Open that window straight away |
| `--welcome-page=1..4` | With `--show=welcome`, jump to a page |
| `--settings-section=general`, `airpods`, `history`, `sound`, `shortcuts`, `advanced`, `about` | With `--show=settings`, jump to a section |
| `--demo=nearby`, `--demo=connecting` | Preview a device before the audio connection completes |
| `--demo-controls` | Developer preview of experimental listening controls with simulated data |
| `--demo-history` | Fill the battery history chart with made-up data (never saved) |
| `--demo-history=sparse` | Made-up history with long gaps, as when AirPods are only used with this PC now and then |
| `--demo-battery=low`, `unknown`, `stale` | Start with that battery situation |
| `--demo-model=0x1720` | Show a different model's artwork and battery layout, by its model id |
| `--demo-ears=in`, `out`, `left`, `case` | Report where the earbuds are (in ears, out of the case, only the left out, both in the case), so you can see the buds pull out over their rings |

To preview a build alongside your installed copy, add `--isolated-demo` to `--transport=demo`. The preview starts with fresh, in-memory settings, writes its log in `%TEMP%\Clasp-Preview` and skips profile migration, global shortcuts and link registration. Try `--demo-theme=light`, `--demo-theme=dark` or `--demo-reduced-motion` with this option. One preview and one regular copy can run at a time. The installer build uses this isolated preview for its startup check.

## Build the installer

You need Inno Setup 6.7.3 (its `ISCC.exe` is the compiler) and the Visual Studio C++ build tools, as described in [TOOLCHAIN.md](TOOLCHAIN.md). From the repository root:

```powershell
.\windows\hub\installer\Build-Installer.ps1 -Version 0.0.1 -OutputDirectory .\artifacts\installer -CompilerPath '<path to ISCC.exe>'
```

This publishes a self-contained x64 build, checks the payload, starts it once in Demo mode as a smoke test, and writes `Clasp-<version>-win-x64-setup.exe` plus a `.sha256` file. It does not run the installer. See `windows/hub/installer/README.md` for what the installer does. Release signing is covered in [RELEASING-UPDATES.md](RELEASING-UPDATES.md) and only matters to the maintainer.

For local UI testing, use a fresh output directory and add `-KeepPublishedApp`. The build keeps a copy of the tested native app in `Preview` next to the installer. Run `Preview\Clasp.exe --transport=demo --isolated-demo --show=welcome --demo-history` from the output directory to try it without installing. Only the installer and its verification files belong on the release page.

## The optional Rust engine

`windows/daemon` holds `clasp-engine`, a small Rust program the app can talk to for hardware control. The shipped app does not start it. To build it, run `cargo build --release --bin clasp-engine` and `cargo test` inside `windows/daemon`.
