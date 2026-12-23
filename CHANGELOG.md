# What's new in Clasp 0.10.1

## Fixes for headphones that are already paired

- **Pair AirPods or Beats opens Bluetooth settings.** On current Windows 11, the button opened the Cast panel instead.
- **Clasp no longer asks you to pair before it has checked.** If Windows is slow or can't list your devices yet, the panel now says so. One sound device that Windows can't read no longer stops Clasp from finding your headphones.
- **Beats are recognized by name** when Windows doesn't share their model number.
- **Paired headphones with no sound output** now get a clear message and a button to open Bluetooth settings.
- **A new Bluetooth adapter no longer loses your headphones.** Clasp keeps your chosen device when Windows gives it a new ID.
- **You'll see a message** if the panel can't open Bluetooth settings.

[Download the installer](https://github.com/yirock7/Clasp-releases/releases/tag/clasp-v0.10.1) or [see how to update](docs/INSTALLING-AND-UPDATING.md#updating).
