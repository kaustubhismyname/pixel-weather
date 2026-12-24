# Builds build\PixelWeather.apk with Google's command-line tools alone, without Gradle or Android Studio.
$ErrorActionPreference='Stop'; Set-Location $PSScriptRoot
# Google's tools: in ..\.sdk, or wherever PIXELWEATHER_SDK says.
$sdk=if($env:PIXELWEATHER_SDK){ $env:PIXELWEATHER_SDK }else{ (Resolve-Path ..\.sdk).Path }; $bt="$sdk\build-tools\34.0.0"; $jar="$sdk\platforms\android-34\android.jar"
if(-not $env:JAVA_HOME){ throw 'Set JAVA_HOME to a JDK 17' }
$java="$($env:JAVA_HOME.TrimEnd('\'))\bin"
function Step($what){ if($LASTEXITCODE){ throw "$what failed" } }
# The steps in between go to a short path: aapt2 stops at Windows' 260 characters.
$b="$([IO.Path]::GetTempPath())pw-$(Get-Date -Format yyyyMMdd-HHmmss)"; New-Item -ItemType Directory -Force "$b\gen","$b\classes","$b\dex","build" | Out-Null
& "$bt\aapt2.exe" compile --dir res -o "$b\res.zip"; Step 'aapt2 compile'
& "$bt\aapt2.exe" link -I $jar --manifest AndroidManifest.xml -A assets --java "$b\gen" -o "$b\base.apk" "$b\res.zip"; Step 'aapt2 link'
$src=@(Get-ChildItem src -Recurse -Filter *.java | Resolve-Path -Relative) + @(Get-ChildItem "$b\gen" -Recurse -Filter *.java | ForEach-Object { '"' + $_.FullName + '"' }) -replace '\\','/'
$src | Out-File "$b\sources.txt" -Encoding ascii
& "$java\javac.exe" -nowarn -Xlint:-options --release 11 -classpath $jar -d "$b\classes" "@$b\sources.txt"; Step 'javac'
& "$java\jar.exe" cf "$b\classes.jar" -C "$b\classes" .; Step 'jar'
& "$java\java.exe" -cp "$bt\lib\d8.jar" com.android.tools.r8.D8 --release --min-api 26 --lib $jar --output "$b\dex" "$b\classes.jar"; Step 'd8'
Copy-Item "$b\base.apk" "$b\full.apk"; & "$java\jar.exe" uf "$b\full.apk" -C "$b\dex" classes.dex; Step 'adding the code'
& "$bt\zipalign.exe" -f 4 "$b\full.apk" "$b\aligned.apk"; Step 'zipalign'
if($env:PIXELWEATHER_UNSIGNED){ 'Built, but not signed: no APK'; return }
# The key that says updates come from the same maker. Keep it: without it, friends have to uninstall first.
if(-not (Test-Path signing\release.jks)){
  if($env:CI){ throw 'The signing key is missing, and a build server must not make another' }
  New-Item -ItemType Directory -Force signing | Out-Null
  $bytes=New-Object byte[] 24; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
  [IO.File]::WriteAllText("$PSScriptRoot\signing\password.txt",([BitConverter]::ToString($bytes) -replace '-',''))
  $ErrorActionPreference='Continue' # keytool reports its progress as if it were an error
  & "$java\keytool.exe" -genkeypair -keystore signing\release.jks -storepass:file signing\password.txt -keypass:file signing\password.txt -alias pixelweather -keyalg RSA -keysize 2048 -validity 10000 -dname 'CN=Pixel Weather' 2>$null; Step 'keytool'
  $ErrorActionPreference='Stop'
}
& "$java\java.exe" -jar "$bt\lib\apksigner.jar" sign --ks signing\release.jks --ks-pass file:signing\password.txt --out build\PixelWeather.apk "$b\aligned.apk"; Step 'signing'
& "$java\java.exe" -jar "$bt\lib\apksigner.jar" verify --min-sdk-version 26 build\PixelWeather.apk; Step 'verifying'
Get-Item build\PixelWeather.apk | Select-Object Name,Length
