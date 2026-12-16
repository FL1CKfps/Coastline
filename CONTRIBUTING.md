# Contributing to Coastline

A short, repeatable report from a midrange GPU is especially useful. Use the [performance form](https://github.com/FL1CKfps/Coastline/issues/new?template=performance.yml) for measurements or the [bug form](https://github.com/FL1CKfps/Coastline/issues/new?template=bug.yml) for failures.

1. Read the [test method](docs/benchmarks.md). Change one variable and repeat a short route with frame generation off.
2. Include output and render sizes separately. For quality reports, describe what changes in motion, in the distance and up close.
3. Review logs before sharing. Leave out personal paths, full saves, game files, download links, private keys and account details.

For code changes, [build locally](docs/setup.md#build-from-source), run the affected checks and explain which hardware you tested. Keep renderer changes in the native module or the patch against the pinned revision. Attach a launcher screenshot for visible UI changes. Preserve source notices and identify any third-party work.
