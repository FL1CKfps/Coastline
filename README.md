# Coastline

[![Installer downloads](https://img.shields.io/github/downloads/FL1CKfps/Coastline/latest/Coastline-Setup.exe?displayAssetName=false&style=flat-square&label=Installer%20downloads&color=24a88b)](https://github.com/FL1CKfps/Coastline/releases/latest/download/Coastline-Setup.exe)
[![Portable downloads](https://img.shields.io/github/downloads/FL1CKfps/Coastline/latest/Coastline-win-x64.zip?displayAssetName=false&style=flat-square&label=Portable%20downloads&color=4581cc)](https://github.com/FL1CKfps/Coastline/releases/latest/download/Coastline-win-x64.zip)
![Approximate README views](https://komarev.com/ghpvc/?username=FL1CKfps-Coastline-117299453&label=README%20views&style=flat-square&color=7b60b4)

**A Windows launcher and Direct3D 12 runtime built for midrange GPUs.** Start with a 6 GB graphics card, pick an image quality target, and see the resolution and base frame rate you actually get.

[**Windows installer**](https://github.com/FL1CKfps/Coastline/releases/latest/download/Coastline-Setup.exe) · [Portable ZIP](https://github.com/FL1CKfps/Coastline/releases/latest/download/Coastline-win-x64.zip) · [Setup](docs/setup.md) · [Measurements](docs/benchmarks.md) · [Report a result](https://github.com/FL1CKfps/Coastline/issues/new?template=performance.yml)

![Coastline showing the Clear profile, adaptive memory enabled and frame generation off](docs/coastline.png)

## What does 1080p cost on a 6 GB laptop?

We measured two profiles on an **RTX 4050 Laptop GPU, Ryzen 7 7435HS and 16 GB RAM**. Both used DLSS Performance with frame generation off. The renderer reported the internal sizes below.

| Profile | Internal render | Output | Median base FPS | Range of reports |
| --- | --- | --- | ---: | ---: |
| **Clear** | 960 × 544 | 1920 × 1080 | **27.0** | 21.8–33.6 |
| **Speed** | 640 × 368 | 1280 × 720 | **30.6** | 28.0–31.0 |

**Clear** starts with 2.22× as many rendered pixels as Speed. It disables sharpening and motion blur. Both profiles target one texture level below full detail. Both use upscaling. The separate **Native** profile targets 1280 × 720 at 1:1 with DLAA and has no published result yet.

These are short rolling medians from one laptop. Scene complexity varied. We saw dips below 30 FPS in both runs. [Read the method and limits](docs/benchmarks.md) or [inspect all 23 retained reports](docs/measurements.csv).

## Start playing

1. Run the **Windows installer** and open Coastline from Start. For the portable edition, extract the ZIP to a writable folder and keep `Coastline.exe` beside the `Engine` folder.
2. Open `Coastline.exe`. Select **Set up files** and review the list of missing components. The first setup needs internet access.
3. Choose **Locate game** and select the executable in your existing compatible installation. Then choose **Launch game**.

Coastline supports one Xbox Series build on Windows. It requires a compatible local installation and hardware. No game, saves or vendor DLLs are included. [Requirements and troubleshooting](docs/setup.md)

## What you can control

- **Adaptive memory** reserves part of a small VRAM budget for buffers in active use. Under moderate pressure, the runtime tries to preserve nearby texture detail. It can still reduce quality under heavy pressure.
- **Scene first** gives current rendering work priority while other pipelines continue in the background. Switch to Lazy, Wait for history or Full library if startup stutters or geometry appears late.
- **Five profiles** keep settings separate. Search 159 graphics and launch controls, compare changes, or import and export a profile. Available options depend on the hardware and installed components.
- **Base FPS and VRAM** appear next to the active render resolution. The launcher keeps local history for each settings combination. Optional frame generation affects displayed smoothness and can add latency.
- **Separate saves** keep Coastline progress apart from other launchers. The default backup policy retains the latest five local save snapshots.

<details>
<summary>See the settings panel</summary>

![Clear settings with shader startup, frame generation and upscaling controls](docs/settings.png)

</details>

## Help test other cards

We'd like to see results from more 6 GB and 8 GB systems. Include the internal and output resolutions, VRAM budget, scene, and base FPS with frame generation off. A repeatable slow section is especially useful. [Contributing](CONTRIBUTING.md) · [Open an issue](https://github.com/FL1CKfps/Coastline/issues/new/choose)

[Build from source](docs/setup.md#build-from-source) · [Runtime origins and credits](CREDITS.md) · [GPL-3.0-or-later](LICENSE) · [Changes](CHANGELOG.md)

Download badges count requests for each Windows package in the latest release. The README view badge counts approximate image loads through Komarev. Caching and bots affect those totals. The app and installer contain no analytics.
