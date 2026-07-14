param(
    [string]$OutDir = "engine/Assets/Resources/BridgeDefenseV4"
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
    @($bmp, $g)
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

function Get-CnFontFamily {
    $names = @("Microsoft YaHei", "SimHei", "Microsoft JhengHei", "Arial Unicode MS", "Arial")
    foreach ($name in $names) {
        try { return [System.Drawing.FontFamily]::new($name) } catch {}
    }
    [System.Drawing.FontFamily]::GenericSansSerif
}

function Draw-OutlinedCenter($g, [string]$text, [float]$size, [float]$y, [float]$w = 240, [float]$h = 74) {
    $family = Get-CnFontFamily
    $path = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $format = [System.Drawing.StringFormat]::new()
    $format.Alignment = [System.Drawing.StringAlignment]::Center
    $format.LineAlignment = [System.Drawing.StringAlignment]::Center
    $rect = [System.Drawing.RectangleF]::new(0, $y, $w, $h)
    $path.AddString($text, $family, [int][System.Drawing.FontStyle]::Bold, $size, $rect, $format)
    $outline = Pen (C 235 87 27 112) 7
    $g.DrawPath($outline, $path)
    $outline.Dispose()
    $fill = Brush (C 255 255 255 255)
    $g.FillPath($fill, $path)
    $fill.Dispose()
    $path.Dispose()
    $format.Dispose()
    $family.Dispose()
}

function DrawChain($g, [float]$x, [float]$y1, [float]$y2, [float]$tilt) {
    $dark = Pen (C 245 13 12 14) 8
    $hi = Pen (C 120 118 78 62) 2
    for ($y = $y1; $y -lt $y2; $y += 42) {
        $wiggle = [Math]::Sin($y * .025) * 8
        $rect = [System.Drawing.RectangleF]::new($x + $wiggle, $y, 40, 20)
        $g.DrawArc($dark, $rect, 0 + $tilt, 310)
        $g.DrawArc($hi, $rect, 38 + $tilt, 116)
    }
    $dark.Dispose()
    $hi.Dispose()
}

function Make-BridgeBackground {
    $pair = New-Bmp 720 1280 $false
    $bmp = $pair[0]; $g = $pair[1]

    $bg = [System.Drawing.Drawing2D.LinearGradientBrush]::new([System.Drawing.Rectangle]::new(0, 0, 720, 1280), (C 255 120 23 72), (C 255 43 10 38), 90)
    $g.FillRectangle($bg, 0, 0, 720, 1280)
    $bg.Dispose()

    $mist1 = Brush (C 38 255 55 166)
    $mist2 = Brush (C 32 72 16 62)
    for ($i = 0; $i -lt 18; $i++) {
        $x = if ($i % 2 -eq 0) { -185 } else { 548 }
        $y = -30 + $i * 76
        $g.FillEllipse($mist1, $x, $y, 340, 176)
        $g.FillEllipse($mist2, $x + 28, $y + 18, 250, 120)
    }
    $mist1.Dispose(); $mist2.Dispose()

    $bridgeRect = [System.Drawing.Rectangle]::new(70, -8, 580, 1296)
    $wood = [System.Drawing.Drawing2D.LinearGradientBrush]::new($bridgeRect, (C 255 77 48 39), (C 255 151 101 72), 0)
    $g.FillRectangle($wood, $bridgeRect)
    $wood.Dispose()

    $centerShade = [System.Drawing.Drawing2D.LinearGradientBrush]::new([System.Drawing.Rectangle]::new(70, 0, 580, 1280), (C 58 255 214 152), (C 18 0 0 0), 90)
    $g.FillRectangle($centerShade, 92, 0, 536, 1280)
    $centerShade.Dispose()

    $edge = Brush (C 255 39 27 25)
    $g.FillRectangle($edge, 70, 0, 24, 1280)
    $g.FillRectangle($edge, 626, 0, 24, 1280)
    $edge.Dispose()

    $rand = [System.Random]::new(404)
    for ($row = -1; $row -lt 20; $row++) {
        $y = $row * 72 + 20
        $shadow = Pen (C 225 35 21 17) 7
        $g.DrawLine($shadow, 74, $y, 646, $y + [Math]::Sin($row * .6) * 7)
        $shadow.Dispose()
        $hi = Pen (C 90 232 170 116) 2
        $g.DrawLine($hi, 94, $y + 8, 622, $y + 8 + [Math]::Cos($row) * 4)
        $hi.Dispose()
    }

    for ($i = 0; $i -lt 300; $i++) {
        $x = $rand.Next(105, 610)
        $y = $rand.Next(0, 1280)
        $len = $rand.Next(26, 130)
        $a = $rand.Next(24, 78)
        $pen = Pen (C $a 32 20 17) ($rand.Next(2, 5))
        $pts = [System.Drawing.PointF[]]::new(4)
        $pts[0] = [System.Drawing.PointF]::new($x, $y)
        $pts[1] = [System.Drawing.PointF]::new($x + $len * .32, $y + $rand.Next(-12, 12))
        $pts[2] = [System.Drawing.PointF]::new($x + $len * .7, $y + $rand.Next(-10, 10))
        $pts[3] = [System.Drawing.PointF]::new($x + $len, $y + $rand.Next(-8, 8))
        $g.DrawCurve($pen, $pts)
        $pen.Dispose()
    }

    $nail = Brush (C 160 30 20 18)
    for ($y = 44; $y -lt 1280; $y += 72) {
        foreach ($x in @(112, 602)) {
            $g.FillEllipse($nail, $x - 4, $y - 4, 8, 8)
            $g.FillEllipse($nail, $x - 4, $y + 25, 8, 8)
        }
    }
    $nail.Dispose()

    DrawChain $g 26 -8 1300 18
    DrawChain $g 656 -8 1300 -18

    $postBrush = [System.Drawing.Drawing2D.LinearGradientBrush]::new([System.Drawing.Rectangle]::new(0, 0, 50, 90), (C 255 83 56 44), (C 255 34 23 21), 0)
    $postPen = Pen (C 235 24 18 16) 5
    for ($y = 38; $y -lt 1280; $y += 142) {
        $g.FillRectangle($postBrush, 42, $y, 38, 82)
        $g.DrawRectangle($postPen, 42, $y, 38, 82)
        $g.FillRectangle($postBrush, 640, $y + 22, 38, 82)
        $g.DrawRectangle($postPen, 640, $y + 22, 38, 82)
    }
    $postBrush.Dispose(); $postPen.Dispose()

    Save $bmp $g "battle_bridge_bg_v4.png"
}

function DrawSoldier($g, [float]$x, [float]$y, $face, $armor, $armor2, $helm, $shield, $accent, [float]$scale) {
    $shadow = Brush (C 82 0 0 0)
    $g.FillEllipse($shadow, $x + 4*$scale, $y + 122*$scale, 120*$scale, 26*$scale)
    $shadow.Dispose()

    $shaft = Pen (C 255 55 38 23) (6*$scale)
    $shaft.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $shaft.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $g.DrawLine($shaft, $x + 98*$scale, $y + 118*$scale, $x + 122*$scale, $y + 18*$scale)
    $shaft.Dispose()
    $tip = Brush (C 255 255 227 83)
    $g.FillPolygon($tip, @(
        [System.Drawing.PointF]::new($x + 116*$scale, $y + 14*$scale),
        [System.Drawing.PointF]::new($x + 132*$scale, $y + 14*$scale),
        [System.Drawing.PointF]::new($x + 124*$scale, $y - 8*$scale)
    ))
    $tip.Dispose()

    $leg = Brush (C 255 32 63 150)
    $g.FillRectangle($leg, $x + 50*$scale, $y + 103*$scale, 12*$scale, 28*$scale)
    $g.FillRectangle($leg, $x + 78*$scale, $y + 103*$scale, 12*$scale, 28*$scale)
    $leg.Dispose()

    $b = Brush $armor2
    FillRound $g ($x + 35*$scale) ($y + 62*$scale) (70*$scale) (58*$scale) (16*$scale) $b
    $b.Dispose()
    $b = Brush $armor
    FillRound $g ($x + 39*$scale) ($y + 56*$scale) (62*$scale) (42*$scale) (13*$scale) $b
    $b.Dispose()

    $b = Brush $face
    $g.FillEllipse($b, $x + 45*$scale, $y + 32*$scale, 50*$scale, 48*$scale)
    $b.Dispose()
    $b = Brush $helm
    $g.FillPie($b, $x + 35*$scale, $y + 14*$scale, 70*$scale, 58*$scale, 188, 165)
    $g.FillRectangle($b, $x + 34*$scale, $y + 42*$scale, 74*$scale, 15*$scale)
    $b.Dispose()
    $b = Brush $accent
    $g.FillPolygon($b, @(
        [System.Drawing.PointF]::new($x + 70*$scale, $y + 6*$scale),
        [System.Drawing.PointF]::new($x + 84*$scale, $y + 0*$scale),
        [System.Drawing.PointF]::new($x + 78*$scale, $y + 28*$scale)
    ))
    $b.Dispose()

    $b = Brush $shield
    $g.FillPie($b, $x + 11*$scale, $y + 68*$scale, 48*$scale, 64*$scale, 242, 236)
    $b.Dispose()
    $shine = Brush (C 100 255 255 255)
    $g.FillPie($shine, $x + 18*$scale, $y + 72*$scale, 28*$scale, 40*$scale, 250, 120)
    $shine.Dispose()

    $eye = Brush (C 255 28 22 18)
    $g.FillEllipse($eye, $x + 56*$scale, $y + 52*$scale, 7*$scale, 6*$scale)
    $g.FillEllipse($eye, $x + 79*$scale, $y + 52*$scale, 7*$scale, 6*$scale)
    $eye.Dispose()

    $outline = Pen (C 230 28 22 19) (3.5*$scale)
    $g.DrawEllipse($outline, $x + 45*$scale, $y + 32*$scale, 50*$scale, 48*$scale)
    StrokeRound $g ($x + 35*$scale) ($y + 62*$scale) (70*$scale) (58*$scale) (16*$scale) $outline
    $g.DrawPie($outline, $x + 11*$scale, $y + 68*$scale, 48*$scale, 64*$scale, 242, 236)
    $outline.Dispose()
}

function Make-Soldier([string]$name, [bool]$white) {
    $pair = New-Bmp 170 196
    $bmp = $pair[0]; $g = $pair[1]
    if ($white) {
        DrawSoldier $g 18 30 (C 255 235 228 200) (C 255 246 248 242) (C 255 207 226 246) (C 255 255 226 69) (C 255 48 105 228) (C 255 255 249 132) 1.05
    } else {
        DrawSoldier $g 18 30 (C 255 230 173 62) (C 255 255 222 43) (C 255 215 142 22) (C 255 255 232 86) (C 255 107 69 34) (C 255 255 249 132) 1.05
    }
    Save $bmp $g $name
}

function Make-AttackSpark {
    $pair = New-Bmp 144 240
    $bmp = $pair[0]; $g = $pair[1]
    for ($i = 0; $i -lt 18; $i++) {
        $a = [Math]::Max(34, 205 - $i * 8)
        $w = [Math]::Max(2, 24 - $i)
        $pen = Pen (C $a 255 226 28) $w
        $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
        $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
        $x1 = 72 + [Math]::Sin($i * 1.7) * 28
        $x2 = 72 + [Math]::Cos($i * 1.31) * 22
        $g.DrawBezier($pen, $x1, 226 - $i*4, 34 + ($i % 5)*8, 150, 108 - ($i % 4)*10, 80, $x2, 12 + $i*3)
        $pen.Dispose()
    }
    $core = Pen (C 255 255 255 176) 8
    $core.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $core.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $g.DrawLine($core, 72, 226, 72, 10)
    $core.Dispose()
    Save $bmp $g "attack_spark_v4.png"
}

function Make-Zombie {
    $pair = New-Bmp 150 190
    $bmp = $pair[0]; $g = $pair[1]
    $shadow = Brush (C 86 0 0 0)
    $g.FillEllipse($shadow, 24, 158, 104, 24)
    $shadow.Dispose()
    $skin = Brush (C 255 45 164 86)
    $g.FillEllipse($skin, 45, 24, 62, 58)
    $skin.Dispose()
    $robe = Brush (C 255 23 84 58)
    FillRound $g 35 78 80 82 18 $robe
    $robe.Dispose()
    $dark = Brush (C 255 13 44 33)
    $g.FillRectangle($dark, 31, 52, 88, 14)
    $g.FillRectangle($dark, 54, 23, 42, 34)
    $dark.Dispose()
    $paper = Brush (C 255 250 216 54)
    FillRound $g 62 70 28 58 5 $paper
    $paper.Dispose()
    $mark = Pen (C 255 152 31 28) 3
    $g.DrawLine($mark, 68, 84, 84, 84)
    $g.DrawLine($mark, 72, 96, 80, 116)
    $mark.Dispose()
    $eye = Brush (C 255 12 38 24)
    $g.FillEllipse($eye, 58, 50, 8, 8)
    $g.FillEllipse($eye, 86, 50, 8, 8)
    $eye.Dispose()
    $outline = Pen (C 230 12 45 30) 5
    $g.DrawEllipse($outline, 45, 24, 62, 58)
    StrokeRound $g 35 78 80 82 18 $outline
    $outline.Dispose()
    Save $bmp $g "enemy_zombie_v4.png"
}

function Make-RedPlatform {
    $pair = New-Bmp 560 280
    $bmp = $pair[0]; $g = $pair[1]
    $shadow = Brush (C 110 0 0 0)
    $g.FillEllipse($shadow, 54, 198, 452, 42)
    $shadow.Dispose()

    $under = [System.Drawing.Drawing2D.LinearGradientBrush]::new([System.Drawing.Rectangle]::new(46, 146, 468, 84), (C 255 142 20 25), (C 255 70 9 18), 90)
    FillRound $g 46 146 468 84 28 $under
    $under.Dispose()
    $baseGrad = [System.Drawing.Drawing2D.LinearGradientBrush]::new([System.Drawing.Rectangle]::new(54, 118, 452, 82), (C 255 235 52 39), (C 255 124 7 18), 90)
    FillRound $g 54 118 452 82 26 $baseGrad
    $baseGrad.Dispose()
    $top = Brush (C 255 244 203 44)
    for ($x = 74; $x -lt 490; $x += 28) {
        $g.FillEllipse($top, $x, 132, 13, 13)
        $g.FillRectangle($top, $x + 4, 144, 5, 54)
    }
    $top.Dispose()
    $edge = Pen (C 245 75 17 20) 7
    StrokeRound $g 54 118 452 82 26 $edge
    $edge.Dispose()
    $canopy = [System.Drawing.Drawing2D.LinearGradientBrush]::new([System.Drawing.Rectangle]::new(70, 46, 420, 98), (C 255 255 54 46), (C 255 104 7 18), 0)
    FillRound $g 70 56 420 82 24 $canopy
    $canopy.Dispose()
    $rim = Pen (C 255 255 208 51) 5
    $g.DrawLine($rim, 78, 73, 478, 73)
    $g.DrawLine($rim, 78, 124, 478, 124)
    $rim.Dispose()
    $shine = Pen (C 100 255 245 180) 3
    for ($x = 96; $x -lt 456; $x += 48) {
        $g.DrawLine($shine, $x, 66, $x + 28, 66)
    }
    $shine.Dispose()
    $flame = Brush (C 210 255 80 28)
    for ($i = 0; $i -lt 20; $i++) {
        $x = 70 + $i * 21
        $g.FillPie($flame, $x, 18 + ($i % 4)*5, 34, 74, 220, 100)
    }
    $flame.Dispose()
    $ember = Brush (C 230 255 207 48)
    for ($i = 0; $i -lt 14; $i++) {
        $x = 92 + $i * 29
        $g.FillEllipse($ember, $x, 96 + ($i % 2)*8, 8, 8)
    }
    $ember.Dispose()
    Save $bmp $g "enemy_red_platform_v4.png"
}

function Make-Boss {
    $pair = New-Bmp 560 640
    $bmp = $pair[0]; $g = $pair[1]
    $shadow = Brush (C 100 0 0 0)
    $g.FillEllipse($shadow, 94, 528, 372, 58)
    $shadow.Dispose()
    $body = [System.Drawing.Drawing2D.LinearGradientBrush]::new([System.Drawing.Rectangle]::new(112, 210, 336, 342), (C 255 128 76 50), (C 255 58 35 31), 90)
    FillRound $g 112 210 336 342 72 $body
    $body.Dispose()
    $belly = Brush (C 255 176 108 62)
    $g.FillEllipse($belly, 178, 304, 204, 178)
    $belly.Dispose()
    $head = [System.Drawing.Drawing2D.LinearGradientBrush]::new([System.Drawing.Rectangle]::new(128, 78, 304, 226), (C 255 228 142 70), (C 255 112 54 38), 90)
    $g.FillEllipse($head, 128, 78, 304, 226)
    $head.Dispose()
    $horn = Brush (C 255 54 36 27)
    $g.FillPolygon($horn, @([System.Drawing.Point]::new(172,122),[System.Drawing.Point]::new(42,32),[System.Drawing.Point]::new(222,86)))
    $g.FillPolygon($horn, @([System.Drawing.Point]::new(388,122),[System.Drawing.Point]::new(518,32),[System.Drawing.Point]::new(338,86)))
    $horn.Dispose()
    $mask = Brush (C 150 215 42 24)
    $g.FillPie($mask, 162, 70, 236, 192, 190, 160)
    $mask.Dispose()
    $brow = Pen (C 255 48 22 18) 12
    $brow.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $brow.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $g.DrawLine($brow, 202, 148, 250, 166)
    $g.DrawLine($brow, 358, 148, 310, 166)
    $brow.Dispose()
    $eye = Brush (C 255 18 12 10)
    $g.FillEllipse($eye, 218, 168, 30, 24)
    $g.FillEllipse($eye, 312, 168, 30, 24)
    $eye.Dispose()
    $mouthBrush = Brush (C 255 65 12 14)
    FillRound $g 214 218 132 42 18 $mouthBrush
    $mouthBrush.Dispose()
    $tooth = Brush (C 255 255 236 178)
    for ($x = 232; $x -le 312; $x += 28) {
        $g.FillPolygon($tooth, @(
            [System.Drawing.Point]::new($x, 220),
            [System.Drawing.Point]::new($x + 16, 220),
            [System.Drawing.Point]::new($x + 8, 244)
        ))
    }
    $tooth.Dispose()
    $arm = Brush (C 255 82 51 39)
    FillRound $g 62 270 102 202 34 $arm
    FillRound $g 396 270 102 202 34 $arm
    $arm.Dispose()
    $club = Pen (C 255 64 42 31) 20
    $club.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $club.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $g.DrawLine($club, 414, 290, 500, 186)
    $club.Dispose()
    $spike = Brush (C 255 38 24 18)
    for ($x = 164; $x -le 380; $x += 36) {
        $g.FillPolygon($spike, @(
            [System.Drawing.Point]::new($x, 226),
            [System.Drawing.Point]::new($x + 18, 190),
            [System.Drawing.Point]::new($x + 36, 226)
        ))
    }
    $spike.Dispose()
    $outline = Pen (C 238 38 24 18) 9
    $g.DrawEllipse($outline, 128, 78, 304, 226)
    StrokeRound $g 112 210 336 342 72 $outline
    StrokeRound $g 62 270 102 202 34 $outline
    StrokeRound $g 396 270 102 202 34 $outline
    $outline.Dispose()
    $glow = Pen (C 130 255 69 26) 6
    for ($i = 0; $i -lt 18; $i++) {
        $a = $i * 20 * [Math]::PI / 180
        $g.DrawLine($glow, 280, 82, 280 + [Math]::Cos($a) * 190, 120 + [Math]::Sin($a) * 78)
    }
    $glow.Dispose()
    Save $bmp $g "boss_v4.png"
}

function Make-RewardTower {
    $pair = New-Bmp 320 680
    $bmp = $pair[0]; $g = $pair[1]
    $shadow = Brush (C 80 0 0 0)
    $g.FillEllipse($shadow, 20, 620, 280, 34)
    $shadow.Dispose()
    for ($i = 0; $i -lt 6; $i++) {
        $y = 34 + $i * 96
        $grad = [System.Drawing.Drawing2D.LinearGradientBrush]::new([System.Drawing.Rectangle]::new(36, $y, 248, 74), (C 255 255 226 96), (C 255 172 83 28), 90)
        FillRound $g 36 $y 248 74 18 $grad
        $grad.Dispose()
        $pen = Pen (C 255 86 36 18) 5
        StrokeRound $g 36 $y 248 74 18 $pen
        $pen.Dispose()
        $hi = Pen (C 120 255 255 220) 3
        $g.DrawLine($hi, 54, $y + 16, 264, $y + 16)
        $hi.Dispose()
    }
    Save $bmp $g "reward_tower_v4.png"
}

function Make-Impact {
    $pair = New-Bmp 280 280
    $bmp = $pair[0]; $g = $pair[1]
    for ($i = 0; $i -lt 28; $i++) {
        $angle = $i * 360 / 28 * [Math]::PI / 180
        $len = 92 + ($i % 4) * 16
        $pen = Pen (C 220 255 226 30) (7 + ($i % 4))
        $g.DrawLine($pen, 140, 140, 140 + [Math]::Cos($angle) * $len, 140 + [Math]::Sin($angle) * $len)
        $pen.Dispose()
    }
    $outer = Brush (C 210 255 76 26)
    $g.FillEllipse($outer, 64, 64, 152, 152)
    $outer.Dispose()
    $inner = Brush (C 245 255 255 196)
    $g.FillEllipse($inner, 90, 90, 100, 100)
    $inner.Dispose()
    Save $bmp $g "impact_gold_v4.png"
}

function Make-BoostIcon([string]$name, [string]$label, $c1, $c2, [float]$fontSize) {
    $pair = New-Bmp 240 240
    $bmp = $pair[0]; $g = $pair[1]
    for ($r = 112; $r -gt 12; $r -= 7) {
        $a = [int](175 * (1 - $r / 124))
        $b = Brush (C $a $c1.R $c1.G $c1.B)
        $g.FillEllipse($b, 120-$r, 120-$r, $r*2, $r*2)
        $b.Dispose()
    }
    $brush = [System.Drawing.Drawing2D.LinearGradientBrush]::new([System.Drawing.Rectangle]::new(28, 28, 184, 184), $c1, $c2, 45)
    $g.FillEllipse($brush, 28, 28, 184, 184)
    $brush.Dispose()
    $pen = Pen (C 246 255 255 255) 7
    $g.DrawEllipse($pen, 44, 44, 152, 152)
    $pen.Dispose()
    Draw-OutlinedCenter $g $label $fontSize 84 240 78
    Save $bmp $g $name
}

Make-BridgeBackground
Make-Soldier "soldier_gold_v4.png" $false
Make-Soldier "soldier_white_v4.png" $true
Make-AttackSpark
Make-Zombie
Make-RedPlatform
Make-Boss
Make-RewardTower
Make-Impact

$attackLabel = "$([char]0x653B)$([char]0x51FB)"
$countLabel = "$([char]0x4EBA)$([char]0x6570)"
Make-BoostIcon "boost_attack_x2_v4.png" ($attackLabel + "x2") ([System.Drawing.Color]::FromArgb(255,130,57,210)) ([System.Drawing.Color]::FromArgb(255,255,126,247)) 38
Make-BoostIcon "boost_attack_plus5_v4.png" ($attackLabel + "+5") ([System.Drawing.Color]::FromArgb(255,130,57,210)) ([System.Drawing.Color]::FromArgb(255,255,126,247)) 38
Make-BoostIcon "boost_count_184_v4.png" ($countLabel + "+184") ([System.Drawing.Color]::FromArgb(255,37,106,235)) ([System.Drawing.Color]::FromArgb(255,75,218,255)) 31
Make-BoostIcon "boost_attack_1200_v4.png" ($attackLabel + "+1200") ([System.Drawing.Color]::FromArgb(255,130,57,210)) ([System.Drawing.Color]::FromArgb(255,255,126,247)) 28

Write-Host "Generated BridgeDefense V4 art under $outPath"
