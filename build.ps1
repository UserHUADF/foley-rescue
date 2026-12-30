param([switch]$Check)
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$fw=Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319'
$compiler=Join-Path $fw 'csc.exe'
if (!(Test-Path -LiteralPath $compiler)) {throw 'Install .NET Framework 4.8 (Windows x64).'}
New-Item -ItemType Directory -Force -Path build | Out-Null
$options=@('/nologo','/platform:x64','/utf8output','/codepage:65001','/optimize+','/win32manifest:app.manifest','/main:Foley.Boot')
foreach($ref in @('WindowsBase','PresentationCore','PresentationFramework')){
  $options+="/reference:$fw\WPF\$ref.dll"
}
$options+="/reference:$fw\System.Xaml.dll"
$options+='/resource:audio\studio.pcm,studio.pcm'
$options+='/resource:art\cover.png,cover.png'
$options+='/resource:art\sets.png,sets.png'
if(Test-Path -LiteralPath '.\art\duck.ico'){$options+='/win32icon:art\duck.ico'}
if($Check){
  $options+=@('/target:exe','/define:CHECKS','/out:build\test.exe')
  $options+=(Get-ChildItem -LiteralPath qa -Filter '*.cs').FullName
}else{
  $options+=@('/target:winexe','/out:build\FoleyRescue.exe')
}
$options+=(Get-ChildItem -LiteralPath src -Filter '*.cs').FullName
& $compiler @options
if($LASTEXITCODE -ne 0){throw 'Build failed.'}
