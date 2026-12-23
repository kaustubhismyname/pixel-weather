# Pixel Weather for Windows

A small pixel world on your desktop that shows the time and the weather where you are. The sun, the light, the clouds, the rain and every colour follow the real hour and the real forecast.

![Four hours of weather](docs/screenshot.png)

One file of about 200 KB. No browser inside, nothing to install.

## Start

1. Download `PixelWeather.zip` and **unzip it** (right-click, *Extract All*) into a folder you will keep, such as `Documents\PixelWeather`.
2. Double-click `PixelWeather.exe`.
3. Type your city, press Enter, pick it from the list, and press OK.

**"Windows protected your PC"?** The program is not signed, because a certificate costs money every year. Choose *More info*, then *Run anyway*, if you trust where you got it. A PC with *Smart App Control* turned on may refuse it completely. You can also build it yourself, see below.

It needs Windows 10 or 11 with .NET Framework 4.8, which is part of Windows 11 and of up-to-date Windows 10.

## Use

- **Move it:** drag the picture.
- **Resize it:** drag an edge or a corner. It leans towards 276, 552 and 828 px, which are the sharpest.
- **Look through the day:** drag along the bars at the bottom. Click the sky to return to now.
- **It shows:** the city, the weather, the day's high and low, the date, and one line of what matters now, such as "Rain at 4 pm", "Feels like" or the next sunrise. The moon has its real phase.
- **Its colours follow your wallpaper:** nights, mornings, sunsets, rain and snow take on its hues, and change when it does. Turn off *Match my wallpaper* in the right-click menu for the original colours. A moving wallpaper from another program is not seen; it goes by the one set in Windows.
- **Everything else:** right-click. Sizes, temperature or time as the big numbers, °C or °F, 12 (with am/pm) or 24 hours, city, always on top, lock, animation, start with Windows, exit.
- **Lost it?** Start `PixelWeather.exe` again and it comes to the front.

**To remove it:** turn off *Start with Windows* in the menu, choose *Exit*, and delete the folder.

## How light it is

Measured over ten minutes on a laptop with an i5-13450HX (16 threads), while also being dragged about now and then:

- **Memory:** 25 to 31 MB, and steady.
- **Processor:** 0.2% of the whole in clear weather, 0.4% in rain, and practically none while covered.
- **Graphics card:** Windows lists no use by the widget itself. Windows does a little work to put it on the screen, too little to tell apart from the rest.

It draws 12 frames a second (24 in rain), and nothing at all while other windows cover it, the PC is locked or the screen is off. Battery saver halves the rate. *Animation* in the menu turns the movement off.

## Privacy

It sends the name you search for, and your city's position rounded to about a kilometre, to [Open-Meteo](https://open-meteo.com) for the forecast, once an hour. There is no account, no tracking and no other connection. The wallpaper is only looked at on your PC. Settings stay in the program's own folder.

## Build it yourself

Double-click `build.bat`. It uses the C# compiler that is already part of Windows.

`tests/README.md` tells how the picture is checked, cell by cell, against the original (without a wallpaper's colours).

## Credits

See [NOTICE.md](NOTICE.md). The picture is chatcn's [Pixel weather](https://chatcn.dev/docs/components/pixel-weather). This is an unofficial port, not made or endorsed by chatcn.
