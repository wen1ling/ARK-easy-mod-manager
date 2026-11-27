param([Parameter(Mandatory = $true)][string]$OutputPath)

Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
Add-Type @"
using System;
using System.Runtime.InteropServices;

public static class ArkBackupCaptureNative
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
    public static extern bool PrintWindow(IntPtr hWnd, IntPtr hdc, uint flags);
}
"@

$dialogTitle = [string][char]0x5907 +
    [string][char]0x4EFD +
    [string][char]0x7BA1 +
    [string][char]0x7406
$desktop = [System.Windows.Automation.AutomationElement]::RootElement
$windows = $desktop.FindAll(
    [System.Windows.Automation.TreeScope]::Children,
    [System.Windows.Automation.Condition]::TrueCondition)
$dialog = $null
foreach ($window in $windows) {
    if ($window.Current.Name -eq $dialogTitle) {
        $dialog = $window
        break
    }
}
if ($null -eq $dialog) {
    $testProcess = Get-Process -Name BackupManagerTest -ErrorAction SilentlyContinue |
        Select-Object -First 1
    if ($null -ne $testProcess -and $testProcess.MainWindowHandle -ne 0) {
        $handle = $testProcess.MainWindowHandle
    }
    else {
        throw "Backup manager dialog not found."
    }
}
else {
    $handle = [IntPtr]$dialog.Current.NativeWindowHandle
}

$rect = New-Object ArkBackupCaptureNative+RECT
[ArkBackupCaptureNative]::GetWindowRect($handle, [ref]$rect) | Out-Null
$width = $rect.Right - $rect.Left
$height = $rect.Bottom - $rect.Top
$bitmap = New-Object System.Drawing.Bitmap($width, $height)
$graphics = [System.Drawing.Graphics]::FromImage($bitmap)
try {
    $hdc = $graphics.GetHdc()
    try {
        [ArkBackupCaptureNative]::PrintWindow($handle, $hdc, 2) | Out-Null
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
