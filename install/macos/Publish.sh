#!/bin/bash
# Собирает Zaslon.app и службу под macOS в папку artifacts/macos-<архитектура>. Ничего не устанавливает.
# Запуск: install/macos/Publish.sh <arm64|x64> [номер версии]
set -euo pipefail

arch="${1:?Укажите архитектуру: arm64 или x64}"
version="${2:-}"
here="$(cd "$(dirname "$0")" && pwd)"
root="$(cd "$here/../.." && pwd)"
output="$root/artifacts/macos-$arch"
app="$output/Zaslon.app"
service="$output/Service"

publish() {
    local arguments=("$root/src/Zaslon.$1/Zaslon.$1.csproj" --configuration Release --framework net10.0
        --runtime "osx-$arch" --self-contained true --output "$2" --nologo)
    if [ -n "$version" ]; then
        arguments+=("-p:Version=$version")
    fi

    dotnet publish "${arguments[@]}"
    # Отладочные символы сторонних библиотек занимают половину папки.
    find "$2" -name '*.pdb' -delete
}

# iconutil собирает значок из картинок всех нужных размеров.
make_icon() {
    local iconset
    iconset="$(mktemp -d)/Zaslon.iconset"
    mkdir -p "$iconset"
    for size in 16 32 128 256 512; do
        sips -z "$size" "$size" "$here/Zaslon.png" --out "$iconset/icon_${size}x${size}.png" >/dev/null
        sips -z $((size * 2)) $((size * 2)) "$here/Zaslon.png" --out "$iconset/icon_${size}x${size}@2x.png" >/dev/null
    done
    iconutil --convert icns "$iconset" --output "$1"
}

rm -rf "$output"
publish Service "$service"
publish App "$app/Contents/MacOS"

cp "$here/io.github.chudovad.zaslon.plist" "$here/uninstall.sh" "$service/"
mkdir -p "$app/Contents/Resources"
cp "$here/unblock.command" "$app/Contents/Resources/"
chmod +x "$service/uninstall.sh" "$app/Contents/Resources/unblock.command"

bundle_version="${version:-$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' "$root/Directory.Build.props")}"
sed "s/__VERSION__/$bundle_version/g" "$here/Info.plist" > "$app/Contents/Info.plist"
make_icon "$app/Contents/Resources/Zaslon.icns"

# Без подписи Apple Silicon не запустит программу. Подпись своя, без Developer ID.
find "$service" -type f \( -name '*.dylib' -o -name 'Zaslon.Service' \) -exec codesign --force --sign - {} \;
codesign --force --deep --sign - "$app"

echo "Готово: $output"
