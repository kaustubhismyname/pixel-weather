# Puts a build with a made-up weather code on the phone, measures it, and leaves the source as it was. Usage: weather.sh 65 rain
. mobile/android/tests/phone.sh
F=mobile/android/src/app/pixelweather/Forecast.java; cp $F tests/out/Forecast.keep
sed -i "s/f.codes\[i\] = k.optInt(i, i > 0 ? f.codes\[i - 1\] : 0);/f.codes[i] = $1;/" $F
powershell -NoProfile -File mobile/android/build.ps1 | grep -c 'PixelWeather.apk'; cp tests/out/Forecast.keep $F
$A logcat -c; $A install -r mobile/android/build/PixelWeather.apk | tail -1; sleep 5
$A shell screenrecord --time-limit 4 --bit-rate 20000000 /data/local/tmp/pw.mp4; $A pull /data/local/tmp/pw.mp4 $O/$2.mp4 >/dev/null
$A logcat -d | tr -d '\r' | grep -E 'PixelWeather|app.pixelweather.*Exception' | sed 's/^.\{31\}//' | tail -3
python mobile/android/tests/motion.py $O/$2.mp4 $O/$2.png
