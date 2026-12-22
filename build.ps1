$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    if (!(Test-Path $compiler)) { $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
    if (!(Test-Path $compiler)) { throw 'Windows .NET Framework compiler not found.' }
    & .\make-icon.ps1
    $iconArg = @()
    if (Test-Path Tempo.ico) { $iconArg = @('/win32icon:Tempo.ico') }
    & $compiler /nologo /target:winexe /optimize+ /out:Tempo.exe /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:System.Web.Extensions.dll /r:Microsoft.CSharp.dll @iconArg /r:System.Xml.dll /r:System.Xml.Linq.dll /r:System.Security.dll Tempo.cs WidgetManager.cs Installer.cs GitHubUpdater.cs ICloud.cs CloudStore.cs CalendarSubscriptions.cs TempoSubscriptions.cs DesktopAnchor.cs AcrylicSurface.cs DpiSupport.cs BotanicalDecoration.cs
    if ($LASTEXITCODE -ne 0) { throw "Compilation failed: $LASTEXITCODE" }
    Write-Host 'Built Tempo.exe. Launch it manually to test.'
} finally { Pop-Location }

