# Собирает службу и окно в папку artifacts. Ничего не устанавливает.
$ErrorActionPreference = 'Stop'

$root = Split-Path $PSScriptRoot -Parent
$artifacts = Join-Path $root 'artifacts'

foreach ($project in 'Service', 'App') {
    $output = Join-Path $artifacts $project
    if (Test-Path $output) {
        Remove-Item $output -Recurse -Force
    }

    $source = Join-Path $root "src\Zaslon.$project\Zaslon.$project.csproj"
    & dotnet publish $source --configuration Release --runtime win-x64 --self-contained true --output $output --nologo
    if ($LASTEXITCODE -ne 0) {
        throw "Не удалось собрать Zaslon.$project."
    }

    # Отладочные символы сторонних библиотек занимают половину папки.
    Get-ChildItem $output -Filter *.pdb | Remove-Item
}

Write-Host "Готово: $artifacts"
