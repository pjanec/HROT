# Pack a portable "HROT editor + SimNetGateway + Unreal player station" bundle for ONE scenario (default: Stechovice battle), runnable on
# another Windows PC with nothing installed. One folder + one zip:
#   powershell -File scripts/unreal/hrot_pack_bundle.ps1 [-Name hrot-stechovice] [-Client D:\Work\HrotIG\1.2] [-Terrain Stechovice]
#                                                       [-Scenario showcases/stechovice-battle] [-Out D:\Work\HrotBundle] [-NoZip]
# Inputs (built beforehand - this script only COLLECTS):
#   - HROT-live Release build (Hrot.ClusterRunner bin) with the gateway packaged into bin\extensions\simnetgateway
#     (gateway checkout: HROT_ROOT=<HROT-live> bash scripts/package-extension.sh <bin>\extensions\simnetgateway)
#   - the packaged Unreal client release (scripts/unreal/hrot_package_client.ps1) with the terrain package cooked into it
#     (scripts/unreal/hrot_package_terrain.ps1 -Terrain <T> -Release <R> -Client <client>)
#   - HROT-live data\shared (scenarios, assets, macros, recipes, training) - recordings and node staging are NOT copied
#   - the .NET 8 runtime of THIS machine (copied as a private runtime, so the target needs no .NET install)
# Never copied: the Unreal project's Config\DefaultCrypto.ini (the key is compiled into the client), recordings, logs.
param([string]$Name = "hrot-stechovice", [string]$HrotLive = "D:\Work\HROT-live", [string]$Client = "D:\Work\HrotIG\1.2",
      [string]$Terrain = "Stechovice", [string]$Scenario = "showcases/stechovice-battle", [string]$Out = "D:\Work\HrotBundle",
      [string]$DotnetRoot = "C:\Program Files\dotnet", [string]$Engine = "C:\UE_5.8\UE_5.8", [switch]$NoZip)
$ErrorActionPreference = "Stop"
[System.Threading.Thread]::CurrentThread.CurrentCulture = [System.Globalization.CultureInfo]::InvariantCulture   # no decimal commas (R-4221)
$bin = "$HrotLive\Hrot\Runner\Hrot.ClusterRunner\bin\Release\net8.0"
$B = Join-Path $Out $Name
function Need($p, $why) { if (-not (Test-Path $p)) { throw "missing: $p ($why)" } }
Need "$bin\Hrot.ClusterRunner.dll" "build HROT-live Release first"
Need "$bin\extensions\simnetgateway\SimNetGateway.HrotHost.dll" "package the gateway into the HROT bin first"
Need "$Client\Windows\HrotUnreal.exe" "package the Unreal client first (hrot_package_client.ps1)"
Need "$Client\Windows\HrotUnreal\Terrains\$Terrain" "cook the terrain package first (hrot_package_terrain.ps1 -Terrain $Terrain)"
Need "$HrotLive\data\shared\scenarios\$Scenario\scenario.json" "the scenario"
$fx = Get-ChildItem "$DotnetRoot\shared\Microsoft.NETCore.App" -Directory | ? { $_.Name -like "8.*" } | Sort-Object { [version]$_.Name } | Select-Object -Last 1
if (-not $fx) { throw "no .NET 8 runtime under $DotnetRoot" }
$hostfxr = "$DotnetRoot\host\fxr\$($fx.Name)"
Need $hostfxr "the .NET host resolver matching runtime $($fx.Name)"

if (Test-Path $B) { Remove-Item -Recurse -Force $B }
New-Item -ItemType Directory -Force $B | Out-Null
function Copy-Tree($from, $to, [string[]]$xd = @(), [string[]]$xf = @()) {
  $a = @($from, $to, "/E", "/NFL", "/NDL", "/NJH", "/NJS", "/NP", "/MT:16", "/R:1", "/W:1")
  if ($xd) { $a += "/XD"; $a += $xd }
  if ($xf) { $a += "/XF"; $a += $xf }
  & robocopy @a | Out-Null
  if ($LASTEXITCODE -ge 8) { throw "robocopy $from -> $to failed ($LASTEXITCODE)" }
}

