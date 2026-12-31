# Betterblox 2.7.3

Betterblox is an independent Roblox launcher for Windows x64 and Linux (preview), built with vibe coding. It has no affiliation with Roblox Corporation.

[Windows MSI](https://github.com/GGkoko0904/Betterblox-Launcher/releases/download/v2.7.3/BetterBlox-Setup-2.7.3.msi) · [Linux TAR.GZ](https://github.com/GGkoko0904/Betterblox-Launcher/releases/download/v2.7.3/Betterblox-2.7.3-linux.tar.gz) · [Linux ZIP](https://github.com/GGkoko0904/Betterblox-Launcher/releases/download/v2.7.3/Betterblox-2.7.3-linux.zip) · [Русский](README.ru.md)

## Linux preview

Extract either Linux archive and open a terminal in `Betterblox-Linux`. If you cloned this repository, open `linux/` instead. You need a graphical desktop, Python 3.9+, Tk 8.6 (`python3-tk` on Ubuntu/Debian or `python3-tkinter` on Fedora), and [Flatpak with Flathub](https://flatpak.org/setup/).

```bash
flatpak install flathub org.vinegarhq.Sober
python3 betterblox.py
```

Select **Play** to complete setup and sign in through [Sober](https://sober.vinegarhq.org/), an experimental third-party runtime. **Game settings** opens [Sober configuration](https://vinegarhq.org/Sober/Configuration/index.html). **Launcher settings** controls the accent color and whether Betterblox closes after launch.

Run `python3 betterblox.py --install` to add a menu shortcut. Keep the extracted folder in place. See the [Linux guide](linux/README.md) for removal instructions. Windows mods, profile detection and the FastFlags editor are unavailable in this preview.

## Windows x64

![Home with the two launch buttons](docs/home.png)

## Features

- Set a frame rate limit, adjust graphics and select the Roblox game language.
- Browse 22 built-in mods, import a ZIP or choose a custom death sound.
- Customize the launcher with 12 color palettes, wallpapers and fonts.

## Setup

Run `BetterBlox-Setup-2.7.3.msi` and choose your shortcuts and whether to open Betterblox after installation. The launcher and setup are in English. You can still select the Roblox game language in **Game settings → Engine and graphics**.

Closing the launcher silently hides it when both tray options are on. Double-click the tray icon to restore the window, or right-click and choose **Exit**. To close the app completely with the window, turn off **Keep running in the system tray** in **Launcher settings → Tray and behavior**.

## Profile and avatar

Betterblox checks recent Roblox Player logs for the last local user ID. Select the pencil to preview a different username or ID. Select **Detect on this PC** to resume automatic detection. This only changes your launcher preview. The selected Roblox account and any custom characters inside individual games are controlled by Roblox.

The launcher displays a static image from Roblox. Use **View Roblox profile** to open the profile in a browser. Select the R6 or R15 badge to see equipment from the public avatar profile, including animations. Use the refresh button to check for changes. Betterblox also rechecks when you return to the window after three minutes.

## Interface style

**Liquid Glass** is the default for new installs and upgrades from earlier versions. Translucent panels soften the background and pick up the colors of your palette or custom wallpaper. The blur stays inside the launcher.

Open **Launcher settings → Appearance → Interface style** and select **Classic** for the [previous look](docs/classic.png). Switching styles takes effect immediately and preserves your palette, accent and wallpaper. Betterblox remembers your choice. **Reset style** restores Liquid Glass and the default colors.

## Button feedback

![Button feedback in Appearance](docs/feedback.png)

Open **Launcher settings → Appearance → Button feedback**. Select **Bubble**, **Crystal** or **Arcade**, set the volume and choose **Sparkles** or **Ripple**. Use **Preview** to try the combination. Sound and animation each have an **Off** option. Sound and animation start off, including on upgrade. Use **Turn off both** to silence clicks and disable effects together. If Windows animations are disabled the launcher skips the click animation.

Buttons, navigation tabs, switch changes and Play use different sounds. All sounds are generated locally and only play in the launcher.

## Play without mods

Close Roblox and choose **Play without mods** on Home to restore backed-up assets. Use **Play** to resume your mods. Previously applied game settings stay in place.

## Cursor

Open **Game settings → Cursor, sounds and font**. Select **Windows** and click **Apply now** with Roblox closed. Built-in arrows follow the Windows pointer size. For custom PNGs, put the arrow tip at the upper left. Choose **Roblox original** to restore the stock textures.

## Mods

![Mod library](docs/mods.png)

Close Roblox before changing mods. Search by name, filter by category, star favorites or choose **Enabled** to see active mods. The last selection wins if two mods replace the same file. Use the dropdown above the cards to change the death sound. Betterblox stores original files under `%LOCALAPPDATA%\BetterBlox\Backups`.

## Build from source

Use Windows x64, .NET SDK 10.0.405 and access to NuGet for WiX. From the project root run these commands in PowerShell.

```powershell
cd project
dotnet publish src/BetterBlox.csproj -c Release -o ../portable
dotnet build setup/Installer.wixproj -c Release
```

The outputs are `portable/BetterBlox.exe` and `project/setup/bin/Release/BetterBlox-2.7.3-x64.msi`.

[Interface](project/src/Views) · [Services](project/src/Services) · [Settings](project/src/Models) · [Installer](project/setup)


