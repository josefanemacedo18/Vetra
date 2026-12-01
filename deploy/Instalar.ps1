# Instala o Vetra no Revit 2027 do usuário atual.
# Uso (na raiz do repositório, no PowerShell):
#   dotnet build src/Vetra.Revit -c Release
#   powershell -ExecutionPolicy Bypass -File deploy/Instalar.ps1
param(
    [string]$Configuracao = "Release",
    [string]$VersaoRevit = "2027"
)

$ErrorActionPreference = "Stop"
$raiz = Split-Path -Parent $PSScriptRoot
$saida = Join-Path $raiz "src/Vetra.Revit/bin/$Configuracao/net10.0-windows"
if (-not (Test-Path (Join-Path $saida "Vetra.Revit.dll"))) {
    Write-Host "Compilando Vetra ($Configuracao)..."
    dotnet build (Join-Path $raiz "src/Vetra.Revit") -c $Configuracao
}

$addins = Join-Path $env:APPDATA "Autodesk/Revit/Addins/$VersaoRevit"
$destino = Join-Path $addins "Vetra"
New-Item -ItemType Directory -Force -Path $destino | Out-Null
Copy-Item (Join-Path $saida "Vetra.Revit.dll") $destino -Force
Copy-Item (Join-Path $saida "Vetra.Core.dll") $destino -Force
Get-ChildItem $saida -Filter "*.pdb" | Copy-Item -Destination $destino -Force
Copy-Item (Join-Path $PSScriptRoot "Vetra.addin") $addins -Force

Write-Host "Vetra instalado em $addins"
Write-Host "Abra o Revit $VersaoRevit: a aba 'Vetra' aparece na faixa de opções."
