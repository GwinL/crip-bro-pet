# Build a multi-resolution Windows icon from the existing character art.
Add-Type -AssemblyName System.Drawing
$image=[Drawing.Bitmap]::FromFile((Resolve-Path 'design/v2/engineer-master.png').Path)
$writer=[IO.BinaryWriter]::new([IO.File]::Create((Join-Path (Get-Location) 'dist/pet.ico')))
try {
    $sizes=16,24,32,48,64,128,256
    $writer.Write([uint16]0)
    $writer.Write([uint16]1)
    $writer.Write([uint16]$sizes.Count)
    $offset=6+16*$sizes.Count
    $frames=@()
    foreach($n in $sizes) {
        $frame=[Drawing.Bitmap]::new($n,$n)
        $g=[Drawing.Graphics]::FromImage($frame)
        $buffer=[IO.MemoryStream]::new()
        try {
            $g.InterpolationMode='HighQualityBicubic'
            $g.DrawImage($image,[Drawing.Rectangle]::new(0,0,$n,$n),260,0,715,715,[Drawing.GraphicsUnit]::Pixel)
            $frame.Save($buffer,[Drawing.Imaging.ImageFormat]::Png)
            $frames+=,($buffer.ToArray())
            $writer.Write([byte]($n%256))
            $writer.Write([byte]($n%256))
            $writer.Write([uint16]0)
            $writer.Write([uint16]1)
            $writer.Write([uint16]32)
            $writer.Write([int]$buffer.Length)
            $writer.Write([int]$offset)
            $offset+=$buffer.Length
        } finally { $g.Dispose(); $frame.Dispose(); $buffer.Dispose() }
    }
    foreach($bytes in $frames) { $writer.Write([byte[]]$bytes) }
} finally { $writer.Dispose(); $image.Dispose() }
