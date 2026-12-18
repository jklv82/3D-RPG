# 제출용 코드 묶음을 만든다: 전투 코어 + 전투 테스트 + 안내 문서 1장
# 실행: powershell -ExecutionPolicy Bypass -File Tools\Make-CodePackage.ps1
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$root = Split-Path $PSScriptRoot -Parent
$name = 'SquadLegends_BattleCode'
$output = Join-Path $root "Builds\Code\$name.zip"
$null = New-Item -ItemType Directory -Force (Split-Path $output)

# 한글 주석이 어느 편집기에서나 깨지지 않게 .cs와 .md는 BOM이 있는 UTF-8로 담는다
$withBom = New-Object Text.UTF8Encoding $true
$noBom = New-Object Text.UTF8Encoding $false

$stream = [IO.File]::Open($output, [IO.FileMode]::Create)
$zip = New-Object IO.Compression.ZipArchive($stream, [IO.Compression.ZipArchiveMode]::Create)
$script:count = 0

function Add-TextFile([string]$path, [string]$entryPath) {
    $encoding = if ($path -match '\.(cs|md)$') { $withBom } else { $noBom }
    $text = [IO.File]::ReadAllText($path) -replace "`r`n", "`n"
    $writer = New-Object IO.StreamWriter($zip.CreateEntry("$name/$entryPath").Open(), $encoding)
    $writer.Write($text)
    $writer.Dispose()
    $script:count++
}

try {
    $folders = @{ 'Assets\Scripts\Battle' = 'Battle'; 'Assets\Tests\EditMode\Battle' = 'Tests' }
    foreach ($source in $folders.Keys) {
        $base = Join-Path $root $source
        Get-ChildItem $base -Recurse -File | Where-Object { $_.Extension -in '.cs', '.asmdef' } | ForEach-Object {
            $relative = $_.FullName.Substring($base.Length + 1).Replace('\', '/')
            Add-TextFile $_.FullName "$($folders[$source])/$relative"
        }
    }
    Add-TextFile (Join-Path $root 'Docs\제출 코드 안내.md') 'README.md'
}
finally {
    $zip.Dispose()
    $stream.Dispose()
}

"$output ($script:count files, $([math]::Round((Get-Item $output).Length / 1KB)) KB)"