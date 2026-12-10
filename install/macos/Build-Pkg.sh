#!/bin/bash
# Собирает установщик pkg из того, что собрал Publish.sh. Пакет не подписан: Gatekeeper спросит, открыть ли его.
# Запуск: install/macos/Build-Pkg.sh <arm64|x64> <номер версии>
set -euo pipefail

arch="${1:?Укажите архитектуру: arm64 или x64}"
version="${2:?Укажите номер версии}"
here="$(cd "$(dirname "$0")" && pwd)"
root="$(cd "$here/../.." && pwd)"
input="$root/artifacts/macos-$arch"
work="$(mktemp -d)"
payload="$work/payload"
package="$root/artifacts/Zaslon-$version-$arch.pkg"

mkdir -p "$payload/Applications" "$payload/Library/Application Support/Zaslon"
cp -R "$input/Zaslon.app" "$payload/Applications/"
cp -R "$input/Service" "$payload/Library/Application Support/Zaslon/"
# Установщик ставит папке права из пакета: настройки и журнал не должны стать видны всем даже на время обновления.
chmod 700 "$payload/Library/Application Support/Zaslon"

# Иначе установщик обновит копию Zaslon.app, найденную в другой папке, а не положит её в /Applications.
pkgbuild --analyze --root "$payload" "$work/components.plist"
index=0
while /usr/libexec/PlistBuddy -c "Print :$index" "$work/components.plist" >/dev/null 2>&1; do
    /usr/libexec/PlistBuddy -c "Set :$index:BundleIsRelocatable false" "$work/components.plist"
    index=$((index + 1))
done

pkgbuild --root "$payload" --component-plist "$work/components.plist" --scripts "$here/scripts" \
    --identifier io.github.chudovad.zaslon --version "$version" --install-location / "$work/Zaslon.pkg"
productbuild --package "$work/Zaslon.pkg" "$package"
rm -rf "$work"

echo "Готово: $package"
