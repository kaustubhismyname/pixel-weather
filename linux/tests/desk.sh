#!/bin/bash
# A desktop to test on, away from the user's own: a virtual screen with the openbox window manager.
# desk.sh start | stop [NUMBER]   (the display is :87 unless another number is given)
T="${PIXELWEATHER_TOOLS:-$HOME/pixelweather-build}"; N="${2:-87}"; R="$T/run$N"; mkdir -p "$R"
export LD_LIBRARY_PATH="$T/stub:$T/tools/usr/lib/x86_64-linux-gnu:$T/tools/usr/lib" DISPLAY=":$N"
case "$1" in
start)
  setsid Xvfb ":$N" -screen 0 1600x1000x24 -nolisten tcp >"$R/xvfb.log" 2>&1 & echo $! >"$R/xvfb.pid"
  for i in $(seq 50); do xwininfo -root >/dev/null 2>&1 && break; sleep 0.1; done
  XDG_CONFIG_DIRS="$T/tools/etc/xdg" XDG_DATA_DIRS="$T/tools/usr/share:/usr/share" setsid "$T/tools/usr/bin/openbox" --config-file "$T/tools/etc/xdg/openbox/rc.xml" >"$R/openbox.log" 2>&1 & echo $! >"$R/openbox.pid"
  sleep 0.7; xwininfo -root | grep -E 'Width|Height'; cat "$R/openbox.log";;
stop) for p in openbox xvfb; do [ -f "$R/$p.pid" ] && kill "$(cat "$R/$p.pid")" 2>/dev/null; done;;
esac
exit 0
