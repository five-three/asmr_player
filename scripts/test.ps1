param([string]$Ffmpeg = 'ffmpeg')
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$app = Join-Path $root 'dist\asmr_player\asmr_player.exe'
if (!(Test-Path -LiteralPath $app -PathType Leaf)) {
    throw '请先运行 ./scripts/package.ps1 生成播放器。'
}
& "$root\tests\test-library.ps1" -Ffmpeg $Ffmpeg
$qa = Join-Path $root '.build\QA'
$log = Join-Path $qa 'test-data\test.txt'
$process = Start-Process -FilePath $app -ArgumentList '--self-test', ('"'+$qa+'"') -WindowStyle Hidden -PassThru -Wait
if (Test-Path -LiteralPath $log) { Get-Content -LiteralPath $log }
if ($process.ExitCode -ne 0 -or (Get-Content -LiteralPath $log -Tail 1) -ne 'PASS') {
    throw '自测未通过，请检查 .build/QA/test-data 下的记录。'
}
