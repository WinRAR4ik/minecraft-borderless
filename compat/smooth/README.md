# Optional Smooth compatibility patch (v0.5.0, Windows x64)

Minecraft Borderless works with the native Windows taskbar without this patch. Smooth is a separate project: https://github.com/fursonek/smooth

The unmodified Smooth v0.5.0 may mistake a windowed Minecraft instance for exclusive fullscreen, disabling its edge reveal and letting the Windows key through. The patch changes only fullscreen recognition for SDL, GLFW and LWJGL 2 Minecraft-style borderless windows; actual popup fullscreen windows remain fullscreen. It does not change Spotify, calendar, layout, pins, settings, or other personal customization.

## Easiest: already installed Smooth v0.5.0

Download the corresponding `Smooth-Minecraft-Patch-v0.5.0.zip` release asset and extract its contents into the folder containing the official `smooth.exe`. Run `Patch Smooth.exe` and confirm. If Smooth was running from that exact folder, the installer requests a graceful exit and starts it again; otherwise start Smooth normally. It verifies both SHA-256 hashes, backs up the original as `smooth.original-v0.5.0.exe`, and refuses unknown builds. No administrator access is required for a user-writable installation directory. The patch installer is unsigned; inspect the provided source if desired. Do not disable antivirus to run it.

To undo, run `Restore Smooth.cmd` from the same directory and confirm. The original executable is restored exactly; the settings remain unchanged. Keep the backup. If Smooth updates to a newer version, the compatibility fix may not be needed or may need a new patch; this installer will not overwrite a different version.

## Developers: patch the source instead

Clone the upstream [Smooth v0.5.0 source](https://github.com/fursonek/smooth/tree/v0.5.0). Install Rust stable with the x86_64-pc-windows-msvc target and Visual Studio C++ Build Tools with Windows SDK. Open the x64 Native Tools command prompt in the source root. Copy `smooth-v0.5.0-minecraft.patch` from this directory into that root, then run:

```powershell
git apply --check smooth-v0.5.0-minecraft.patch
git apply smooth-v0.5.0-minecraft.patch
cargo test --locked -p smooth-platform --profile fast borderless_maximised_windows_are_not_full_screen
cargo build --locked -p smooth-shell --profile fast
```

The executable is `target\fast\smooth.exe`. Apply only to the matching source version. To revert the source changes, use `git apply -R smooth-v0.5.0-minecraft.patch`. For the packaged Windows binary, the complete patched corresponding source archive with Cargo.lock, build instructions above, and upstream license are included under `Smooth-v0.5.0-patched-source.zip`. Smooth is licensed under GNU GPL v3; see `LICENSE-Smooth.txt` and the upstream license. This is an unofficial compatibility patch, not an official Smooth release.

## Verification

- Applied the source patch to a clean copy of the exact official v0.5.0 source tree. Fullscreen detector regression tests passed and the binary built successfully.
- Installer applied the patch to an exact copy of the official stock executable and verified the patched SHA-256. Restore returned the stock executable with its original SHA-256. No installed user copy was modified by this test.
- Window classification fix was previously exercised in local Smooth builds with Create: Astral, Minecraft 1.8.9 and official Minecraft 26.4.1 (SDL). The compatibility-only binary has been built and tested; the install test did not launch it in place of the user's customized Smooth.
