#!/usr/bin/env python3
"""Betterblox for Linux. Run with Python 3 and Tk 8.6."""
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import webbrowser

APP = "org.vinegarhq.Sober"
ROOT = Path(__file__).resolve().parent
CONFIG = Path(os.getenv("XDG_CONFIG_HOME") or Path.home() / ".config") / "betterblox" / "settings.json"
ACCENTS = {"Sky": "#81ceff", "Mint": "#69ebc2", "Lilac": "#c5a5ff"}


def available():
    if not shutil.which("flatpak"):
        return "Flatpak required"
    check = subprocess.run(["flatpak", "info", APP], capture_output=True)
    return "Ready" if check.returncode == 0 else "Sober required"


def start(settings=False):
    args = ["flatpak", "run", APP]
    if settings:
        args.append("config")
    return subprocess.Popen(args, start_new_session=True)


def preferences():
    try:
        data = json.loads(CONFIG.read_text(encoding="utf-8"))
    except (OSError, ValueError):
        return {}
    return data if isinstance(data, dict) else {}


def save(accent, close):
    CONFIG.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.NamedTemporaryFile(mode="w", dir=CONFIG.parent, delete=False) as out:
        json.dump({"accent": accent, "close": close}, out)
    os.replace(out.name, CONFIG)


def install_shortcut():
    folder = Path(os.getenv("XDG_DATA_HOME") or Path.home() / ".local/share") / "applications"
    folder.mkdir(parents=True, exist_ok=True)
    script = str(ROOT / "betterblox.py")
    if any(c in script for c in '\r\n'):
        raise ValueError("Move Betterblox to a folder without line breaks.")
    quoted = script.replace("%", "%%")
    for char in '\\$' + chr(96) + '"':
        quoted = quoted.replace(char, '\\' + char)
    quoted = quoted.replace('\\', '\\\\')
    icon = str(ROOT / "logo.png").replace('\\', '\\\\')
    (folder / "betterblox.desktop").write_text(
        "[Desktop Entry]\nType=Application\nName=Betterblox\n"
        f'Exec=python3 "{quoted}"\nIcon={icon}\nTerminal=false\nCategories=Game;\n',
        encoding="utf-8",
    )


def main():
    try:
        import tkinter as tk
        from tkinter import messagebox
    except ImportError:
        sys.exit("Install Tk for Python 3 (python3-tk on Ubuntu or python3-tkinter on Fedora).")

    root = tk.Tk()
    root.title("Betterblox • Linux")
    root.minsize(630, 405)
    logo = tk.PhotoImage(file=str(ROOT / "logo.png"))
    root.iconphoto(True, logo)
    icon = logo.subsample(max(1, logo.width() // 46))
    bg, card, ink, muted = "#0c1426", "#192944", "#f2f7ff", "#adc1de"
    root.configure(bg=bg)
    prefs = preferences()
    accent = tk.StringVar(value=prefs.get("accent") if prefs.get("accent") in tuple(ACCENTS) else "Sky")
    close = tk.BooleanVar(value=prefs.get("close") is True)
    running = None
    page = tk.Frame(root, bg=bg)
    page.pack(fill="both", expand=True, padx=30, pady=25)

    def label(parent, title, size=11, color=ink, bold=False):
        return tk.Label(parent, text=title, bg=parent["bg"], fg=color,
                        font=("DejaVu Sans", size, "bold" if bold else "normal"))

    def button(parent, title, action, primary=False):
        color = ACCENTS[accent.get()] if primary else "#273e60"
        return tk.Button(parent, text=title, command=action, bg=color, fg=bg if primary else ink,
                         activebackground="#bee4ff", activeforeground=bg, relief="flat",
                         font=("DejaVu Sans", 10, "bold"), padx=15, pady=10, cursor="hand2")

    def header(settings):
        for widget in page.winfo_children():
            widget.destroy()
        bar = tk.Frame(page, bg=bg)
        bar.pack(fill="x", pady=(0, 25))
        tk.Label(bar, image=icon, bg=bg).pack(side="left")
        label(bar, "Betterblox", 16, ink, True).pack(side="left", padx=10)
        button(bar, "Back" if settings else "Launcher settings",
               home if settings else options).pack(side="right")

    def options():
        header(True)
        label(page, "Launcher settings", 20, ink, True).pack(anchor="w")
        label(page, "Accent color", color=muted).pack(anchor="w", pady=(18, 5))
        colors = tk.Frame(page, bg=bg)
        colors.pack(anchor="w")
        for name, color in ACCENTS.items():
            tk.Radiobutton(colors, text=name, value=name, variable=accent, bg=bg,
                           fg=color, selectcolor=card, activebackground=bg,
                           activeforeground=color).pack(side="left", padx=(0, 18))
        tk.Checkbutton(page, text="Close Betterblox after launching Roblox", variable=close,
                       bg=bg, fg=ink, selectcolor=card, activebackground=bg,
                       activeforeground=ink).pack(anchor="w", pady=16)

        def apply():
            try:
                save(accent.get(), close.get())
            except OSError as error:
                messagebox.showerror("Could not save settings", str(error))
                return
            home()

        button(page, "Save settings", apply, True).pack(anchor="w")

    def home():
        header(False)
        panel = tk.Frame(page, bg=card, padx=24, pady=22)
        panel.pack(fill="both", expand=True)
        try:
            status = available()
        except OSError as error:
            status = str(error)
        label(panel, "LINUX   /   SOBER", 10, ACCENTS[accent.get()], True).pack(anchor="w")
        label(panel, "Roblox", 26, ink, True).pack(anchor="w", pady=(9, 0))
        info = label(panel, status, 11, muted)
        info.pack(anchor="w", pady=(0, 20))
        actions = tk.Frame(panel, bg=card)
        actions.pack(anchor="w", side="bottom")

        def launch(settings=False):
            nonlocal running
            try:
                running = start(settings)
            except OSError as error:
                messagebox.showerror("Unable to start Sober", str(error))
                return
            watch(settings)

        def watch(settings):
            for item in actions.winfo_children():
                item.configure(state="disabled")
            info.configure(text="Opening settings…" if settings else "Starting Sober…")

            def check():
                nonlocal running
                code = running.poll()
                if code is None and close.get() and not settings:
                    root.destroy()
                elif code is None:
                    info.configure(text="Settings open" if settings else "Sober is running")
                    actions.after(1000, check)
                else:
                    running = None
                    home()
                    if code:
                        messagebox.showerror("Sober stopped", f"Flatpak exited with code {code}.")

            actions.after(1200, check)

        if status == "Ready":
            button(actions, "Play", launch, True).pack(side="left")
            button(actions, "Game settings", lambda: launch(True)).pack(side="left", padx=10)
            if running is not None:
                watch(running.args[-1] == "config")
        else:
            url = "https://flatpak.org/setup/" if status == "Flatpak required" else "https://sober.vinegarhq.org/"
            button(actions, "Setup guide", lambda: webbrowser.open(url), True).pack(side="left")
            button(actions, "Check again", home).pack(side="left", padx=10)
        label(page, "Betterblox 2.7.3   •   Linux preview", 9, muted).pack(anchor="w", pady=(14, 0))

    home()
    root.mainloop()


if __name__ == "__main__":
    if sys.argv[1:] == ["--install"]:
        install_shortcut()
        print("Betterblox added to your application menu.")
    else:
        main()
