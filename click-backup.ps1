Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
Add-Type @"
using System;
using System.Runtime.InteropServices;

public static class ArkClickNative
{
    [DllImport("user32.dll")]
    public static extern bool SetCursorPos(int x, int y);

    [DllImport("user32.dll")]
    public static extern void mouse_event(
        uint flags,
        uint dx,
        uint dy,
        uint data,
        UIntPtr extraInfo);

    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern bool ShowWindow(IntPtr hWnd, int command);

    [DllImport("user32.dll")]
    public static extern IntPtr SendMessage(
        IntPtr hWnd,
        uint message,
        IntPtr wParam,
        IntPtr lParam);
}
"@

$process = Get-Process |
    Where-Object { $_.MainWindowTitle -like "*ARK*" } |
    Select-Object -First 1
if ($null -eq $process) {
    throw "Unable to find the ARK Mod Order window."
}

$root = [System.Windows.Automation.AutomationElement]::FromHandle(
    $process.MainWindowHandle)
[ArkClickNative]::ShowWindow($process.MainWindowHandle, 9) | Out-Null
[ArkClickNative]::SetForegroundWindow($process.MainWindowHandle) | Out-Null
Start-Sleep -Milliseconds 400
$all = $root.FindAll(
    [System.Windows.Automation.TreeScope]::Descendants,
    [System.Windows.Automation.Condition]::TrueCondition)
$backupManagement = [string][char]0x5907 +
    [string][char]0x4EFD +
    [string][char]0x7BA1 +
    [string][char]0x7406
foreach ($element in $all) {
    if ($element.Current.Name -eq $backupManagement) {
        $nativeHandle = [IntPtr]$element.Current.NativeWindowHandle
        if ($nativeHandle -ne [IntPtr]::Zero) {
            [ArkClickNative]::SendMessage(
                $nativeHandle,
                0x00F5,
                [IntPtr]::Zero,
                [IntPtr]::Zero) | Out-Null
            Start-Sleep -Milliseconds 500
            Write-Output ("clicked-hwnd=" + $nativeHandle)
            break
        }
        $rect = $element.Current.BoundingRectangle
        $x = [int]($rect.Left + $rect.Width / 2)
        $y = [int]($rect.Top + $rect.Height / 2)
        [ArkClickNative]::SetCursorPos($x, $y) | Out-Null
        [ArkClickNative]::mouse_event(0x0002, 0, 0, 0, [UIntPtr]::Zero)
        [ArkClickNative]::mouse_event(0x0004, 0, 0, 0, [UIntPtr]::Zero)
        Start-Sleep -Milliseconds 500
        Write-Output "clicked"
        break
    }
}
