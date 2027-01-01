param([switch]$NoRestore)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    if (!$NoRestore) {
        dotnet restore src --locked-mode
        if ($LASTEXITCODE -ne 0) {throw 'Restore failed'}
    }
    # Build the archive from an empty staging folder, never from a user's existing installation.
    $stage=Join-Path $root ('.build\publish-'+[System.IO.Path]::GetRandomFileName())
    $output=Join-Path $stage 'asmr_player'
    dotnet publish src -c Release --no-restore -p:DebugType=None -p:DebugSymbols=false -o $output
    if ($LASTEXITCODE -ne 0) {throw 'Publish failed'}
    if ((Get-FileHash -LiteralPath "$output\LICENSE").Hash -ne (Get-FileHash -LiteralPath "$root\LICENSE").Hash) {
        throw '发布包中的许可证与项目 LICENSE 不一致。'
    }
    if (Get-ChildItem -LiteralPath $output -File -Recurse | Where-Object { $_.Name -in 'welcome.jpg','产品需求.md' }) {
        throw '发布目录包含本机专用文件，已停止打包。'
    }
    foreach ($name in '使用说明.md','音声库目录规范.md','标签分类规范.md') {
        $text=Get-Content -LiteralPath "docs\$name" -Raw -Encoding utf8
        $text.Replace('(../tags.json)','(tags.json)').Replace('(../licenses/','(licenses/').Replace('(../LICENSE)','(LICENSE)') |
            Set-Content -LiteralPath "$output\$name" -Encoding utf8NoBOM -NoNewline
    }
    $notices=New-Item -ItemType Directory -Force -Path "$output\licenses"
    Copy-Item -Path 'licenses\*' -Destination $notices.FullName -Force
    $plugins=Get-ChildItem "$output\libvlc\win-x64\plugins\access" -File
    if($plugins.Count -ne 1 -or $plugins.Name -ne 'libfilesystem_plugin.dll'){throw 'Check local file plugins'}
    if(Get-ChildItem $output -File -Recurse -Include *.db,*.log,*.wav,*.mp3,*.mp4){throw 'Unexpected data files in bundle'}
    $dist=New-Item -ItemType Directory -Force -Path (Join-Path $root 'dist')
    $zip=Join-Path $dist.FullName 'asmr_player-win-x64.zip'
    $tmp=Join-Path $stage 'bundle.zip'
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [IO.Compression.ZipFile]::CreateFromDirectory($output,$tmp,[IO.Compression.CompressionLevel]::Optimal,$true)
    $target=Join-Path $dist.FullName 'asmr_player'
    New-Item -ItemType Directory -Force -Path $target | Out-Null
    Copy-Item -Path "$output\*" -Destination $target -Recurse -Force
    [IO.File]::Move($tmp,$zip,$true)
    Get-Item $zip | Select-Object FullName,Length
} finally {Pop-Location}
