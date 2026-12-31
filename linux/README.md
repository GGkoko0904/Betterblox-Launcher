# Betterblox 2.7.3 • Linux preview

Extract the entire archive into a permanent folder. Open a terminal there.
Use a graphical Linux desktop with Python 3.9+, Tk 8.6 and Flatpak.
On Ubuntu or Debian install python3-tk and flatpak. On Fedora install python3-tkinter and flatpak.
Set up Flathub for your distribution at https://flatpak.org/setup/.

    flatpak install flathub org.vinegarhq.Sober
    python3 betterblox.py

For a menu shortcut run `python3 betterblox.py --install` as your normal user.
Keep this folder in place. To remove the shortcut delete betterblox.desktop
in $XDG_DATA_HOME/applications (normally ~/.local/share/applications).

Select Play to start Sober. Complete its first-run setup and sign in inside Sober.
Game settings opens Sober's own configuration. Close the game before changing settings.
Launcher settings saves the accent color and close-on-launch preference under
$XDG_CONFIG_HOME/betterblox (normally ~/.config/betterblox).

Sober is an experimental third-party runtime, independent of Roblox and Betterblox.
See https://sober.vinegarhq.org/ for requirements and
https://vinegarhq.org/Sober/Configuration/index.html for game settings.
Windows mods, Roblox profile detection and Windows FastFlags are unavailable in this preview.
