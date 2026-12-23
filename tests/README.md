# Tests

The original source is not kept here, as it is chatcn's to share. To compare with it, save the `content` of

- https://chatcn.dev/r/base/chatcn-pixel-weather.json as `reference/chatcn-pixel-weather.ts`
- https://chatcn.dev/r/pixel-weather.json as `reference/pixel-weather.tsx`

- `make-golden.mjs` draws 952 frames with the original (`node --experimental-strip-types tests/make-golden.mjs`).
- `Walls.cs` draws the card in the colours of any wallpapers given to it, to look at.
- `FactsTest.cs` checks the moon's phase and the line of what matters now.
- `Golden.cs` draws the same frames with the port and compares every cell, colour and label.
- `Even.cs` checks that no cell is wider than another at 121 sizes.
- `Shots.cs` draws PNG files at several sizes and times one frame. `Net.cs` tries the city search and failures.
- `behave-*.ps1` and `soak.ps1` drive a running widget and log its memory, CPU and GPU.
- `MakeIcon.cs` draws the icon.

`tests/build.ps1` builds them all.

## Linux

`linux/build.sh tests` builds `bin/linux/Tests`, which draws the same frames and checks the same facts. It also compares text and whole cards with what Windows drew: run `bin/Letters.exe` and `bin/Cards.exe` on Windows first.

`linux/tests/run.sh behave 87` and `linux/tests/run.sh desktop 88` drive the widget with a simulated mouse and keyboard, each on a virtual desktop of its own. They need Xvfb, openbox and xdotool. `walls.sh` tries the wallpaper settings of several desktops.
