# Снимает все блокировки и удаляет Kordon.
param(
    # Удалить и настройки с журналом.
    [switch]$RemoveData
)

. (Join-Path $PSScriptRoot 'Common.ps1')

# Если блокировки не сняты, служба и программа остаются: иначе снять их было бы нечем.
function Remove-Blocks {
    if (Test-Path $ServiceExe) {
        & $ServiceExe --unblock
        if ($LASTEXITCODE -ne 0) {
            throw 'Сняты не все блокировки. Удаление остановлено, запустите его ещё раз.'
        }
    }
}

function Remove-Service {
    if (Get-KordonService) {
        Invoke-Native sc.exe @('delete', $ServiceName)
    }
}

function Remove-Autostart {
    foreach ($user in Get-ChildItem Registry::HKEY_USERS -ErrorAction SilentlyContinue) {
        $key = "Registry::$($user.Name)\$RunKey"
        if (Get-ItemProperty $key -Name $ServiceName -ErrorAction SilentlyContinue) {
            Remove-ItemProperty $key -Name $ServiceName
        }
    }
}

function Remove-Folder([string]$Path) {
    if (Test-Path $Path) {
        Remove-Item $Path -Recurse -Force
    }
}

Assert-Administrator
Stop-KordonApp
Remove-Blocks
Stop-KordonService
Remove-Service
Remove-Autostart
Remove-Folder $InstallFolder
Remove-Folder $MenuFolder
if ($RemoveData) {
    Remove-Folder $DataFolder
}

Write-Host 'Kordon удалён.'
