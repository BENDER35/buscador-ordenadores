#!/usr/bin/env bash
# Genera el ZIP de la release con el código fuente, las guías y el binario .NET.
# Uso: ./scripts/build-release.sh [versión] [ruta-del-zip]
set -euo pipefail

RAIZ="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
VERSION="${1:-${GITHUB_REF_NAME:-1.0.0}}"
VERSION="${VERSION#v}"
SALIDA="${2:-$RAIZ/release/buscador-ordenadores-$VERSION.zip}"
TMP="$(mktemp -d)"
trap 'rm -rf "$TMP"' EXIT

NOMBRE="buscador-ordenadores-$VERSION"
DEST="$TMP/$NOMBRE"
mkdir -p "$DEST"

cp "$RAIZ"/README.md "$RAIZ"/README.en.md "$RAIZ"/README.ast.md "$DEST/"
cp "$RAIZ"/GUIA_DIDACTICA.md "$RAIZ"/GUIA_DIDACTICA.en.md "$RAIZ"/GUIA_DIDACTICA.ast.md "$DEST/"
cp "$RAIZ"/LICENSE "$DEST/"
mkdir -p "$DEST/python/tests"
cp "$RAIZ"/python/buscar_ordenadores.py "$RAIZ"/python/providers.json "$DEST/python/"
cp "$RAIZ"/python/tests/test_buscar_ordenadores.py "$DEST/python/tests/"
mkdir -p "$DEST/dotnet/BuscadorOrdenadores"
cp "$RAIZ"/dotnet/BuscadorOrdenadores/*.cs \
   "$RAIZ"/dotnet/BuscadorOrdenadores/*.csproj "$DEST/dotnet/BuscadorOrdenadores/"
mkdir -p "$DEST/.github/workflows"
cp "$RAIZ"/.github/workflows/*.yml "$DEST/.github/workflows/"
cp "$RAIZ"/.gitlab-ci.yml "$DEST/"
mkdir -p "$DEST/scripts"
cp "$RAIZ"/scripts/*.sh "$DEST/"

# Publicación .NET para Windows (framework-dependent) con reserva genérica.
PUBLISH="$TMP/publish"
if ! dotnet publish "$RAIZ/dotnet/BuscadorOrdenadores/BuscadorOrdenadores.csproj" \
        -c Release -r win-x64 --self-contained false --nologo -o "$PUBLISH" >/dev/null 2>&1; then
  echo "Aviso: no se pudo publicar para win-x64; se incluye la publicación genérica" >&2
  dotnet publish "$RAIZ/dotnet/BuscadorOrdenadores/BuscadorOrdenadores.csproj" \
        -c Release --nologo -o "$PUBLISH" >/dev/null
fi
mkdir -p "$DEST/dotnet-publicado"
cp -R "$PUBLISH"/. "$DEST/dotnet-publicado/"

mkdir -p "$(dirname "$SALIDA")"
rm -f "$SALIDA"
(cd "$TMP" && zip -q -r "$SALIDA" "$NOMBRE")

echo "ZIP creado: $SALIDA"
unzip -l "$SALIDA" | tail -3
