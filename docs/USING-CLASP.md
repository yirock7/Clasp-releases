# Using Clasp day to day

After [installing Clasp](INSTALLING-AND-UPDATING.md), look for the headphones or case icon near the Windows clock. If it’s hidden, open the **^** menu and drag the icon beside the clock. Click it to open the panel.

## Connect a pair you already own

If Windows already knows your headphones, open **Settings > Devices**, choose your pair and click **Connect** in the tray panel. If they’re missing, [put them in pairing mode](PAIRING-MODES.md). You can reopen the guide under **Settings > About > Show welcome guide**.

Windows can remember your headphones even when they’re in the case. **Ready to connect** means you can ask Windows to reconnect. Check **Sound output** before changing the volume. If it says **Speakers**, the slider adjusts your speakers.

### Clasp doesn’t recognize your headphones

| What the panel says | What to try |
| --- | --- |
| **Checking your devices** or **Can’t check your devices right now** | Wait a few seconds. Clasp keeps trying. If the message stays, check that Bluetooth is on. Then remove the headphones in Windows and pair them again. |
| **Already paired? Choose your headphones in Clasp’s Settings.** | Open **Settings > Devices** and choose your pair. This can happen after you rename them. |
| **Paired, but not ready for audio yet** | Click **Open Bluetooth settings**, remove the headphones and pair them again. |

## Choose where sound plays

Click the name under **Sound output** in the tray panel to see your available Windows outputs. A check mark shows the one in use. Pick another to make it the Windows default for all sound, including calls. The volume slider then follows that output.

From the keyboard, press **Tab** to reach the name and **Enter** to open the list. Move with **Tab** or the arrow keys, then press **Enter** to choose. If Windows can’t switch, the list stays open and tells you why.

## Reading the battery rings

| What you see | What it means | What to try |
| --- | --- | --- |
| **Unknown** or a dash | Clasp hasn’t received a usable reading for that part. | Open the case near your PC with the earbuds inside. Check that nearby detection is on. |
| **Nearby estimate** | A nearby Bluetooth signal supplied the reading. The levels move in 10 percentage point steps. | Check the model if another pair is nearby. A reading can appear before you connect. |
| One Windows reading | Windows supplied a battery level for the device. | Check again with the case open for separate readings on supported earbuds. |
| An old case level | The case went quiet after the lid closed. | Reopen the case for a chance to refresh it. |

**L** and **R** refer to your left and right earbuds. Headphones with a single battery have one ring. A nearby signal alone can’t confirm which pair belongs to you. Clasp uses your Windows selection for connection requests.

Open **Battery history** from the clock button or Settings. Choose **24 hours** or **7 days**. Long gaps are compressed, so check the time labels before comparing how fast the battery drained.

<img src="../assets/screenshots/battery-history.png" alt="Battery history with separate lines for each earbud and the charging case" width="640">

*This chart uses sample readings in Demo. In everyday use, the Sound section below the chart shows your Windows audio options.*

## Pause playback when you remove an AirPod

In **Settings > Sound**, turn on **Pause media when AirPods are removed**. For nearby Bluetooth estimates, also turn on **Ear detection (nearby estimate)** in **Devices**. Allow a few seconds for each change.

- **Either AirPod is removed** pauses when you take one out. To resume, put back as many as you were wearing before the pause.
- **Both AirPods are out** waits until the last AirPod comes out. Put at least one back to resume.

Automatic pause starts off. New profiles select the first option. Upgrading keeps your previous on/off setting and the second option until you change it. Clasp resumes only playback it paused. Using playback controls, switching players or changing the pause rule cancels the pending resume.

## Sound is coming from the wrong place

1. Check that Clasp shows the headphones as connected.
2. Click the name under **Sound output** in the tray panel and choose the headphones. If just one app still plays through the speakers, check that app in the Windows volume mixer.
3. In Clasp’s sound settings, choose whether to switch outputs on connection and restore the previous output on disconnect.

Playback buttons depend on the active media app. If they’re unavailable, start a track in your player first. To change noise cancellation or transparency, use the controls on your headphones.

## Adjust the panel background

Open **Settings > General > Appearance**. Clasp starts with **Wallpaper** at **46%** tint, which draws colours from your desktop wallpaper. Choose **Live** to blur the windows behind Clasp. Move **Tint strength** to the right for a more solid background. **Live** at **50%** restores the original background. The slider leaves the text, battery rings and controls at full strength.

**Reduce transparency** makes the panel solid and remembers your background choice. Windows contrast themes and turning off Windows transparency also override the glass. Turn on **Window edge glow** for a thin coloured outline. It starts off, including when you upgrade from an earlier version. Clasp remembers your choice after that.

[Back to the guides](README.md) · [Report a problem](https://github.com/yirock7/Clasp-releases/issues/new/choose)
