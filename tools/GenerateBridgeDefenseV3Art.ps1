param(
    [string]$OutDir = "engine/Assets/Resources/BridgeDefenseV3"
)

Add-Type -AssemblyName System.Drawing
$ErrorActionPreference = "Stop"
$root = Resolve-Path "."
$outPath = Join-Path $root $OutDir
New-Item -ItemType Directory -Force -Path $outPath | Out-Null

function C([int]$a, [int]$r, [int]$g, [int]$b) {
    [System.Drawing.Color]::FromArgb($a, $r, $g, $b)
}

function New-Bmp([int]$w, [int]$h, [bool]$clear = $true) {
    $bmp = [System.Drawing.Bitmap]::new($w, $h, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    if ($clear) { $g.Clear([System.Drawing.Color]::Transparent) }
    return @($bmp, $g)
}

function Save($bmp, $g, [string]$name) {
    if ($g) { $g.Dispose() }
    $bmp.Save((Join-Path $outPath $name), [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
}

function Brush($color) { [System.Drawing.SolidBrush]::new($color) }
function Pen($color, [float]$w) { [System.Drawing.Pen]::new($color, $w) }

function RoundPath([float]$x, [float]$y, [float]$w, [float]$h, [float]$r) {
    $p = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $d = $r * 2
    $p.AddArc($x, $y, $d, $d, 180, 90)
    $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    $p
}

function FillRound($g, [float]$x, [float]$y, [float]$w, [float]$h, [float]$r, $brush) {
    $p = RoundPath $x $y $w $h $r
    $g.FillPath($brush, $p)
    $p.Dispose()
}

function StrokeRound($g, [float]$x, [float]$y, [float]$w, [float]$h, [float]$r, $pen) {
    $p = RoundPath $x $y $w $h $r
    $g.DrawPath($pen, $p)
    $p.Dispose()
}

function DrawChain($g, [float]$x, [float]$y1, [float]$y2, [float]$tilt) {
    $penDark = Pen (C 245 20 16 16) 7
    $penHi = Pen (C 110 120 88 68) 2
    for ($y = $y1; $y -lt $y2; $y += 46) {
        $rect = [System.Drawing.RectangleF]::new($x + [Math]::Sin($y * .03) * 8, $y, 36, 18)
        $g.DrawArc($penDark, $rect, 0 + $tilt, 300)
        $g.DrawArc($penHi, $rect, 35 + $tilt, 120)
    }
    $penDark.Dispose(); $penHi.Dispose()
}

function Make-BridgeBackground {
    $pair = New-Bmp 720 1280 $false
    $bmp = $pair[0]; $g = $pair[1]
    $bg = [System.Drawing.Drawing2D.LinearGradientBrush]::new([System.Drawing.Rectangle]::new(0,0,720,1280), (C 255 106 35 72), (C 255 47 16 39), 90)
    $g.FillRectangle($bg, 0, 0, 720, 1280); $bg.Dispose()
    $mist = Brush (C 46 230 34 150)
    for ($i = 0; $i -lt 12; $i++) {
        $x = if ($i % 2 -eq 0) { -170 } else { 550 }
        $y = 70 + $i * 102
        $g.FillEllipse($mist, $x, $y, 320, 180)
    }
    $mist.Dispose()
    $bridgeRect = [System.Drawing.Rectangle]::new(72, -10, 576, 1300)
    $wood = [System.Drawing.Drawing2D.LinearGradientBrush]::new($bridgeRect, (C 255 84 53 43), (C 255 136 93 70), 0)
    $g.FillRectangle($wood, $bridgeRect); $wood.Dispose()
    $edgeBrush = Brush (C 255 42 29 27)
    $g.FillRectangle($edgeBrush, 72, 0, 20, 1280)
    $g.FillRectangle($edgeBrush, 628, 0, 20, 1280)
    $edgeBrush.Dispose()
    $rand = [System.Random]::new(713)
    for ($row = -1; $row -lt 18; $row++) {
        $y = $row * 78 + 18
        $pen = Pen (C 215 43 28 24) 6
        $g.DrawLine($pen, 78, $y, 642, $y + [Math]::Sin($row) * 9)
        $pen.Dispose()
        $pen2 = Pen (C 90 230 170 118) 2
        $g.DrawLine($pen2, 90, $y + 8, 624, $y + 8 + [Math]::Cos($row) * 5)
        $pen2.Dispose()
    }
    for ($i = 0; $i -lt 210; $i++) {
        $x = $rand.Next(105, 610)
        $y = $rand.Next(0, 1280)
        $len = $rand.Next(24, 118)
        $pen = Pen (C ($rand.Next(30, 82)) 38 24 19) ($rand.Next(2, 5))
        $pts = [System.Drawing.PointF[]]::new(3)
        $pts[0] = [System.Drawing.PointF]::new($x, $y)
        $pts[1] = [System.Drawing.PointF]::new($x + $len * .4, $y + $rand.Next(-12, 12))
        $pts[2] = [System.Drawing.PointF]::new($x + $len, $y + $rand.Next(-8, 8))
        $g.DrawCurve($pen, $pts)
        $pen.Dispose()
    }
    DrawChain $g 28 0 1280 18
    DrawChain $g 656 0 1280 -18
    $postBrush = Brush (C 255 63 43 35)
    $postPen = Pen (C 230 30 21 18) 5
    for ($y = 36; $y -lt 1280; $y += 148) {
        $g.FillRectangle($postBrush, 44, $y, 34, 76)
        $g.DrawRectangle($postPen, 44, $y, 34, 76)
        $g.FillRectangle($postBrush, 642, $y + 24, 34, 76)
        $g.DrawRectangle($postPen, 642, $y + 24, 34, 76)
    }
    $postBrush.Dispose(); $postPen.Dispose()
    Save $bmp $g "battle_bridge_bg_v3.png"
}

function DrawSoldier($g, [float]$x, [float]$y, $body, $armor, $helm, $shield, [float]$scale) {
    $shadow = Brush (C 84 0 0 0)
    $g.FillEllipse($shadow, $x + 3*$scale, $y + 78*$scale, 76*$scale, 20*$scale)
    $shadow.Dispose()
    $shaft = Pen (C 255 53 37 25) (5*$scale)
    $shaft.StartCap = [System.Drawing.Drawing2D.LineCap]::Round; $shaft.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $g.DrawLine($shaft, $x + 66*$scale, $y + 72*$scale, $x + 78*$scale, $y + 12*$scale)
    $shaft.Dispose()
    $tip = Brush (C 255 255 225 75)
    $g.FillPolygon($tip, @(
        [System.Drawing.PointF]::new($x + 72*$scale, $y + 6*$scale),
        [System.Drawing.PointF]::new($x + 86*$scale, $y + 6*$scale),
        [System.Drawing.PointF]::new($x + 78*$scale, $y - 12*$scale)
    ))
    $tip.Dispose()
    $b = Brush $body
    $g.FillEllipse($b, $x + 25*$scale, $y + 44*$scale, 46*$scale, 48*$scale)
    $b.Dispose()
    $b = Brush $armor
    FillRound $g ($x + 22*$scale) ($y + 32*$scale) (52*$scale) (54*$scale) (13*$scale) $b
    $b.Dispose()
    $b = Brush $helm
    $g.FillEllipse($b, $x + 18*$scale, $y + 8*$scale, 60*$scale, 48*$scale)
    $b.Dispose()
    $b = Brush $shield
    $g.FillPie($b, $x + 2*$scale, $y + 43*$scale, 34*$scale, 48*$scale, 245, 230)
    $b.Dispose()
    $eye = Brush (C 255 34 24 19)
    $g.FillEllipse($eye, $x + 34*$scale, $y + 29*$scale, 6*$scale, 5*$scale)
    $g.FillEllipse($eye, $x + 54*$scale, $y + 29*$scale, 6*$scale, 5*$scale)
    $eye.Dispose()
    $outline = Pen (C 230 31 24 20) (3*$scale)
    $g.DrawEllipse($outline, $x + 18*$scale, $y + 8*$scale, 60*$scale, 48*$scale)
    $g.DrawEllipse($outline, $x + 25*$scale, $y + 44*$scale, 46*$scale, 48*$scale)
    $outline.Dispose()
}

function Make-Soldier([string]$name, [bool]$white) {
    $pair = New-Bmp 112 132
    $bmp = $pair[0]; $g = $pair[1]
    if ($white) {
        DrawSoldier $g 10 18 (C 255 232 238 242) (C 255 250 250 242) (C 255 255 230 80) (C 255 62 118 230) 1.05
    } else {
        DrawSoldier $g 10 18 (C 255 228 166 22) (C 255 255 216 54) (C 255 255 232 91) (C 255 99 70 36) 1.05
    }
    Save $bmp $g $name
}

function Make-AttackSpark {
    $pair = New-Bmp 96 172
    $bmp = $pair[0]; $g = $pair[1]
    for ($i = 0; $i -lt 10; $i++) {
        $a = 170 - $i * 12
        $pen = Pen (C $a 255 238 52) (18 - $i)
        $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round; $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
        $g.DrawLine($pen, 48 + [Math]::Sin($i) * 10, 160 - $i*11, 48 + [Math]::Cos($i) * 10, 12 + $i*4)
        $pen.Dispose()
    }
    $core = Pen (C 255 255 255 196) 6
    $g.DrawLine($core, 48, 156, 48, 8)
    $core.Dispose()
    Save $bmp $g "attack_spark_v3.png"
}

function Make-Zombie {
    $pair = New-Bmp 112 132
    $bmp = $pair[0]; $g = $pair[1]
    $b = Brush (C 255 29 154 78)
    $g.FillEllipse($b, 32, 22, 48, 46)
    $g.FillEllipse($b, 30, 62, 52, 54)
    $b.Dispose()
    $robe = Brush (C 255 25 78 54)
    FillRound $g 25 58 62 58 14 $robe
    $robe.Dispose()
    $hat = Brush (C 255 18 36 25)
    $g.FillRectangle($hat, 23, 42, 66, 12)
    $g.FillRectangle($hat, 38, 22, 36, 22)
    $hat.Dispose()
    $paper = Brush (C 255 248 201 48)
    FillRound $g 46 56 20 40 4 $paper
    $paper.Dispose()
    $outline = Pen (C 230 13 52 32) 4
    $g.DrawEllipse($outline, 32, 22, 48, 46)
    $g.DrawRectangle($outline, 23, 42, 66, 12)
    $outline.Dispose()
    Save $bmp $g "enemy_zombie_v3.png"
}

function Make-RedPlatform {
    $pair = New-Bmp 420 188
    $bmp = $pair[0]; $g = $pair[1]
    $shadow = Brush (C 90 0 0 0)
    $g.FillEllipse($shadow, 42, 132, 336, 36)
    $shadow.Dispose()
    $red = Brush (C 255 162 19 27)
    FillRound $g 42 84 336 68 20 $red
    $red.Dispose()
    $gold = Brush (C 255 255 191 34)
    for ($i = 0; $i -lt 18; $i++) { $g.FillEllipse($gold, 58 + $i * 17, 96, 12, 12) }
    $gold.Dispose()
    $flame = Brush (C 235 255 174 25)
    for ($i = 0; $i -lt 24; $i++) {
        $x = 50 + $i * 13
        $g.FillPolygon($flame, @(
            [System.Drawing.Point]::new($x, 151),
            [System.Drawing.Point]::new($x + 13, 151),
            [System.Drawing.Point]::new($x + 7, 178)
        ))
    }
    $flame.Dispose()
    $pen = Pen (C 255 73 14 17) 7
    StrokeRound $g 42 84 336 68 20 $pen
    $pen.Dispose()
    Save $bmp $g "enemy_red_platform_v3.png"
}

function Make-Boss {
    $pair = New-Bmp 420 500
    $bmp = $pair[0]; $g = $pair[1]
    $shadow = Brush (C 92 0 0 0)
    $g.FillEllipse($shadow, 72, 400, 276, 42)
    $shadow.Dispose()
    $body = [System.Drawing.Drawing2D.LinearGradientBrush]::new([System.Drawing.Rectangle]::new(105,150,210,250), (C 255 194 134 78), (C 255 95 60 44), 90)
    FillRound $g 105 150 210 250 54 $body
    $body.Dispose()
    $arm = Brush (C 255 70 43 32)
    $g.FillEllipse($arm, 42, 240, 100, 86)
    $g.FillEllipse($arm, 278, 240, 100, 86)
    $arm.Dispose()
    $face = Brush (C 255 226 170 88)
    $g.FillEllipse($face, 126, 82, 168, 158)
    $face.Dispose()
    $horn = Brush (C 255 72 46 33)
    $g.FillPolygon($horn, @([System.Drawing.Point]::new(142,102),[System.Drawing.Point]::new(74,30),[System.Drawing.Point]::new(178,82)))
    $g.FillPolygon($horn, @([System.Drawing.Point]::new(278,102),[System.Drawing.Point]::new(346,30),[System.Drawing.Point]::new(242,82)))
    $horn.Dispose()
    $eye = Brush (C 255 18 14 11)
    $g.FillEllipse($eye, 164, 148, 22, 20); $g.FillEllipse($eye, 232, 148, 22, 20)
    $eye.Dispose()
    $mouth = Pen (C 255 75 22 19) 8
    $g.DrawArc($mouth, 170, 184, 80, 42, 15, 150)
    $mouth.Dispose()
    $outline = Pen (C 238 43 26 19) 8
    $g.DrawEllipse($outline, 126, 82, 168, 158)
    StrokeRound $g 105 150 210 250 54 $outline
    $outline.Dispose()
    Save $bmp $g "boss_v3.png"
}

function Make-Bubble([string]$name, $c1, $c2) {
    $pair = New-Bmp 210 210
    $bmp = $pair[0]; $g = $pair[1]
    for ($r = 96; $r -gt 8; $r -= 6) {
        $a = [int](170 * (1 - $r / 110))
        $b = Brush (C $a $c1.R $c1.G $c1.B)
        $g.FillEllipse($b, 105-$r, 105-$r, $r*2, $r*2)
        $b.Dispose()
    }
    $brush = [System.Drawing.Drawing2D.LinearGradientBrush]::new([System.Drawing.Rectangle]::new(32,32,146,146), $c1, $c2, 45)
    $g.FillEllipse($brush, 32, 32, 146, 146); $brush.Dispose()
    $pen = Pen (C 240 255 255 255) 5
    $g.DrawEllipse($pen, 42, 42, 126, 126); $pen.Dispose()
    Save $bmp $g $name
}

function Get-CnFontFamily {
    $names = @("Microsoft YaHei", "SimHei", "Microsoft JhengHei", "Arial Unicode MS", "Arial")
    foreach ($name in $names) {
        try {
            return [System.Drawing.FontFamily]::new($name)
        } catch {
        }
    }
    return [System.Drawing.FontFamily]::GenericSansSerif
}

function Draw-OutlinedCenter($g, [string]$text, [float]$size, [float]$y) {
    $family = Get-CnFontFamily
    $path = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $format = [System.Drawing.StringFormat]::new()
    $format.Alignment = [System.Drawing.StringAlignment]::Center
    $format.LineAlignment = [System.Drawing.StringAlignment]::Center
    $rect = [System.Drawing.RectangleF]::new(0, $y, 210, 64)
    $path.AddString($text, $family, [int][System.Drawing.FontStyle]::Bold, $size, $rect, $format)
    $outline = Pen (C 230 92 24 115) 6
    $g.DrawPath($outline, $path)
    $outline.Dispose()
    $fill = Brush (C 255 255 255 255)
    $g.FillPath($fill, $path)
    $fill.Dispose()
    $path.Dispose()
    $format.Dispose()
    $family.Dispose()
}

function Make-BoostIcon([string]$name, [string]$label, $c1, $c2, [float]$fontSize) {
    $pair = New-Bmp 210 210
    $bmp = $pair[0]; $g = $pair[1]
    for ($r = 96; $r -gt 8; $r -= 6) {
        $a = [int](170 * (1 - $r / 110))
        $b = Brush (C $a $c1.R $c1.G $c1.B)
        $g.FillEllipse($b, 105-$r, 105-$r, $r*2, $r*2)
        $b.Dispose()
    }
    $brush = [System.Drawing.Drawing2D.LinearGradientBrush]::new([System.Drawing.Rectangle]::new(28,28,154,154), $c1, $c2, 45)
    $g.FillEllipse($brush, 28, 28, 154, 154); $brush.Dispose()
    $pen = Pen (C 245 255 255 255) 6
    $g.DrawEllipse($pen, 39, 39, 132, 132); $pen.Dispose()
    Draw-OutlinedCenter $g $label $fontSize 74
    Save $bmp $g $name
}

function Make-RewardTower {
    $pair = New-Bmp 248 560
    $bmp = $pair[0]; $g = $pair[1]
    for ($i = 0; $i -lt 5; $i++) {
        $y = 24 + $i * 96
        $shadow = Brush (C 100 0 0 0)
        FillRound $g 18 ($y+10) 212 76 16 $shadow
        $shadow.Dispose()
        $gold = [System.Drawing.Drawing2D.LinearGradientBrush]::new([System.Drawing.Rectangle]::new(22,$y,204,72), (C 255 255 219 86), (C 255 172 88 34), 90)
        FillRound $g 22 $y 204 72 16 $gold
        $gold.Dispose()
        $pen = Pen (C 255 82 35 20) 5
        StrokeRound $g 22 $y 204 72 16 $pen
        $pen.Dispose()
    }
    Save $bmp $g "reward_tower_v3.png"
}

function Make-Impact {
    $pair = New-Bmp 220 220
    $bmp = $pair[0]; $g = $pair[1]
    for ($i = 0; $i -lt 18; $i++) {
        $angle = $i * 20 * [Math]::PI / 180
        $pen = Pen (C 210 255 230 45) (8 + ($i % 3))
        $g.DrawLine($pen, 110, 110, 110 + [Math]::Cos($angle)*95, 110 + [Math]::Sin($angle)*95)
        $pen.Dispose()
    }
    $b = Brush (C 230 255 255 180)
    $g.FillEllipse($b, 64, 64, 92, 92)
    $b.Dispose()
    Save $bmp $g "impact_gold_v3.png"
}

Make-BridgeBackground
Make-Soldier "soldier_gold_v3.png" $false
Make-Soldier "soldier_white_v3.png" $true
Make-AttackSpark
Make-Zombie
Make-RedPlatform
Make-Boss
Make-Bubble "boost_attack_v3.png" ([System.Drawing.Color]::FromArgb(255,130,57,210)) ([System.Drawing.Color]::FromArgb(255,255,126,247))
Make-Bubble "boost_count_v3.png" ([System.Drawing.Color]::FromArgb(255,37,106,235)) ([System.Drawing.Color]::FromArgb(255,75,218,255))
$attackLabel = "$([char]0x653B)$([char]0x51FB)"
$countLabel = "$([char]0x4EBA)$([char]0x6570)"
Make-BoostIcon "boost_attack_x2_v3.png" ($attackLabel + "x2") ([System.Drawing.Color]::FromArgb(255,130,57,210)) ([System.Drawing.Color]::FromArgb(255,255,126,247)) 34
Make-BoostIcon "boost_attack_plus5_v3.png" ($attackLabel + "+5") ([System.Drawing.Color]::FromArgb(255,130,57,210)) ([System.Drawing.Color]::FromArgb(255,255,126,247)) 34
Make-BoostIcon "boost_count_184_v3.png" ($countLabel + "+184") ([System.Drawing.Color]::FromArgb(255,37,106,235)) ([System.Drawing.Color]::FromArgb(255,75,218,255)) 27
Make-BoostIcon "boost_attack_1200_v3.png" ($attackLabel + "+1200") ([System.Drawing.Color]::FromArgb(255,130,57,210)) ([System.Drawing.Color]::FromArgb(255,255,126,247)) 25
Make-RewardTower
Make-Impact

Write-Host "Generated BridgeDefense V3 art under $outPath"
