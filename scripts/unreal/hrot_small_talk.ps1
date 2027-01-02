# U-101 E (user 2027-01-01: "can you prepare some small talk sentences, man/woman voice, played from time to time when close to the talkers? same for
# telephoning person"): generates the IG's small-talk lines with the Windows speech voices (Microsoft David = a man, Zira = a woman; en-US, offline),
# one WAV per line: <out>/talk/phone_m_NN.wav, phone_f_NN, chat_m_NN, chat_f_NN. Then import them with hrot_sound_import.py (dest /Game/Hrot/Audio).
#   powershell -NoProfile -File scripts/unreal/hrot_small_talk.ps1 -Out <dir>
param([Parameter(Mandatory = $true)][string]$Out)
Add-Type -AssemblyName System.Speech
$phone = @(
  "Hi, it's me. Yeah, I'm on my way.",
  "No, I'm still in town. Give me ten minutes.",
  "Really? That's great news!",
  "Okay, okay. I'll call you back.",
  "Did you get my message?",
  "Can you pick up some bread on the way home?",
  "Yeah... no, that's fine.",
  "I'm just walking past the shops now.",
  "Listen, I can't really talk right now.",
  "Sure. See you tonight."
)
$chat = @(
  "Nice weather today, isn't it?",
  "So, how have you been?",
  "Did you see the game last night?",
  "I was just heading to the market.",
  "Oh, really? I didn't know that.",
  "We should grab a coffee sometime.",
  "How's the family?",
  "Busy week, huh?",
  "I know, right?",
  "Anyway, I'd better get going."
)
$dir = Join-Path $Out "talk"
New-Item -ItemType Directory -Force $dir | Out-Null
$voices = @{ "m" = "Microsoft David Desktop"; "f" = "Microsoft Zira Desktop" }
$n = 0
foreach ($sex in $voices.Keys) {
  $s = New-Object System.Speech.Synthesis.SpeechSynthesizer
  $s.SelectVoice($voices[$sex])
  $s.Rate = 0
  foreach ($set in @(@{ name = "phone"; lines = $phone }, @{ name = "chat"; lines = $chat })) {
    for ($i = 0; $i -lt $set.lines.Count; $i++) {
      $f = Join-Path $dir ("{0}_{1}_{2:D2}.wav" -f $set.name, $sex, ($i + 1))
      $s.SetOutputToWaveFile($f)
      $s.Speak($set.lines[$i])
      $s.SetOutputToNull()
      $n++
    }
  }
  $s.Dispose()
}
"small talk: $n lines written to $dir"
