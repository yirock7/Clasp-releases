# Installing and updating Clasp

You’ll need Windows 11 on an x64 PC with Bluetooth. Setup works for your account without administrator rights and includes the runtime. Leave your Bluetooth driver, Secure Boot and other Windows security settings alone.

[Latest release](https://github.com/yirock7/Clasp-releases/releases/latest) · [Recover from a crash](#updating) · [Build from source](BUILDING.md)

## Check the download first

Under **Assets**, download the installer and its matching signature to the same folder. For 0.9.2, the two files are

- `Clasp-0.9.2-win-x64-setup.exe`
- `Clasp-0.9.2-win-x64-setup.exe.sig`

Open PowerShell **in that folder**. If you downloaded a newer version, change the first line. These commands fetch the checker from a fixed source revision and verify the files without starting Setup.

```powershell
$version = '0.9.2'
$installer = ".\Clasp-$version-win-x64-setup.exe"
Invoke-WebRequest https://raw.githubusercontent.com/yirock7/Clasp-releases/clasp-v0.9.2/windows/hub/tools/Verify-ClaspInstaller.ps1 -OutFile Verify-ClaspInstaller.ps1 -ErrorAction Stop
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Verify-ClaspInstaller.ps1 -Installer $installer
```

Look for **`Signature OK: Clasp 0.9.2`** with your version number. **Stop if verification fails.** Check that the filenames match, including `.exe.sig`, and download both again if needed.

Windows may still show **Unknown publisher** because the installer lacks a Windows Authenticode signature. Only proceed if you trust the source and the Clasp signature check passed.

<details>
<summary>What does the checker verify?</summary>

The [checker](../windows/hub/tools/Verify-ClaspInstaller.ps1) verifies the version, filename and installer hash against [Clasp’s public key](../windows/hub/src/AppleDeviceHub.Core/Updates/UpdateSignature.cs). The checker and installer share a GitHub account, so this cannot rule out compromise of that account.

The SHA-256 fingerprint of the public key’s DER bytes is

`1e656518818d696089c7d3e1688bdc34306926a8c23b87fc21b35fac53536176`

The optional `.sha256` file helps identify damaged downloads. A matching checksum alone cannot establish who published the file.

```powershell
$expected = (Get-Content -LiteralPath ($installer + '.sha256') -Raw).Trim().Split(' ')[0]
if ((Get-FileHash -LiteralPath $installer -Algorithm SHA256).Hash -ine $expected) { throw 'Checksum mismatch' }
```

</details>

## Installing

Run the verified installer. Choose whether to add a desktop shortcut and start Clasp when you sign in. [Pair your headphones](PAIRING-MODES.md) or select a device you’ve already paired under **Settings > Devices**. Look for Clasp beside the Windows clock.

## Updating

**If 0.9.0 closes on startup**, download the latest installer and signature, [check the download](#check-the-download-first) and run Setup over your existing copy. Skip uninstalling to keep your settings and history.

For normal updates open **Settings > About > Check now**. Choose **Update** when you’re ready. Clasp checks the signature with its built-in key, installs the update and reopens in the tray. A failed signature check stops the update.

You can check manually or choose daily, weekly or monthly checks. A check alone never installs an update.

## Where things live

| Location | Contents |
| --- | --- |
| `%LOCALAPPDATA%\Programs\Clasp` | App and uninstaller |
| `%LOCALAPPDATA%\Clasp` | Settings, history and diagnostic files including `hub.log` |
| `%LOCALAPPDATA%\Clasp\updates` | Downloaded updates and setup logs |
| `%TEMP%\Clasp-hub-fallback.log` | Backup log if Clasp cannot write its normal log |

Older builds used `%LOCALAPPDATA%\AppleDeviceHub`. Clasp moves those files on startup. If a pinned shortcut points to the old executable, pin Clasp again from Start.

## Uninstalling

Open **Windows Settings > Apps > Installed apps > Clasp > Uninstall**. Choose **No** when asked about deleting data to keep settings and history for a reinstall. Choose **Yes** to remove them. Silent uninstall keeps your data.

[Everyday controls and troubleshooting](USING-CLASP.md) · [All guides](README.md)
