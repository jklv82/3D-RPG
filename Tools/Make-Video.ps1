# 플레이 영상 만들기: 폰 녹화본을 잘라 왼쪽에 놓고 오른쪽에 자막을 넣는다 (Docs/영상 대본.md).
# 다시 찍으면 -Source 파일과 아래 장면표의 시작 시각만 바꾼다. 결과는 Builds/Video (git 제외).
param(
    [string]$Source = "$PSScriptRoot\..\Builds\Video\raw\phone1.mp4",
    [string]$FfmpegDir = "$env:LOCALAPPDATA\Programs\ffmpeg\ffmpeg-9.1-essentials_build\bin"
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = (Resolve-Path "$PSScriptRoot\..").Path
$out = "$root\Builds\Video"; $work = "$out\work"
New-Item -ItemType Directory -Force $work | Out-Null
$Source = (Resolve-Path $Source).Path
$music = "$root\Assets\ThirdParty\Sounds\Music\battleThemeA.mp3"

# 폰 화면: 1080x2520을 446x1040으로 줄여 (150, 20)에 둔다
$phoneX = 150; $phoneY = 20; $phoneW = 446; $phoneH = 1040

# kind: clip(폰 녹화) / chart(시뮬레이션 그래프) / still(사진) / end(끝 화면)
$scenes = @(
    @{ kind='clip'; start=150.3; len=5;    title='스쿼드 레전드'; lines=@('3D 파티 자동전투 RPG','Unity 6 · C# · 1인 개발') }
    @{ kind='clip'; start=75;    len=9;    title='영웅 4명 중 3명을 편성'; lines=@('앞줄이 적과 먼저 맞붙고,','뒷줄은 뒤에서 공격합니다') }
    @{ kind='clip'; start=84;    len=9;    title='이동과 공격은 자동'; lines=@('전투 로직은 화면을 모르는','순수 C# 코드로 분리했습니다') }
    @{ kind='clip'; start=22;    len=12;   title='궁극기는 직접'; lines=@('초상화를 눌러 발동합니다','스킬은 코드 수정 없이 데이터로 조합') }
    @{ kind='clip'; start=36;    len=12.5; title='보스는 범위를 미리 경고'; lines=@('붉은 원이 다음 공격의 범위입니다','체력이 절반 아래로 떨어지면 분노') }
    @{ kind='clip'; start=173.9; len=8;    title='골드로 성장'; lines=@('레벨업과 장비 강화','오를 능력치를 미리 보여 줍니다') }
    @{ kind='chart';             len=9;    title='밸런스는 시뮬레이터로'; lines=@('게임과 같은 전투 코드를 씁니다','20스테이지 평균 전투 117초 → 77초') }
    @{ kind='still';             len=7;    title='몬스터 50마리, 60fps'; lines=@('Galaxy Z Flip7에서 20초씩 두 번 측정','놓친 프레임 약 1,200개 중 0~1개') }
    @{ kind='end';               len=5;    title='스쿼드 레전드'; lines=@('github.com/jklv82/3D-RPG') }
)

$ink = New-Object Drawing.SolidBrush ([Drawing.ColorTranslator]::FromHtml('#F4F4F0'))
$muted = New-Object Drawing.SolidBrush ([Drawing.ColorTranslator]::FromHtml('#D8D6C8'))
$accent = New-Object Drawing.SolidBrush ([Drawing.Color]::White)
$bar = New-Object Drawing.SolidBrush ([Drawing.ColorTranslator]::FromHtml('#FFD45E'))
function New-Font([single]$size, [string]$style = 'Regular') { New-Object Drawing.Font('Malgun Gothic', $size, [Drawing.FontStyle]$style, [Drawing.GraphicsUnit]::Pixel) }

function Write-Chart($g) {
    $rows = Import-Csv "$root\Docs\밸런스\progression.csv"
    $g.DrawString("가상 플레이어 $($rows[0].players_cleared)명의 스테이지별 평균 도전 횟수", (New-Font 26 'Bold'), $ink, 70, 70)
    $y = 130
    foreach ($row in $rows) {
        $value = [double]$row.avg_attempts
        $g.DrawString($row.stage, (New-Font 24), $muted, 74, $y)
        $g.FillRectangle($bar, 130, $y + 5, [single]($value * 170), 26)
        $g.DrawString($value.ToString('0.0') + '회', (New-Font 24), $ink, [single](140 + $value * 170), $y)
        $y += 43
    }
}

function Write-Card($scene, [string]$path) {
    $bmp = New-Object Drawing.Bitmap 1920, 1080
    $g = [Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'; $g.TextRenderingHint = 'AntiAliasGridFit'; $g.InterpolationMode = 'HighQualityBicubic'
    $image = [Drawing.Image]::FromFile($backdrop)
    $g.DrawImage($image, 0, 0, 1920, 1080); $image.Dispose()
    if ($scene.kind -in 'clip', 'still') {
        # 배경과 색이 비슷한 폰 화면이 묻히지 않게 그림자와 테두리를 두른다
        foreach ($grow in 18, 14, 10, 6) {
            $shadow = New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(38, 0, 0, 0))
            $g.FillRectangle($shadow, $phoneX - $grow, $phoneY - $grow, $phoneW + 2 * $grow, $phoneH + 2 * $grow)
        }
        $g.FillRectangle($ink, $phoneX - 3, $phoneY - 3, $phoneW + 6, $phoneH + 6)
    }
    if ($scene.kind -eq 'end') {
        $center = New-Object Drawing.StringFormat; $center.Alignment = 'Center'
        $g.DrawString($scene.title, (New-Font 110 'Bold'), $accent, 960, 380, $center)
        $g.DrawString($scene.lines[0], (New-Font 50), $ink, 960, 570, $center)
    } else {
        $g.DrawString($scene.title, (New-Font 78 'Bold'), $accent, 760, 380)
        $y = 520
        foreach ($line in $scene.lines) { $g.DrawString($line, (New-Font 46), $ink, 766, $y); $y += 76 }
        if ($scene.kind -eq 'chart') { Write-Chart $g }
        if ($scene.kind -eq 'still') {
            $image = [Drawing.Image]::FromFile("$root\Docs\images\benchmark_50.jpg")
            $g.DrawImage($image, $phoneX, $phoneY, $phoneW, $phoneH); $image.Dispose()
        }
    }
    $g.Dispose(); $bmp.Save($path, [Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
}

function Invoke-Ffmpeg([string[]]$arguments) {
    & "$FfmpegDir\ffmpeg.exe" -hide_banner -v error -y @arguments
    if ($LASTEXITCODE -ne 0) { throw "ffmpeg 실패: $($arguments -join ' ')" }
}

# 그림(RGB)과 폰 영상의 색 정보를 bt709로 통일한다. 섞이면 재생기에 따라 색이 달라 보인다
$color = 'scale=in_range=pc:out_range=tv:out_color_matrix=bt709,format=yuv420p,setparams=range=tv:color_primaries=bt709:color_trc=bt709:colorspace=bt709'
# 배경: 캐릭터가 없는 숲길을 크게 흐리고 어둡게
$backdrop = "$work\backdrop.png"
Invoke-Ffmpeg @('-ss','20.3','-i',$Source,'-frames:v','1','-vf','crop=1080:608:0:1540,scale=1920:1080,gblur=sigma=45,eq=brightness=-0.24:saturation=0.8',$backdrop)

$encode = '-c:v','libx264','-preset','fast','-crf','18','-pix_fmt','yuv420p','-r','60','-threads','6','-c:a','aac','-b:a','192k','-ar','48000','-ac','2'
$list = @(); $musicAt = 30.0
for ($i = 0; $i -lt $scenes.Count; $i++) {
    $s = $scenes[$i]; $card = "$work\card_$i.png"; $part = "$work\part_$i.mp4"; $fadeOut = $s.len - 0.3
    Write-Card $s $card
    $fade = "afade=t=in:d=0.2,afade=t=out:st=${fadeOut}:d=0.3"
    if ($s.kind -eq 'clip') {
        $filter = "[1:v]fps=60,scale=${phoneW}:${phoneH}:flags=lanczos,setsar=1[p];[0:v]$color[c];[c][p]overlay=${phoneX}:${phoneY}:shortest=1[v];[1:a]$fade[a]"
        Invoke-Ffmpeg (@('-loop','1','-framerate','60','-t',"$($s.len)",'-i',$card,'-ss',"$($s.start)",'-t',"$($s.len)",'-i',$Source,'-filter_complex',$filter,'-map','[v]','-map','[a]','-t',"$($s.len)") + $encode + $part)
    } else {
        # 폰 소리가 없는 장면은 같은 전투 음악을 이어서 깐다
        Invoke-Ffmpeg (@('-loop','1','-framerate','60','-t',"$($s.len)",'-i',$card,'-ss',"$musicAt",'-t',"$($s.len)",'-i',$music,'-filter_complex',"[0:v]$color[v];[1:a]volume=0.16,$fade[a]",'-map','[v]','-map','[a]','-t',"$($s.len)") + $encode + $part)
        $musicAt += $s.len
    }
    $list += "file 'part_$i.mp4'"
}
[IO.File]::WriteAllLines("$work\list.txt", $list)
$final = "$out\SquadLegends_연습판.mp4"
Invoke-Ffmpeg @('-f','concat','-safe','0','-i',"$work\list.txt",'-c:v','copy','-af','loudnorm=I=-16:TP=-1.5','-c:a','aac','-b:a','192k','-ar','48000','-movflags','+faststart',$final)
"$final ($([math]::Round((Get-Item $final).Length / 1MB)) MB)"
