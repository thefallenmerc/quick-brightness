<div align="center">

<img src="site/icon.svg" alt="" width="76">

# Quick Brightness

**Control your external monitor’s brightness with <kbd>Win</kbd> + <kbd>A</kbd> on Windows 11.**

[**Download QuickBrightness.exe**](https://github.com/thefallenmerc/quick-brightness/releases/latest/download/QuickBrightness.exe) · [Try the interactive demo](https://quickbrightness.singhstack.in/) · [Release notes · v1.0.1](https://github.com/thefallenmerc/quick-brightness/releases/tag/v1.0.1)

Windows 11 · Single executable · No installer · No administrator access required

</div>

Quick Brightness places a slider just above Windows Quick Settings. Drag it to change the monitor’s own brightness through DDC/CI, the connection that lets your PC control the display. You can also open the slider directly from Start.

| Adjust brightness | Choose whether to launch at sign-in |
|:---:|:---:|
| ![Website demo showing the brightness slider at 72% beside a settings cog](docs/images/brightness.png) | ![Website demo showing Start with Windows, Close and Quit app](docs/images/settings.png) |

*These screenshots show the [website demo](https://quickbrightness.singhstack.in/). Its controls only affect the preview.*

## Get started

1. **Check your monitor.** Open its physical settings menu and enable **DDC/CI** if the option is available.
2. **[Download QuickBrightness.exe](https://github.com/thefallenmerc/quick-brightness/releases/latest/download/QuickBrightness.exe)** and save it somewhere permanent, such as a QuickBrightness folder in Documents. The Start menu shortcut points to this file.
3. **Run it once.** The brightness card opens and Quick Brightness adds a shortcut to your Start menu. There’s no installer or extra tray icon.
4. **Press <kbd>Win</kbd> + <kbd>A</kbd>** or click the network and volume area of the taskbar. Drag the slider above Quick Settings. You can also search Start for **Quick Brightness** to open the card on its own.

> [!NOTE]
> The Windows executable is unsigned, so Windows may show an unknown publisher warning. You can [build it from source](#build-from-source) if you prefer.

## Choose a monitor and manage settings

| Monitor picker | App settings |
|:---:|:---:|
| ![Sample extended displays with LG QHD selected and Studio Display available](picker-preview.png) | ![App settings with Close in the header and Quit app at the bottom](docs/images/app-settings.png) |

**Multiple displays.** In Extend mode, use the dropdown above the slider to choose a monitor. The app remembers your choice. If you unplug that monitor, the slider temporarily controls an available display. Mirrored monitors share one Windows screen.

**Settings.** Click the cog beside the brightness percentage in either view.

| Control | What it does |
| --- | --- |
| Start with Windows | Opens the app quietly at sign-in. Off by default. |
| Refresh | Reads the monitor’s current brightness again. |
| Close × | Returns to the slider and keeps the app running. |
| Quit app | Stops Quick Brightness. Open it again from Start to resume. |

<details>
<summary><strong>Keyboard and mouse controls</strong></summary>

The keyboard shortcuts below work when the standalone card has focus.

| Action | Control |
| --- | --- |
| Adjust brightness by one percentage point | <kbd>←</kbd> or <kbd>→</kbd> |
| Adjust by five percentage points | Scroll over the slider |
| Open the monitor picker | <kbd>F4</kbd> or <kbd>Alt</kbd> + <kbd>↓</kbd> |
| Select a monitor | <kbd>↑</kbd> or <kbd>↓</kbd>, then <kbd>Enter</kbd> |
| Open or close settings | <kbd>Ctrl</kbd> + <kbd>,</kbd> |
| Toggle startup in settings | <kbd>Space</kbd> or <kbd>Enter</kbd> |
| Go back or dismiss the card | <kbd>Esc</kbd> |

</details>

## Downloads and releases

- **[Download QuickBrightness.exe](https://github.com/thefallenmerc/quick-brightness/releases/latest/download/QuickBrightness.exe)** — the latest stable Windows build. Choose the executable under **Assets** if downloading from a release page.
- **[Quick Brightness v1.0.1](https://github.com/thefallenmerc/quick-brightness/releases/tag/v1.0.1)** — fixes missing brightness controls when opening Quick Settings with Win + A. [Download v1.0.1 directly](https://github.com/thefallenmerc/quick-brightness/releases/download/v1.0.1/QuickBrightness.exe).
- **[Quick Brightness v1.0.0](https://github.com/thefallenmerc/quick-brightness/releases/tag/v1.0.0)** — first stable release, with setup instructions and the SHA-256 checksum. [Download v1.0.0 directly](https://github.com/thefallenmerc/quick-brightness/releases/download/v1.0.0/QuickBrightness.exe).
- **[All releases](https://github.com/thefallenmerc/quick-brightness/releases)** — browse versioned downloads and release notes.
- **[Change history](https://github.com/thefallenmerc/quick-brightness/commits/main/)** — see what changed on the main branch.

**To update**, open the cog and choose **Quit app**. Replace the old executable with the new one in the same folder, then run it. Keeping the same path preserves the shortcuts.

## Troubleshooting

<details>
<summary><strong>The card doesn’t appear above Quick Settings</strong></summary>

Open **Quick Brightness** from Start. If the app was already running, this brings back the standalone slider. The attached card relies on English Windows 11 panel titles and needs room above the panel. A Windows update or display scaling change can affect placement. The standalone slider works independently.

</details>

<details>
<summary><strong>The slider can’t read or change brightness</strong></summary>

Check that you selected the right monitor and that DDC/CI is enabled in its menu. Choose **Refresh**. If you use a dock, adapter or KVM switch, try connecting the display directly over HDMI or DisplayPort. Some connections don’t pass monitor control commands through.

</details>

<details>
<summary><strong>The app no longer starts at sign-in</strong></summary>

Run the executable from its permanent location. Open settings, switch **Start with Windows** off, then on again to recreate the shortcut for your account.

</details>

Still having trouble? [Open an issue](https://github.com/thefallenmerc/quick-brightness/issues/new) with your Windows version, monitor model, connection type and what happened.

## Uninstall

1. Open settings, turn off **Start with Windows**, then choose **Quit app**.
2. Delete the executable. Press <kbd>Win</kbd> + <kbd>R</kbd>, enter `shell:Programs`, and delete the **Quick Brightness** shortcut.
3. To forget the saved monitor preference, remove `%LOCALAPPDATA%\QuickBrightness\monitor.txt`.

## Build from source

<details>
<summary><strong>Windows build, tests and website deployment</strong></summary>

From the repository root, run these commands in PowerShell on 64-bit Windows 11. The build uses the .NET Framework compiler included with Windows.

```powershell
.\build.ps1
.\test.ps1
.\QuickBrightness.exe
```

Run `.\test.ps1 -hardware` to include the display readback and settings checks. The startup tests use a temporary shortcut.

For a website release, run `.\build.ps1 -Output site\QuickBrightness.exe` and check the download size shown in `site/index.html`. Commit the rebuilt executable with the source changes. Cloudflare Pages publishes the contents of `site/` from `main` to [quickbrightness.singhstack.in](https://quickbrightness.singhstack.in/) and [quick-brightness.pages.dev](https://quick-brightness.pages.dev/). Publishing a GitHub release by itself does not trigger deployment.

With Node.js, Playwright and Chrome installed, run `node check.cjs` to check the responsive layouts, preview controls and download. To regenerate the Windows icon after editing `site/icon.svg`, run `node check.cjs --icon` before building.

For an optional offline copy, create the `release` folder and package only the website files.

```powershell
New-Item -ItemType Directory -Force release
Compress-Archive -Path site\* -DestinationPath release\QuickBrightness-site.zip -Force
```

</details>
