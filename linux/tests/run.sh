#!/bin/bash
# Runs the widget on a virtual desktop of its own and drives it: run.sh behave|desktop|update [NUMBER]
# Both can run at the same time under different numbers. The pictures it takes are left in tests/out.
cd "$(dirname "$0")/../.."; N="${2:-87}"; T="${PIXELWEATHER_TOOLS:-$HOME/pixelweather-build}"; R="$T/run$N"; mkdir -p "$R/data" "$R/config" tests/out
bash linux/tests/desk.sh start "$N" >/dev/null; export DISPLAY=":$N" XDG_CONFIG_HOME="$R/config"
# Only "update" is told of a newer version, and has a stand-in for the browser.
extra=updates=0; if [ "$1" = update ]; then
  extra="latest=9.9.9 checked=$(date +%s)"; mkdir -p "$R/bin"; : > "$R/opened"
  printf '#!/bin/sh\necho "$1" > "%s"\n' "$R/opened" > "$R/bin/xdg-open"; chmod +x "$R/bin/xdg-open"; export PATH="$R/bin:$PATH"
fi
printf '%s\n' city=Chennai lat=13.09 lon=80.28 x=600 y=100 size=276 locked=0 clock24=0 wallpaper=0 $extra > "$R/data/PixelWeather.ini"
cp bin/linux/PixelWeather "$R/PixelWeather"; "$R/PixelWeather" --data "$R/data" > "$R/out.log" 2>&1 & P=$!
for i in $(seq 50); do xwininfo -name "Pixel Weather" 2>/dev/null | grep -q IsViewable && break; sleep 0.1; done; sleep 1.5
timeout 85 python3 "linux/tests/$1.py" "$R/data" $P; e=$?
kill $P; wait $P 2>/dev/null; grep -v -e Gtk -e '^$' "$R/out.log"; bash linux/tests/desk.sh stop "$N"; exit $e
