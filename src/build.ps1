# Builds Zeta Task (ZetaTask.exe) with the C# compiler that ships with Windows (.NET Framework 4)
param([string]$Output)  # optional: path of the generated .exe
$ErrorActionPreference = 'Stop'
$src = $PSScriptRoot
$out = Split-Path $src -Parent
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
$files = Get-ChildItem $src -Filter *.cs | ForEach-Object FullName
$exe = if ($Output) { [IO.Path]::GetFullPath($Output) } else { Join-Path $out 'ZetaTask.exe' }
$ico = Join-Path $src 'zetatask.ico'

function Build([string[]]$extra) {
    & $csc /nologo /target:winexe /optimize+ /platform:anycpu /codepage:65001 "/out:$exe" @extra `
        /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:Microsoft.VisualBasic.dll $files
    if ($LASTEXITCODE -ne 0) { throw "Build failed" }
}

if (-not (Test-Path $ico)) {
    Build @()
    Start-Process $exe -ArgumentList '--make-icon', "`"$ico`"" -Wait
}
Build @("/win32icon:$ico")
"OK: $exe  ($([int]((Get-Item $exe).Length / 1KB)) KB)"
