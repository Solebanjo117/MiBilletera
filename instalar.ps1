<#
.SYNOPSIS
    Prepara tu PC con Windows para compilar y abrir MiBilletera.

.DESCRIPTION
    1. Busca el SDK de .NET 10 y, si no está, lo instala (con winget o con el instalador oficial de Microsoft).
    2. Instala la carga de trabajo de .NET MAUI para Windows (si falta).
    3. Compila la app para Windows.
    4. La abre.

    Puedes ejecutarlo las veces que quieras: lo que ya está instalado se salta.
    Para Android o iOS usa Visual Studio 2026 (ver README.md).

.EXAMPLE
    .\instalar.ps1                 # instala lo que falte, compila y abre la app
.EXAMPLE
    .\instalar.ps1 -NoAbrir        # solo instala y compila
#>
param(
    [switch]$NoAbrir
)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'

$Raiz = $PSScriptRoot
$Proyecto = Join-Path $Raiz 'MiBilletera\MiBilletera.csproj'
$DestinoWindows = 'net10.0-windows10.0.19041.0'
$OrigenNuGet = 'https://api.nuget.org/v3/index.json'

function Write-Paso([string]$Texto) {
    Write-Host ''
    Write-Host "==> $Texto" -ForegroundColor Cyan
}

function Write-Ok([string]$Texto) {
    Write-Host "    $Texto" -ForegroundColor Green
}

function Stop-ConError([string]$Texto) {
    Write-Host ''
    Write-Host "ERROR: $Texto" -ForegroundColor Red
    exit 1
}

# Devuelve la ruta de un dotnet.exe que tenga el SDK 10, o $null.
function Find-DotNet10 {
    $candidatos = @()
    $comando = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($comando) { $candidatos += $comando.Source }
    $candidatos += (Join-Path $env:ProgramFiles 'dotnet\dotnet.exe')
    $candidatos += (Join-Path $env:LOCALAPPDATA 'Microsoft\dotnet\dotnet.exe')

    foreach ($ruta in ($candidatos | Select-Object -Unique)) {
        if (-not (Test-Path $ruta)) { continue }
        $sdks = & $ruta --list-sdks 2>$null
        if ($sdks | Where-Object { $_ -match '^10\.' }) { return $ruta }
    }
    return $null
}

function Test-Administrador {
    $identidad = [Security.Principal.WindowsIdentity]::GetCurrent()
    return ([Security.Principal.WindowsPrincipal]$identidad).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
}

Write-Host 'MiBilletera - instalación para Windows' -ForegroundColor White

# ---------------------------------------------------------------------------
# 0. Ruta corta (el compilador XAML de WinUI falla con rutas de más de 260 caracteres)
# ---------------------------------------------------------------------------
if ($Raiz.Length -gt 80) {
    Write-Host ''
    Write-Host "AVISO: la carpeta del proyecto tiene una ruta larga ($($Raiz.Length) caracteres):" -ForegroundColor Yellow
    Write-Host "       $Raiz" -ForegroundColor Yellow
    Write-Host '       Si la compilación falla con "Input JSON file ... doesn''t exist", mueve el proyecto a una ruta corta como C:\dev\MiBilletera.' -ForegroundColor Yellow
}

# ---------------------------------------------------------------------------
# 1. SDK de .NET 10
# ---------------------------------------------------------------------------
Write-Paso 'Buscando el SDK de .NET 10'
$DotNet = Find-DotNet10

if ($DotNet) {
    Write-Ok "Encontrado: $DotNet"
}
else {
    Write-Host '    No está instalado. Se instalará ahora.'
    if (Get-Command winget -ErrorAction SilentlyContinue) {
        Write-Host '    Instalando con winget (puede pedirte aceptar los términos y permiso de administrador)...'
        winget install --id Microsoft.DotNet.SDK.10 --exact
    }
    else {
        Write-Host '    winget no está disponible; usando el instalador oficial de Microsoft (sin permisos de administrador)...'
        $instalador = Join-Path $env:TEMP 'dotnet-install.ps1'
        Invoke-WebRequest -Uri 'https://dot.net/v1/dotnet-install.ps1' -OutFile $instalador -UseBasicParsing
        & powershell -NoProfile -ExecutionPolicy Bypass -File $instalador -Channel 10.0 -InstallDir (Join-Path $env:LOCALAPPDATA 'Microsoft\dotnet')
    }

    $DotNet = Find-DotNet10
    if (-not $DotNet) {
        Stop-ConError 'No se pudo instalar el SDK de .NET 10. Instálalo a mano desde https://dotnet.microsoft.com/download/dotnet/10.0 y vuelve a ejecutar este script.'
    }
    Write-Ok "Instalado: $DotNet"
}

