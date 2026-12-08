# Compila Folder Kolor con el compilador de C# que ya trae Windows (.NET Framework 4.8).
# Uso:  powershell -ExecutionPolicy Bypass -File build.ps1
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { throw "No se encontró csc.exe ($csc)" }

$sources = Get-ChildItem src -Filter *.cs | ForEach-Object { $_.FullName }
$common = @('/nologo', '/target:winexe', '/optimize+', '/codepage:65001', '/platform:anycpu',
            '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll',
            '/win32manifest:src\app.manifest')

New-Item -ItemType Directory -Force build, dist, icons | Out-Null

# 1) Compilación previa sin icono, solo para generar los iconos
& $csc @common '/out:build\FolderKolor.tmp.exe' @sources
if ($LASTEXITCODE) { throw 'Falló la compilación (paso 1)' }
$p = Start-Process -Wait -PassThru -FilePath 'build\FolderKolor.tmp.exe' `
        -ArgumentList '--export-icons', "`"$PSScriptRoot\icons`"", '--quiet'
if ($p.ExitCode) { throw 'Falló la generación de iconos' }

# 2) Compilación final con el icono de la app incrustado
& $csc @common '/win32icon:icons\app.ico' '/out:dist\FolderKolor.exe' @sources
if ($LASTEXITCODE) { throw 'Falló la compilación (paso 2)' }

Remove-Item build -Recurse -Force
Write-Host "Listo: dist\FolderKolor.exe" -ForegroundColor Green
