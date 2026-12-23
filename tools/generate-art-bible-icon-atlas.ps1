Add-Type -AssemblyName System.Drawing

$cell = 128
$columns = 6
$rows = 4
$bitmap = [System.Drawing.Bitmap]::new($cell * $columns, $cell * $rows, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$graphics = [System.Drawing.Graphics]::FromImage($bitmap)
$graphics.Clear([System.Drawing.Color]::Transparent)
$graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
$white = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::White)
$pen = [System.Drawing.Pen]::new([System.Drawing.Color]::White, 10)
$pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
$pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
$pen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round

function P([int]$index, [scriptblock]$draw) {
    $state = $script:graphics.Save()
    $x = ($index % $script:columns) * $script:cell
    $y = [Math]::Floor($index / $script:columns) * $script:cell
    $script:graphics.TranslateTransform($x, $y)
    & $draw
    $script:graphics.Restore($state)
}
function L([single]$x1,[single]$y1,[single]$x2,[single]$y2) { $script:graphics.DrawLine($script:pen,$x1,$y1,$x2,$y2) }
function E([single]$x,[single]$y,[single]$w,[single]$h,[bool]$fill=$true) { if($fill){$script:graphics.FillEllipse($script:white,$x,$y,$w,$h)}else{$script:graphics.DrawEllipse($script:pen,$x,$y,$w,$h)} }
function RectShape([single]$x,[single]$y,[single]$w,[single]$h,[bool]$fill=$true) { if($fill){$script:graphics.FillRectangle($script:white,$x,$y,$w,$h)}else{$script:graphics.DrawRectangle($script:pen,$x,$y,$w,$h)} }
function Poly([single[]]$coords,[bool]$fill=$true) { $pts=[System.Drawing.PointF[]]::new($coords.Length/2); for($i=0;$i -lt $pts.Length;$i++){ $pts[$i]=[System.Drawing.PointF]::new($coords[$i*2],$coords[$i*2+1]) }; if($fill){$script:graphics.FillPolygon($script:white,$pts)}else{$script:graphics.DrawPolygon($script:pen,$pts)} }
function B([single]$x1,[single]$y1,[single]$x2,[single]$y2,[single]$x3,[single]$y3,[single]$x4,[single]$y4) { $script:graphics.DrawBezier($script:pen,$x1,$y1,$x2,$y2,$x3,$y3,$x4,$y4) }
function S([single]$cx,[single]$cy,[single]$r1,[single]$r2) { $a=[single[]]::new(20); for($i=0;$i -lt 10;$i++){ $ang=(-90 + $i*36)*[Math]::PI/180; $r=if($i%2 -eq 0){$r1}else{$r2}; $a[$i*2]=$cx+[Math]::Cos($ang)*$r; $a[$i*2+1]=$cy+[Math]::Sin($ang)*$r }; Poly $a $true }

# Status icons: Conviction, Guilt, Fanatic, Hardened, Jaded, Cover,
# Turncoat, Glamour, Flustered, Silenced, Dumbfounded, Airtime.
P 0 { E 53 18 22 30; RectShape 61 43 6 43; B 64 84 64 96 74 101 83 99; Poly ([single[]](36,75,49,83,50,96,44,104,31,97)) $true }
P 1 { E 59 17 10 15; E 59 39 10 15; E 59 61 10 15; Poly ([single[]](35,84,93,84,87,110,70,116,43,110)) $true; L 41 85 35 106; L 87 85 93 106 }
P 2 { L 39 17 39 111; Poly ([single[]](42,27,91,43,42,59)) $true; B 70 92 66 83 76 77 77 69; B 77 69 78 60 71 57 70 51; B 70 51 62 57 61 63 65 68; B 65 68 66 77 72 82 70 92 }
P 3 { RectShape 25 28 78 18 $false; RectShape 25 52 78 18 $false; RectShape 25 76 78 18 $false; L 50 28 50 46; L 78 52 78 70; L 41 76 41 94 }
P 4 { $graphics.DrawArc($pen,28,27,72,72,205,130); $graphics.DrawArc($pen,28,27,72,72,25,130); L 63 50 53 64; L 53 64 66 69; L 66 69 55 86 }
P 5 { B 17 72 25 39 45 24 64 24; B 64 24 83 24 103 39 111 72; B 111 72 98 69 92 81 80 74; B 80 74 68 67 61 67 49 74; B 49 74 37 81 30 69 17 72; L 64 32 64 104; B 64 104 64 113 75 114 78 105 }
P 6 { B 24 41 34 21 51 19 64 29; B 64 29 77 19 94 21 104 41; B 104 41 99 69 84 92 64 108; B 64 108 44 92 29 69 24 41; L 64 29 64 108; L 39 44 51 56; L 89 44 77 56 }
P 7 { Poly ([single[]](38,42,52,24,79,24,94,42,85,84,64,102,43,84)) $true; L 47 50 57 59; L 57 59 51 69; L 68 48 76 53; L 76 53 72 60; S 98 28 9 4 }
P 8 { B 34 34 32 47 45 55 50 64; B 50 64 53 71 50 82 44 91; B 58 21 55 34 66 43 69 53; B 69 53 72 61 70 70 65 79; B 83 36 80 48 90 57 92 66; B 92 66 94 74 89 85 84 92 }
P 9 { E 53 23 22 29; RectShape 60 48 8 23; B 64 71 64 85 73 85 73 98; L 46 35 82 35; L 64 19 64 48 }
P 10 { S 45 52 22 14; S 83 52 22 14; L 63 52 65 52; L 74 37 67 51; L 67 51 75 58; L 75 58 69 68 }
P 11 { RectShape 25 43 78 55 $false; L 42 43 42 29; L 86 43 86 29; L 42 29 56 38; L 86 29 72 38; L 34 65 47 65; L 53 65 66 65; L 72 65 85 65; L 43 80 43 86; L 54 80 54 86; L 65 80 65 86; L 76 80 76 86 }

