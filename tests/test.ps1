[CmdletBinding()]
param([Parameter(Mandatory)][string]$GamePath)
$ErrorActionPreference = 'Stop'
$game = (Resolve-Path -LiteralPath $GamePath).Path
$repo = Split-Path -Parent $PSScriptRoot
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$bin = Join-Path $repo 'artifacts\tests'
$null = New-Item -ItemType Directory -Path $bin -Force
$managed = Join-Path $game 'EscapeFromTarkov_Data\Managed'
$references = @((Join-Path $game 'BepInEx\core\BepInEx.dll'), (Join-Path $game 'BepInEx\core\0Harmony.dll'))
$references += @('UnityEngine.dll','UnityEngine.CoreModule.dll','netstandard.dll') | ForEach-Object { Join-Path $managed $_ }
$argsForCompiler = @($references | ForEach-Object { '/reference:' + $_ })
& $compiler /nologo /warnaserror+ /platform:x64 ('/out:' + (Join-Path $bin 'MonoHost.exe')) (Join-Path $PSScriptRoot 'MonoHost.cs')
if ($LASTEXITCODE) { throw 'Could not compile Mono host.' }
& $compiler /nologo /codepage:65001 /warnaserror+ /platform:x64 ('/out:' + (Join-Path $bin 'LocalizationValidation.exe')) $argsForCompiler (Join-Path $PSScriptRoot 'LocalizationValidation.cs')
if ($LASTEXITCODE) { throw 'Could not compile localization checks.' }
$result = @(& (Join-Path $bin 'MonoHost.exe') $game (Join-Path $bin 'LocalizationValidation.exe') (Join-Path $repo 'artifacts\bin\ahav4ik.QuestCheckmarksRedux.dll') (Join-Path $game 'BepInEx\plugins\spt\ConfigurationManager\ConfigurationManager.dll') 2>&1)
$code = $LASTEXITCODE
$result | Set-Content -LiteralPath (Join-Path $bin 'localization.log') -Encoding UTF8
if ($code) { $result | Write-Output; throw "Localization checks failed ($code)." }
$result | Where-Object { $_ -match '^(PASS |Native Mono )' }
