param(
    [Parameter(Mandatory = $true)][string]$OutputPath,
    [switch]$Maximize
)

Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.Windows.Forms
Add-Type @"
using System;
using System.Runtime.InteropServices;

public static class ArkCaptureNative
{
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [DllImport("user32.dll")]
    public static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern bool ShowWindow(IntPtr hWnd, int command);

    [DllImport("user32.dll")]
    public static extern bool PrintWindow(IntPtr hWnd, IntPtr hdc, uint flags);

    [DllImport("user32.dll")]
    public static extern bool MoveWindow(
        IntPtr hWnd,
        int x,
        int y,
        int width,
        int height,
        bool repaint);
}
"@

$process = Get-Process |
    Where-Object { $_.MainWindowTitle -like "*ARK*" } |
    Select-Object -First 1
if ($null -eq $process) {
    throw "Unable to find the ARK Mod Order window."
}
$handle = $process.MainWindowHandle
[ArkCaptureNative]::ShowWindow($handle, $(if ($Maximize) { 3 } else { 9 })) |
    Out-Null
[ArkCaptureNative]::SetForegroundWindow($handle) | Out-Null
Start-Sleep -Milliseconds 650

$rect = New-Object ArkCaptureNative+RECT
if (-not [ArkCaptureNative]::GetWindowRect($handle, [ref]$rect)) {
    throw "Unable to read ARKModOrder window bounds."
}

$width = $rect.Right - $rect.Left
$height = $rect.Bottom - $rect.Top
$bitmap = New-Object System.Drawing.Bitmap($width, $height)
$graphics = [System.Drawing.Graphics]::FromImage($bitmap)
try {
    $hdc = $graphics.GetHdc()
    try {
        [ArkCaptureNative]::PrintWindow($handle, $hdc, 2) | Out-Null
    }
    finally {
        $graphics.ReleaseHdc($hdc)
    }
    $bitmap.Save($OutputPath, [System.Drawing.Imaging.ImageFormat]::Png)
    Write-Output ("{0}x{1}" -f $width, $height)
}
finally {
    $graphics.Dispose()
    $bitmap.Dispose()
}
