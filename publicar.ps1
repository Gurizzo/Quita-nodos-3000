# Publica la app y el servicio juntos, listos para usar.
#   .\publicar.ps1                         -> dist\ (necesita el runtime de escritorio de .NET 10)
#   .\publicar.ps1 -Autocontenido          -> dist\ (incluye .NET, no hay que instalar nada)
#   .\publicar.ps1 -Autocontenido -Zip     -> además arma QuitaNodos3000-v<versión>.zip
#
# Resultado:
#   dist\QuitaNodos3000.exe                      <- la app (doble clic)
#   dist\servicio\QuitaNodos3000.Servicio.exe    <- el servicio (lo instala la app)
param(
    [switch]$Autocontenido,
    [switch]$Zip,
    [string]$Salida = (Join-Path $PSScriptRoot 'dist')
)

$ErrorActionPreference = 'Stop'
$valorAutocontenido = if ($Autocontenido) { 'true' } else { 'false' }

$servicio = Get-Service -Name 'QuitaNodos3000' -ErrorAction SilentlyContinue
if ($servicio -and $servicio.Status -eq 'Running' -and $servicio.BinaryPathName -like "*$Salida*") {
    throw 'El servicio está en marcha desde esta carpeta. Detenelo desde la app antes de volver a publicar.'
}

dotnet publish (Join-Path $PSScriptRoot 'src\QuitaNodos3000.App\QuitaNodos3000.App.csproj') `
    -c Release -r win-x64 --self-contained $valorAutocontenido -o $Salida
if ($LASTEXITCODE -ne 0) { throw 'Falló la publicación de la app' }

dotnet publish (Join-Path $PSScriptRoot 'src\QuitaNodos3000.Servicio\QuitaNodos3000.Servicio.csproj') `
    -c Release -r win-x64 --self-contained $valorAutocontenido -o (Join-Path $Salida 'servicio')
if ($LASTEXITCODE -ne 0) { throw 'Falló la publicación del servicio' }

Copy-Item (Join-Path $PSScriptRoot 'README.md'), (Join-Path $PSScriptRoot 'THIRD-PARTY-NOTICES.txt') $Salida -Force

if ($Zip) {
    $version = ([xml](Get-Content (Join-Path $PSScriptRoot 'src\QuitaNodos3000.App\QuitaNodos3000.App.csproj'))).Project.PropertyGroup.Version
    $archivoZip = Join-Path (Split-Path $Salida) "QuitaNodos3000-v$version.zip"
    if (Test-Path $archivoZip) { Remove-Item $archivoZip }
    # tar.exe de Windows arma el zip con barras normales (Compress-Archive usa barras invertidas).
    & "$env:SystemRoot\System32\tar.exe" -a -cf $archivoZip -C $Salida *
    if ($LASTEXITCODE -ne 0) { throw 'Falló el armado del zip' }
    Write-Host "Zip: $archivoZip" -ForegroundColor Green
}

Write-Host ''
Write-Host "Listo. Abrí: $Salida\QuitaNodos3000.exe" -ForegroundColor Green
