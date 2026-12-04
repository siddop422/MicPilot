# SonicLift 1.1.1

[![Windows installer](https://img.shields.io/badge/Windows-x64%20Installer-2f80ed)](https://github.com/siddop422/MicPilot/releases/tag/continuous)
[![Compact install](https://img.shields.io/badge/installer-compact-2ea44f)](https://github.com/siddop422/MicPilot/releases/tag/continuous)

**SonicLift** is a lightweight Windows volume control and five-band equalizer with a compact per-user installer. It replaces the old MicPilot microphone tester.

## Download

**Recommended — compact Windows installer**

[Download SonicLift-Setup-x64.exe](https://github.com/siddop422/MicPilot/releases/download/continuous/SonicLift-Setup-x64.exe)

Run the installer, follow the prompts, and launch SonicLift from the Start Menu. It installs for the current Windows user, does not require administrator permission, and uses the .NET Framework included with Windows 11. Uninstall it from Windows Settings → Apps.

**Portable version**

[Download SonicLift-Portable-x64.zip](https://github.com/siddop422/MicPilot/releases/download/continuous/SonicLift-Portable-x64.zip)

Extract the complete ZIP and run `SonicLift.exe` from the extracted folder.

**Source code**

[Download SonicLift-Source.zip](https://github.com/siddop422/MicPilot/releases/download/continuous/SonicLift-Source.zip)

All three downloads are attached to the [latest release](https://github.com/siddop422/MicPilot/releases/tag/continuous).

## Features

- **Windows device volume:** select an active playback endpoint and change its Windows master volume. This affects other apps using that output device too.
- **Extra playback boost:** adjust SonicLift's own playback gain from 0% to 200% (up to about +6 dB before peak protection).
- **Five-band equalizer:** 60 Hz, 250 Hz, 1 kHz, 4 kHz and 12 kHz, each from -12 dB to +12 dB.
- **Presets:** Flat, Bass Boost, Vocal, Treble and Podcast.
- **Audio player:** open supported audio files and control playback/seek while hearing the boost and EQ.
- **Set to Default:** restores Flat EQ, 100% app gain, the original Windows output volume recorded at launch, and the current Windows default playback device.
- **Installer:** Start Menu shortcut, optional desktop shortcut, per-user install, and standard uninstaller.
- **Small package:** uses the Windows .NET Framework instead of bundling a second desktop runtime.

## Important audio scope

Windows endpoint volume is system-wide. The extra gain and EQ process audio played **inside SonicLift**. They do not alter unrelated Windows applications. System-wide equalization would require a separately installed virtual audio driver or system audio effect; SonicLift does not install one.

## Build from source

Requirements: Windows 10/11 x64 with .NET Framework 4.8 or later, and the .NET SDK.

```powershell
dotnet restore SonicLift.csproj
dotnet publish SonicLift.csproj -c Release -o publish
```

Compile the installer with Inno Setup 6:

```powershell
ISCC.exe installer\SonicLift.iss
```

## Troubleshooting

Install with the setup EXE or extract the entire portable ZIP. Do not move `SonicLift.exe` away from its supporting files. Startup diagnostics are stored at `%LOCALAPPDATA%\\SonicLift\\startup-trace.txt`; managed startup errors are written to `startup-error.txt` in the same folder.

## License

MIT. NAudio is used for Windows audio device access and playback.
