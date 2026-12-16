# Measuring base FPS

The December 16, 2026 runs used the Coastline 1.2 desktop interface and Coastline Core 1.1 on Windows with a Ryzen 7 7435HS, RTX 4050 Laptop GPU (6 GB) and 16 GB RAM. These were short development sessions. The portable release adds first-run setup and interface changes. It has not been independently benchmarked.

| Setting | Speed | Clear |
| --- | --- | --- |
| Render size reported by DLSS | 640 × 368 | 960 × 544 |
| Output | 1280 × 720 | 1920 × 1080 |
| DLSS mode | Performance | Performance |
| Sharpening | RCAS 0.3 | Off |
| Motion blur | Runtime default | Off |
| Base FPS median | 30.6 | 27.0 |
| Lowest interval average | 28.0 | 21.8 |
| Highest interval average | 31.0 | 33.6 |
| Reports retained | 12 | 11 |

Both runs used the Series S profile, adaptive memory, Scene first, async compute, 60 FPS cap, Reflex on, frame generation off, ray reconstruction off, textures one level down, view distance 50%, crowds 40% and traffic 40%.

## What the counter measures

The launcher reads the runtime's base-frame reports, usually about five seconds apart. It discards reports with fewer than 2,500 draws per frame, skips the first two eligible reports, then keeps the latest twelve. The middle value is the median. With an even count it averages the two middle values. The range describes interval averages. Individual frames can be slower.

[Download the retained reports](measurements.csv). Time starts at the first retained report for each session. Memory numbers are the most recent readings paired with each report. The operating system can assign a smaller budget than physical VRAM.

A draw-count filter can still admit cutscenes and reject simple gameplay. The routes were not synchronized. The results do not establish a minimum frame rate, a win over another launcher or the isolated impact of a particular optimization. There was no controlled image-quality capture. A higher internal pixel count alone cannot measure texture clarity in motion.

## Repeat the comparison

1. Fix the save, route, camera, time of day, power mode and driver. Let the same route warm the caches for both tests.
2. Pick a profile. Leave frame generation off. Record render and output sizes separately.
3. Drive or walk the same route for at least a minute. Repeat three times in alternating order and include the slowest stretch.
4. For a memory-policy test, change only **Adaptive memory**. Keep the pipeline setting fixed. For a scheduling test, change only the startup mode.
5. Compare the reported base FPS and frame times. For visual checks, capture the same view and compare fine detail, distant signs and motion at equal output sizes.

The dashboard shows a rolling window. For a long route keep separate readings for each segment. [Share a hardware report](https://github.com/FL1CKfps/Coastline/issues/new?template=performance.yml) without raw logs or private paths.
