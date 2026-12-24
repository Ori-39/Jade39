# Jade39

A desktop task list for Windows 11 x64. Tasks stay on your PC. No sign-in is required. The interface is in Simplified Chinese.

[Download the latest release](https://github.com/Ori-39/Jade39/releases/latest) · [中文](README.md)

<img src="assets/screenshots/tasks.png" width="340" alt="Starred tasks and completion times">

## Run

Extract the entire Windows ZIP and run `Jade39.exe` beside its three DLLs. The executable is unsigned. Requires .NET Framework 4.8 and [WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/).

- Type a task and press Enter. Click its title to edit or delete it. Click a date to use the calendar, then save.
- Start a task with a date such as `明天` (tomorrow) or `下周三` (next Wednesday). Prefix it with `!` or `！` to star it. Dismiss a preview chip to keep its text. Parsing runs locally.
- Click a group heading to collapse it. Drag within a group to reorder. The star filter keeps unlisted tasks in place. Hover over a truncated title to read it.
- Completed tasks move to history the next day. Click the clock beside the completed group to review or restore them. Progress counts pending tasks and today's completions.
- Undo a deletion from the five-second prompt or press `Ctrl + Z` in the list. The app remembers up to 20 deletions per session.
- Drag the header to move and the lower-right corner to resize. Switch between desktop and always-on-top modes. Settings include automatic wallpaper colors, transparency and startup at sign-in.
- Right-click the tray icon to hide or show the list, or quit. Double-click to show the list.

## Storage

Quit the app before backing up or restoring `%LOCALAPPDATA%\Jade39\tasks.json`. The list is stored as plain text. Window bounds are saved in `window.txt`. There is no cloud sync. Due dates are visual labels without notifications.

## Build

Run `.\scripts\build.ps1` in a 64-bit PowerShell session on Windows 11 from the repository root. The script verifies a pinned WebView2 SDK download and compiles with the .NET Framework compiler. Find the executable and ZIP under `dist/`.

[MIT](LICENSE). Microsoft WebView2 components are distributed under their own license and notices included in the ZIP.
