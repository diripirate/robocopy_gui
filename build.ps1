$ErrorActionPreference = "Stop"

$Root = Split-Path -Parent $MyInvocation.MyCommand.Path
$SrcDir = Join-Path $Root "src"
$OutExe = Join-Path $Root "RobocopyGUI.exe"

$Csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$WpfDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"

if (-not (Test-Path $Csc)) {
    throw "No se encontró csc.exe en $Csc"
}

$Sources = @(
    (Join-Path $SrcDir "Program.cs"),
    (Join-Path $SrcDir "NativeMethods.cs"),
    (Join-Path $SrcDir "RobocopyOptions.cs"),
    (Join-Path $SrcDir "RobocopyRunner.cs"),
    (Join-Path $SrcDir "UiHelpers.cs"),
    (Join-Path $SrcDir "MainWindow.cs")
)

$Args = @(
    "/nologo",
    "/target:winexe",
    "/optimize+",
    "/platform:anycpu",
    "/utf8output",
    "/out:$OutExe",
    "/win32icon:$(Join-Path $SrcDir 'app.ico')",
    "/win32manifest:$(Join-Path $SrcDir 'app.manifest')",
    "/r:System.dll",
    "/r:System.Core.dll",
    "/r:System.Xml.dll",
    "/r:System.Xaml.dll",
    "/r:System.Windows.Forms.dll",
    "/r:$WpfDir\WindowsBase.dll",
    "/r:$WpfDir\PresentationCore.dll",
    "/r:$WpfDir\PresentationFramework.dll"
) + $Sources

Write-Host "Compilando RobocopyGUI.exe..." -ForegroundColor Cyan
& $Csc @Args
if ($LASTEXITCODE -ne 0) {
    throw "Error de compilación (exit code $LASTEXITCODE)"
}

$info = Get-Item $OutExe
Write-Host "Compilado correctamente: $($info.FullName) ($([Math]::Round($info.Length / 1KB, 1)) KB)" -ForegroundColor Green
