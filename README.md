# Minecraft Borderless

A small standalone Windows utility for Minecraft Java Edition. Enjoy borderless windowed gameplay, a title bar that appears only when the cursor reaches the top, and easy dragging between monitors. No Minecraft mod, injected DLL, administrator access, or network connection is required.

## Features

- Borderless window covering the monitor without using exclusive fullscreen.
- Reveal window controls by moving a free cursor to the top edge; minimize, restore, close, and drag to another monitor in one gesture.
- On the stock Windows taskbar, move a free cursor to the bottom edge to reveal the bar above the game. The utility does not change Windows taskbar settings. Press Windows normally to open Start.
- Detects modern SDL and GLFW and legacy LWJGL 2 Minecraft Java windows without a launcher dependency. Recognizes standard game titles and known Prism Launcher, official Launcher, Modrinth App and CurseForge Java process paths/parents.
- Supports multiple monitors and waiting in the background for a game to launch. Optional Windows autostart via a shortcut. Supports Java Edition only (not Minecraft for Windows/Bedrock Edition).

## Download

[Download the latest Windows x64 release](https://github.com/WinRAR4ik/minecraft-borderless/releases/latest). Choose the Minecraft Borderless ZIP. The separate Smooth patch is optional.

## Get started

1. Extract the release to a writable folder. Launch Minecraft Java in windowed mode (turn off F11 fullscreen), then run `MinecraftBorderless.exe`.
2. In the main menu or after pressing Escape in a world, move the cursor to the top or bottom edge. Use the revealed title bar to drag the game to another monitor. To return to borderless after restoring the window, maximize it.
3. Run `Stop MinecraftBorderless.cmd` to stop the utility and restore the standard window. Stop the old version before running an update.

If a heavily customized modpack uses an unusual title and Java runtime, add the start of its exact window title (at least three characters) to `game-titles.txt`, one per line. Only Java GLFW/LWJGL windows are eligible. No restart is required to read new title entries.

To start with Windows, create a shortcut to the executable in the Startup folder (`Win+R`, `shell:startup`). No installer is needed. Do not disable your security software; the experimental executable is not digitally signed. Start testing in the main menu before entering a world.

## Build and tests

Windows x64 with .NET Framework 4.x. Run `powershell -NoProfile -File .\build.ps1`. The script compiles the source with the Windows .NET Framework C# compiler, runs recognition and edge-geometry self-tests, and places the executable and stop command under `dist/`.

## Compatibility and status

- Tested on Windows 11 with Prism Launcher, Minecraft 1.8.9 (LWJGL 2) and Create: Astral 1.18.2 (GLFW). Monifactory recognition was confirmed on another computer with an earlier revision. Recognition self-tests cover physical launcher-independent Java windows and known launch paths/process names for the official Minecraft Launcher, Modrinth App, and CurseForge; real gameplay on Modrinth and CurseForge has not yet been tested. Official Minecraft Launcher: Java Edition 26.4.1 (SDL) tested on Windows 11; borderless mode, stock Windows taskbar and Start were confirmed in a real world.
- Stock Windows 11 taskbar: user tested the bottom-edge reveal, hiding, and Start key in a real Minecraft world (normal taskbar, auto-hide disabled). Other Windows builds and native auto-hide configurations have not been independently tested.
- Smooth is optional. If using Smooth, existing stock builds may treat a borderless Minecraft window as exclusive fullscreen and hide their bar. Use the optional [Smooth v0.5.0 compatibility patch](compat/smooth/README.md), available separately for both installed Smooth and its source. Do not disable Windows Explorer.
- Experimental: not every modpack, launcher, concurrent game instance, and multi-DPI setup has been tested. Stop the utility if a game behaves unexpectedly.

This project is independent, not affiliated with Mojang, Microsoft, Prism Launcher, or Smooth.

## License

Minecraft Borderless is released under the [MIT License](LICENSE). The optional Smooth source patch and upstream Smooth code are under the original [GNU GPL v3](compat/smooth/LICENSE-Smooth.txt); the standalone patch installer source is original project code under MIT. The packaged Smooth release includes full corresponding patched source.