# Enemy intent icons: Condemn, Rebuke, Rally, Disrupt, Murmur, Recruit,
# Cover (same glyph), Counter, Calm, Yield.
P 12 { S 54 48 15 9; S 74 40 15 9; S 94 48 15 9; Poly ([single[]](50,62,78,62,78,77,91,77,64,107,37,77,50,77)) $true }
P 13 { S 54 46 15 9; S 74 38 15 9; S 94 46 15 9; Poly ([single[]](50,61,78,61,78,75,91,75,64,103,37,75,50,75)) $true; L 35 111 93 111 }
P 14 { Poly ([single[]](25,49,79,30,79,46,105,46,105,71,79,71,79,87)) $true; L 26 49 26 87; L 92 25 101 15; L 101 15 110 25 }
P 15 { RectShape 33 24 62 80 $false; L 43 48 84 31; L 43 65 88 65; L 43 81 82 96; B 35 24 22 41 22 87 35 104; L 48 51 68 51; L 48 66 70 66; L 48 81 65 81 }
P 16 { B 30 42 30 28 41 24 52 24; L 52 24 88 24; B 88 24 99 24 99 36 99 46; L 99 46 99 86; B 99 86 99 98 89 102 79 102; L 79 102 43 102; B 43 102 32 102 30 91 30 82; L 30 82 30 42; E 45 61 8 8; E 61 61 8 8; E 77 61 8 8 }
P 17 { Poly ([single[]](29,34,99,34,99,91,62,91,47,106,47,91,29,91)) $false; Poly ([single[]](66,45,89,45,89,54,78,54,78,78,66,78)) $true; L 54 56 54 75; L 45 66 63 66 }
P 18 { # intentionally identical to status Cover
    B 17 72 25 39 45 24 64 24; B 64 24 83 24 103 39 111 72; B 111 72 98 69 92 81 80 74; B 80 74 68 67 61 67 49 74; B 49 74 37 81 30 69 17 72; L 64 32 64 104; B 64 104 64 113 75 114 78 105
}
P 19 { RectShape 32 53 64 38 $false; L 42 53 86 53; L 45 91 83 91; B 43 91 43 104 84 104 84 91; L 64 42 64 57; L 57 49 64 42; L 71 49 64 42 }
P 20 { B 30 69 42 49 57 44 70 48; B 70 48 86 52 96 63 98 79; B 98 79 87 95 66 100 49 89; B 49 89 38 84 32 76 30 69; L 47 58 60 67; L 60 67 75 67; L 75 67 88 58; L 58 80 74 80 }
P 21 { Poly ([single[]](34,44,84,44,84,67,74,67,63,84,52,67,34,67)) $false; L 84 46 84 24; L 84 24 102 45; L 102 45 84 67; L 84 24 103 24; L 103 24 84 45 }

# Card badges: Allowance and Owed (Glamour reuses status icon 7).
P 22 { RectShape 26 36 76 56 $false; L 28 51 100 51; L 40 70 58 70; Poly ([single[]](78,36,102,36,102,60)) $false; L 78 36 78 60; L 78 60 102 60 }
P 23 { Poly ([single[]](34,25,93,25,91,34,97,42,91,51,97,60,90,70,96,79,88,88,94,98,34,102)) $false; L 47 57 81 57; L 47 72 74 72; E 73 32 15 15 $false }

