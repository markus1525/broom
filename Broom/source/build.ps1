# Builds Broom.exe with the compiler that comes with Windows. Nothing is downloaded.
# "-Test" makes a copy that only sees made-up files in a "test-files" folder next to it.
param([switch]$Test)
$src = $PSScriptRoot
$out = Split-Path $src
$fw = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
Add-Type -AssemblyName System.Drawing
(New-Object Xml.XmlDocument).Load("$src\Broom.xaml") # the compiler doesn't look inside the page layout, so a broken one stops here
if (-not $?) { exit 1 }

# Icon: a cream cat face on night blue, in the sizes Windows uses
$pngs = foreach ($n in 16, 24, 32, 48, 64, 256) {
    $b = New-Object Drawing.Bitmap $n, $n
    $g = [Drawing.Graphics]::FromImage($b); $g.SmoothingMode = 'AntiAlias'; $g.ScaleTransform($n / 64, $n / 64)
    $tile = New-Object Drawing.Drawing2D.GraphicsPath
    $tile.AddArc(0, 0, 28, 28, 180, 90); $tile.AddArc(35, 0, 28, 28, 270, 90); $tile.AddArc(35, 35, 28, 28, 0, 90); $tile.AddArc(0, 35, 28, 28, 90, 90); $tile.CloseFigure()
    $g.FillPath((New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(24, 35, 100))), $tile)
    $cream = New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(255, 244, 214)); $ink = New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(22, 28, 70))
    $g.FillEllipse($cream, 11, 19, 42, 36)
    $g.FillPolygon($cream, [Drawing.PointF[]]@((New-Object Drawing.PointF 11, 36), (New-Object Drawing.PointF 14, 9), (New-Object Drawing.PointF 32, 22)))
    $g.FillPolygon($cream, [Drawing.PointF[]]@((New-Object Drawing.PointF 53, 36), (New-Object Drawing.PointF 50, 9), (New-Object Drawing.PointF 32, 22)))
    $g.FillEllipse($ink, 19, 31, 8, 11); $g.FillEllipse($ink, 37, 31, 8, 11)
    $m = New-Object IO.MemoryStream; $b.Save($m, [Drawing.Imaging.ImageFormat]::Png); $g.Dispose(); $b.Dispose()
    , @($n, $m.ToArray())
}
$ico = New-Object IO.MemoryStream; $w = New-Object IO.BinaryWriter $ico
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$pngs.Count); $at = 6 + 16 * $pngs.Count
foreach ($p in $pngs) { $w.Write([byte]($p[0] % 256)); $w.Write([byte]($p[0] % 256)); $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$p[1].Length); $w.Write([uint32]$at); $at += $p[1].Length }
foreach ($p in $pngs) { $w.Write([byte[]]$p[1]) }
[IO.File]::WriteAllBytes("$src\Broom.ico", $ico.ToArray())

& "$fw\csc.exe" /nologo /target:winexe /optimize+ /codepage:65001 $(if ($Test) { '/define:TEST' } else { '/define:REAL' }) "/out:$out\Broom.exe" "/win32icon:$src\Broom.ico" "/resource:$src\Broom.xaml,Broom.xaml" $(Get-ChildItem "$src\art\*.jpg", "$src\art\*.png" | ForEach-Object { "/resource:$($_.FullName),$($_.Name)" }) `
    "/lib:$fw\WPF" /r:PresentationFramework.dll /r:PresentationCore.dll /r:WindowsBase.dll "/r:$fw\System.Xaml.dll" "/r:$fw\System.Core.dll" "/r:$fw\Microsoft.CSharp.dll" "/r:$fw\System.IO.Compression.dll" "$src\Broom.cs" "$src\Health.cs" "$src\Extras.cs" "$src\Home.cs" "$src\Bin.cs" "$src\Files.cs" "$src\Tidy.cs" "$src\Tiles.cs" "$src\Makers.cs" "$src\Scene.cs" "$src\Glide.cs" "$src\Find.cs" "$src\Updates.cs" "$src\RamLog.cs" "$src\Notices.cs" "$src\Pages.cs" "$src\Welcome.cs" "$src\SelfUpdate.cs" "$src\Safe.cs" "$src\One.cs" "$src\Privacy.cs" "$src\Weak.cs" "$src\Once.cs" "$src\House.cs" "$src\Classic.cs" "$src\Rooms.cs" /r:System.Management.dll /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll
"compiler exit code $LASTEXITCODE"
