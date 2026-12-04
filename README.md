# SonicLift

**SonicLift** is a self-contained Windows x64 volume control and five-band equalizer. It replaces the old MicPilot microphone tester.

## Run

1. Download **SonicLift-Windows-x64.zip** from [Releases](https://github.com/siddop422/MicPilot/releases).
2. Extract the **entire ZIP** to a normal folder.
3. Open that folder and double-click **SonicLift.exe**.

The package includes the .NET 10 runtime and all required app libraries. You do **not** need to install .NET separately. Do not run the EXE from inside the ZIP preview or move it away from the other files in the extracted folder.

## Features

- **Windows device volume:** select an active playback endpoint and change its Windows master volume. This affects other apps using that output device too.
- **Extra playback boost:** adjust SonicLift's own playback gain from 0% to 200% (up to about +6 dB before peak protection).
- **Five-band equalizer:** 60 Hz, 250 Hz, 1 kHz, 4 kHz and 12 kHz, each from -12 dB to +12 dB.
- **Presets:** Flat, Bass Boost, Vocal, Treble and Podcast.
- **Audio player:** open supported audio files and control playback/seek while hearing the boost and EQ.
- **Set to Default:** restores Flat EQ, 100% app gain, the original Windows output volume recorded at launch, and the current Windows default playback device.

## Important audio scope

Windows endpoint volume is system-wide. The extra gain and EQ process audio played **inside SonicLift**. They do not alter unrelated Windows applications. System-wide equalization would require a separately installed virtual audio driver or system audio effect; SonicLift does not install one.

## Build from source

- Windows 10/11 x64
- .NET 10 SDK

```powershell
dotnet restore SonicLift.csproj
dotnet publish SonicLift.csproj -c Release -r win-x64 --self-contained true -o publish
```

## Troubleshooting

If Windows blocks the downloaded file, use **Properties → Unblock** on the ZIP before extracting it. Always extract the full archive. Startup diagnostics are stored at `%LOCALAPPDATA%\\SonicLift\\startup-trace.txt`; managed startup errors are written to `startup-error.txt` in the same folder.

## License

MIT. NAudio is used for Windows audio device access and playback.
