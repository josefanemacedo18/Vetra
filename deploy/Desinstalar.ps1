# Remove o Vetra do Revit 2027 do usuário atual.
param([string]$VersaoRevit = "2027")
$addins = Join-Path $env:APPDATA "Autodesk/Revit/Addins/$VersaoRevit"
Remove-Item (Join-Path $addins "Vetra.addin") -Force -ErrorAction SilentlyContinue
Remove-Item (Join-Path $addins "Vetra") -Recurse -Force -ErrorAction SilentlyContinue
Write-Host "Vetra removido de $addins"
