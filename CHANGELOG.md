# What's new in Clasp 0.10.2

## More fixes for headphones Windows struggles with

- **Renamed headphones are recognized more often.** If Windows doesn't link a pair to its sound device, Clasp now looks up the missing details. You can connect it as usual instead of being told to pair again.
- **Better handling of sound devices Windows can't read.** Clasp now tries a second way to read them. If your headphones still show no sound output, the panel says it can't check. Until it can, Clasp won't treat them as disconnected or pick another pair for you.
- **Battery history survives a new Bluetooth adapter.** History, last seen and the last case level now stay with your headphones when Windows gives them a new ID. If an earlier change already split your history, Clasp joins it back together.

[Download the installer](https://github.com/yirock7/Clasp-releases/releases/tag/clasp-v0.10.2) or [see how to update](docs/INSTALLING-AND-UPDATING.md#updating).
