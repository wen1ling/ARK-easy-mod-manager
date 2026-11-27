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

function Write-Element {
    param(
        [System.Windows.Automation.AutomationElement]$Element,
        [int]$Depth
    )
    if ($Depth -gt 5) {
        return
    }

    $name = $Element.Current.Name
    $type = $Element.Current.ControlType.ProgrammaticName
    $bounds = $Element.Current.BoundingRectangle
    $offscreen = $Element.Current.IsOffscreen
    if ($name -or $type -match "Button|CheckBox|Label|Pane") {
        Write-Output (
            ("  " * $Depth) +
            $type +
            " | " +
            $name +
            " | " +
            $bounds +
            " | offscreen=" +
            $offscreen)
    }

    $walker = [System.Windows.Automation.TreeWalker]::ControlViewWalker
    $child = $walker.GetFirstChild($Element)
    while ($child -ne $null) {
        Write-Element -Element $child -Depth ($Depth + 1)
        $child = $walker.GetNextSibling($child)
    }
}

Write-Element -Element $root -Depth 0

$all = $root.FindAll(
    [System.Windows.Automation.TreeScope]::Descendants,
    [System.Windows.Automation.Condition]::TrueCondition)
Write-Output "--- actionable controls ---"
foreach ($element in $all) {
    $type = $element.Current.ControlType
    if ($type -eq [System.Windows.Automation.ControlType]::Button -or
        $type -eq [System.Windows.Automation.ControlType]::CheckBox) {
        Write-Output (
            $element.Current.ControlType.ProgrammaticName +
            " | " +
            $element.Current.Name +
            " | " +
            $element.Current.BoundingRectangle +
            " | offscreen=" +
            $element.Current.IsOffscreen)
    }
}

$up = [string][char]0x25B2
$down = [string][char]0x25BC
$enable = [string][char]0x542F + [string][char]0x7528
$chooseConfig = [string][char]0x9009 +
    [string][char]0x62E9 +
    [string][char]0x914D +
    [string][char]0x7F6E
$targetNames = @(
    $up,
    $down,
    $enable,
    $chooseConfig,
    "10",
    "11",
    "12"
)
Write-Output "--- named actions ---"
foreach ($element in $all) {
    if ($targetNames -contains $element.Current.Name) {
        Write-Output (
            $element.Current.ControlType.ProgrammaticName +
            " | " +
            $element.Current.Name +
            " | " +
            $element.Current.BoundingRectangle +
            " | offscreen=" +
            $element.Current.IsOffscreen)
    }
}
