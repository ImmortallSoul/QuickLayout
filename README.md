# QuickLayout

[**Русский**](./README.ru.md) | [**Українська**](./README.uk.md)

Automatic correction of text typed in the wrong keyboard layout (EN/RU/UK) for Windows.

For example: `ghbdtn ` → `привет `, `руддщ ` → `hello `. Works in the system tray, intercepts input in real time and replaces the word immediately after pressing Space.

## Features

- **Auto-correction after Space** — detects that a word was typed in the wrong layout and replaces it without requiring extra user actions.
- **Three languages supported** — English (`0x409`), Russian (`0x419`), Ukrainian (`0x422`). Switching EN ↔ RU ↔ UK.
- **Manual field conversion** — hotkey combination (default `Ctrl + Shift`) translates the entire text in the active input field.
- **YouTube Music mode** — separate processing of Chrome search field with `AutomationId=input`.
- **Email** — `Shift + 2` in Cyrillic layout is replaced with `@` (`user.name42"` → `user.name42@`).
- **Ukrainian hints** — replacements `ы` → `і`, `ны` → `ні`, `э` → `є` and others when working in Russian layout.
- **Exclusions** — does not work in games, IDEs (VS Code, IntelliJ, PyCharm, etc.), fullscreen windows, and password fields. `OpenCode` and `YouTube Music` are explicitly allowed.
- **Tray** — pause, autostart with Windows, hotkey selection, test field.
- **Local operation** — nothing is sent over the network, text is not logged, passwords are not touched.

## How it works

1. On Space press, the program reads up to 26 characters before the caret via UI Automation (`TextPattern`).
2. The word is compared against frequency dictionaries (~872k entries for three languages).
3. If a suitable word on another layout is found, Backspace is sent for the original tail, corrected text is typed, and a keyboard layout change is requested in the window (`WM_INPUTLANGCHANGEREQUEST`).
4. Before input, focus, text, and request validity are rechecked — input is not corrupted during fast window switching.

## Exclusions (does not correct in)

- **IDEs and editors:** VS Code, VSCodium, Cursor, Windsurf, Visual Studio, Rider, IntelliJ, PyCharm, WebStorm, Sublime Text, Notepad++, Zed, Eclipse, NetBeans, Fleet, etc.
- **Games:** Minecraft, Roblox, CS2, Dota 2, League of Legends, GTA 5, Overwatch, World of Warcraft, Hearthstone, Rust, Apex Legends, Escape from Tarkov, Warframe, Genshin Impact, Cyberpunk 2077, Elden Ring, Terraria, Stardew Valley and many others.
- Fullscreen windows, password fields (`IsPassword`).
- `opencode-desktop` and `YouTube Music` are explicitly allowed.

## Settings

Settings panel opens with left click on the tray icon:

- Pause / resume
- Enable/disable Ukrainian hints
- Hotkey selection for manual switching: `Ctrl + Shift`, `Alt + Shift`, `Ctrl + Alt`, `Disabled`
- Test field for checking input
- Autostart with Windows (registry `HKCU\...Run`)

Settings are stored in `%LOCALAPPDATA%\QuickLayout\`:
- `shortcut.txt` — selected hotkey combination
- `disable-uk-hints` — if this file exists, Ukrainian hints are disabled

## Installation

1. Build the project: `dotnet publish QuickLayout.csproj -c Release -o .\staging`
2. Run `--test` and `--ui-test` on the built version (must return code `0`).
3. Copy `staging\QuickLayout.*` to `app\` (only executable files and metadata, do not touch `custom.txt`).
4. Run `app\QuickLayout.exe`.

For convenient installation, use `Update.ps1` script:
```powershell
powershell.exe -NoProfile -NonInteractive -File "C:\Users\Roman\QuickLayout\Update.ps1"
```

The script itself builds, tests, backs up `app\`, installs new files, verifies SHA-256 and launches the application.

## Build

Requires .NET SDK 10.0.401 and .NET Desktop Runtime.

```powershell
dotnet publish .\QuickLayout.csproj -c Release -o .\staging
```

## Testing

```powershell
# Built-in checks (must return code 0)
staging\QuickLayout.exe --test
app\QuickLayout.exe --test

# Interface test (must return code 0)
staging\QuickLayout.exe --ui-test
app\QuickLayout.exe --ui-test

# Input test (requires focus, run separately)
staging\QuickLayout.exe --typing-test
```

## Security and privacy

- Input text is **not logged**, passwords, addresses and personal data are not recorded.
- `app\Data\custom.txt` — user's personal dictionary. The program does not overwrite it during updates.
- For diagnostics only synthetic examples are used, not real user input.

## Project structure

| File / folder | Purpose |
|--------------|------------|
| `QuickLayout.csproj` | C#, `net10.0-windows`, x64, WinExe, WinForms + WPF |
| `Program.cs` | Entry point, tray, hooks, queue, checks, auto-correction |
| `Words.cs` | Dictionaries, keyboard tables, language selection, correction, commas |
| `Native.cs` | Win32 API: hooks, keyboard layouts, text input |
| `Exclusions.cs` | Exclusions for games, IDEs and other applications |
| `ManualShortcut.cs` | Hotkey combination for manual switching |
| `Dashboard.cs` | Tray settings panel |
| `Tests.cs` | Built-in regression tests |
| `Update.ps1` | Build, tests, installation and launch |
| `Data/*.txt` | Frequency dictionaries (`en`, `ru`, `uk`, `extra`, `tech`, `custom`) |
| `app/` | Installed working version |
| `staging/` | Intermediate publication for testing |
| `AGENTS.md` | Rules for agents (secondary document) |
| `PROJECT_CONTEXT.md` | Main project description and change history |

## For agents and developers

When making code changes:
1. Read `PROJECT_CONTEXT.md` and `AGENTS.md`.
2. Make changes, add a regression test in `Tests.cs`.
3. Build in `staging`, run `--test` and `--ui-test`.
4. Install via `Update.ps1`, check PID and `Responding=True`.
5. Update `PROJECT_CONTEXT.md` in the same task.

---

License: local project, no fixed version in Git. Before major changes, save sources and binaries separately.
