$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$refs = @('/r:System.dll','/r:System.Core.dll','/r:System.IO.Compression.dll','/r:System.Windows.Forms.dll','/r:System.Drawing.dll','/r:System.Web.Extensions.dll','/r:Microsoft.CSharp.dll')
$opt = @('/nologo','/optimize+','/platform:x64','/codepage:65001','/win32icon:compass.ico','/resource:Aralun-v1.0.0.json,manifest','/resource:..\media\pass.jpg,land')
Push-Location -LiteralPath $PSScriptRoot
try {
    & $compiler @refs @opt /target:winexe /out:Aralun-Setup.exe Setup.cs Window.cs
    if ($LASTEXITCODE -ne 0) { throw 'Failed to build installer' }
    Get-FileHash -Algorithm SHA256 -LiteralPath .\Aralun-Setup.exe
} finally { Pop-Location }
