# Betterblox

**This Roblox launcher for Windows x64 was created using VibeCoding.**

[Download the Windows x64 installer](https://github.com/GGkoko0904/Betterblox-Launcher/releases/download/v2.4.0/BetterBlox-Setup-2.4.0.msi) · [Source ZIP](https://github.com/GGkoko0904/Betterblox-Launcher/releases/download/v2.4.0/BetterBlox-2.4.0-source.zip) · [Русский](README.ru.md)

![Betterblox 2.4.0 home screen showing the public Roblox example profile](docs/home.png)

## What Betterblox Can Do

- Saves your Roblox launch settings for FPS, graphics, and language.
- Lets you choose between the default death sound, an 8-bit version, or your own OGG file.
- Supports mod search, favorites, and a filter for enabled mods.
- Offers 12 color palettes, custom wallpapers, fonts, and animation settings.

## Profile and avatar

Betterblox looks for the last player ID in recent Roblox Player logs on this PC. If the logs are out of date, the launcher may show a previous player. Click the pencil to enter a username or ID, or select **Detect on this PC** to return to automatic detection. This only changes the launcher preview. Sign in through Roblox to switch accounts.

The default 3D sketch uses a public avatar image. Hidden details such as the back are approximate. Drag to rotate, scroll to zoom, and double-click to reset. Select **2D** to see the original image.

For a full model, choose **Roblox model** and use one of these options.

- **Open OBJ** loads a local export. Select one OBJ file, its MTL file and the matching PNG or JPG images together. The combined size limit is 48 MB.
- **Load model** requests the model from Roblox using your own [Open Cloud key](https://devforum.roblox.com/t/4435303) with only the thumbnails read permission. This optional network feature is experimental. The launcher sends the key only to `thumbnails.roblox.com` and does not save it to disk. Never enter your Roblox password or cookies.

Refreshing the profile or exiting the launcher clears the loaded model.

## Mod library

![Mod library with preview cards and category filters](docs/mods.png)

Browse 22 built-in mods, search by English or Russian name, or click a star to add a favorite. Use **Enabled** to see active mods. When two mods replace the same file, the last selection wins. The death sound has its own dropdown above the cards. Use **Import ZIP** to add a local mod package.

## Installation

Download the MSI from Releases or build it yourself using the instructions below. Select English or Russian, check the desired shortcuts, and click Install. English is selected by default. Part of the interface remains in Russian.

Close Roblox before changing mods. BetterBlox saves copies of the replaced files in `%LOCALAPPDATA%\BetterBlox\Backups`. After updating Roblox, launch the client through BetterBlox to reapply the mods.

## Building Version 2.4.0

You’ll need Windows x64, .NET SDK 10.0.405, and access to NuGet to restore WiX dependencies. From the root of the repository, run the following in PowerShell

```powershell
cd project
dotnet publish src -c Release -o ../portable
dotnet build setup/Installer.wixproj -c Release
```

The launcher will be located at `portable/BetterBlox.exe`, and the installer at `project/setup/bin/Release/BetterBlox-2.4.0-x64.msi`.

## Source Code

- [WPF Interface](project/src/Views)
- [Launching Roblox and Applying Mods](project/src/Services)

Betterblox is an independent project and is not affiliated with Roblox Corporation.

Original README translated with DeepL.com (free version).