$outDir = Join-Path (Get-Location) 'Assets/Art/AI/UI/Kit/Icons'
$outPath = Join-Path $outDir 'art-bible-icon-atlas.png'
$bitmap.Save($outPath, [System.Drawing.Imaging.ImageFormat]::Png)
$graphics.Dispose(); $bitmap.Dispose(); $white.Dispose(); $pen.Dispose()
$names = @(
    'status_conviction','status_guilt','status_fanatic','status_hardened','status_jaded','status_cover',
    'status_turncoat','status_glamour','status_flustered','status_silenced','status_dumbfounded','status_airtime',
    'intent_condemn','intent_rebuke','intent_rally','intent_disrupt','intent_murmur','intent_recruit',
    'intent_cover','intent_counter','intent_calm','intent_yield','badge_allowance','badge_owed'
)
$meta = [System.Collections.Generic.List[string]]::new()
$meta.AddRange([string[]]@(
    'fileFormatVersion: 2',
    'guid: 85b878f1bb0749639b3f81042f913e72',
    'TextureImporter:',
    '  internalIDToNameTable: []',
    '  externalObjects: {}',
    '  serializedVersion: 13',
    '  mipmaps:',
    '    mipMapMode: 0',
    '    enableMipMap: 0',
    '  isReadable: 0',
    '  sRGBTexture: 1',
    '  textureType: 8',
    '  textureShape: 1',
    '  alphaIsTransparency: 1',
    '  spriteMode: 2',
    '  spriteExtrude: 1',
    '  spriteMeshType: 1',
    '  alignment: 0',
    '  spritePivot: {x: 0.5, y: 0.5}',
    '  spritePixelsToUnits: 100',
    '  spriteBorder: {x: 0, y: 0, z: 0, w: 0}',
    '  spriteGenerateFallbackPhysicsShape: 1',
    '  alphaUsage: 1',
    '  spriteTessellationDetail: -1',
    '  maxTextureSize: 2048',
    '  textureSettings:',
    '    serializedVersion: 2',
    '    filterMode: 1',
    '    aniso: 1',
    '    mipBias: 0',
    '    wrapU: 1',
    '    wrapV: 1',
    '    wrapW: 1',
    '  nPOTScale: 0',
    '  spriteSheet:',
    '    serializedVersion: 2',
    '    sprites:'
))
for ($i = 0; $i -lt $names.Count; $i++) {
    $row = [Math]::Floor($i / $columns)
    $col = $i % $columns
    $y = ($rows - 1 - $row) * $cell
    $hash = [System.Security.Cryptography.MD5]::HashData([System.Text.Encoding]::UTF8.GetBytes($names[$i]))
    $spriteId = [Convert]::ToHexString($hash).ToLowerInvariant()
    $internalId = -1000000000000000000 + $i
    $meta.AddRange([string[]]@(
        '    - serializedVersion: 2',
        "      name: $($names[$i])",
        '      rect:',
        '        serializedVersion: 2',
        "        x: $($col * $cell)",
        "        y: $y",
        "        width: $cell",
        "        height: $cell",
        '      alignment: 0',
        '      pivot: {x: 0.5, y: 0.5}',
        '      border: {x: 0, y: 0, z: 0, w: 0}',
        '      customData: ',
        '      outline: []',
        '      physicsShape: []',
        '      tessellationDetail: -1',
        '      bones: []',
        "      spriteID: $spriteId",
        "      internalID: $internalId",
        '      vertices: []',
        '      indices: ',
        '      edges: []',
        '      weights: []'
    ))
}
$meta.AddRange([string[]]@('    outline: []', '    customData: ', '    physicsShape: []'))
[System.IO.File]::WriteAllLines("$outPath.meta", $meta, [System.Text.UTF8Encoding]::new($false))
$legend = @'
Art bible icon atlas
Grid: 6 columns x 4 rows; each cell is 128 x 128 px. Read left-to-right, top-to-bottom.

Row 1: status_conviction, status_guilt, status_fanatic, status_hardened, status_jaded, status_cover
Row 2: status_turncoat, status_glamour, status_flustered, status_silenced, status_dumbfounded, status_airtime
Row 3: intent_condemn, intent_rebuke, intent_rally, intent_disrupt, intent_murmur, intent_recruit
Row 4: intent_cover, intent_counter, intent_calm, intent_yield, badge_allowance, badge_owed

The intent Cover and Glamour card badge reuse the matching status glyph. The atlas is a first-pass
visual set; inspect each sliced icon at the 30 px status-chip display size before production use.
'@
[System.IO.File]::WriteAllText((Join-Path $outDir 'art-bible-icon-atlas.txt'), $legend, [System.Text.UTF8Encoding]::new($false))
Write-Output "Wrote $outPath ($($cell*$columns)x$($cell*$rows), $columns x $rows cells)"