"== HROT editor + gateway extension"
Copy-Tree $bin "$B\hrot" -xd @("logs") -xf @("*.log")
"== private .NET runtime $($fx.Name)"
New-Item -ItemType Directory -Force "$B\dotnet" | Out-Null
Copy-Item "$DotnetRoot\dotnet.exe" "$B\dotnet\dotnet.exe"
Copy-Tree $hostfxr "$B\dotnet\host\fxr\$($fx.Name)"
Copy-Tree $fx.FullName "$B\dotnet\shared\Microsoft.NETCore.App\$($fx.Name)"
"== HROT data (shared content only)"
foreach ($d in "scenarios", "assets", "macros", "recipes", "training") {
  if (Test-Path "$HrotLive\data\shared\$d") { Copy-Tree "$HrotLive\data\shared\$d" "$B\data\shared\$d" }
}
"== Unreal player station (terrain $Terrain only)"
$others = @(Get-ChildItem "$Client\Windows\HrotUnreal\Terrains" -Directory | ? { $_.Name -ne $Terrain } | % { $_.FullName })
Copy-Tree "$Client\Windows" "$B\unreal" -xd (@("$Client\Windows\HrotUnreal\Saved") + $others) -xf @("Manifest_*.txt")
"== prerequisites"
New-Item -ItemType Directory -Force "$B\prereqs" | Out-Null
if (Test-Path "$Engine\Engine\Extras\Redist\en-us\vc_redist.x64.exe") { Copy-Item "$Engine\Engine\Extras\Redist\en-us\vc_redist.x64.exe" "$B\prereqs\" }

"== config + launchers"
New-Item -ItemType Directory -Force "$B\config" | Out-Null
'{ "dps": { "domain": 5, "partition": "ig-live" } }' | Set-Content -Encoding ascii "$B\config\simnetgateway.json"
$crlf = "`r`n"
$env1 = @('@echo off', 'setlocal', 'set "ROOT=%~dp0"',
  'rem HROT keeps its data (scenarios, recordings) under data\ beside this file',
  'set "FDP_STAGING_ROOT=%ROOT%data"', 'set "SIMNETGATEWAY_CONFIG=%ROOT%config\simnetgateway.json"',
  'if "%HROT_DEBUG_API_PORT%"=="" set "HROT_DEBUG_API_PORT=8111"', 'set "DOTNET_ROOT=%ROOT%dotnet"', 'set "DOTNET_MULTILEVEL_LOOKUP=0"')
($env1 + @('cd /d "%ROOT%hrot"', 'echo Starting the HROT editor (debug API on http://localhost:%HROT_DEBUG_API_PORT%) ...',
  '"%ROOT%dotnet\dotnet.exe" "%ROOT%hrot\Hrot.ClusterRunner.dll" --mode editor --domain 7') -join $crlf) |
  Set-Content -Encoding ascii "$B\1-start-hrot.bat"
$api = 'http://localhost:%HROT_DEBUG_API_PORT%'
(@('@echo off', 'setlocal', 'if "%HROT_DEBUG_API_PORT%"=="" set "HROT_DEBUG_API_PORT=8111"', "set `"SCN=%~1`"", "if `"%SCN%`"==`"`" set `"SCN=$Scenario`"",
  'echo Loading %SCN% as a LIVE exercise (it is recorded) - this takes a minute on a large terrain ...',
  ":retry", "curl.exe -s --noproxy * -X POST $api/scenario/load/live -H `"Content-Type: application/json`" -d `"{\`"name\`":\`"%SCN%\`",\`"waitForReady\`":true}`" -m 600 > `"%TEMP%\hrot-load.json`"",
  'findstr /c:"\"ok\":true" "%TEMP%\hrot-load.json" >nul || (type "%TEMP%\hrot-load.json" & echo. & echo not loaded yet - retrying in 5 s & timeout /t 5 >nul & goto retry)',
  "curl.exe -s --noproxy * $api/status", 'echo.', 'echo Loaded. Start the Unreal station (3-start-unreal.bat), then press Play in HROT (or run 4-play.bat).') -join $crlf) |
  Set-Content -Encoding ascii "$B\2-load-scenario.bat"
(@('@echo off', 'set "ROOT=%~dp0"', 'rem DPS domain / partition must match config\simnetgateway.json',
  'start "" "%ROOT%unreal\HrotUnreal.exe" -windowed -ResX=1920 -ResY=1080 -HrotDpsDomain=5 -HrotDpsPartition=ig-live %*') -join $crlf) |
  Set-Content -Encoding ascii "$B\3-start-unreal.bat"
(@('@echo off', 'if "%HROT_DEBUG_API_PORT%"=="" set "HROT_DEBUG_API_PORT=8111"',
  "curl.exe -s --noproxy * -X POST $api/sim/play -H `"Content-Type: application/json`" -d `"{}`"", 'echo.') -join $crlf) |
  Set-Content -Encoding ascii "$B\4-play.bat"

"== README"
$hrotSha = (git -C $HrotLive rev-parse --short=10 HEAD)
$gwInfo = (Get-Item "$bin\extensions\simnetgateway\SimNetGateway.HrotHost.dll").VersionInfo.ProductVersion
$readme = Get-Content -Raw -Encoding UTF8 "$(Split-Path $MyInvocation.MyCommand.Path)\hrot_pack_bundle_README.md"
$readme = $readme.Replace("{{NAME}}", $Name).Replace("{{SCENARIO}}", $Scenario).Replace("{{TERRAIN}}", $Terrain).Replace("{{HROT}}", $hrotSha).
  Replace("{{GATEWAY}}", "$gwInfo").Replace("{{CLIENT}}", (Split-Path $Client -Leaf)).Replace("{{DOTNET}}", $fx.Name).Replace("{{DATE}}", (Get-Date -Format "yyyy-MM-dd"))
[IO.File]::WriteAllText("$B\README.md", $readme, [Text.UTF8Encoding]::new($false))

if (Test-Path "$B\unreal\HrotUnreal\Config\DefaultCrypto.ini") { throw "DefaultCrypto.ini found in the bundle - refusing" }
$size = (Get-ChildItem -Recurse -File $B | Measure-Object Length -Sum).Sum / 1GB
"bundle folder: $B ({0:N1} GB)" -f $size
if (-not $NoZip) {
  $zip = "$Out\$Name.zip"
  if (Test-Path $zip) { Remove-Item -Force $zip }
  & "C:\Program Files\7-Zip\7z.exe" a -tzip -mx=1 -mmt=on $zip "$B\*" | Select-Object -Last 3
  if ($LASTEXITCODE -ne 0) { throw "7z failed ($LASTEXITCODE)" }
  "zip: $zip ({0:N1} GB)" -f ((Get-Item $zip).Length / 1GB)
}
