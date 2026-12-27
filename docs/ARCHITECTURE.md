# Architecture

Start with the [build guide](BUILDING.md) to run Clasp locally. The regular app reads nearby Bluetooth broadcasts and asks Windows about connected devices and audio outputs. A battery estimate and an audio connection can arrive independently. The tray panel keeps those states separate.

For UI work, [Demo mode](BUILDING.md#demo-mode) uses `DemoAirPodsTransport` and a simulated volume controller. The default preview leaves experimental listening controls hidden. Developers can opt into those simulations with `--demo-controls`.

## The idea

Three things are kept separate on purpose, because mixing them is how apps end up lying to you:

1. **Nearby observation.** Bluetooth broadcasts from Apple devices, read passively. This gives battery estimates in 10% steps and "a case was opened nearby" prompts. Broadcasts can be heard from anyone's AirPods and can be faked, so they never decide which device is *yours*.
2. **Your paired device.** The device you picked from the ones paired in Windows, or the one you just paired from the welcome guide. Its identity comes from Windows Bluetooth metadata, never from a broadcast. Clasp calls it connected only once Windows shows an active audio endpoint for it.
3. **Audio routing.** Which output Windows is currently using. Tracked separately, so choosing a device never silently changes your sound output.

```mermaid
flowchart LR
    UI[WinUI app and tray] --> Core[AppleDeviceHub.Core]
    Core --> Demo[Demo transport<br/>made-up data]
    Core --> BLE[Nearby observation<br/>Bluetooth broadcasts]
    UI --> Pair[Connection view model]
    Pair --> WinAudio[Windows paired-device controller<br/>explicit reconnect request]
    WinAudio --> Endpoint[Device audio endpoint]
    UI --> Pairing[Welcome guide pairing<br/>Windows device search, pair on click]
    Pairing --> WinAudio
    BLE -. "unmatched nearby source" .-> Estimate[Approximate battery estimate]
    UI --> Output[Windows audio output state]
```

Nearby detection and automatic reconnect are off by default. The app does not offer the advanced control-channel features (listening modes, true ear detection); see the README.

## Where things are

| Path | What it is |
|---|---|
| `windows/hub/src/AppleDeviceHub.Core` | Plain .NET, no UI. Rules and decisions: battery parsing, the model catalog, identity matching, settings, update checks and signature verification, view models. Testable without a device. |
| `windows/hub/src/AppleDeviceHub.App` | The WinUI 3 app: tray icon, flyout, case card, Settings, welcome guide, and the Windows audio and Bluetooth glue. |
| `windows/hub/src/AppleDeviceHub.Core/Storage/AppDataFolder.cs` | Where Clasp keeps its data (`%LOCALAPPDATA%\Clasp`) and the one-time move of any data found in `%LOCALAPPDATA%\AppleDeviceHub`. It tries a rename first, then copies; the old folder stays authoritative until every file is copied and is removed only afterwards. |
| `windows/hub/src/AppleDeviceHub.Core/Storage/CrashMarker.cs` | A tiny `crash.marker` file written when Clasp dies from an unhandled exception (time and exception type only, no message). The next start shows a notification and clears it. |
| `windows/hub/src/AppleDeviceHub.Core/Startup/LegacyExecutable.cs` | Rewrites a sign-in or `clasp:` link command that names `AppleDeviceHub.exe` in the running program's folder so it names `Clasp.exe`. |
| `windows/hub/tests` | Core tests. |
| `windows/hub/installer` | The per-user Inno Setup installer. |
| `windows/hub/tools` | Developer tools: logo and icon generators, the update signer, the signature-check script, and a few Bluetooth probes. |
| `windows/daemon` | `clasp-engine`, an optional Rust program for hardware control. The app does not ship or start it. |
| `windows/drivers/aap` | Source of the optional Bluetooth driver. Not part of the app. |
| `windows/protocol/clasp-engine-v1` | The wire protocol between the app and the optional engine. |

## Core rules worth knowing

- **Unknown is not zero.** A value that was not reported is `null` and shows as unknown. Old values show as stale with their age.
- **Battery is per part.** Left, right and case are separate readings; out-of-range values become unknown, and a charging flag without a level is dropped.
- **Data origin is labelled.** Every state says whether it is demo, nearby or hardware data. Demo data is labelled "Demo" on screen.
- **One selected device.** The view model follows one device id. States for any other id are ignored, and out-of-order or duplicate states are dropped.
- **Hostile input is expected.** Anyone can broadcast Apple-looking Bluetooth packets. Incoming sightings are rate-limited, grouped once per observation, and a forged battery reading cannot trigger low-battery alerts.
- **The UI is not flooded.** Bursts of state changes are coalesced so the UI thread sees only the latest state.

## The tray, flyout and rendering

- **Tray icon.** A small wrapper over the Win32 notification area, so the flyout can be positioned next to the icon. It draws the silhouette of your selected device, tinted by battery level (no digits), dimmed when disconnected, and picks a light or dark version from the taskbar theme. It re-adds itself after Explorer restarts.
- **Flyout.** One reusable borderless window with a selectable backdrop and rounded corners, placed from the icon's rectangle onto the right monitor at that monitor's DPI. Clicking away or pressing Escape dismisses it.
- **Case card.** A small window that does not steal focus, shown near the bottom of the screen when a case is opened nearby. It stays quiet during full-screen apps and presentations.
- **Settings.** The sidebar follows the current section as you scroll. Direct links to battery history wait for the first layout so the chart opens in view.
- **Motion.** Composition animates the battery rings and pauses the window outline when its host is hidden. The pairing illustration runs only while its instructions are expanded and in view in Settings.
- **Background.** Wallpaper uses Windows Mica by default with 46% tint. Live uses desktop acrylic. The controller stays active during a passive case preview. Tint changes update the current controller and save after a 250 ms pause.
- **Effects.** Windows' "Animation effects", "Transparency effects" and High contrast settings are respected, with overrides in Settings. Reduced transparency gives opaque surfaces; reduced motion removes movement and keeps short fades.
- **Window edge.** The flyout, Settings and Welcome windows carry a thin outline in the app icon's colours (`Design/AuroraEdge.cs`), last in each window's root layout. It is one composition visual: the `AuroraEdgeBrush` gradient drawn through a nine-grid alpha mask, rendered once in code at 8 pixels per DIP from `AuroraEdgePolicy.EdgeAlpha` (about 3 DIP deep, soft on both sides, following the rounded corners), so there are no bands. The gradient turns once every 16 s so the colours drift around the window, and it glows a little brighter for under a second each time a window opens. Users can enable **Window edge glow** (`HubSettings.ColoredWindowEdge`) in General. It starts off because older versions saved the previous default on every write. High contrast and reduced transparency suppress it. Reduced motion keeps the outline still. Colours and opacities are the `AuroraEdge*` tokens in `GlassTokens.xaml`.

## Data and logs

The installed app stores settings, battery history, `hub.log`, `crash.marker` and downloaded updates under `%LOCALAPPDATA%\Clasp`, resolved by `AppDataFolder`. The optional isolated demo uses a separate instance lock, in-memory settings and a log under `%TEMP%\Clasp-Preview`. It skips data migration and startup registration. `hub.log` records errors by type and code and omits device names and Bluetooth addresses. User-visible text comes from `Strings` in Core and `Resources.resw` in the App.

## Updates

With your permission, Clasp checks the public GitHub release list for the newest eligible stable version. It looks for both the installer and its signature. When you click **Update**, Clasp downloads the files, checks the size and verifies the signature against the built-in key before starting Setup. See [INSTALLING-AND-UPDATING.md](INSTALLING-AND-UPDATING.md) and [RELEASING-UPDATES.md](RELEASING-UPDATES.md).

## The optional engine and driver

`windows/daemon` and `windows/drivers/aap` exist so that listening modes and true ear detection can come back one day. They need a Bluetooth driver that Microsoft has signed, which does not exist yet, so the shipped app neither starts the engine nor installs a driver. The app has a hardware transport that talks to the engine over a private, identity-checked pipe, but it is only used for development and cannot run on an ordinary PC.
