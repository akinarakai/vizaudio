# vizaudio

**Minimalist audio visualizer overlay for Windows.**  
Captures system audio in real time and renders smooth visualizations on top of all windows — borderless, UI-free, and with no virtual audio cables required.

![vizaudio demo](assets/demo1.gif)
![vizaudio demo](assets/demo2.gif)

## Requirements

- Windows 10 / Windows 11
- .NET Desktop Runtime 8.0+

## Quick Start

### Option 1 — Pre-built Release
1. Download the [latest release](https://github.com/akinarakai/vizaudio/releases/latest).
2. Extract the archive and run `vizaudio.exe`.
3. An icon will appear in the system tray — right-click it to customize.

### Option 2 — Build from Source
```bash
git clone https://github.com/akinarakai/vizaudio
cd vizaudio
dotnet build -c Release
dotnet run --project src/vizaudio
```

## What vizaudio is for

- **Desktop atmosphere**: Brings your desktop to life while listening to music, podcasts, or background tracks.
- **Visual audio feedback**: Lets you see system audio activity during gaming or work without switching windows or taking up taskbar space.
- **Streaming and recording**: The overlay stays hidden from screen capture and broadcasts, remaining visible only to you.

## Key Advantages

- **Never gets in the way**: With `Click-Through` mode enabled, all mouse clicks pass straight through the overlay to the windows underneath.
- **Smooth fade on hover**: Gently becomes semi-transparent when you hover over it so it never blocks important UI elements.
- **Free positioning**: Drag the borderless window anywhere on your screen and resize it directly with your mouse.
- **Works out of the box**: Automatically captures system audio with no virtual audio cables or complex setup needed.
- **Lightweight**: Runs quietly in the system tray with minimal resource usage.

## Features & Customization

- **Flexible visual customization**:
  - Multiple audio visualization modes.
  - Customizable dynamic backgrounds and adaptive color matching.
  - Real-time post-processing effects to match your aesthetic.
  - Fine-grained control over smoothing, scale, line thickness, and response speed.
- **Easy configuration**: All settings are saved to a config file that you can easily open and tweak to your liking.
- **Quick tray controls**: Switch visualization modes, effects, visibility, and overlay behavior in a couple of clicks from the Windows notification area.