# Tests

The original source of the scene is not kept here. To compare with it, save the component linked in `NOTICE.md` as `reference/scene.ts` (the scene) and `reference/pixel-weather.tsx` (the component).

- `make-golden.mjs` draws 952 frames with the original (`node --experimental-strip-types tests/make-golden.mjs`).
- `Walls.cs` draws the card in the colours of any wallpapers given to it, to look at.
- `FactsTest.cs` checks the moon's phase, the line of what matters now, and the sun near the poles.
- `Golden.cs` draws the same frames with the port and compares every cell, colour and label.
- `Even.cs` checks that no cell is wider than another at 121 sizes.
- `Shots.cs` draws PNG files at several sizes and times one frame. `Net.cs` tries the city search and failures.
- `behave-*.ps1` and `soak.ps1` drive a running widget and log its memory, CPU and GPU.
- `Under.cs` imitates a PC whose desktop rises when it is clicked, and checks that the widget stays in view: `bin/Under.exe WIDGET.exe DATA-FOLDER`.
- `MakeIcon.cs` draws the icon.

`tests/build.ps1` builds them all.

On every push and pull request, `.github/workflows/build.yml` builds the Windows and Linux programs, runs `FactsTest` in C# and Java, and checks that `port.py` still gives the Java that is kept here.

## Linux

`linux/build.sh tests` builds `bin/linux/Tests`, which draws the same frames and checks the same facts. It also compares text and whole cards with what Windows drew: run `bin/Letters.exe` and `bin/Cards.exe` on Windows first.

`linux/tests/run.sh behave 87` and `linux/tests/run.sh desktop 88` drive the widget with a simulated mouse and keyboard, each on a virtual desktop of its own. They need Xvfb, openbox and xdotool. `walls.sh` tries the wallpaper settings of several desktops.
