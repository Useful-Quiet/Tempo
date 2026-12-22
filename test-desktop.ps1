$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
 $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
 if (!(Test-Path $compiler)) { $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
 $out = Join-Path ([IO.Path]::GetTempPath()) ("TempoDesktopTests-"+[Guid]::NewGuid().ToString("N")+".exe")
 try {
  & $compiler /nologo /target:exe /main:DesktopRegression "/out:$out" /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:System.Web.Extensions.dll /r:Microsoft.CSharp.dll /r:System.Xml.dll /r:System.Xml.Linq.dll /r:System.Security.dll Tempo.cs WidgetManager.cs Installer.cs GitHubUpdater.cs ICloud.cs CloudStore.cs CalendarSubscriptions.cs TempoSubscriptions.cs DesktopAnchor.cs AcrylicSurface.cs DpiSupport.cs BotanicalDecoration.cs "tests\DesktopRegression.cs"
  if ($LASTEXITCODE -ne 0) { throw 'Desktop placement regression compilation failed' }
  & $out
  if ($LASTEXITCODE -ne 0) { throw 'Desktop placement regression checks failed' }
 } finally { if (Test-Path $out) { Remove-Item $out -Force } }
} finally { Pop-Location }
