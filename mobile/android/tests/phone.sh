# Helpers for trying the app on a phone over USB. Every tap first checks that our own app (or $OK) is in front.
export MSYS_NO_PATHCONV=1 PYTHONIOENCODING=utf8
A=mobile/.sdk/platform-tools/adb.exe; O=tests/out/phone
front() { $A shell dumpsys activity activities | grep -m1 topResumedActivity | sed 's/.* u0 //; s/ .*//' | tr -d '\r'; }
mine() { case "$(front)" in app.pixelweather/*|${OK:-app.pixelweather/}*) ;; *) echo "STOP: in front is $(front)"; exit 1;; esac; }
ui() { $A shell uiautomator dump /data/local/tmp/ui.xml >/dev/null; $A exec-out cat /data/local/tmp/ui.xml > $O/ui.xml; python - "$1" <<'P'
import re,sys
s=open('tests/out/phone/ui.xml',encoding='utf8').read()
for m in re.finditer(r'<node [^>]*?text="([^"]*)"[^>]*?content-desc="([^"]*)"[^>]*?bounds="\[(\d+),(\d+)\]\[(\d+),(\d+)\]"',s):
    t=m[1] or m[2]; b=list(map(int,m.groups()[2:]))
    if t and (not sys.argv[1] or re.search(sys.argv[1],t)): print((b[0]+b[2])//2,(b[1]+b[3])//2,t[:110].replace('\n',' '))
P
}
tap() { mine; local p; p=$(ui "$1" | head -1); [ -z "$p" ] && { echo "not found: $1"; return 1; }; echo "tap: $p"; set -- $p; $A shell input tap $1 $2; }
shot() { $A exec-out screencap -p > $O/$1.png; python -c "
from PIL import Image
i=Image.open('$O/$1.png');i.resize((i.width//2,i.height//2)).save('$O/$1-s.png')"; }
