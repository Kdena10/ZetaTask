# Zeta Task

🇺🇸 English · 🇧🇷 [Português](README.pt-BR.md)

A macro recorder for Windows: it records your mouse and keyboard and plays them back exactly the same way.
Lightweight (a single ~110 KB `.exe`), no installation and no dependencies beyond the .NET Framework 4 that ships with Windows.

## Features

- **F8** record / stop · **F9** play / stop (works even when the window is minimized)
- **Speed** from 0.25x to 100x (default 1x) and **repeat** count (1x up to ∞): slider with − / + buttons, click, drag or mouse wheel
- **Share codes**: every recording can become a `ZT1-…` text; whoever pastes the code gets the same recording (*Paste code* button, Ctrl+V, or drag the text onto the window)
- **Library**: recordings are saved automatically to `Documents\Zeta Task` (`.zdm` files)
- **Make EXE**: creates a standalone executable that plays the macro by itself when opened
- **Compact mode**: a small bar with just record, play, speed and repeat
- Countdown before recording, shorten long pauses, minimize while playing, always on top
- Languages: English, Português, Español
- Multi-monitor and high-DPI support

## How to use

1. Download `ZetaTask.exe` from the [Releases](../../releases) page and run it.
2. Press **F8** (or *Record*), do whatever you want to repeat, then press **F8** again.
3. Pick the speed and repeat count and press **F9** (or *Play*). **F9** stops at any time.

> Mouse positions are absolute screen coordinates. To share a recording, use the same resolution and window layout.
> Recordings with a lot of mouse movement produce long codes; for those, turn off *Record mouse movement* or send the `.zdm` file instead.

## Building

No Visual Studio needed — the C# compiler comes with Windows:

```powershell
powershell -ExecutionPolicy Bypass -File .\src\build.ps1
```

`ZetaTask.exe` is written to the project root. Use `-Output <path>` to write it somewhere else.

## Project layout

| File | Contents |
|---|---|
| `src/Core.cs` | Recording (low-level mouse/keyboard hooks), playback (`SendInput`) and the `.zdm` format |
| `src/ShareCode.cs` | `ZT1-` share codes (varints + Deflate + URL-safe Base64) |
| `src/MainForm.cs` | Main window, library, settings and EXE generation |
| `src/Widgets.cs` | Buttons, sliders, language picker and the paste-code dialog |
| `src/Controls.cs` | Theme, icons and toggle switches |
| `src/Gfx.cs` | Palette, logo and sounds |
| `src/Lang.cs` | UI strings in EN / PT / ES |
