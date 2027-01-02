# U-104 (live 2027-01-02, lc-showcase-street-robbery: "police when arresting robber (he surrenders) is not calling anything - should be some shouts"):
# the police's commands, man / woman voice (Microsoft David / Zira, en-US, offline), one WAV per line: <out>/police/<kind>_<m|f>_NN.wav - the kinds
# are the HROT utterances asked for (NOTE_UnrealIg_To_Coordinator_Police_Shouts): Police, HandsUp, GetDown, DropIt, UnderArrest, StepBack.
# Shouted: a faster rate, full volume. Import with hrot_sound_import.py (dest /Game/Hrot/Audio, not versioned).
#   powershell -NoProfile -File scripts/unreal/hrot_police_lines.ps1 -Out <dir>
param([Parameter(Mandatory = $true)][string]$Out)
Add-Type -AssemblyName System.Speech
$lines = [ordered]@{
  "police"      = @("Police! Don't move!", "Police! Stop right there!", "Police!")
  "handsup"     = @("Hands up! Hands where I can see them!", "Show me your hands!", "Hands up, now!")
  "getdown"     = @("Get down! On the ground, now!", "Down on the ground!", "Get on your knees!")
  "dropit"      = @("Drop it! Drop the weapon!", "Drop the gun, now!", "Put it down!")
  "underarrest" = @("You're under arrest.", "Turn around. Hands behind your back.", "Don't resist. You're under arrest.")
  "stepback"    = @("Step back! Everybody, step back!", "Move along, nothing to see here.", "Keep back, please!")
}
$dir = Join-Path $Out "police"
New-Item -ItemType Directory -Force $dir | Out-Null
$voices = @{ "m" = "Microsoft David Desktop"; "f" = "Microsoft Zira Desktop" }
$n = 0
foreach ($sex in $voices.Keys) {
  $s = New-Object System.Speech.Synthesis.SpeechSynthesizer
  $s.SelectVoice($voices[$sex]); $s.Rate = 2; $s.Volume = 100
  foreach ($kind in $lines.Keys) {
    $set = $lines[$kind]
    for ($i = 0; $i -lt $set.Count; $i++) {
      $f = Join-Path $dir ("{0}_{1}_{2:D2}.wav" -f $kind, $sex, ($i + 1))
      $s.SetOutputToWaveFile($f); $s.Speak($set[$i]); $s.SetOutputToNull(); $n++
    }
  }
  $s.Dispose()
}
"$n police lines written to $dir"
