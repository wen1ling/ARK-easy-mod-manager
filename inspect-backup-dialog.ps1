Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes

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
    foreach ($window in $windows) {
        if ($window.Current.Name) {
            Write-Output ("window | " + $window.Current.Name)
        }
    }
    throw "Backup manager dialog not found."
}

Write-Output (
    "dialog | " +
    $dialog.Current.Name +
    " | " +
    $dialog.Current.BoundingRectangle)
$all = $dialog.FindAll(
    [System.Windows.Automation.TreeScope]::Descendants,
    [System.Windows.Automation.Condition]::TrueCondition)
foreach ($element in $all) {
    $name = $element.Current.Name
    if ($name) {
        Write-Output (
            $element.Current.ControlType.ProgrammaticName +
            " | " +
            $name +
            " | " +
            $element.Current.BoundingRectangle)
    }
}
