Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes

$process = Get-Process |
    Where-Object { $_.MainWindowTitle -like "*ARK*" } |
    Select-Object -First 1
if ($null -eq $process) {
    throw "Unable to find the ARK Mod Order window."
}

$root = [System.Windows.Automation.AutomationElement]::FromHandle(
    $process.MainWindowHandle)
$all = $root.FindAll(
    [System.Windows.Automation.TreeScope]::Descendants,
    [System.Windows.Automation.Condition]::TrueCondition)

foreach ($element in $all) {
    $patternObject = $null
    if ($element.TryGetCurrentPattern(
        [System.Windows.Automation.ScrollPattern]::Pattern,
        [ref]$patternObject)) {
        $pattern = [System.Windows.Automation.ScrollPattern]$patternObject
        if ($pattern.Current.VerticallyScrollable) {
            $pattern.SetScrollPercent(
                [System.Windows.Automation.ScrollPattern]::NoScroll,
                100)
            Write-Output "scrolled"
            break
        }
    }
}
