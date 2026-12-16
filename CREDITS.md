# Credits and source

Coastline's Windows launcher, skyline artwork, profile editor, local measurements, component setup and integration are developed in this project. The project also adds a VRAM admission controller, nearby texture policy and scene-first scheduling changes to the native renderer.

The native runtime is derived from [VODKA 0.7.6](https://github.com/skuza-oss/vodka/tree/0f331e0875b1fec4acfb663a098a4d4bd7bc0fdc), by skuza and the upstream contributors, including the LARP projects. We thank them for their work. [Upstream credits and notices](https://github.com/skuza-oss/vodka/blob/0f331e0875b1fec4acfb663a098a4d4bd7bc0fdc/README.md#license-and-credits)

The changes dated December 16–17, 2026 are in [runtime.patch](native/runtime.patch) and [coastline.rs](native/coastline.rs). The launcher's settings catalog comes from the upstream settings schema using [Catalog.rs](Catalog.rs). Component metadata is based on the pinned upstream runtime script and archive. Source builds fetch the pinned revision, check the commit and apply the changes locally. The public launcher invokes the modified native core directly.

Coastline is distributed under [GPL-3.0-or-later](LICENSE). Original notices remain with the upstream source. Third-party software, libraries and separately downloaded support files remain under their respective terms. The project is independent of hardware vendors and game publishers.

[Build instructions](docs/setup.md#build-from-source) · [Upstream source archive](https://github.com/skuza-oss/vodka/archive/0f331e0875b1fec4acfb663a098a4d4bd7bc0fdc.zip)
