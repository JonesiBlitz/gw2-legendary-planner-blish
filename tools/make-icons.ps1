# Draws the module's own icons into src/LegendaryPlanner/ref, so no game art is shipped.
Add-Type -AssemblyName System.Drawing
$ref = Join-Path $PSScriptRoot '..\src\LegendaryPlanner\ref'

function New-Icon([string]$Name, [scriptblock]$Draw) {
    $image = New-Object Drawing.Bitmap 32, 32
    $g = [Drawing.Graphics]::FromImage($image)
    $g.SmoothingMode = 'AntiAlias'
    & $Draw $g
    $g.Dispose()
    $image.Save((Join-Path $ref $Name), [Drawing.Imaging.ImageFormat]::Png)
    $image.Dispose()
}

$gold = [Drawing.Color]::FromArgb(255, 236, 190, 92)
$pale = [Drawing.Color]::FromArgb(255, 225, 225, 215)
function Pen([Drawing.Color]$c, [float]$w) { $p = New-Object Drawing.Pen $c, $w; $p.StartCap = 'Round'; $p.EndCap = 'Round'; $p.LineJoin = 'Round'; $p }
function Pts([float[]]$xy) { , [Drawing.PointF[]](0..($xy.Count / 2 - 1) | ForEach-Object { New-Object Drawing.PointF $xy[2 * $_], $xy[2 * $_ + 1] }) }
function Star($g, $brush, [float]$cx, [float]$cy, [float]$r) {
    $points = foreach ($i in 0..9) { $a = [Math]::PI * ($i / 5 - 0.5); $d = if ($i % 2) { $r * 0.42 } else { $r }; $cx + $d * [Math]::Cos($a); $cy + $d * [Math]::Sin($a) }
    $g.FillPolygon($brush, (Pts $points))
}
$goldBrush = New-Object Drawing.SolidBrush $gold
$paleBrush = New-Object Drawing.SolidBrush $pale

# A star at the end of a route.
New-Icon 'icon.png' { param($g)
    $g.DrawLines((Pen $pale 2.5), (Pts 5, 27, 12, 20, 9, 13, 17, 12))
    $g.FillEllipse($paleBrush, 2, 24, 6, 6)
    Star $g $goldBrush 21 11 10
}
New-Icon 'tab-weapons.png' { param($g)
    $g.DrawLine((Pen $pale 3), 8, 24, 25, 7)
    $g.DrawLine((Pen $gold 3), 7, 17, 15, 25)
    $g.DrawLine((Pen $gold 3), 5, 27, 9, 23)
}
New-Icon 'tab-route.png' { param($g)
    $g.DrawLines((Pen $pale 2.5), (Pts 6, 25, 14, 18, 9, 11, 25, 7))
    foreach ($p in (6, 25), (14, 18), (9, 11), (25, 7)) { $g.FillEllipse($goldBrush, $p[0] - 3.5, $p[1] - 3.5, 7, 7) }
}
New-Icon 'tab-here.png' { param($g)
    $g.FillEllipse($goldBrush, 8, 4, 16, 16)
    $g.FillPolygon($goldBrush, (Pts 9, 15, 23, 15, 16, 28))
    $g.CompositingMode = 'SourceCopy'
    $g.FillEllipse([Drawing.Brushes]::Transparent, 13, 9, 6, 6)
}
New-Icon 'tab-crafted.png' { param($g)
    $g.DrawLine((Pen $pale 3), 8, 26, 18, 13)
    $g.DrawLine((Pen $gold 7), 13, 7, 24, 15)
}
# An eye.
New-Icon 'tab-vision.png' { param($g)
    $g.DrawBezier((Pen $pale 2.5), 3, 16, 10, 5, 22, 5, 29, 16)
    $g.DrawBezier((Pen $pale 2.5), 3, 16, 10, 27, 22, 27, 29, 16)
    $g.FillEllipse($goldBrush, 11, 11, 10, 10)
}
# The sun coming up.
New-Icon 'tab-aurora.png' { param($g)
    $g.FillPie($goldBrush, 8, 13, 16, 16, 180, 180)
    $g.DrawLine((Pen $pale 2.5), 3, 25, 29, 25)
    $g.DrawLine((Pen $gold 2.5), 16, 4, 16, 8)
    $g.DrawLine((Pen $gold 2.5), 5, 10, 8, 13)
    $g.DrawLine((Pen $gold 2.5), 27, 10, 24, 13)
}
# The sign for infinity.
New-Icon 'tab-ad-infinitum.png' { param($g)
    $g.DrawBezier((Pen $gold 3), 16, 16, 9, 6, 3, 8, 3, 16)
    $g.DrawBezier((Pen $gold 3), 3, 16, 3, 24, 9, 26, 16, 16)
    $g.DrawBezier((Pen $pale 3), 16, 16, 23, 6, 29, 8, 29, 16)
    $g.DrawBezier((Pen $pale 3), 29, 16, 29, 24, 23, 26, 16, 16)
}
New-Icon 'tab-about.png' { param($g)
    $g.DrawEllipse((Pen $pale 2.5), 5, 5, 22, 22)
    $g.DrawLine((Pen $gold 3), 16, 15, 16, 22)
    $g.FillEllipse($goldBrush, 14, 9, 4, 4)
}
