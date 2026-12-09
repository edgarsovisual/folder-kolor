# Compila Folder Kolor.
#
#   powershell -ExecutionPolicy Bypass -File build.ps1               # todo (exe + extensión de Windows 11)
#   powershell -ExecutionPolicy Bypass -File build.ps1 -ClassicOnly  # solo el exe clásico (sin C++ ni SDK)
#
# Firma del paquete para GitHub (sin firma no se incrusta la extensión en el exe):
#   variables de entorno FK_PFX_PATH y FK_PFX_PASSWORD
#
# Paquete para la Microsoft Store (valores de Partner Center → Identidad del producto):
#   -StoreIdentityName  -StorePublisher  -StorePublisherDisplayName
#   (o FK_STORE_IDENTITY_NAME, FK_STORE_PUBLISHER, FK_STORE_PUBLISHER_DISPLAY_NAME)
param(
    [switch]$ClassicOnly,
    [string]$PfxPath = $env:FK_PFX_PATH,
    [string]$PfxPassword = $env:FK_PFX_PASSWORD,
    [string]$StoreIdentityName = $env:FK_STORE_IDENTITY_NAME,
    [string]$StorePublisher = $env:FK_STORE_PUBLISHER,
    [string]$StorePublisherDisplayName = $env:FK_STORE_PUBLISHER_DISPLAY_NAME
)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

$version = (Select-String -Path src\Program.cs -Pattern 'Version = "(.+)"').Matches[0].Groups[1].Value
$pkgVersion = "$version.0"
Write-Host "Folder Kolor $version" -ForegroundColor Cyan

# Identidad del paquete de GitHub: debe coincidir con el sujeto de packaging\FolderKolor.cer
$sideload = @{ Name = 'FolderKolor'; Publisher = 'CN=Folder Kolor'; PublisherDisplayName = 'Folder Kolor' }

# ------------------------------------------------------------------ C#
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { throw "No se encontró csc.exe ($csc)" }
$sources = Get-ChildItem src -Filter *.cs | ForEach-Object { $_.FullName }

function Invoke-Csc([string]$out, [string[]]$extra) {
    $common = @('/nologo', '/target:winexe', '/optimize+', '/codepage:65001', '/platform:anycpu',
                '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll', '/win32manifest:src\app.manifest')
    & $csc @common @extra "/out:$out" @sources
    if ($LASTEXITCODE) { throw "Falló la compilación de $out" }
}

function Invoke-Exe([string]$exe, [string[]]$arguments) {
    $p = Start-Process -Wait -PassThru -FilePath $exe -ArgumentList ($arguments + '--quiet')
    if ($p.ExitCode) { throw "Falló: $exe $arguments" }
}

if (Test-Path build) { Remove-Item build -Recurse -Force }
New-Item -ItemType Directory -Force build, dist, icons | Out-Null
Get-ChildItem dist -File | Remove-Item -Force

