# scripts/publish.ps1
# Збирає один файл publish\LocalShot.exe. Потребує .NET 10 Desktop Runtime на комп'ютері, де запускається.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
dotnet publish "$root\src\LocalShot" -c Release -r win-x64 --self-contained false `
    -p:PublishSingleFile=true -p:DebugType=embedded -o "$root\publish"
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
