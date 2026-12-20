# MuseStandardLauncher

[中文说明](README.zh-CN.md)

Fix for: **Muse for Windows loses Computer Use / file access when Windows runs under the built-in Administrator account.**

## The problem

On PCs where the user signs in with the built-in `Administrator` account, every process runs elevated (high integrity level) by default — including Muse. While Muse itself runs as administrator, its computer-control, window list, screen capture, file access and process tools are disabled, and the Settings toggles for them disappear or cannot be changed.

## The fix

`MuseStandard.exe` is a tiny de-elevation launcher:

1. It takes the current (elevated) process token and creates a **restricted token** (`CreateRestrictedToken` with `LUA_TOKEN`), which filters out administrative groups and privileges.
2. It sets the token's integrity level to **Medium** (`S-1-16-8192`) and fixes the token's default DACL so new objects are owned by the user SID instead of the disabled Administrators group.
3. It verifies the resulting token is truly standard (Medium integrity, not elevated, Administrators group not enabled, no UIAccess). If verification fails, it refuses to launch.
4. It relaunches itself with the restricted token, then activates the Muse Store app via `IApplicationActivationManager`, so Muse starts at normal privilege and Computer Use works again.

No files, registry keys, or system permissions are modified. The change applies only to the new process token.

## Usage

1. Build `MuseStandard.exe` (see below) and put it somewhere stable, e.g. `%LOCALAPPDATA%\MuseStandardLauncher\`.
2. Create a desktop shortcut (run `Create-Shortcut.ps1`, or manually point a shortcut at the exe).
3. Quit Muse from the system tray first if it is already running elevated.
4. Launch Muse through the shortcut. The launcher shows a message if an elevated Muse instance is still running.

Run `MuseStandard.exe --check` to verify token generation without launching Muse; it writes `check.txt` next to the exe.

## Build

Requires the .NET Framework C# compiler (ships with Windows):

```bat
build.bat
```

or manually:

```bat
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe /out:MuseStandard.exe MuseStandard.cs
```

## Notes

- The Muse app is activated by its public Store package ID (`Facebook.Muse_8xx8rvfyw5nnt!App`). If Meta changes the package ID, update `MuseActivation.Launch()`.
- This launcher only *lowers* its own privileges; it never elevates anything.
- Tested on Windows 10 22H2 with Muse for Windows 6.33.x under the built-in Administrator account.

## License

MIT

---

*Independent community project. Not affiliated with, endorsed by, or supported by Meta. "Muse" is a product of Meta; this launcher only adjusts the privilege level at which the official app is started.*
