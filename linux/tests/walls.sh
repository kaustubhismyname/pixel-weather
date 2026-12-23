#!/bin/bash
# Whether the wallpaper is found on each kind of desktop, by settings files made for the purpose.
P="$1"; A="$(realpath "$2")"; B="$(realpath "$3")"; C=$(mktemp -d); export XDG_CONFIG_HOME="$C/config"; mkdir -p "$XDG_CONFIG_HOME/xfce4/xfconf/xfce-perchannel-xml" "$C/pack/contents/images"
bad=0; is() { got="$(XDG_CURRENT_DESKTOP="$2" "$P" --wallpaper where | tail -n +2)"; if [ "$got" = "$3" ]; then echo "ok    $1"; else echo "WRONG $1: got '$got', wanted '$3'"; bad=1; fi; }
rc="$XDG_CONFIG_HOME/plasma-org.kde.plasma.desktop-appletsrc"
printf '[Containments][1][Wallpaper][org.kde.image][General]\nImage=file://%s\n' "${A// /%20}" > "$rc"; is "KDE, a picture" KDE "$A"
cp "$A" "$C/pack/contents/images/1920x1080.jpg"; cp "$B" "$C/pack/contents/images/400x300.png"; printf 'Image=%s\n' "$C/pack/" > "$rc"
is "KDE, a package of sizes" KDE "$(ls -S "$C/pack/contents/images/"* | tail -1)"
printf '[x]\nColor=32,48,64\n' > "$rc"; is "KDE, a plain colour" KDE "#203040"
printf '<channel><property name="last-image" type="string" value="%s"/></channel>\n' "$B" > "$XDG_CONFIG_HOME/xfce4/xfconf/xfce-perchannel-xml/xfce4-desktop.xml"; is "XFCE" XFCE "$B"
if gsettings list-schemas 2>/dev/null | grep -q org.gnome.desktop.background; then
  export GSETTINGS_BACKEND=keyfile
  gsettings set org.gnome.desktop.background picture-uri "file://${A// /%20}"; gsettings set org.gnome.desktop.background picture-uri-dark "file://$B"
  is "GNOME, light" ubuntu:GNOME "$A"; gsettings set org.gnome.desktop.interface color-scheme prefer-dark; is "GNOME, dark" ubuntu:GNOME "$B"
  gsettings set org.gnome.desktop.background picture-options none; gsettings set org.gnome.desktop.background primary-color '#123456'; is "GNOME, a plain colour" GNOME "#123456"
  gsettings set org.gnome.desktop.interface enable-animations false; [ "$(XDG_CURRENT_DESKTOP=GNOME "$P" --wallpaper where | head -1)" = still ] && echo "ok    animations switched off are noticed" || { echo "WRONG animations"; bad=1; }
else echo "(no GNOME settings on this system to try)"; fi
for f in "$A" "$B"; do "$P" --wallpaper colours "$f" > "$C/c.txt"; echo "colours of $(basename "$f"): $(wc -c < "$C/c.txt") digits"; cp "$C/c.txt" "tests/out/colours-$(basename "$f").txt"; done
"$P" --wallpaper colours /etc/passwd >/dev/null 2>&1 && { echo "WRONG not a picture"; bad=1; } || echo "ok    a file that is no picture is passed over"
exit $bad
