# Computer Finder

[![Mirror to GitLab](https://github.com/BENDER35/buscador-ordenadores/actions/workflows/mirror-gitlab.yml/badge.svg)](https://github.com/BENDER35/buscador-ordenadores/actions/workflows/mirror-gitlab.yml)
[![Tests](https://github.com/BENDER35/buscador-ordenadores/actions/workflows/tests.yml/badge.svg)](https://github.com/BENDER35/buscador-ordenadores/actions/workflows/tests.yml)

A command-line tool that gathers computers advertised by shops, supermarkets
and hypermarkets into one list. It ships with **two equivalent
implementations**:

- `python/buscar_ordenadores.py` — Python 3, no external dependencies.
- `dotnet/BuscadorOrdenadores/` — C# / .NET 10 for Windows (and any other
  .NET-compatible platform).

It includes a `--demo` mode with a local catalogue so you can try it offline,
and a real mode that queries the stores defined in `python/providers.json`.

> **Important note:** the patterns in `providers.json` are configurable
> examples. Every retailer changes its HTML and may block automated queries.
> Check their terms of use, respect `robots.txt`, and update the patterns or
> use their official APIs before running the tool intensively.

## Features

- Search several retailers at once (Spain and US examples).
- Minimum/maximum price filters and store selection by `id`.
- Sort by price, store or title, with duplicate removal.
- Human-readable table, CSV or JSON output.
- Per-store error isolation: one failing store does not stop the rest.
- The same `providers.json` is shared by both implementations.
- Unit tests using only the Python standard library.
- Automatic bidirectional mirror GitHub ⇄ GitLab.

## Layout

```
├── python/
│   ├── buscar_ordenadores.py          # Python CLI
│   ├── providers.json                 # stores and extraction patterns
│   └── tests/test_buscar_ordenadores.py
├── dotnet/BuscadorOrdenadores/        # C# CLI (.NET 10)
├── .github/workflows/                 # tests + GitHub → GitLab mirror
├── .gitlab-ci.yml                     # GitLab → GitHub mirror
├── scripts/build-release.sh           # builds the release ZIP
├── README.md / README.en.md / README.ast.md
└── GUIA_DIDACTICA*.md
```

## Quick start

### Python

```bash
python3 python/buscar_ordenadores.py --demo -q "laptop"
python3 python/buscar_ordenadores.py --demo -q "computer" --max-precio 700 \
        --formato csv -o results.csv
python3 python/buscar_ordenadores.py --listar-tiendas
python3 -m unittest discover -s python/tests -v
```

Without `--demo`, the real URLs from `providers.json` are queried:

```bash
python3 python/buscar_ordenadores.py -q "laptop" \
        --tiendas mediamarkt,carrefour --timeout 15 -v
```

### .NET (Windows)

```powershell
cd dotnet\BuscadorOrdenadores
dotnet build -c Release
dotnet run -c Release -- --demo -q "laptop" --formato json
```

You can also run the compiled DLL from the repository root:

```powershell
dotnet dotnet\BuscadorOrdenadores\bin\Release\net10.0\BuscadorOrdenadores.dll `
       --demo -q "laptop" --max-precio 700
```

The executable looks for `providers.json` in the working directory, next to
the binary, or in `python/` while walking up the directory tree. You can also
set `--config PATH` or the `BUSCADOR_CONFIG` environment variable.

## Options

| Option | Description |
| --- | --- |
| `-q, --query TEXT` | Text to search for (default `ordenador portátil`). |
| `--demo` | Use the local catalogue, no network access. |
| `--tiendas IDS` | Comma-separated ids; all by default. |
| `--min-precio`, `--max-precio` | Price filter. |
| `--orden precio\|tienda\|titulo` | Sort criterion. |
| `--formato tabla\|json\|csv` | Output format. |
| `-o, --salida FILE` | Write to a file instead of stdout. |
| `--timeout SECONDS` | Seconds per request (default 10). |
| `--max-resultados N` | Limit the number of results. |
| `--config PATH` | Alternative path to `providers.json`. |
| `--listar-tiendas` | List configured ids. |
| `-v, --verbose` | Show per-store errors. |

## Adding a store

Edit `python/providers.json` and add an entry:

```json
{
  "id": "mystore",
  "nombre": "My store",
  "pais": "United States",
  "moneda": "USD",
  "idioma": "en-US,en;q=0.9",
  "url": "https://www.mystore.com/search?q={query}",
  "patron_item": "<a[^>]+href=\"(?P<url>[^\"]+)\"[^>]*>(?P<titulo>[^<>]{6,140})</a>[\\s\\S]{0,2000}?(?:price)[\\s\\S]{0,100}?(?P<precio>[0-9][0-9.,\\s]*\\d)"
}
```

The pattern must define named groups `titulo`, `precio` and `url`. Both Python
and .NET read the same file, so a new store is available in both versions.

## GitHub ⇄ GitLab mirror

- **GitHub → GitLab:** `.github/workflows/mirror-gitlab.yml` runs on every
  `push` and uses `git push -o ci.skip` so the GitLab pipeline is not
  triggered, preventing loops. It uses a GitLab deploy key with write
  access.
- **GitLab → GitHub:** `.gitlab-ci.yml` pushes using a GitHub deploy key
  with write access. The loop stops naturally because after the first pass
  the commits already exist on both sides, so no ref update occurs.

Deploy keys do not expire, unlike access tokens. To configure it on your own
account:

```bash
ssh-keygen -t ed25519 -N '' -f mirror-gitlab
ssh-keygen -t ed25519 -N '' -f mirror-github

# GitLab: add the public key as a deploy key with can_push=true
glab api -X POST 'projects/ID/deploy_keys' \
  -F 'title=mirror-from-github' -F "key=$(cat mirror-gitlab.pub)" -F 'can_push=true'

# GitHub Actions: store the private key in base64
gh secret set GITLAB_SSH_KEY_B64 --body "$(base64 -w0 mirror-gitlab)"

# GitHub: add the public key as a deploy key with write access
gh api repos/OWNER/REPO/keys -f title=mirror-from-gitlab \
  -f key="$(cat mirror-github.pub)" -f read_only=false

# GitLab CI: store the private key in base64 as a masked variable
glab variable set GITHUB_SSH_KEY_B64 "$(base64 -w0 mirror-github)" --masked
```

`scripts/comprobar-espejo.sh` checks that both repositories point to the same
`HEAD`.

## Release

Build the release ZIP with:

```bash
./scripts/build-release.sh
```

It contains the source code, the three-language guides, `providers.json` and
the compiled .NET project. It is published on the GitHub *Releases* page.

## License

MIT. See [`LICENSE`](LICENSE).
