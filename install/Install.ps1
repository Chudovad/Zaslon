# Собирает и устанавливает Zaslon. Повторный запуск обновляет установленную версию.
# Программы из списка защиты при обновлении остаются под правилами фаервола.
param(
    # Чьи программы защищать. По умолчанию - пользователь, который сидит за компьютером.
    [string]$UserName = (Get-CimInstance Win32_ComputerSystem).UserName
)

. (Join-Path $PSScriptRoot 'Common.ps1')

function Get-UserSid([string]$Name) {
    if (-not $Name) {
        throw 'Не удалось определить пользователя. Укажите его: -UserName ДОМЕН\имя'
    }

    (New-Object Security.Principal.NTAccount $Name).Translate([Security.Principal.SecurityIdentifier]).Value
}

function Copy-Program {
    $artifacts = Join-Path (Split-Path $PSScriptRoot -Parent) 'artifacts'
    foreach ($part in 'Service', 'App') {
        $target = Join-Path $InstallFolder $part
        if (Test-Path $target) {
            Remove-Item $target -Recurse -Force
        }

        New-Item $InstallFolder -ItemType Directory -Force | Out-Null
        Copy-Item (Join-Path $artifacts $part) $target -Recurse
    }

    Copy-Item (Join-Path (Split-Path $PSScriptRoot -Parent) 'THIRD-PARTY-NOTICES.md') $InstallFolder
}

# Менять настройки и журнал заморозки могут только служба и администраторы.
function Protect-Data {
    New-Item $DataFolder -ItemType Directory -Force | Out-Null
    Invoke-Native icacls.exe @($DataFolder, '/setowner', '*S-1-5-32-544', '/T', '/Q')
    Invoke-Native icacls.exe @($DataFolder, '/reset', '/T', '/Q')
    Invoke-Native icacls.exe @($DataFolder, '/inheritance:r', '/grant:r', '*S-1-5-18:(OI)(CI)F', '*S-1-5-32-544:(OI)(CI)F', '/Q')
}

function Register-Service([string]$Sid) {
    $command = "`"$ServiceExe`" --user $Sid"
    if (Get-ZaslonService) {
        $service = Get-CimInstance Win32_Service -Filter "Name='$ServiceName'"
        $result = Invoke-CimMethod $service -MethodName Change -Arguments @{ PathName = $command; StartMode = 'Automatic' }
        if ($result.ReturnValue -ne 0) {
            throw "Не удалось изменить службу: код $($result.ReturnValue)."
        }
    }
    else {
        New-Service -Name $ServiceName -BinaryPathName $command -DisplayName 'Zaslon' -StartupType Automatic -DependsOn 'BFE' `
            -Description 'Замораживает выбранные программы, когда сеть не разрешена.' | Out-Null
    }

    # Перезапуск после сбоя, в том числе после завершения с ошибкой.
    Invoke-Native sc.exe @('failure', $ServiceName, 'reset=', '86400', 'actions=', 'restart/1000/restart/1000/restart/5000')
    Invoke-Native sc.exe @('failureflag', $ServiceName, '1')
}

function New-Shortcut([string]$Name, [string]$Target, [string]$Arguments) {
    $path = Join-Path $MenuFolder "$Name.lnk"
    $shortcut = (New-Object -ComObject WScript.Shell).CreateShortcut($path)
    $shortcut.TargetPath = $Target
    $shortcut.Arguments = $Arguments
    $shortcut.Save()
    $path
}

# Отмечает в ярлыке "Запускать от имени администратора".
function Set-ElevatedShortcut([string]$Path) {
    $flagsByte = 0x15
    $runAsFlag = 0x20
    $bytes = [IO.File]::ReadAllBytes($Path)
    $bytes[$flagsByte] = $bytes[$flagsByte] -bor $runAsFlag
    [IO.File]::WriteAllBytes($Path, $bytes)
}

function Add-Shortcuts {
    New-Item $MenuFolder -ItemType Directory -Force | Out-Null
    New-Shortcut 'Zaslon' $AppExe '' | Out-Null
    $unblock = New-Shortcut 'Снять все блокировки Zaslon' $env:ComSpec "/k `"`"$ServiceExe`" --unblock`""
    Set-ElevatedShortcut $unblock
}

Assert-Administrator
$sid = Get-UserSid $UserName
& (Join-Path $PSScriptRoot 'Publish.ps1')

Stop-ZaslonApp
Stop-ZaslonService
Copy-Program
Protect-Data
Register-Service $sid
Add-Shortcuts
Start-Service -Name $ServiceName

Write-Host "Zaslon установлен для $UserName. Откройте его из меню «Пуск» и подтвердите настройку."
