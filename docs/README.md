# Clasp guides

Clasp runs in the Windows 11 system tray. The regular download uses Windows Bluetooth and audio services. You can skip everything in the driver and protocol folders.

## Using Clasp

| I want to… | Start here |
| --- | --- |
| Install Clasp or recover from a crash on 0.9.0 | [Download, verify and install](INSTALLING-AND-UPDATING.md) |
| Connect headphones for the first time | [Pair AirPods or Beats](PAIRING-MODES.md) |
| Find the tray icon or switch sound back to my speakers | [Everyday use](USING-CLASP.md) |
| Understand a missing or unexpected reading | [Battery readings](USING-CLASP.md#reading-the-battery-rings) |
| See what changed | [Changelog](../CHANGELOG.md) and [release notes](release-notes/) |
| Get help or share results | [Discussions](https://github.com/yirock7/Clasp-releases/discussions) and [issue forms](https://github.com/yirock7/Clasp-releases/issues/new/choose) |

## Working on Clasp

1. [Get the source and run the tests](BUILDING.md). The [toolchain guide](TOOLCHAIN.md) explains which tools each build needs.
2. [Explore the app](../windows/hub/README.md) or [follow a reading from Bluetooth to the screen](ARCHITECTURE.md).
3. [Contribute a fix, translation or hardware report](../CONTRIBUTING.md). Please follow the [code of conduct](../CODE_OF_CONDUCT.md) and [report security problems privately](../SECURITY.md).

Maintainers can find the [installer checks](../windows/hub/installer/README.md), [release process](RELEASING-UPDATES.md) and [third-party notices](../THIRD-PARTY-NOTICES.md) here.

## Research archive

The [Windows research notes](../windows/docs/README.md) cover experimental work outside the standard app. The following Apple control protocol references come from [LibrePods](https://github.com/kavishdevar/librepods).

[AAP definitions](AAP%20Definitions.md) · [Opcodes](opcodes.md) · [Control commands](control_commands.md) · [Device information](device-info.md)
