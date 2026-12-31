param([string]$Output="QuickBrightness.exe")
$ErrorActionPreference="Stop"
Set-Location $PSScriptRoot
$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
& "$fx\csc.exe" /nologo /target:winexe /win32icon:QuickBrightness.ico /optimize+ "/out:$Output" "/lib:$fx\WPF" /r:WindowsBase.dll,UIAutomationClient.dll,UIAutomationTypes.dll QuickBrightness.cs PanelLayout.cs MonitorChoice.cs
if($LASTEXITCODE){throw "Build failed"}


