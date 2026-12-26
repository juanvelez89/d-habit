param([string]$Out, [string]$Line1, [string]$Line2, [string]$FontDir)
Add-Type -AssemblyName System.Drawing
$W = 3840; $H = 1646
$safe = New-Object Drawing.RectangleF 1097, 493, 1646, 661

$fonts = New-Object Drawing.Text.PrivateFontCollection
$fonts.AddFontFile("$FontDir\BricolageGrotesque-ExtraBold.ttf")
$fonts.AddFontFile("$FontDir\IBMPlexSans-Regular.ttf")
$bric = $fonts.Families | Where-Object Name -like "Bricolage*"
$plex = $fonts.Families | Where-Object Name -like "IBM Plex*"

$bg = [Drawing.ColorTranslator]::FromHtml("#2E6A4D")
$cream = [Drawing.ColorTranslator]::FromHtml("#F5F2EA")
$ember = [Drawing.ColorTranslator]::FromHtml("#F08A4B")

$bmp = New-Object Drawing.Bitmap $W, $H, ([Drawing.Imaging.PixelFormat]::Format24bppRgb)
$g = [Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = 'AntiAlias'; $g.TextRenderingHint = 'AntiAliasGridFit'; $g.PixelOffsetMode = 'HighQuality'
$g.Clear($bg)
$creamB = New-Object Drawing.SolidBrush $cream
$emberB = New-Object Drawing.SolidBrush $ember

$fmt = [Drawing.StringFormat]::GenericTypographic
$fTitle = New-Object Drawing.Font $bric, 268, ([Drawing.FontStyle]::Bold), ([Drawing.GraphicsUnit]::Pixel)
if ($fTitle.Name -notlike "Bricolage*") { $fTitle = New-Object Drawing.Font $bric, 268, ([Drawing.FontStyle]::Regular), ([Drawing.GraphicsUnit]::Pixel) }
$f1 = New-Object Drawing.Font $plex, 122, ([Drawing.FontStyle]::Regular), ([Drawing.GraphicsUnit]::Pixel)
$f2 = New-Object Drawing.Font $plex, 88, ([Drawing.FontStyle]::Regular), ([Drawing.GraphicsUnit]::Pixel)

$wD = $g.MeasureString("D", $fTitle, 10000, $fmt).Width
$wH = $g.MeasureString("Habit", $fTitle, 10000, $fmt).Width
$dash = 100; $dashGap = 18
$titleW = $wD + $dashGap + $dash + $dashGap + $wH
$textW = [Math]::Max($titleW, [Math]::Max($g.MeasureString($Line1, $f1, 10000, $fmt).Width, $g.MeasureString($Line2, $f2, 10000, $fmt).Width))

# Logo (geometría de appicon.svg, unidades 0..64): barra x12..20 y8..56, puntos hasta x≈43.6
$s = 12.2; $logoW = (43.6 - 12) * $s; $logoH = (58.4 - 6.2) * $s
$gap = 120
$groupW = $logoW + $gap + $textW
$x0 = $safe.X + ($safe.Width - $groupW) / 2
$lx = $x0 - 12 * $s; $ly = $safe.Y + ($safe.Height - $logoH) / 2 - 6.2 * $s

$bar = New-Object Drawing.Drawing2D.GraphicsPath
$r = 4 * $s * 2; $bx = $lx + 12 * $s; $by = $ly + 8 * $s; $bw = 8 * $s; $bh = 48 * $s
$bar.AddArc($bx, $by, $r, $r, 180, 180); $bar.AddArc($bx, $by + $bh - $r, $r, $r, 0, 180); $bar.CloseFigure()
$g.FillPath($creamB, $bar)
$dots = @(@(25.18,9.83,3.6), @(32.97,15.03,3.6), @(38.17,22.82,3.6), @(40.0,32.0,3.6), @(38.17,41.18,3.6), @(32.97,48.97,3.6))
foreach ($d in $dots) { $g.FillEllipse($creamB, $lx + ($d[0]-$d[2])*$s, $ly + ($d[1]-$d[2])*$s, 2*$d[2]*$s, 2*$d[2]*$s) }
$g.FillEllipse($emberB, $lx + (25.18-4.2)*$s, $ly + (54.17-4.2)*$s, 8.4*$s, 8.4*$s)

# Texto
$tx = $x0 + $logoW + $gap
$titleH = 268; $l1H = 122 * 1.3; $l2H = 88 * 1.3; $sp1 = 44; $sp2 = 10
$blockH = $titleH + $sp1 + $l1H + $sp2 + $l2H
$ty = $safe.Y + ($safe.Height - $blockH) / 2 - 20
$g.DrawString("D", $fTitle, $creamB, $tx, $ty, $fmt)
$g.FillRectangle($emberB, $tx + $wD + $dashGap, $ty + $titleH * 0.50, $dash, $titleH * 0.13)
$g.DrawString("Habit", $fTitle, $creamB, $tx + $wD + $dashGap + $dash + $dashGap, $ty, $fmt)
$g.DrawString($Line1, $f1, $creamB, $tx, $ty + $titleH + $sp1, $fmt)
$g.DrawString($Line2, $f2, $creamB, $tx, $ty + $titleH + $sp1 + $l1H + $sp2, $fmt)

$bmp.Save($Out, [Drawing.Imaging.ImageFormat]::Png)
$g.Dispose(); $bmp.Dispose()
"$Out  grupo=$([int]$groupW)px de 1646 (zona segura)"
