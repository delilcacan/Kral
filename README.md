# Kral 🎙️

A Turkish voice assistant for Windows, developed by **Delil Çaçan**.

Kral lets you control everyday computer tasks using Turkish voice commands. Speech recognition runs locally using Vosk after the initial voice package download.

## Features

- Launch applications with voice commands.
- Control Wi-Fi, Bluetooth and mobile hotspot.
- Adjust system volume.
- Play or pause media and skip tracks.
- Lock the screen.
- Create custom modes to open applications and websites together.
- Access the assistant from the system tray.

## Example commands

Say **“Kral”** followed by a command.

| Command | Action |
|---|---|
| `Kral, ses kırk` | Set volume to 40% |
| `Kral, duraklat` | Toggle media playback |
| `Kral, sonraki şarkı` | Skip to the next track |
| `Kral, ekranı kilitle` | Lock the screen |
| `Kral, wifi aç` | Turn on Wi-Fi |
| `Kral, bluetooth kapat` | Turn off Bluetooth |
| `Kral, ders modu` | Run the configured study mode |

Command recognition depends on microphone quality and background noise. Wireless controls depend on device and Windows support.

## Requirements

- 64-bit Windows
- A working microphone
- .NET Framework 4.x with the framework compiler for building
- Internet access for the initial speech engine and Turkish model download

Speech recognition works offline after setup. Opening websites and downloading files still require an internet connection.

## Build from source

1. Download this repository using **Code → Download ZIP**, then extract it.
2. Open PowerShell in the `Kaynak` folder.
3. Run the build script.

```powershell
.\Derle.ps1
```

4. Launch the generated `Kral.exe` inside `Kaynak`.

## Getting started

1. Launch Kral.
2. Enable voice listening and let the initial voice package download finish.
3. Allow microphone access in Windows if required.
4. Say “Kral”, then speak a command.
5. Configure custom modes with your preferred applications and websites.

## Technology

- C#
- Windows Forms
- .NET Framework
- Vosk speech recognition
- PowerShell for Windows wireless controls

## Contributing

Bug reports and pull requests are welcome. When reporting a problem, include your Windows version, the command you used and the behavior you observed.
