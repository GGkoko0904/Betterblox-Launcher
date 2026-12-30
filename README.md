# Betterblox 2.7.0

Betterblox is a Windows x64 launcher for Roblox, built with vibe coding. It is an independent project with no affiliation to Roblox Corporation.

[Download MSI for Windows x64](https://github.com/GGkoko0904/Betterblox-Launcher/releases/download/v2.7.0/BetterBlox-Setup-2.7.0.msi) · [Source ZIP](https://github.com/GGkoko0904/Betterblox-Launcher/releases/download/v2.7.0/BetterBlox-2.7.0-source.zip) · [Русский](README.ru.md)

![Home with the Roblox example profile](docs/home.png)

## Features

- Set a frame rate limit, adjust graphics and select the Roblox game language.
- Browse 22 built-in mods, import a ZIP or choose a custom death sound.
- Customize the launcher with 12 color palettes, wallpapers and fonts.

## Setup

Run `BetterBlox-Setup-2.7.0.msi` and choose your shortcuts and whether to open Betterblox after installation. The launcher and setup are in English. You can still select the Roblox game language in **Settings → Launch and client**.

Closing the launcher silently hides it when both tray options are on. Double-click the tray icon to restore the window, or right-click and choose **Exit**. To close the app completely with the window, turn off **Keep running in the system tray** in **Settings → Tray and behavior**.

## Profile and avatar

Betterblox checks recent Roblox Player logs for the last local user ID. Select the pencil to preview a different username or ID. Select **Detect on this PC** to resume automatic detection. This only changes your launcher preview. The selected Roblox account and any custom characters inside individual games are controlled by Roblox.

The launcher displays a static image from Roblox. Use **View Roblox profile** to open the profile in a browser. Select the R6 or R15 badge to see equipment from the public avatar profile, including animations. Use the refresh button to check for changes. Betterblox also rechecks when you return to the window after three minutes.

## Interface style

**Liquid Glass** is the default for new installs and upgrades from earlier versions. Translucent panels soften the background and pick up the colors of your palette or custom wallpaper. The blur stays inside the launcher.

Open **Appearance → Interface style** and select **Classic** for the [previous look](docs/classic.png). Switching styles takes effect immediately and preserves your palette, accent and wallpaper. Betterblox remembers your choice. **Reset style** restores Liquid Glass and the default colors.

## Button feedback

![Button feedback in Appearance](docs/feedback.png)

Open **Appearance → Button feedback**. Select **Bubble**, **Crystal** or **Arcade**, set the volume and choose **Sparkles** or **Ripple**. Use **Preview** to try the combination. Sound and animation each have an **Off** option. The defaults are Bubble at 38% and Sparkles. If Windows animations are disabled the launcher skips the click animation.

Buttons, navigation tabs, switch changes and Play use different sounds. All sounds are generated locally and only play in the launcher.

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

The outputs are `portable/BetterBlox.exe` and `project/setup/bin/Release/BetterBlox-2.7.0-x64.msi`.

[Interface](project/src/Views) · [Services](project/src/Services) · [Settings](project/src/Models) · [Installer](project/setup)
