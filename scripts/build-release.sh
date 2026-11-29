#!/bin/bash
set -e
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
OUT="${1:-$ROOT/dist}"
DOTNET="${DOTNET:-dotnet}"
command -v "$DOTNET" >/dev/null || DOTNET="$HOME/.dotnet/dotnet"
case "$COMPOSTA_APP_DB" in
    *Port=6543*)
        echo "COMPOSTA_APP_DB memakai transaction pooler (port 6543). Gunakan session pooler (port 5432) karena token sesi disimpan per koneksi."
        exit 1
        ;;
esac

rm -rf "$OUT"

publish() {
    local runtime="$1" target="$2"
    "$DOTNET" publish "$ROOT/src/CompostaUI" -c Release -r "$runtime" --self-contained true \
        -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none \
        -o "$OUT/$target"
    cp "$ROOT/docs/panduan-instalasi.md" "$OUT/$target/PANDUAN.md"
    if [ -n "$COMPOSTA_APP_DB" ]; then
        printf '%s' "$COMPOSTA_APP_DB" > "$OUT/$target/composta-db.txt"
    fi
    if [ -n "$COMPOSTA_WEATHER_KEY" ]; then
        printf '%s' "$COMPOSTA_WEATHER_KEY" > "$OUT/$target/composta-weather.txt"
    fi
}

if [ -z "$COMPOSTA_APP_DB" ]; then
    echo "Peringatan: COMPOSTA_APP_DB kosong, paket akan memakai database lokal."
fi
if [ -z "$COMPOSTA_WEATHER_KEY" ]; then
    echo "Peringatan: COMPOSTA_WEATHER_KEY kosong, paket akan memakai cuaca simulasi."
fi

publish win-x64 Composta-Windows
mv "$OUT/Composta-Windows/CompostaUI.exe" "$OUT/Composta-Windows/Composta.exe"

publish osx-arm64 Composta-macOS
mv "$OUT/Composta-macOS/CompostaUI" "$OUT/Composta-macOS/Composta"
chmod +x "$OUT/Composta-macOS/Composta"

cd "$OUT"
zip -qr Composta-Windows.zip Composta-Windows
zip -qry Composta-macOS.zip Composta-macOS
echo "Paket siap di $OUT"
