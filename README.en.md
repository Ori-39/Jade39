# Jade39

A desktop task list for Windows 11 x64. Tasks stay on your PC. No sign-in is required. The interface is in Simplified Chinese.

[Download the latest release](https://github.com/Ori-39/Jade39/releases/latest) · [中文](README.md)

<img src="assets/screenshots/tasks.png" width="340" alt="Tasks with due dates and completion times">

## Run

Extract the entire Windows ZIP and run `Jade39.exe` beside its three DLLs. The executable is unsigned. Requires .NET Framework 4.8 and [WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/).

- Type a task and press Enter. Click its title to edit or delete it. Click a date to use the calendar, then save.
- Drag tasks within a group. Stars mark priorities without reordering. Checking an item records the completion time. Completed tasks remain until removed.
- Drag the header to move and the lower-right corner to resize. Switch between desktop and always-on-top modes. Settings include opacity and startup at sign-in.
- Right-click the tray icon to hide, restore, reset the window position or quit. Double-click to show the list.

## Storage

Quit the app before backing up or restoring `%LOCALAPPDATA%\Jade39\tasks.json`. The list is stored as plain text. Window bounds are saved in `window.txt`. There is no cloud sync. Due dates are visual labels without notifications.

## Build

Run `.\scripts\build.ps1` in a 64-bit PowerShell session on Windows 11 from the repository root. The script verifies a pinned WebView2 SDK download and compiles with the .NET Framework compiler. Find the executable and ZIP under `dist/`.

[MIT](LICENSE). Microsoft WebView2 components are distributed under their own license and notices included in the ZIP.
