# Set up Coastline

## Windows download

Use the [Windows installer](https://github.com/FL1CKfps/Coastline/releases/download/v1.2.0-preview.1/Coastline-Setup-1.2.0.exe) for a Start menu shortcut and an uninstall entry. It installs for the current user under `%LOCALAPPDATA%\Programs\Coastline`. Alternatively, extract the [Windows x64 ZIP](https://github.com/FL1CKfps/Coastline/releases/download/v1.2.0-preview.1/Coastline-1.2.0-win-x64.zip) into a new writable folder. The source archives are for developers.

- Windows 10 or 11 x64 with .NET Framework 4.8 and an x86-64-v3 CPU with AVX2.
- A Direct3D 12 driver with enhanced barriers, Shader Model 6.6, Resource Binding Tier 3, 32-lane waves and hardware ray tracing. The defaults target RTX laptops. Other configurations need testing.
- An existing, compatible Xbox Series installation with `game_scarlett_master.exe` and `common.rpf` in the same directory. Use files you have permission to use.

Open Coastline from Start or run `Coastline.exe`. Click **Set up files** and review the components. The launcher fetches the Direct3D Agility SDK, SDL3, DLSS, Streamline and the upstream shader set. It checks downloaded archives and files against the [embedded SHA-256 list](../ui/components.txt). Only the specified files are installed. The first setup may download several hundred MB.

After setup select **Locate game**, pick the executable, then **Launch game**. The first selection only records the location. You can adjust the settings before launch.

## Pick a profile

| Profile | Output | Rendering | Texture target |
| --- | --- | --- | --- |
| Clear | 1080p | DLSS Performance, sharpening off | One level down |
| Speed | 720p | DLSS Performance, RCAS 0.3 | One level down |
| Native | 720p | DLAA, 1:1 target | One level down |
| Balanced | 720p | DLSS Quality | One level down |
| Detail | 936p | DLSS Balanced | Full |

**Settings → Quick tuning** controls pipeline startup, output size, upscaling, frame generation and scene density. Frame generation starts off. Choose 2× on supported hardware or review optional dependencies before enabling 3× or 4×. Experimental extensions can affect stability or introduce artifacts. The preview uses an optional third-party module for higher DLSS multipliers. Some settings need a restart.

**Scene first** allows pending pipelines to compile in the background after the initial render phases are ready. A cold cache can still cause pauses. **Lazy** uses selective preloading. **Wait for history** also queues prior draws. **Full library** waits for the broader queue and may take a long time.

## Troubleshooting

- **Build guide appears in place of Launch.** Extract the complete Windows ZIP. Check that `Engine\CoastlineCore.exe` is beside the launcher in its Engine subfolder.
- **Setup interrupted.** Select **Set up files** again. Completed files are retained. An interrupted download restarts for that component. For a hash mismatch, retry from a clean directory and report persistent failures.
- **Performance drops after a few minutes.** Compare the memory reading with the Windows budget. Try Speed with frame generation off and report the internal resolution and budget.
- **Geometry appears late.** Try Wait for history. Measure once the cache is warm.
- **No previous save.** Coastline keeps separate data at `%LOCALAPPDATA%\Coastline`. It does not migrate saves from other launchers. Its own backups are under `backups`. Close the runtime before restoring any file.

Profiles, bindings, caches, logs and save backups remain on the PC. Review excerpts before sharing them. The portable app can be removed by deleting its extracted folder once it is closed. That leaves the separate local progress directory in place.

## Build from source

Use PowerShell 7 in an x64 Visual Studio developer environment with Git, Rust 1.98.1 MSVC, the C++ build tools, Windows SDK, x64 DirectX Shader Compiler and .NET Framework 4.8. Use a short directory path. Set `DXC` if the compiler is outside the SDK.

```powershell
git clone https://github.com/FL1CKfps/Coastline.git
Set-Location Coastline
.\Build.ps1
```

Open `out\Coastline.exe`. The normal first-run setup can supply missing components. Alternatively, `.\Build.ps1 -InstallComponents` stages the default vendor components using the pinned upstream helper. Use `.\BuildUI.ps1` and `.\out\CoastlineTest.exe --check-ui` for an offline UI test with no game or runtime.

The native build uses the GPL source revision pinned in `Prepare.ps1`. It checks the revision and applies `native/runtime.patch` and `native/coastline.rs` in a dedicated checkout. Preserve local changes before switching revisions. To run the focused native tests after preparing the sources, enter `runtime` and run the following.

```powershell
cargo test --locked --lib -p larp-gpu -- 'cardmem::' 'pipeline::make::' 'shadow::tests::' 'host::tests::'
```

Both packages ship the GUI and native executable. The source build compiles local replacements from the pinned sources. The packaged app downloads the corresponding upstream release shader set during setup. Compiler output can differ. [Source origin and credits](../CREDITS.md)

To create the ZIP and installer after building, run `.\Package.ps1` with NSIS 3.12 on PATH. For release builds, work in a neutral folder outside user profiles. The packager rejects embedded Windows user paths. Run `.\VerifyReports.ps1` to check the published summary against the CSV.
