<#
Baut den Helfer mit dem C#-Compiler, der in Windows steckt, und kopiert das Widget in den Rainmeter-Ordner.
  .\installieren.ps1 -ApplicationId 123456789012345678
Mit -Ziel laesst sich ein anderer Skins-Ordner angeben. Eine vorhandene Freigabe bleibt erhalten.
#>
param([string]$ApplicationId, [string]$Ziel = (Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'Rainmeter\Skins'))
$ErrorActionPreference = 'Stop'
if ($ApplicationId -and $ApplicationId -notmatch '^\d{15,22}$') { throw 'Die Application ID besteht nur aus Ziffern.' }
$net = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$res = Join-Path $Ziel 'Glas\@Resources'; $skin = Join-Path $Ziel 'Glas\Discord'; $gross = Join-Path $Ziel 'Glas\DiscordGross'; $exe = Join-Path $res 'DiscordWidget.exe'
New-Item -ItemType Directory -Force $res, $skin, $gross | Out-Null
Get-Process DiscordWidget -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe } | ForEach-Object { $_ | Stop-Process -Force; $_.WaitForExit(3000) | Out-Null }
& "$net\csc.exe" /nologo /target:winexe /optimize /codepage:65001 "/out:$exe" "/r:$net\System.Web.Extensions.dll" "/r:$net\System.Security.dll" "/r:$net\System.Drawing.dll" (Join-Path $PSScriptRoot 'src\DiscordWidget.cs')
if ($LASTEXITCODE) { throw 'Der Helfer liess sich nicht bauen.' }
# Rainmeter liest Umlaute nur aus UTF-16 richtig
$utf8 = New-Object Text.UTF8Encoding $false
foreach ($p in @(@('Discord.ini', $skin), @('DiscordGross.ini', $gross), @('discord.lua', $res))) {
  $t = [IO.File]::ReadAllText((Join-Path $PSScriptRoot "skin\$($p[0])"), $utf8) -replace "`r?`n", "`r`n"
  [IO.File]::WriteAllText((Join-Path $p[1] $p[0]), $t, [Text.Encoding]::Unicode)
}
Copy-Item (Join-Path $PSScriptRoot 'skin\*.png') $res -Force
if ($ApplicationId) { [IO.File]::WriteAllText((Join-Path $res 'discord-id.txt'), $ApplicationId) }
Write-Host "Fertig: $skin"
Write-Host 'In Rainmeter: Rechtsklick auf das Symbol, "Alle aktualisieren", dann Glas > Discord > Discord.ini laden und im Widget auf "Verbinden" klicken.'
