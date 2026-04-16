# GTA San Andreas Fixer
A simple tool to fix and modernize the original **GTA San Andreas (2004 PC)** without turning it into a modded mess.

It installs the essential fixes automatically and lets you add optional improvements safely.

## What It Does
- Installs required base components:
  - Mod Loader
  - CLEO4
  - GInput
- Downloads and installs popular fixes for:
  - Stability (crash fixes, limits, etc.)
  - Widescreen + modern resolution support
  - Visual improvements (while keeping the original style)
- Automatically:
  - Detects your game folder
  - Extracts mod archives
  - Installs them in the correct locations
  - Avoids overwriting core game files (uses modloader when possible)

## Screenshots
### Main Window
![Main Window](screenshots/main.png)

### Confirm Install Dialog
![Confirm Install Dialog](screenshots/confirming-install.png)

### Installed State
![Installed State](screenshots/installed.png)

### Credits Window
![Credits Window](screenshots/credits.png)

## Requirements
- Windows 10/11
- .NET 8 SDK (for building from source)
- A valid GTA San Andreas (2004 PC) install folder containing `gta_sa.exe`

## How To Use
1. Start the app.
2. Set your game folder with `Browse...` or `Autolocate`.
3. Keep required libraries enabled (auto-selected by design).
4. Select optional mods.
5. Click `Install Selected`, review confirmation, and continue.
6. Check status/log output for progress and completion.

## Troubleshooting
- If startup says `Invalid mods.json`, fix JSON syntax and required entries.
- If a download fails, confirm the URL is a direct archive link.
- If checksum fails, update the catalog hash to the new trusted release hash.
- If install fails, retry as Administrator if your game folder is protected.

## Developer Notes
- Main app UI and flow: `gtasa-fixer/MainForm.cs`
- Install logic: `gtasa-fixer/ModInstaller.cs`
- Catalog schema/validation: `gtasa-fixer/ModCatalog.cs`
- Archive extraction: `gtasa-fixer/ArchiveExtractor.cs`

See also:
- `TESTING.md`
- `THIRD_PARTY_NOTICES.md`
