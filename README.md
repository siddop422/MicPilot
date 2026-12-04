# SonicLift

**SonicLift** replaces the old MicPilot microphone tester with a focused Windows volume booster and five-band equalizer.

## Features

- **Windows device volume:** select an active playback endpoint and change its Windows master volume. This affects other apps using that output device too.
- **Extra playback boost:** adjust SonicLift's own playback gain from 0% to 200% (up to about +6 dB before peak protection).
- **Five-band equalizer:** 60 Hz, 250 Hz, 1 kHz, 4 kHz and 12 kHz, each from -12 dB to +12 dB.
- **Presets:** Flat, Bass Boost, Vocal, Treble and Podcast.
- **Audio player:** open supported audio files and control playback/seek while hearing the boost and EQ.
- **Set to Default:** one button restores Flat EQ, 100% app gain, the original Windows output volume recorded at launch, and the current Windows default playback device.
- **No hidden services or drivers:** SonicLift runs as a normal desktop app.

## Important audio scope

Windows endpoint volume is system-wide. The extra gain and EQ process audio played **inside SonicLift**. They do not secretly alter unrelated Windows applications; system-wide equalization would require a separately installed virtual audio driver or system audio effect. SonicLift does not install one.

## Build requirements

- Windows 10/11 x64
- .NET Framework 4.8 Developer Pack
- Visual Studio 2022 or MSBuild

```powershell
nuget restore SonicLift.sln
msbuild SonicLift.sln /m /p:Configuration=Release /p:Platform="Any CPU"
```

The executable is `bin\Release\SonicLift.exe`.

## Download

Open [Releases](https://github.com/siddop422/MicPilot/releases) and download `SonicLift-Windows-x64.zip`. Extract it and run `SonicLift.exe`.

## License

MIT. NAudio is used for Windows audio device access and playback.


## If SonicLift does not start

1. Extract the entire `SonicLift-Windows-x64.zip` folder first. Do not run the EXE from inside the ZIP preview; the NAudio DLL files must stay beside `SonicLift.exe`.
2. Double-click `SonicLift.exe`.
3. If Windows shows a SonicLift startup error, read the diagnostic file at `%LOCALAPPDATA%\\SonicLift\\startup-error.txt`.

SonicLift now handles unavailable Windows audio endpoints without closing during startup. You can still open the interface and refresh or select an output device when one becomes available.
