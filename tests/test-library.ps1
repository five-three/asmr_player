param([string]$Ffmpeg="ffmpeg")
$ErrorActionPreference="Stop"
$root=Split-Path -Parent $PSScriptRoot
$dir=Join-Path $root ".build\QA\library"
$work=Join-Path $dir "LOCAL-0001 - Night"
$a=Join-Path $work 'audio\main'
$backup=Join-Path $work 'backup\mp3'
$v=Join-Path $work 'video\main'
$b=Join-Path $dir "LOCAL-0002 - Moon\audio\main"
New-Item -ItemType Directory -Path $a,$v,$b,$backup -Force | Out-Null
function New-TestMedia {
    & $Ffmpeg -y -nostdin -loglevel error @args
    if($LASTEXITCODE -ne 0){throw "Failed to generate local test media"}
}
New-TestMedia -f lavfi -i 'sine=frequency=340:duration=12' -af 'volume=0.01' "$a\01 - Rain.wav"
New-TestMedia -i "$a\01 - Rain.wav" "$backup\01 - Rain.mp3"
New-TestMedia -i "$a\01 - Rain.wav" -t 1.6 "$a\02 - End.wav"
Copy-Item -LiteralPath "$a\02 - End.wav" -Destination "$b\01 - Moon.wav"
Copy-Item -LiteralPath "$backup\01 - Rain.mp3" -Destination "$b\01 - Moon.mp3"
Copy-Item -LiteralPath "$backup\01 - Rain.mp3" -Destination "$b\02 - Solo.mp3"
$variant=Join-Path $b '..\alternate'
$variantBackup=Join-Path $b '..\..\backup\mp3\alternate'
New-Item -ItemType Directory -Path $variant,$variantBackup -Force | Out-Null
Copy-Item -LiteralPath "$a\01 - Rain.wav" -Destination "$variant\01 - Rain.wav"
Copy-Item -LiteralPath "$backup\01 - Rain.mp3" -Destination "$variantBackup\01 - Rain.mp3"
New-TestMedia -f lavfi -i 'testsrc2=size=320x180:rate=24:duration=6' -i "$a\01 - Rain.wav" -shortest '-c:v' mpeg4 "$v\01 - Film.mp4"
$avi=Join-Path $dir "RJ00000003 - Cinema\video\main"
$bonus=Join-Path $work "audio\bonus"
New-Item -ItemType Directory -Path $avi,$bonus -Force | Out-Null
New-TestMedia -i "$v\01 - Film.mp4" -c copy "$avi\01 - Film.avi"
New-TestMedia -i "$a\01 - Rain.wav" "$bonus\01 - Bonus.flac"
New-TestMedia -i "$a\01 - Rain.wav" "$bonus\02 - Outro.m4a"
New-TestMedia -f lavfi -i 'color=c=0x462538:s=640x360' '-frames:v' 1 -update 1 "$work\cover.jpg"
'{"title":"\u96e8\u591c\u6765\u4fe1","circle":"Nightfall","voiceActors":["Aki"],"tags":["maid"],"description":"\u6d4b\u8bd5\u7528\u7684\u672c\u5730\u4f5c\u54c1\u3002"}' | Set-Content "$work\work.json" -Encoding UTF8
"WEBVTT`n`n00:00:00.000 --> 00:00:05.000`nThe rain is falling.`n`n00:00:05.000 --> 00:00:11.000`nGood night." | Set-Content "$a\01 - Rain.zh.vtt" -Encoding UTF8
"1`n00:00:00,000 --> 00:00:02,500`nHello" | Set-Content "$a\01 - Rain.ja.srt" -Encoding UTF8
"[00:00.00]End" | Set-Content "$a\02 - End.lrc" -Encoding UTF8
"WEBVTT`n`n00:00:00.000 --> 00:00:11.000`nBackup" | Set-Content "$backup\01 - Rain.mp3.zh.vtt" -Encoding UTF8
"Dialogue: 0,0:00:00.00,0:00:05.92,Default,,0,0,0,,Film" | Set-Content "$v\01 - Film.ass" -Encoding UTF8
