#!/usr/bin/env bash
# Compara el HEAD de la rama main en GitHub y en GitLab.
# Requiere `gh` y `glab` autenticados y `jq`.
set -euo pipefail

GH_REPO="${GH_REPO:-BENDER35/buscador-ordenadores}"
GL_REPO="${GL_REPO:-BENDER_5000/buscador-ordenadores}"
RAMA="${RAMA:-main}"

GH_SHA="$(gh api "repos/${GH_REPO}/commits/${RAMA}" --jq '.sha')"
GL_CODIGO="${GL_REPO/\//%2F}"
GL_SHA="$(glab api "projects/${GL_CODIGO}/repository/branches/${RAMA}" | jq -r '.commit.id')"

echo "GitHub: ${GH_SHA}"
echo "GitLab: ${GL_SHA}"

if [ "$GH_SHA" = "$GL_SHA" ]; then
  echo "OK: los espejos están sincronizados en ${RAMA}."
  exit 0
fi

echo "AVISO: los espejos no coinciden en ${RAMA}." >&2
exit 1
