param(
    [string]$OutDir = "engine/Assets/Resources/BridgeDefenseV2"
)

Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.Windows.Forms

$ErrorActionPreference = "Stop"
$root = Resolve-Path "."
$outPath = Join-Path $root $OutDir
New-Item -ItemType Directory -Force -Path $outPath | Out-Null

function Color([int]$a, [int]$r, [int]$g, [int]$b) {
    return [System.Drawing.Color]::FromArgb($a, $r, $g, $b)
}

function New-Bitmap([int]$w, [int]$h, [bool]$transparent = $true) {
    $bmp = New-Object System.Drawing.Bitmap($w, $h, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    if ($transparent) {
        $g.Clear([System.Drawing.Color]::Transparent)
    } else {
        $g.Clear((Color 255 86 48 37))
    }
    return @($bmp, $g)
}

function Save-Png($bmp, [string]$name) {
    $path = Join-Path $outPath $name
    $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
}

function RoundedPath([float]$x, [float]$y, [float]$w, [float]$h, [float]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $r * 2
    $p.AddArc($x, $y, $d, $d, 180, 90)
    $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    return $p
}

function FillRounded($g, [float]$x, [float]$y, [float]$w, [float]$h, [float]$r, $brush) {
    $p = RoundedPath $x $y $w $h $r
    $g.FillPath($brush, $p)
    $p.Dispose()
}

function StrokeRounded($g, [float]$x, [float]$y, [float]$w, [float]$h, [float]$r, $pen) {
    $p = RoundedPath $x $y $w $h $r
    $g.DrawPath($pen, $p)
    $p.Dispose()
}

function Draw-Spark($g, [float]$cx, [float]$cy, [float]$s, $color) {
    $pen = New-Object System.Drawing.Pen($color, [Math]::Max(1, $s / 5))
    $g.DrawLine($pen, $cx - $s, $cy, $cx + $s, $cy)
    $g.DrawLine($pen, $cx, $cy - $s, $cx, $cy + $s)
    $g.DrawLine($pen, $cx - $s * .7, $cy - $s * .7, $cx + $s * .7, $cy + $s * .7)
    $g.DrawLine($pen, $cx - $s * .7, $cy + $s * .7, $cx + $s * .7, $cy - $s * .7)
    $pen.Dispose()
}

function Draw-Shaft($g, [float]$x1, [float]$y1, [float]$x2, [float]$y2, [float]$w, $main, $hi) {
    $pen = New-Object System.Drawing.Pen($main, $w)
    $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $g.DrawLine($pen, $x1, $y1, $x2, $y2)
    $pen.Dispose()
    $pen = New-Object System.Drawing.Pen($hi, [Math]::Max(1, $w * .25))
    $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $g.DrawLine($pen, $x1 + 2, $y1, $x2 + 2, $y2)
    $pen.Dispose()
}

function Make-BridgePlank {
    $pair = New-Bitmap 768 256 $false
    $bmp = $pair[0]; $g = $pair[1]
    $rect = [System.Drawing.Rectangle]::new(0, 0, 768, 256)
    $grad = New-Object System.Drawing.Drawing2D.LinearGradientBrush($rect, (Color 255 83 45 34), (Color 255 143 91 55), 90)
    $g.FillRectangle($grad, $rect)
    $grad.Dispose()
    for ($i = 0; $i -lt 7; $i++) {
        $y = $i * 42 + 12
        $pen = New-Object System.Drawing.Pen((Color 115 52 27 19), 5)
        $g.DrawLine($pen, 0, $y, 768, $y + [Math]::Sin($i) * 4)
        $pen.Dispose()
    }
    $rand = New-Object Random 31
    for ($i = 0; $i -lt 70; $i++) {
        $x = $rand.Next(14, 744)
        $y = $rand.Next(18, 236)
        $len = $rand.Next(24, 110)
        $pen = New-Object System.Drawing.Pen((Color ($rand.Next(22, 56)) 34 18 12), $rand.Next(2, 5))
        $pts = New-Object 'System.Drawing.PointF[]' 3
        $pts[0] = New-Object System.Drawing.PointF([float]$x, [float]$y)
        $pts[1] = New-Object System.Drawing.PointF([float]($x + $len * .35), [float]($y + $rand.Next(-9, 9)))
        $pts[2] = New-Object System.Drawing.PointF([float]($x + $len), [float]($y + $rand.Next(-8, 8)))
        $g.DrawCurve($pen, $pts)
        $pen.Dispose()
    }
    foreach ($x in @(42, 726)) {
        for ($y = 35; $y -lt 240; $y += 44) {
            $b = New-Object System.Drawing.SolidBrush((Color 210 40 23 18))
            $g.FillEllipse($b, $x - 5, $y - 5, 10, 10)
            $b.Dispose()
            $b = New-Object System.Drawing.SolidBrush((Color 105 230 170 100))
            $g.FillEllipse($b, $x - 3, $y - 4, 3, 3)
            $b.Dispose()
        }
    }
    $pen = New-Object System.Drawing.Pen((Color 220 43 22 18), 12)
    $g.DrawLine($pen, 0, 4, 768, 4)
    $g.DrawLine($pen, 0, 252, 768, 252)
    $pen.Dispose()
    $g.Dispose(); Save-Png $bmp "bridge_plank_v2.png"
}

function Make-Post {
    $pair = New-Bitmap 160 260
    $bmp = $pair[0]; $g = $pair[1]
    $rect = [System.Drawing.Rectangle]::new(42, 26, 76, 198)
    $grad = New-Object System.Drawing.Drawing2D.LinearGradientBrush($rect, (Color 255 70 38 24), (Color 255 135 83 47), 0)
    $g.FillRectangle($grad, $rect)
    $grad.Dispose()
    $pen = New-Object System.Drawing.Pen((Color 240 37 21 15), 7)
    $g.DrawRectangle($pen, 42, 26, 76, 198)
    $pen.Dispose()
    for ($i = 0; $i -lt 5; $i++) {
        $pen = New-Object System.Drawing.Pen((Color 70 28 15 10), 3)
        $pts = New-Object 'System.Drawing.PointF[]' 3
        $pts[0] = New-Object System.Drawing.PointF([float]48, [float](54 + $i * 34))
        $pts[1] = New-Object System.Drawing.PointF([float]80, [float](46 + $i * 34))
        $pts[2] = New-Object System.Drawing.PointF([float]112, [float](62 + $i * 34))
        $g.DrawCurve($pen, $pts)
        $pen.Dispose()
    }
    $b = New-Object System.Drawing.SolidBrush((Color 230 34 21 17))
    $g.FillRectangle($b, 32, 16, 96, 28)
    $g.FillRectangle($b, 32, 216, 96, 26)
    $b.Dispose()
    $g.Dispose(); Save-Png $bmp "bridge_post_v2.png"
}

function Make-Rope {
    $pair = New-Bitmap 128 256
    $bmp = $pair[0]; $g = $pair[1]
    for ($i = 0; $i -lt 8; $i++) {
        Draw-Shaft $g (18 + $i * 5) 236 (104 + $i * 3) 18 8 (Color 235 33 19 16) (Color 120 112 70 48)
    }
    $g.Dispose(); Save-Png $bmp "bridge_rope_v2.png"
}

function Make-Gate([string]$name, [bool]$positive) {
    $pair = New-Bitmap 512 256
    $bmp = $pair[0]; $g = $pair[1]
    $fill1 = if ($positive) { Color 230 33 96 235 } else { Color 230 190 26 37 }
    $fill2 = if ($positive) { Color 235 87 205 255 } else { Color 235 255 95 58 }
    $edge = if ($positive) { Color 255 132 235 255 } else { Color 255 255 184 70 }
    $shadow = New-Object System.Drawing.SolidBrush((Color 82 0 0 0))
    FillRounded $g 36 44 440 154 24 $shadow
    $shadow.Dispose()
    $rect = [System.Drawing.Rectangle]::new(48, 34, 416, 154)
    $grad = New-Object System.Drawing.Drawing2D.LinearGradientBrush($rect, $fill1, $fill2, 90)
    FillRounded $g 48 34 416 154 22 $grad
    $grad.Dispose()
    $pen = New-Object System.Drawing.Pen((Color 255 36 22 20), 8)
    StrokeRounded $g 48 34 416 154 22 $pen
    $pen.Dispose()
    $pen = New-Object System.Drawing.Pen($edge, 5)
    StrokeRounded $g 59 45 394 132 18 $pen
    $pen.Dispose()
    $shine = New-Object System.Drawing.SolidBrush((Color 52 255 255 255))
    FillRounded $g 72 50 368 48 18 $shine
    $shine.Dispose()
    foreach ($x in @(72, 424)) {
        $b = New-Object System.Drawing.SolidBrush((Color 255 78 43 27))
        $g.FillRectangle($b, $x - 18, 18, 36, 196)
        $b.Dispose()
        $pen = New-Object System.Drawing.Pen((Color 220 35 20 14), 5)
        $g.DrawRectangle($pen, $x - 18, 18, 36, 196)
        $pen.Dispose()
    }
    Draw-Spark $g 80 58 16 $edge
    Draw-Spark $g 432 58 16 $edge
    $g.Dispose(); Save-Png $bmp $name
}

function Draw-Unit([System.Drawing.Graphics]$g, [int]$tier, [int]$x, [int]$y) {
    $pal = @(
        @{ body=Color 255 126 72 35; armor=Color 255 162 96 49; helm=Color 255 92 55 31; shield=Color 255 90 55 35; blade=Color 255 218 205 181 },
        @{ body=Color 255 86 96 105; armor=Color 255 165 172 174; helm=Color 255 196 202 205; shield=Color 255 112 75 38; blade=Color 255 226 226 218 },
        @{ body=Color 255 190 26 30; armor=Color 255 236 68 51; helm=Color 255 132 18 25; shield=Color 255 228 180 42; blade=Color 255 232 232 220 },
        @{ body=Color 255 228 156 25; armor=Color 255 255 213 61; helm=Color 255 255 231 94; shield=Color 255 128 91 34; blade=Color 255 255 239 130 },
        @{ body=Color 255 232 235 238; armor=Color 255 255 255 248; helm=Color 255 255 224 83; shield=Color 255 57 111 230; blade=Color 255 255 241 123 }
    )[$tier]
    $shadow = New-Object System.Drawing.SolidBrush((Color 92 0 0 0))
    $g.FillEllipse($shadow, $x + 30, $y + 130, 96, 30)
    $shadow.Dispose()
    Draw-Shaft $g ($x + 108) ($y + 124) ($x + 122) ($y + 32) 8 (Color 255 64 42 27) $pal.blade
    $b = New-Object System.Drawing.SolidBrush($pal.body)
    $g.FillEllipse($b, $x + 50, $y + 70, 58, 62)
    $b.Dispose()
    $gradRect = [System.Drawing.Rectangle]::new($x + 44, $y + 42, 72, 70)
    $grad = New-Object System.Drawing.Drawing2D.LinearGradientBrush($gradRect, $pal.armor, $pal.body, 90)
    FillRounded $g ($x + 44) ($y + 46) 72 72 20 $grad
    $grad.Dispose()
    $b = New-Object System.Drawing.SolidBrush($pal.helm)
    $g.FillEllipse($b, $x + 42, $y + 28, 76, 58)
    $b.Dispose()
    $b = New-Object System.Drawing.SolidBrush((Color 255 38 26 21))
    $g.FillEllipse($b, $x + 58, $y + 58, 10, 8)
    $g.FillEllipse($b, $x + 90, $y + 58, 10, 8)
    $b.Dispose()
    $b = New-Object System.Drawing.SolidBrush($pal.shield)
    $g.FillPie($b, $x + 18, $y + 74, 48, 64, 250, 220)
    $b.Dispose()
    $pen = New-Object System.Drawing.Pen((Color 220 31 21 16), 5)
    $g.DrawEllipse($pen, $x + 42, $y + 28, 76, 58)
    $g.DrawEllipse($pen, $x + 50, $y + 70, 58, 62)
    $pen.Dispose()
}

function Make-Player([int]$tier) {
    $pair = New-Bitmap 160 190
    $bmp = $pair[0]; $g = $pair[1]
    Draw-Unit -g $g -tier $tier -x 0 -y 0
    $g.Dispose(); Save-Png $bmp ("player_t{0}_v2.png" -f $tier)
}

function Make-Enemy {
    $pair = New-Bitmap 160 190
    $bmp = $pair[0]; $g = $pair[1]
    $shadow = New-Object System.Drawing.SolidBrush((Color 95 0 0 0))
    $g.FillEllipse($shadow, 32, 132, 96, 28)
    $shadow.Dispose()
    $b = New-Object System.Drawing.SolidBrush((Color 255 28 153 76))
    $g.FillEllipse($b, 48, 64, 64, 72)
    $g.FillEllipse($b, 48, 28, 62, 58)
    $b.Dispose()
    $robe = New-Object System.Drawing.SolidBrush((Color 255 23 82 51))
    FillRounded $g 42 82 74 58 16 $robe
    $robe.Dispose()
    $hat = New-Object System.Drawing.SolidBrush((Color 255 21 35 24))
    $g.FillRectangle($hat, 38, 48, 82, 14)
    $g.FillRectangle($hat, 54, 26, 50, 24)
    $hat.Dispose()
    $paper = New-Object System.Drawing.SolidBrush((Color 255 246 198 54))
    FillRounded $g 67 70 26 44 4 $paper
    $paper.Dispose()
    $eye = New-Object System.Drawing.SolidBrush((Color 255 8 20 13))
    $g.FillEllipse($eye, 62, 52, 8, 7)
    $g.FillEllipse($eye, 88, 52, 8, 7)
    $eye.Dispose()
    $pen = New-Object System.Drawing.Pen((Color 220 10 42 28), 5)
    $g.DrawEllipse($pen, 48, 28, 62, 58)
    $g.DrawRectangle($pen, 38, 48, 82, 14)
    $pen.Dispose()
    $g.Dispose(); Save-Png $bmp "enemy_zombie_v2.png"
}

function Make-Boss {
    $pair = New-Bitmap 540 480
    $bmp = $pair[0]; $g = $pair[1]
    $shadow = New-Object System.Drawing.SolidBrush((Color 105 0 0 0))
    $g.FillEllipse($shadow, 96, 372, 348, 58)
    $shadow.Dispose()
    $bodyGradRect = [System.Drawing.Rectangle]::new(138, 118, 264, 270)
    $grad = New-Object System.Drawing.Drawing2D.LinearGradientBrush($bodyGradRect, (Color 255 181 119 66), (Color 255 103 63 43), 90)
    FillRounded $g 132 112 276 280 62 $grad
    $grad.Dispose()
    $arm = New-Object System.Drawing.SolidBrush((Color 255 69 42 31))
    $g.FillEllipse($arm, 70, 216, 124, 104)
    $g.FillEllipse($arm, 348, 216, 124, 104)
    $arm.Dispose()
    $face = New-Object System.Drawing.SolidBrush((Color 255 221 166 83))
    $g.FillEllipse($face, 164, 68, 212, 184)
    $face.Dispose()
    $horn = New-Object System.Drawing.SolidBrush((Color 255 67 44 32))
    $g.FillPolygon($horn, @(
        (New-Object System.Drawing.Point(170,98)),
        (New-Object System.Drawing.Point(106,28)),
        (New-Object System.Drawing.Point(204,72))
    ))
    $g.FillPolygon($horn, @(
        (New-Object System.Drawing.Point(370,98)),
        (New-Object System.Drawing.Point(434,28)),
        (New-Object System.Drawing.Point(336,72))
    ))
    $horn.Dispose()
    $brow = New-Object System.Drawing.SolidBrush((Color 255 85 36 27))
    $g.FillRectangle($brow, 186, 130, 60, 14)
    $g.FillRectangle($brow, 294, 130, 60, 14)
    $brow.Dispose()
    $eye = New-Object System.Drawing.SolidBrush((Color 255 17 13 11))
    $g.FillEllipse($eye, 206, 146, 24, 22)
    $g.FillEllipse($eye, 310, 146, 24, 22)
    $eye.Dispose()
    $nose = New-Object System.Drawing.SolidBrush((Color 255 118 62 44))
    $g.FillEllipse($nose, 246, 158, 48, 48)
    $nose.Dispose()
    $mouthPen = New-Object System.Drawing.Pen((Color 255 70 24 20), 10)
    $g.DrawArc($mouthPen, 218, 186, 102, 64, 12, 158)
    $mouthPen.Dispose()
    $red = New-Object System.Drawing.SolidBrush((Color 255 171 24 22))
    FillRounded $g 98 320 344 76 20 $red
    $red.Dispose()
    $gold = New-Object System.Drawing.SolidBrush((Color 255 255 204 61))
    for ($i = 0; $i -lt 12; $i++) {
        $g.FillEllipse($gold, 116 + $i * 26, 332, 18, 18)
    }
    $gold.Dispose()
    $pen = New-Object System.Drawing.Pen((Color 235 42 24 18), 9)
    $g.DrawEllipse($pen, 164, 68, 212, 184)
    StrokeRounded $g 132 112 276 280 62 $pen
    $pen.Dispose()
    $g.Dispose(); Save-Png $bmp "boss_bridge_v2.png"
}

function Make-Glow([string]$name, $inner, $outer) {
    $pair = New-Bitmap 256 256
    $bmp = $pair[0]; $g = $pair[1]
    for ($r = 126; $r -gt 4; $r -= 5) {
        $t = 1 - ($r / 126)
        $a = [int](($t * $t) * 150)
        $col = Color $a $outer.R $outer.G $outer.B
        $b = New-Object System.Drawing.SolidBrush($col)
        $g.FillEllipse($b, 128 - $r, 128 - $r, $r * 2, $r * 2)
        $b.Dispose()
    }
    $b = New-Object System.Drawing.SolidBrush($inner)
    $g.FillEllipse($b, 96, 96, 64, 64)
    $b.Dispose()
    $g.Dispose(); Save-Png $bmp $name
}

function Make-Shadow {
    $pair = New-Bitmap 192 96
    $bmp = $pair[0]; $g = $pair[1]
    for ($r = 92; $r -gt 4; $r -= 4) {
        $a = [int](80 * ($r / 92))
        $b = New-Object System.Drawing.SolidBrush((Color $a 0 0 0))
        $g.FillEllipse($b, 96 - $r, 48 - $r / 2, $r * 2, $r)
        $b.Dispose()
    }
    $g.Dispose(); Save-Png $bmp "shadow_v2.png"
}

function Make-Rewards {
    $names = @("reward_talisman_v2.png", "reward_hammer_v2.png", "reward_armor_v2.png")
    for ($i = 0; $i -lt 3; $i++) {
        $pair = New-Bitmap 180 180
        $bmp = $pair[0]; $g = $pair[1]
        $back = New-Object System.Drawing.SolidBrush((Color 230 255 215 72))
        FillRounded $g 20 20 140 140 28 $back
        $back.Dispose()
        $pen = New-Object System.Drawing.Pen((Color 255 82 38 22), 7)
        StrokeRounded $g 20 20 140 140 28 $pen
        $pen.Dispose()
        if ($i -eq 0) {
            $b = New-Object System.Drawing.SolidBrush((Color 255 43 156 80))
            $g.FillEllipse($b, 60, 48, 60, 60)
            $b.Dispose()
            $b = New-Object System.Drawing.SolidBrush((Color 255 230 55 48))
            FillRounded $g 72 85 36 52 8 $b
            $b.Dispose()
        } elseif ($i -eq 1) {
            Draw-Shaft $g 54 118 124 48 18 (Color 255 80 48 29) (Color 255 255 234 125)
            $b = New-Object System.Drawing.SolidBrush((Color 255 98 105 118))
            FillRounded $g 96 34 52 42 8 $b
            $b.Dispose()
        } else {
            $b = New-Object System.Drawing.SolidBrush((Color 255 78 112 190))
            FillRounded $g 54 52 72 88 18 $b
            $b.Dispose()
            $b = New-Object System.Drawing.SolidBrush((Color 255 245 245 235))
            $g.FillPolygon($b, @(
                (New-Object System.Drawing.Point(64,60)),
                (New-Object System.Drawing.Point(90,82)),
                (New-Object System.Drawing.Point(116,60)),
                (New-Object System.Drawing.Point(108,132)),
                (New-Object System.Drawing.Point(72,132))
            ))
            $b.Dispose()
        }
        $g.Dispose(); Save-Png $bmp $names[$i]
    }
}

function Make-Mist {
    $pair = New-Bitmap 512 512
    $bmp = $pair[0]; $g = $pair[1]
    for ($i = 0; $i -lt 12; $i++) {
        $r = 160 - $i * 8
        $a = 18 + $i * 4
        $b = New-Object System.Drawing.SolidBrush((Color $a 172 36 118))
        $g.FillEllipse($b, 70 + $i * 8, 80 + (($i % 3) * 35), $r * 2, $r)
        $b.Dispose()
    }
    $g.Dispose(); Save-Png $bmp "purple_mist_v2.png"
}

Make-BridgePlank
Make-Post
Make-Rope
Make-Gate "gate_blue_v2.png" $true
Make-Gate "gate_red_v2.png" $false
for ($i = 0; $i -lt 5; $i++) { Make-Player $i }
Make-Enemy
Make-Boss
Make-Glow "glow_gold_v2.png" (Color 150 255 246 92) (Color 255 255 174 22)
Make-Glow "glow_green_v2.png" (Color 130 94 255 160) (Color 255 22 212 105)
Make-Shadow
Make-Rewards
Make-Mist

Write-Host "Generated BridgeDefense V2 art under $outPath"
