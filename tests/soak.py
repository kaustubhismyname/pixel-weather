# Writes test profiles with made-up forecasts, so that it is about noon in clear weather or in heavy rain.
import json, datetime, os
now = datetime.datetime.now(datetime.timezone.utc)
off = int(((12.2 - (now.hour + now.minute / 60)) % 24) * 3600)
if off > 14 * 3600: off -= 86400
start = (now + datetime.timedelta(seconds=off)).date()
days = [str(start + datetime.timedelta(days=i)) for i in range(3)]
def profile(name, code, **ini):
    d = f"tests/out/soak-{name}"; os.makedirs(d, exist_ok=True)
    times = [f"{q}T{h:02}:00" for q in days for h in range(24)]
    body = {"utc_offset_seconds": off, "hourly": {"time": times, "temperature_2m": [round(18 + 6 * ((h % 24) / 24), 1) for h in range(72)], "weather_code": [code] * 72},
            "daily": {"time": days, "sunrise": [f"{q}T06:10" for q in days], "sunset": [f"{q}T18:20" for q in days]}}
    open(d + "/forecast.json", "w", newline="\n").write("0 0\n" + json.dumps(body))
    s = dict(city=name.title(), lat=0, lon=0, fahrenheit=0, clock24=0, bigtime=0, ontop=1, locked=0, animate=1, size=414); s.update(ini)
    open(d + "/PixelWeather.ini", "w").write("".join(f"{k}={v}\n" for k, v in s.items()))
profile("clear", 0, x=1440, y=40)
profile("rain", 65, x=-1500, y=120)
profile("covered", 0, x=700, y=300, ontop=0)
