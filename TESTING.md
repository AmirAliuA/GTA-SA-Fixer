# Testing Checklist

## Build Verification
```powershell
dotnet build gtasa-fixer.sln
```

Expected: build succeeds with no errors.

## Manual Smoke Test
1. Launch app.
2. Confirm required libraries are checked and disabled:
   - `Mod Loader`
   - `CLEO4`
   - `GInput`
3. Select at least one optional mod.
4. Click `Install Selected`.
5. Confirm modal lists required + selected optional items.
6. Cancel once to verify safe abort.
7. Re-run and confirm install continues normally.

## Catalog Validation Tests
1. Break `mods.json` syntax intentionally.
2. Start app.
3. Confirm app shows `Invalid mods.json` and exits.
4. Restore valid `mods.json`.

## URL/Archive Handling
1. Use a valid direct archive URL (`.zip`/`.rar`/`.7z`).
2. Verify file downloads to `<game>\mods`.
3. Verify extraction and install complete.
4. Replace one URL with non-archive HTML page.
5. Verify app blocks with unsupported download error.

## Checksum Validation
1. Add `sha256` for one mod entry.
2. Install and verify checksum passes.
3. Change one hash character.
4. Verify checksum mismatch blocks install for that archive.

## Rollback Behavior
1. Start install and force an error mid-way (invalid/corrupt archive or cancellation).
2. Verify partially copied files are not left behind for that failed operation.
3. Verify existing files touched during failed operation are restored.