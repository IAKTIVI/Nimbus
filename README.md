# Nimbus

A lightweight Roblox launcher for Windows with a clean frosted-glass look. One `Nimbus.exe` with everything inside: nothing else to install, no admin rights.

## Download

1. Go to **[Releases](../../releases/latest)** and download `Nimbus.exe`.
2. Run it and click **Install Nimbus**.
   - If Windows says "Windows protected your PC", click **More info → Run anyway** (Nimbus isn't code-signed).
3. Play from the **Roblox (Nimbus)** desktop icon or the Play button on roblox.com.

## What it does

- **Home:** jump back into your last game or its exact server, see your recent games and how much you played in the last 7 days, and switch the graphics profile.
- **Launcher:** installs and updates Roblox straight from Roblox's servers, always starts on the LIVE channel (or another release channel you pick), version pinning, multiple Roblox windows, repair.
- **Graphics:** a preview picture that changes with the quality, sky, grass and water settings, and every FastFlag Roblox still allows (graphics API, anti-aliasing, textures, quality, gray sky, no grass, ...), with an editor that marks flags Roblox ignores. Potato / Balanced / Quality profiles and your own.
- **Mods:** death sounds (classic "oof", two soft built-in sounds, or your own files, with a play button to listen first), classic or custom cursors (dot, circle, crosshairs, your own image), fonts (free fonts like Monocraft or Press Start 2P download when you pick them, or your own), see-through water, and a mods folder. Originals are always restored when you turn a mod off.
- **Performance:** CPU priority, max FPS, high-performance GPU, fullscreen optimizations, and a cleaner for logs and caches.
- **While you play:** Discord status, server location, game history with rejoin and most played games, auto-rejoin, and a **music card** in Roblox for whatever plays on your PC (Spotify app, YouTube, ...) with an optional stats line (CPU, GPU, clock, session time, server). Press **Right Ctrl** in game to switch widgets on or off and move the card.
- **Uninstalling** removes Nimbus and its Roblox copy but keeps your settings, so a reinstall picks them back up.

Can't find an option? Type it into **Find a setting** at the top (Ctrl+F).

Nimbus never injects into Roblox or touches its anti-cheat. It is a fan project and is not affiliated with Roblox.

## Build it yourself

Needs the .NET 10 SDK.

```
dotnet publish src/Nimbus/Nimbus.csproj -c Release -r win-x64 -o publish
dotnet test Nimbus.slnx
```
