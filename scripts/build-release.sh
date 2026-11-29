#!/bin/bash
set -e
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
OUT="${1:-$ROOT/dist}"
DOTNET="${DOTNET:-dotnet}"
command -v "$DOTNET" >/dev/null || DOTNET="$HOME/.dotnet/dotnet"
rm -rf "$OUT"

publish() {
    local runtime="$1" target="$2"
    "$DOTNET" publish "$ROOT/src/CompostaUI" -c Release -r "$runtime" --self-contained true \
        -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none \
        -o "$OUT/$target"
    cp "$ROOT/docs/panduan-instalasi.md" "$OUT/$target/PANDUAN.md"
    if [ -n "$COMPOSTA_CLOUD_DB" ]; then
        printf '%s' "$COMPOSTA_CLOUD_DB" > "$OUT/$target/composta-db.txt"
    fi
}

if [ -z "$COMPOSTA_CLOUD_DB" ]; then
    echo "Peringatan: COMPOSTA_CLOUD_DB kosong, paket akan memakai database lokal."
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
