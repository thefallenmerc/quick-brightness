$ErrorActionPreference="Stop"
Set-Location $PSScriptRoot
$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
foreach($test in "LayoutTests","MonitorTests"){
    & "$fx\csc.exe" /nologo "/main:$test" "/out:$env:TEMP\QB$test.exe" "/lib:$fx\WPF" /r:WindowsBase.dll,UIAutomationClient.dll,UIAutomationTypes.dll QuickBrightness.cs PanelLayout.cs MonitorChoice.cs "$test.cs"
    if($LASTEXITCODE){throw "Build failed"}
    & "$env:TEMP\QB$test.exe" @args
    if($LASTEXITCODE){throw "Tests failed"}
}
