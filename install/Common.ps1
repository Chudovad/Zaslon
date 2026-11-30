# Общие пути и действия для установки и удаления.
$ErrorActionPreference = 'Stop'

$ServiceName = 'Zaslon'
$InstallFolder = Join-Path $env:ProgramFiles 'Zaslon'
$DataFolder = Join-Path $env:ProgramData 'Zaslon'
$ServiceExe = Join-Path $InstallFolder 'Service\Zaslon.Service.exe'
$AppExe = Join-Path $InstallFolder 'App\Zaslon.App.exe'
$MenuFolder = Join-Path ([Environment]::GetFolderPath('CommonPrograms')) 'Zaslon'
$RunKey = 'Software\Microsoft\Windows\CurrentVersion\Run'

function Assert-Administrator {
    $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
    $principal = New-Object Security.Principal.WindowsPrincipal $identity
    if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
        throw 'Запустите PowerShell от имени администратора.'
    }
}

function Invoke-Native([string]$Path, [string[]]$Arguments) {
    & $Path @Arguments | Out-Null
    if ($LASTEXITCODE -ne 0) {
        throw "$Path $Arguments завершилась с кодом $LASTEXITCODE."
    }
}

function Get-ZaslonService {
    Get-Service -Name $ServiceName -ErrorAction SilentlyContinue
}

# Закрывает только установленное окно: отладочное запускается из другой папки.
function Stop-ZaslonApp {
    $running = Get-Process -Name 'Zaslon.App' -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $AppExe }
    if ($running) {
        $running | Stop-Process -Force
        $running | Wait-Process -Timeout 10
    }
}

# Обычная остановка не размораживает программы и не снимает правила.
function Stop-ZaslonService {
    $service = Get-ZaslonService
    if ($service -and $service.Status -ne 'Stopped') {
        Stop-Service -Name $ServiceName
        $service.WaitForStatus('Stopped', [TimeSpan]::FromSeconds(30))
    }

    Get-Process -Name 'Zaslon.Service' -ErrorAction SilentlyContinue |
        Where-Object { $_.Path -eq $ServiceExe } |
        Wait-Process -Timeout 10
}
