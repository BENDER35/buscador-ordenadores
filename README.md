# Mirror Status
- GitHub: https://github.com/BENDER35/busq_orden_7000
- GitLab: https://gitlab.com/BENDER_5000/busq_orden_7000

This project is mirrored between GitHub and GitLab for backup and accessibility.


[![Mirror a GitLab](https://github.com/BENDER35/buscador-ordenadores/actions/workflows/mirror-gitlab.yml/badge.svg)](https://github.com/BENDER35/buscador-ordenadores/actions/workflows/mirror-gitlab.yml)
[![Pruebas](https://github.com/BENDER35/buscador-ordenadores/actions/workflows/tests.yml/badge.svg)](https://github.com/BENDER35/buscador-ordenadores/actions/workflows/tests.yml)

Herramienta de línea de comandos que reúne en una sola lista los ordenadores
anunciados por tiendas, supermercados e hipermercados. Tiene **dos
implementaciones equivalentes**:

- `python/buscar_ordenadores.py` — Python 3, sin dependencias externas.
- `dotnet/BuscadorOrdenadores/` — C# / .NET 10 para Windows (y cualquier
  plataforma compatible con .NET).

Incluye un modo `--demo` con catálogo local para probar sin conexión y un modo
real que consulta las tiendas definidas en `python/providers.json`.

> **Aviso importante:** los patrones de `providers.json` son ejemplos
> configurables. Cada minorista cambia su HTML y puede bloquear consultas
> automatizadas. Consulta sus condiciones de uso, respeta `robots.txt` y
> actualiza los patrones o usa sus APIs oficiales antes de explotar el
> programa de forma intensiva.

## Características

- Búsqueda en varias tiendas a la vez (España y Estados Unidos de ejemplo).
- Filtros por precio mínimo/máximo y selección de tiendas por `id`.
- Ordenación por precio, tienda o título y eliminación de duplicados.
- Salida en tabla legible, CSV o JSON.
- Errores por tienda aislados: si una falla, las demás siguen funcionando.
- Mismo archivo `providers.json` compartido por ambas implementaciones.
- Pruebas unitarias con la biblioteca estándar de Python.
- Espejo automático bidireccional GitHub ⇄ GitLab.

## Estructura

```
├── python/
│   ├── buscar_ordenadores.py          # CLI en Python
│   ├── providers.json                 # tiendas y patrones de extracción
│   └── tests/test_buscar_ordenadores.py
├── dotnet/BuscadorOrdenadores/        # CLI en C# (.NET 10)
├── .github/workflows/                 # pruebas + espejo GitHub → GitLab
├── .gitlab-ci.yml                     # espejo GitLab → GitHub
├── scripts/build-release.sh           # genera el ZIP de la release
├── README.md / README.en.md / README.ast.md
└── GUIA_DIDACTICA*.md
```

## Inicio rápido

### Python

```bash
python3 python/buscar_ordenadores.py --demo -q "portátil"
python3 python/buscar_ordenadores.py --demo -q "ordenador" --max-precio 700 \
        --formato csv -o resultados.csv
python3 python/buscar_ordenadores.py --listar-tiendas
python3 -m unittest discover -s python/tests -v
```

Sin `--demo` se consultan las URLs reales de `providers.json`:

```bash
python3 python/buscar_ordenadores.py -q "ordenador portátil" \
        --tiendas mediamarkt,carrefour --timeout 15 -v
```

### .NET (Windows)

```powershell
cd dotnet\BuscadorOrdenadores
dotnet build -c Release
dotnet run -c Release -- --demo -q "portátil" --formato json
```

También puedes ejecutar el DLL compilado desde la raíz del repositorio:

```powershell
dotnet dotnet\BuscadorOrdenadores\bin\Release\net10.0\BuscadorOrdenadores.dll `
       --demo -q "portátil" --max-precio 700
```

El ejecutable busca `providers.json` en el directorio de trabajo, en el
directorio del binario o en `python/` (subiendo por los directorios padre).
También se puede indicar con `--config RUTA` o con la variable de entorno
`BUSCADOR_CONFIG`.

## Opciones

| Opción | Descripción |
| --- | --- |
| `-q, --query TEXTO` | Texto a buscar (por defecto `ordenador portátil`). |
| `--demo` | Usa el catálogo local, sin acceso a red. |
| `--tiendas IDS` | Ids separados por comas; por defecto, todas. |
| `--min-precio`, `--max-precio` | Filtro de precio. |
| `--orden precio\|tienda\|titulo` | Criterio de ordenación. |
| `--formato tabla\|json\|csv` | Formato de salida. |
| `-o, --salida ARCHIVO` | Escribe en un archivo en vez de la consola. |
| `--timeout SEGUNDOS` | Segundos por petición (por defecto 10). |
| `--max-resultados N` | Limita el número de resultados. |
| `--config RUTA` | Ruta alternativa a `providers.json`. |
| `--listar-tiendas` | Lista los ids configurados. |
| `-v, --verbose` | Muestra los errores de cada tienda. |

## Añadir una tienda

Edita `python/providers.json` y añade una entrada:

```json
{
  "id": "mitienda",
  "nombre": "Mi tienda",
  "pais": "España",
  "moneda": "EUR",
  "idioma": "es-ES,es;q=0.9",
  "url": "https://www.mitienda.es/buscar?q={query}",
  "patron_item": "<a[^>]+href=\"(?P<url>[^\"]+)\"[^>]*>(?P<titulo>[^<>]{6,140})</a>[\\s\\S]{0,2000}?(?:precio)[\\s\\S]{0,100}?(?P<precio>[0-9][0-9.,\\s]*\\d)"
}
```

El patrón debe tener los grupos con nombre `titulo`, `precio` y `url`. El
mismo archivo lo leen Python y .NET, así que la tienda nueva aparece en las
dos versiones. En el modo `--demo` también se muestra si tiene productos de
ejemplo en el catálogo.

## Espejo GitHub ⇄ GitLab

- **GitHub → GitLab:** `.github/workflows/mirror-gitlab.yml` se ejecuta en
  cada `push` y empuja con `git push -o ci.skip` para no disparar el CI de
  GitLab y evitar bucles. Usa una *deploy key* de GitLab con permiso de
  escritura.
- **GitLab → GitHub:** `.gitlab-ci.yml` empuja con una *deploy key* de GitHub
  con permiso de escritura. El bucle se corta porque, tras la primera pasada,
  los commits ya existen en ambos extremos y no hay cambios de referencias.

Las *deploy keys* no caducan, a diferencia de los tokens de acceso. Para
configurarlo en tu propia cuenta:

```bash
ssh-keygen -t ed25519 -N '' -f mirror-gitlab
ssh-keygen -t ed25519 -N '' -f mirror-github

# GitLab: añadir la clave pública como deploy key con can_push=true
glab api -X POST 'projects/ID/deploy_keys' \
  -F 'title=mirror-from-github' -F "key=$(cat mirror-gitlab.pub)" -F 'can_push=true'

# GitHub Actions: guardar la privada en base64
gh secret set GITLAB_SSH_KEY_B64 --body "$(base64 -w0 mirror-gitlab)"

# GitHub: añadir la clave pública como deploy key con acceso de escritura
gh api repos/OWNER/REPO/keys -f title=mirror-from-gitlab \
  -f key="$(cat mirror-github.pub)" -f read_only=false

# GitLab CI: guardar la privada en base64 como variable enmascarada
glab variable set GITHUB_SSH_KEY_B64 "$(base64 -w0 mirror-github)" --masked
```

También existe `scripts/comprobar-espejo.sh` para verificar que ambos
repositorios apuntan al mismo `HEAD`.

## Release

El ZIP de la versión se genera con:

```bash
./scripts/build-release.sh
```

Incluye el código fuente, las guías en tres idiomas, `providers.json` y el
proyecto .NET compilado. Se publica en la pestaña *Releases* de GitHub.

## Licencia

MIT. Consulta [`LICENSE`](LICENSE).


## Uso en Windows

- **WSL2 (recomendado):** `wsl --install`, después abre Ubuntu y ejecuta los scripts `.sh` como en Linux.
- **PowerShell nativo:** los scripts de espejo tienen versión `.ps1` en `scripts/`:

```powershell
$env:GITLAB_TOKEN = "tu-token-de-gitlab"
.\scripts\mirror-to-gitlab.ps1
$env:GH_TOKEN = "tu-token-de-github"
.\scripts\mirror-to-github.ps1
```

- Si el script principal solo existe en Bash, ejecútalo desde WSL o Git Bash.


## Uso en Android

- **Termux (recomendado):** instala Termux desde F-Droid y ejecuta `pkg update && pkg install git openssh`; después clona el repositorio con `git clone <url>`.
- **Scripts de espejo para Termux:** están en `scripts/` con el sufijo `.termux.sh`:

```bash
export GITLAB_TOKEN="tu-token-de-gitlab"
./scripts/mirror-to-gitlab.termux.sh
export GH_TOKEN="tu-token-de-github"
./scripts/mirror-to-github.termux.sh
```

- Los scripts `.sh` originales también funcionan en Termux. Si alguna herramienta requiere escritorio, usa `proot-distro install ubuntu`.


## Versión Windows (.NET)

El espejo también está implementado en C#/.NET 10 en `dotnet/MirrorNet`:

```powershell
cd dotnet\MirrorNet
dotnet publish -c Release -r win-x64 --self-contained false
$env:GITLAB_TOKEN = "tu-token-de-gitlab"
.\bin\Release\net10.0\win-x64\publish\MirrorNet.exe --to=gitlab
$env:GH_TOKEN = "tu-token-de-github"
.\bin\Release\net10.0\win-x64\publish\MirrorNet.exe --to=github
```

Los repositorios de destino ya vienen configurados en `mirror.json`; también puedes indicarlos con `--repo=owner/name.git`.

<!-- PLATAFORMAS:INICIO -->
## Plataformas: Windows · Android (APK) · Termux y espejo GitHub <-> GitLab

| Plataforma | Versión en este repo | Uso |
|---|---|---|
| Linux | Programa principal del repo (`dotnet/BuscadorOrdenadores/BuscadorOrdenadores.csproj`) | Ejecuta el programa como indica el README principal |
| Windows | `windows/buscador-ordenadores.cmd` / `windows/buscador-ordenadores.ps1`, o el proyecto .NET: `dotnet/BuscadorOrdenadores/BuscadorOrdenadores.csproj` | `powershell -ExecutionPolicy Bypass -File windows\buscador-ordenadores.ps1 --list` · `windows\buscador-ordenadores.cmd` |
| Android (APK) | `android/buscador-ordenadores.apk` (WebView + puente a Termux) | Instala el APK y pulsa «Ejecutar en Termux» (requiere Termux de F-Droid) |
| Termux | `termux/buscador-ordenadores.sh` | `bash termux/buscador-ordenadores.sh --install` · `bash termux/buscador-ordenadores.sh --list` · `bash termux/buscador-ordenadores.sh --run 1` |

- **Espejo bidireccional automático:** GitHub: https://github.com/BENDER35/buscador-ordenadores · GitLab: https://gitlab.com/BENDER_5000/buscador-ordenadores
- GitLab → GitHub: *push mirror* nativo de GitLab (Settings → Repository → Mirroring) + respaldo `mirror-pull-gitlab.yml`.
- GitHub → GitLab: workflow `mirror-to-gitlab.yml` + `scripts/mirror.sh --to gitlab` (sin `--force`; si diverge, avisa).
- Verificar sin escribir: `bash scripts/mirror.sh --to gitlab --verify` y `bash scripts/mirror.sh --to github --verify`.
- Detalle completo y comandos de compilación: [`PLATAFORMAS.md`](PLATAFORMAS.md).
<!-- PLATAFORMAS:FIN -->

---

## Versión para Linux de bajos recursos / equipos antiguos (release aparte)

Se publica una release separada **`v2026.12.20-lowres`** pensada para equipos con pocos recursos o hardware antiguo.

### Artefactos (según el proyecto)
- `*-linux-portable.zip` / `.tar.gz`: paquete portable para Linux (scripts/JAR/binarios incluidos cuando aplica).
- `*_all.deb` / `*_amd64.deb`: paquete Debian/Ubuntu.
- `*-windows-x64.zip`: ejecutable/paquete para Windows x64 (cuando aplica).
- `*-linux-x64.zip`, `*-linux-arm64.zip`, `*-linux-armhf.zip`: binarios Linux (cuando aplica).
- `*.jar`: ejecutable Java (requiere JRE 8+), opción ligera para equipos antiguos.

### Recomendaciones para equipos antiguos / bajos recursos
- Preferir el binario/script/ JAR más simple (menor RAM/CPU).
- En Linux usar `.deb` o el paquete portable `.tar.gz`.
- Evitar modos con historial completo o ejecución paralela masiva; usar opciones de límite cuando existan.
- No requiere GPU ni servicios en segundo plano.
