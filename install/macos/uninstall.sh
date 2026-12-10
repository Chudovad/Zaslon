#!/bin/bash
# Снимает все блокировки и удаляет Zaslon. С ключом --remove-data удаляет и настройки с журналом.
# Запуск: sudo "/Library/Application Support/Zaslon/Service/uninstall.sh" [--remove-data]
set -euo pipefail

label=io.github.chudovad.zaslon
data="/Library/Application Support/Zaslon"
service="$data/Service/Zaslon.Service"

if [ "$(id -u)" -ne 0 ]; then
    echo "Запустите удаление через sudo." >&2
    exit 1
fi

/usr/bin/pkill -x Zaslon.App || true

# Если блокировки не сняты, служба остаётся: иначе снять их было бы нечем.
if [ -x "$service" ] && ! "$service" --uninstall; then
    echo "Сняты не все блокировки. Удаление остановлено, запустите его ещё раз." >&2
    exit 1
fi

/bin/launchctl bootout "system/$label" 2>/dev/null || true
rm -f "/Library/LaunchDaemons/$label.plist"
rm -rf /Applications/Zaslon.app "$data/Service"
/usr/sbin/pkgutil --forget "$label" >/dev/null 2>&1 || true

if [ "${1:-}" = "--remove-data" ]; then
    rm -rf "$data" /Library/Logs/Zaslon
fi

echo "Zaslon удалён."
