# Buscador d'ordenadores

[![Espeyu a GitLab](https://github.com/BENDER35/buscador-ordenadores/actions/workflows/mirror-gitlab.yml/badge.svg)](https://github.com/BENDER35/buscador-ordenadores/actions/workflows/mirror-gitlab.yml)
[![Pruebes](https://github.com/BENDER35/buscador-ordenadores/actions/workflows/tests.yml/badge.svg)](https://github.com/BENDER35/buscador-ordenadores/actions/workflows/tests.yml)

Una ferramienta de llinia de comandos que axunta nuna sola llista los
ordenadores que venden les tiendes, supermercaos ya hipermercaos. Tien **dos
versiones equivalentes**:

- `python/buscar_ordenadores.py` — Python 3, ensin dependencies esternes.
- `dotnet/BuscadorOrdenadores/` — C# / .NET 10 pa Windows (y cualquier
  plataforma que mateye con .NET).

Inclui un mou `--demo` con un catálogu local pa probalu ensin rede, y un mou
real que pregunta a les tiendes definíes en `python/providers.json`.

> **Avisu importante:** los patrones de `providers.json` son exemplos
> configurables. Cada minorista camuda'l so HTML y pue bloquiar les
> consultes automátiques. Mira les sos condiciones d'usu, respeta'l
> `robots.txt` y anueva los patrones o usa les sos API oficiales enantes
> d'emplegar el programa de forma intensiva.

## Carauterístiques

- Busca en delles tiendes al empar (España y EE.XX. como exemplos).
- Filtros de preciu mínimu y máximu y eleición de tiendes pol `id`.
- Ordenación por preciu, tienda o títulu, quitando los duplicaos.
- Salida en tabla llexible, CSV o JSON.
- Los fallos d'una tienda nun pare'l restu.
- El mesmu ficheru `providers.json` pa dambes versiones.
- Pruebes unitaries cola biblioteca estándar de Python.
- Espeyu automáticu bidireccional GitHub ⇄ GitLab.

## Estructura

```
├── python/
│   ├── buscar_ordenadores.py          # CLI en Python
│   ├── providers.json                 # tiendes y patrones
│   └── tests/test_buscar_ordenadores.py
├── dotnet/BuscadorOrdenadores/        # CLI en C# (.NET 10)
├── .github/workflows/                 # pruebes + espeyu GitHub → GitLab
├── .gitlab-ci.yml                     # espeyu GitLab → GitHub
├── scripts/build-release.sh           # fai'l ZIP de la versión
├── README.md / README.en.md / README.ast.md
└── GUIA_DIDACTICA*.md
```

## Entamu rápido

### Python

```bash
python3 python/buscar_ordenadores.py --demo -q "portátil"
python3 python/buscar_ordenadores.py --demo -q "ordenador" --max-precio 700 \
        --formato csv -o resultaos.csv
python3 python/buscar_ordenadores.py --listar-tiendas
python3 -m unittest discover -s python/tests -v
```

Ensin `--demo` precurten les URLs reales de `providers.json`:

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

Tamién pue executase la DLL compilada dende la raíz del repositoriu:

```powershell
dotnet dotnet\BuscadorOrdenadores\bin\Release\net10.0\BuscadorOrdenadores.dll `
       --demo -q "portátil" --max-precio 700
```

L'executable busca `providers.json` nel direutoriu de trabayu, xunto al
binariu o en `python/` xubiendo pelos direutorios pai. Tamién se pue indicar
con `--config RUTA` o cola variable d'entornu `BUSCADOR_CONFIG`.

## Opciones

| Opción | Descripción |
| --- | --- |
| `-q, --query TEXTO` | Testu a buscar (por defectu `ordenador portátil`). |
| `--demo` | Usa'l catálogu local, ensin accesu a rede. |
| `--tiendas IDS` | IDs separtaos por comess; por defectu, toes. |
| `--min-precio`, `--max-precio` | Filtro de preciu. |
| `--orden precio\|tienda\|titulo` | Criteriu d'ordenación. |
| `--formato tabla\|json\|csv` | Formatu de salida. |
| `-o, --salida FICHERU` | Escribi nun ficheru en vez de na consola. |
| `--timeout SEGUNDOS` | Segundos por petición (por defectu 10). |
| `--max-resultados N` | Llenda'l númberu de resultaos. |
| `--config RUTA` | Otra ruta a `providers.json`. |
| `--listar-tiendas` | Amuesa los IDs configuraos. |
| `-v, --verbose` | Amuesa los errores de cada tienda. |

## Amestar una tienda

Edita `python/providers.json` y amiesta una entrada:

```json
{
  "id": "mitienda",
  "nombre": "La mi tienda",
  "pais": "España",
  "moneda": "EUR",
  "idioma": "es-ES,es;q=0.9",
  "url": "https://www.mitienda.es/buscar?q={query}",
  "patron_item": "<a[^>]+href=\"(?P<url>[^\"]+)\"[^>]*>(?P<titulo>[^<>]{6,140})</a>[\\s\\S]{0,2000}?(?:precio)[\\s\\S]{0,100}?(?P<precio>[0-9][0-9.,\\s]*\\d)"
}
```

El patrón tien de tener los grupos con nome `titulo`, `precio` y `url`.
Python y .NET lleen el mesmu ficheru, asina que la tienda nueva apaez en
dambes versiones.

## Espeyu GitHub ⇄ GitLab

- **GitHub → GitLab:** `.github/workflows/mirror-gitlab.yml` execútase en
  cada `push` y empuxa con `git push -o ci.skip` pa nun disparar el CI de
  GitLab y evitar bucles. Usa una *deploy key* de GitLab con permisu
  d'escritura.
- **GitLab → GitHub:** `.gitlab-ci.yml` empuxa con una *deploy key* de
  GitHub con permisu d'escritura. El bucle córtase porque, dempués de la
  primer pasada, los commits yá tan en dambos llados.

Les *deploy keys* nun caduquen, a diferencia de los tokens. Pa configuralo
na tu cuenta:

```bash
ssh-keygen -t ed25519 -N '' -f mirror-gitlab
ssh-keygen -t ed25519 -N '' -f mirror-github

# GitLab: amiesta la clave pública como deploy key con can_push=true
glab api -X POST 'projects/ID/deploy_keys' \
  -F 'title=mirror-from-github' -F "key=$(cat mirror-gitlab.pub)" -F 'can_push=true'

# GitHub Actions: guarda la privada en base64
gh secret set GITLAB_SSH_KEY_B64 --body "$(base64 -w0 mirror-gitlab)"

# GitHub: amiesta la clave pública como deploy key con accesu d'escritura
gh api repos/OWNER/REPO/keys -f title=mirror-from-gitlab \
  -f key="$(cat mirror-github.pub)" -f read_only=false

# GitLab CI: guarda la privada en base64 como variable enmascarada
glab variable set GITHUB_SSH_KEY_B64 "$(base64 -w0 mirror-github)" --masked
```

`scripts/comprobar-espejo.sh` comprueba que dambos repositorios apunten al
mesmu `HEAD`.

## Versión

Fai'l ZIP de la versión con:

```bash
./scripts/build-release.sh
```

Inclui'l códigu fonte, les guíes en tres idiomes, `providers.json` y'l
proyeutu .NET compiláu. Publícase na páxina *Releases* de GitHub.

## Llicencia

MIT. Mira [`LICENSE`](LICENSE).
