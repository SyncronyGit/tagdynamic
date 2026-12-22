<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./dark.png">
  <source media="(prefers-color-scheme: light)" srcset="./light.png">
  <img src="./light.png" alt="tag Dynamic Island for Windows">
</picture>

<p align="center">
  <a href="https://github.com/summersalestart/tagdynamic/releases">
    <img src="https://img.shields.io/github/downloads/summersalestart/tagdynamic/total?style=for-the-badge&label=Downloads" alt="Downloads">
  </a>
  <a href="https://github.com/summersalestart/tagdynamic/releases">
    <img src="https://img.shields.io/github/v/release/summersalestart/tagdynamic?style=for-the-badge&label=Releases" alt="Releases">
  </a>
</p>

## Using the island

Run `DynIsland.exe` on Windows 10 (build 19041 or later) or Windows 11. The island starts hidden. Press **Ctrl+Shift+D** or right-click the **tag** tray icon and choose **Show/Hide Island**. Hover to keep the island open. It hides five seconds after the pointer leaves.

- Hover over the idle island to change the clock, weather, notifications, size and opacity. During playback, use the gear on the music card.
- Right-click the tray icon and choose **Timer** to start a countdown. The menu shows the remaining time and lets you pause, resume or cancel. Paused timers survive restarts. A running timer keeps its original deadline. If it expires while the app is closed, it clears silently on the next launch.
- **Start with Windows** controls the current user's startup entry. New installations leave it off. If you move the app, turn it off and back on to update the path.

Settings live in `%APPDATA%\DynIsland\settings.json`. Weather uses IP-based approximate location via ip-api.com over HTTP by default, then requests the forecast from [Open-Meteo](https://open-meteo.com/). Switching weather off cancels lookups. Switching notifications off stops the Windows notification watchers. The timer alarm works independently of those watchers.

## Build and test

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), then run

```sh
dotnet build DynIsland.csproj -c Release
dotnet test tests/DynIsland.Tests.csproj -c Release
```

The timer and weather tests also run on Linux. The WPF interface requires Windows. To create a portable x64 Windows folder with the runtime included, run

```sh
dotnet publish DynIsland.csproj -c Release -r win-x64 --self-contained true
```

Keep the files in the `publish` directory together and launch `DynIsland.exe`.
