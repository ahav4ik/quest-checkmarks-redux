[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$name = 'QuestCheckmarksRedux'
$version = '1.5.0'
$dllName = 'ahav4ik.QuestCheckmarksRedux.dll'
$dll = Join-Path $PSScriptRoot ('artifacts\bin\' + $dllName)
if (!(Test-Path -LiteralPath $dll)) { throw 'Run build.ps1 first.' }
if ([Reflection.AssemblyName]::GetAssemblyName($dll).Version.ToString() -ne ($version + '.0')) {
    throw 'DLL version does not match the package version.'
}
$stage = Join-Path $PSScriptRoot ('artifacts\package-' + [Guid]::NewGuid().ToString('N'))
$plugin = Join-Path $stage ('BepInEx\plugins\' + $name)
$null = New-Item -ItemType Directory -Path $plugin -Force
Copy-Item -LiteralPath $dll -Destination $plugin
foreach ($file in @('README.md','LICENSE','NOTICE','RELEASE_CHECKLIST.md','CHANGELOG.md')) {
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot $file) -Destination $plugin
}
$release = Join-Path $PSScriptRoot 'artifacts\release'
$null = New-Item -ItemType Directory -Path $release -Force
$zip = Join-Path $release ($name + '-' + $version + '.zip')
Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip -Force
$sourceZip = Join-Path $release ($name + '-' + $version + '-source.zip')
$source = @('src','tests','build.ps1','package.ps1','README.md','LICENSE','NOTICE','FORGE_DESCRIPTION.md','RELEASE_CHECKLIST.md','CHANGELOG.md','.gitignore') |
    ForEach-Object { Join-Path $PSScriptRoot $_ }
Compress-Archive -LiteralPath $source -DestinationPath $sourceZip -Force
Get-FileHash -LiteralPath $zip,$sourceZip -Algorithm SHA256
