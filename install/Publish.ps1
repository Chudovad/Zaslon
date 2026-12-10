# Собирает службу и окно в папку artifacts. Ничего не устанавливает.
param(
    # Номер версии, например 1.0.42. По умолчанию - из Directory.Build.props.
    [string]$Version
)

$ErrorActionPreference = 'Stop'

$root = Split-Path $PSScriptRoot -Parent
$artifacts = Join-Path $root 'artifacts'

# Служба собирается и под macOS, поэтому у неё платформа указывается явно.
$frameworks = @{ Service = 'net10.0-windows10.0.19041.0'; App = 'net10.0' }

foreach ($project in 'Service', 'App') {
    $output = Join-Path $artifacts $project
    if (Test-Path $output) {
        Remove-Item $output -Recurse -Force
    }

    $source = Join-Path $root "src\Zaslon.$project\Zaslon.$project.csproj"
    $arguments = @($source, '--configuration', 'Release', '--framework', $frameworks[$project], '--runtime', 'win-x64', '--self-contained', 'true', '--output', $output, '--nologo')
    if ($Version) {
        $arguments += "-p:Version=$Version"
    }

    & dotnet publish @arguments
    if ($LASTEXITCODE -ne 0) {
        throw "Не удалось собрать Zaslon.$project."
    }

    # Отладочные символы сторонних библиотек занимают половину папки.
    Get-ChildItem $output -Filter *.pdb | Remove-Item
}

Write-Host "Готово: $artifacts"
