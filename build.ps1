$ErrorActionPreference="Stop"
Set-Location -LiteralPath $PSScriptRoot
$OutputName="FocusOS.exe"
& .\make-icon.ps1
$fx = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"
& "$fx\csc.exe" /nologo /target:winexe /out:$OutputName /resource:Main.xaml /win32icon:FocusOS.ico /resource:FocusOS.png /reference:"$fx\WPF\PresentationFramework.dll" /reference:"$fx\WPF\PresentationCore.dll" /reference:"$fx\WPF\WindowsBase.dll" /reference:System.Xaml.dll Focus.cs Extras.cs Protection.cs Features.cs Planner.cs Month.cs TaskEditor.cs Week.cs Tools.cs Reminders.cs Notes.cs Daily.cs AssemblyInfo.cs
if ($LASTEXITCODE) { throw 'Build failed' }
