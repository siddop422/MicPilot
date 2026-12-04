# MicPilot

MicPilot is a lightweight Windows desktop microphone tester, control panel, and troubleshooting utility.

## Download

Open [MicPilot Releases](https://github.com/siddop422/MicPilot/releases) and download **MicPilot-Windows-x64.zip** from **MicPilot - Latest Windows Build**. Extract the ZIP and run `MicPilot.exe`.

The latest build is published automatically from the `main` branch after each successful GitHub Actions build. Version tags beginning with `v` also produce versioned releases.

## Features

- List and select Windows recording devices.
- Set the selected microphone as the Windows default for Console, Multimedia, and Communications.
- Live microphone input meter.
- Five-second WAV recording test and playback.
- Direct input volume and mute/unmute controls.
- One-click unmute and set input level to 85%.
- Troubleshooting report for the selected endpoint, default device, mute/volume, audio services, and signal level.
- Shortcuts to Windows Sound settings, microphone privacy settings, Classic Sound, Device Manager, and Services.
- Audio stays on the local PC. MicPilot does not upload recordings.

## Source

The complete Visual Studio source project is in [MicPilot-Source.zip](./MicPilot-Source.zip). GitHub Actions extracts this archive and builds the application on a Windows runner.

## Requirements

- Windows 10 or Windows 11, 64-bit.
- .NET Framework 4.8.
- A microphone/recording endpoint recognized by Windows.

## Build locally

1. Download and extract `MicPilot-Source.zip`.
2. Open `MicPilot.sln` in Visual Studio 2022 with the .NET desktop development workload.
3. Restore NuGet packages.
4. Build Release / Any CPU (the project targets x64).

Command line (Developer PowerShell):

```powershell
nuget restore MicPilot.sln
msbuild MicPilot.sln /m /p:Configuration=Release /p:Platform="Any CPU"
```

## License

MIT. See the LICENSE file inside the source archive.
