$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
 $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
 if (!(Test-Path $compiler)) { $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
 $out = Join-Path ([IO.Path]::GetTempPath()) ("TempoUpdaterTests-"+[Guid]::NewGuid().ToString("N")+".exe")
 try {
  & $compiler /nologo /target:exe /main:UpdaterRegression "/out:$out" /r:System.dll /r:System.Core.dll /r:System.Windows.Forms.dll /r:System.IO.Compression.dll /r:System.Web.Extensions.dll /r:Microsoft.CSharp.dll GitHubUpdater.cs Installer.cs "tests\UpdaterRegression.cs"
  if ($LASTEXITCODE -ne 0) { throw 'Updater regression compilation failed' }
  & $out (Resolve-Path Tempo.exe).Path
  if ($LASTEXITCODE -ne 0) { throw 'Updater regression checks failed' }
 } finally { if (Test-Path $out) { Remove-Item $out -Force } }
} finally { Pop-Location }