$RaizDotNet = Split-Path $DotNet
$env:DOTNET_ROOT = $RaizDotNet
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = '1'

# ---------------------------------------------------------------------------
# 2. Carga de trabajo de .NET MAUI para Windows
# ---------------------------------------------------------------------------
Write-Paso 'Revisando la carga de trabajo de .NET MAUI (Windows)'
$cargas = & $DotNet workload list 2>$null | Out-String

if ($cargas -match 'maui-windows|\bmaui\b') {
    Write-Ok 'Ya está instalada.'
}
else {
    Write-Host '    Instalando maui-windows (descarga de varios cientos de MB, puede tardar unos minutos)...'
    $argumentos = @('workload', 'install', 'maui-windows', '--source', $OrigenNuGet)

    # Si .NET está en "Archivos de programa", instalar cargas de trabajo requiere administrador.
    if ($RaizDotNet -like "$env:ProgramFiles*" -and -not (Test-Administrador)) {
        Write-Host '    Windows te pedirá permiso de administrador para este paso.'
        $proceso = Start-Process -FilePath $DotNet -ArgumentList $argumentos -Verb RunAs -Wait -PassThru
        $codigo = $proceso.ExitCode
    }
    else {
        & $DotNet @argumentos
        $codigo = $LASTEXITCODE
    }

    if ($codigo -ne 0) {
        Stop-ConError "No se pudo instalar la carga de trabajo de MAUI (código $codigo). Prueba ejecutando este script como administrador."
    }
    Write-Ok 'Instalada.'
}

# ---------------------------------------------------------------------------
# 3. Compilar para Windows
# ---------------------------------------------------------------------------
Write-Paso 'Compilando MiBilletera para Windows'

# Una copia abierta de la app bloquea los archivos que se van a reemplazar.
Get-Process MiBilletera -ErrorAction SilentlyContinue |
    Where-Object { $_.Path -and $_.Path.StartsWith($Raiz, [StringComparison]::OrdinalIgnoreCase) } |
    ForEach-Object {
        Write-Host '    Cerrando la copia de MiBilletera que estaba abierta...'
        $_ | Stop-Process -Force
        Start-Sleep -Seconds 1
    }

# Solo se compila el destino de Windows: Android e iOS necesitan sus propias cargas de trabajo.
& $DotNet build $Proyecto -f $DestinoWindows "-p:TargetFrameworks=$DestinoWindows" -nologo -v q
if ($LASTEXITCODE -ne 0) {
    Stop-ConError 'La compilación falló. Revisa los mensajes de arriba.'
}
Write-Ok 'Compilación correcta.'

$exe = Get-ChildItem -Path (Join-Path $Raiz 'MiBilletera\bin\Debug') -Recurse -Filter 'MiBilletera.exe' -ErrorAction SilentlyContinue |
    Where-Object { $_.FullName -like "*$DestinoWindows*" } |
    Sort-Object LastWriteTime -Descending |
    Select-Object -First 1

if (-not $exe) {
    Stop-ConError 'No se encontró MiBilletera.exe después de compilar.'
}

# ---------------------------------------------------------------------------
# 4. Abrir la app
# ---------------------------------------------------------------------------
if ($NoAbrir) {
    Write-Paso 'Listo'
    Write-Ok "La app está en: $($exe.FullName)"
    exit 0
}

Write-Paso 'Abriendo MiBilletera'
Start-Process -FilePath $exe.FullName -WorkingDirectory $exe.DirectoryName
Write-Ok 'Listo. Para volver a abrirla, ejecuta este script otra vez o abre MiBilletera.sln en Visual Studio y pulsa F5.'
