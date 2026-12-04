[CmdletBinding()]
param([Parameter(Mandatory)][string]$GamePath)
$ErrorActionPreference = 'Stop'
$game = (Resolve-Path -LiteralPath $GamePath).Path
$core = Join-Path $game 'BepInEx\core'
$managed = Join-Path $game 'EscapeFromTarkov_Data\Managed'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$assemblies = @('BepInEx.dll','0Harmony.dll' | ForEach-Object { Join-Path $core $_ })
$assemblies += @('UnityEngine.dll','UnityEngine.CoreModule.dll','UnityEngine.UI.dll','UnityEngine.UIModule.dll','netstandard.dll' |
    ForEach-Object { Join-Path $managed $_ })
$references = @($assemblies | ForEach-Object { '/reference:' + $_ })
$sources = @(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src') -Filter '*.cs' -File | ForEach-Object FullName)
$outputDirectory = Join-Path $PSScriptRoot 'artifacts\bin'
$null = New-Item -ItemType Directory -Path $outputDirectory -Force
$dll = Join-Path $outputDirectory 'ahav4ik.QuestCheckmarksRedux.dll'
& $compiler /nologo /codepage:65001 /target:library /optimize+ /warnaserror+ ('/out:' + $dll) $references $sources
if ($LASTEXITCODE) { throw "Compilation failed ($LASTEXITCODE)." }
Get-Item -LiteralPath $dll