# 1) Exe provisional para generar iconos y logos
Invoke-Csc 'build\tmp.exe' @()
Invoke-Exe 'build\tmp.exe' @('--export-icons', "`"$PSScriptRoot\icons`"")
Invoke-Exe 'build\tmp.exe' @('--export-assets', "`"$PSScriptRoot\build\assets`"")

# 2) Exe base con su icono (el que va dentro del paquete)
New-Item -ItemType Directory -Force build\core | Out-Null
Invoke-Csc 'build\core\FolderKolor.exe' @('/win32icon:icons\app.ico')

if ($ClassicOnly) {
    Copy-Item build\core\FolderKolor.exe dist\FolderKolor.exe
    Remove-Item build -Recurse -Force
    Write-Host "Listo (solo clásico): dist\FolderKolor.exe" -ForegroundColor Green
    return
}

# ------------------------------------------------------------------ C++ (extensión del menú)
$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
if (-not (Test-Path $vswhere)) { throw 'No se encontró Visual Studio / Build Tools (C++). Usa -ClassicOnly o instálalos.' }
$vs = & $vswhere -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
if (-not $vs) { throw 'Visual Studio no tiene las herramientas de C++.' }
$vcvars = Join-Path $vs 'VC\Auxiliary\Build\vcvarsall.bat'

$archs = @('x64', 'arm64')
foreach ($arch in $archs) {
    $vcArch = if ($arch -eq 'x64') { 'x64' } else { 'x64_arm64' }
    $out = "build\shell\$arch"
    New-Item -ItemType Directory -Force $out | Out-Null
    $cmdFile = "build\shell\build-$arch.cmd"
    @"
@echo off
set "PATH=$(Split-Path $vswhere);%PATH%"
call "$vcvars" $vcArch >nul || exit /b 1
cl /nologo /LD /O2 /MT /EHsc /utf-8 /W4 /WX /DUNICODE /D_UNICODE /DNDEBUG shell\FolderKolorShell.cpp /Fo$out\ /Fe$out\FolderKolorShell.dll /link /DEF:shell\FolderKolorShell.def ole32.lib shell32.lib shlwapi.lib user32.lib || exit /b 1
"@ | Set-Content $cmdFile -Encoding ascii
    cmd /c $cmdFile
    if ($LASTEXITCODE) { throw "Falló la compilación del DLL ($arch)" }
}

# ------------------------------------------------------------------ MSIX
$sdkBin = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin" -Directory -Filter '10.*' -ErrorAction SilentlyContinue |
          Sort-Object { [version]$_.Name } -Descending |
          Where-Object { Test-Path (Join-Path $_.FullName 'x64\makeappx.exe') } | Select-Object -First 1
if (-not $sdkBin) { throw 'No se encontró el Windows SDK (makeappx.exe).' }
$makeappx = Join-Path $sdkBin.FullName 'x64\makeappx.exe'
$signtool = Join-Path $sdkBin.FullName 'x64\signtool.exe'

function New-Bundle([hashtable]$identity, [string]$variant, [string]$outFile) {
    $bundleDir = "build\bundle\$variant"
    New-Item -ItemType Directory -Force $bundleDir | Out-Null
    $template = Get-Content packaging\AppxManifest.xml -Raw -Encoding UTF8
    foreach ($arch in $archs) {
        $layout = "build\pkg\$variant\$arch"
        New-Item -ItemType Directory -Force "$layout\icons", "$layout\Assets" | Out-Null
        Copy-Item build\core\FolderKolor.exe $layout
        Copy-Item "build\shell\$arch\FolderKolorShell.dll" $layout
        Copy-Item icons\*.ico "$layout\icons"
        Copy-Item build\assets\*.png "$layout\Assets"
        $manifest = $template.Replace('{{NAME}}', $identity.Name).
                              Replace('{{PUBLISHER}}', [Security.SecurityElement]::Escape($identity.Publisher)).
                              Replace('{{PUBLISHER_DISPLAY_NAME}}', [Security.SecurityElement]::Escape($identity.PublisherDisplayName)).
                              Replace('{{VERSION}}', $pkgVersion).
                              Replace('{{ARCH}}', $arch)
        [IO.File]::WriteAllText((Join-Path $PSScriptRoot "$layout\AppxManifest.xml"), $manifest, (New-Object Text.UTF8Encoding $false))
        & $makeappx pack /o /h SHA256 /d $layout /p "$bundleDir\FolderKolor_$arch.msix" | Out-Null
        if ($LASTEXITCODE) { & $makeappx pack /o /h SHA256 /d $layout /p "$bundleDir\FolderKolor_$arch.msix"; throw "Falló makeappx pack ($variant/$arch)" }
    }
    & $makeappx bundle /o /bv $pkgVersion /d $bundleDir /p $outFile | Out-Null
    if ($LASTEXITCODE) { throw "Falló makeappx bundle ($variant)" }
}

# Paquete de GitHub (firmado con el certificado propio)
New-Bundle $sideload 'sideload' 'dist\FolderKolor.msixbundle'
$signed = $false
if ($PfxPath -and (Test-Path $PfxPath)) {
    & $signtool sign /q /fd SHA256 /f $PfxPath /p $PfxPassword dist\FolderKolor.msixbundle
    if ($LASTEXITCODE) { throw 'Falló la firma del paquete' }
    Copy-Item packaging\FolderKolor.cer dist\FolderKolor.cer
    $signed = $true
} else {
    Write-Warning 'Sin certificado (FK_PFX_PATH): el paquete no se firma y el exe no incluirá la extensión.'
}

# Paquete para la Microsoft Store (sin firmar: la Store lo firma)
if ($StoreIdentityName -and $StorePublisher) {
    if (-not $StorePublisherDisplayName) { $StorePublisherDisplayName = 'Folder Kolor' }
    New-Item -ItemType Directory -Force dist\store | Out-Null
    New-Bundle @{ Name = $StoreIdentityName; Publisher = $StorePublisher; PublisherDisplayName = $StorePublisherDisplayName } `
               'store' "dist\store\FolderKolor_$version.msixbundle"
    Write-Host "Paquete para la Store: dist\store\FolderKolor_$version.msixbundle" -ForegroundColor Green
}

# ------------------------------------------------------------------ Exe final
if ($signed) {
    Invoke-Csc 'dist\FolderKolor.exe' @('/win32icon:icons\app.ico',
        '/resource:dist\FolderKolor.msixbundle,FolderKolor.Package',
        '/resource:packaging\FolderKolor.cer,FolderKolor.Cert')
} else {
    Copy-Item build\core\FolderKolor.exe dist\FolderKolor.exe
}

Remove-Item build -Recurse -Force
Write-Host "Listo:" -ForegroundColor Green
Get-ChildItem dist -Recurse -File | ForEach-Object { "  {0,-40} {1,8:N0} KB" -f $_.FullName.Substring($PSScriptRoot.Length + 1), ($_.Length / 1KB) }
