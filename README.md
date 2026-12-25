# Ultrawide Main Menu UI (SPT 5.0)

Pins the main menu's bottom bar to the screen edges on ultrawide displays.

Only the bottom bar is changed. Menu screens and other UI are untouched.

**Compatible with:** SPT 5.0.x (EFT 1.3.5, BepInEx 6 / IL2CPP)

## Installation

1. Download the latest release.
2. Extract it into your SPT root folder so the file ends up at:

   ```
   BepInEx/plugins/UltrawideMainMenuUI.dll
   ```

3. Launch the game. The config file is created on first run in `BepInEx/config`.

## Settings

Open the in-game config window (usually **F12**, requires a BepInEx configuration manager) or edit `BepInEx/config/com.vrdoktor.ultrawidemainmenuui.cfg`. Changes apply live.

**Hide Version Text** (off by default) hides the game/SPT version text in the bottom left corner of the main menu.

An advanced **Dump UI Hierarchy** debug option also exists. It is hidden unless "Show advanced settings" is ticked, is off by default, and writes nothing unless you enable it.

## Notes

- Does nothing noticeable on a 16:9 screen, where the bar already fills the width.
- Other mods that rearrange the bottom bar may conflict.

## Building from source

Requirements: Visual Studio 2022+ (or the .NET 10 SDK).

1. Clone the repo.
2. Restore and build in Release. Packages come from the SP-Tushonka NuGet feed configured in `NuGet.Config`. No game install is needed to compile.
3. Output: `bin/Release/net10.0/UltrawideMainMenuUI.dll`.

## License

MIT. See [LICENSE](LICENSE).
