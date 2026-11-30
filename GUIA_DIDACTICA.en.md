# Tutorial: how to use and understand the computer finder

This guide is written for someone who has never used the command line. It
walks through the project step by step, from the simplest thing to the most
advanced. It is also available in [Spanish](GUIA_DIDACTICA.md) and
[Asturian](GUIA_DIDACTICA.ast.md).

## Before you start

You need:

- A terminal (PowerShell or Terminal on Windows).
- Python 3.8+ **or** the .NET 10 SDK.
- Git if you want to clone the repository and test the mirrors.

Check the versions:

```bash
python3 --version
dotnet --version
git --version
```

Clone the project:

```bash
git clone https://github.com/BENDER35/buscador-ordenadores.git
cd buscador-ordenadores
```

> If you do not want to clone, download the ZIP from the *Releases* section
> and unzip it.

---

## Lesson 1: your first search (offline)

`--demo` uses a sample catalogue, so it does not depend on the stores being
reachable. It is the best starting point.

```bash
python3 python/buscar_ordenadores.py --demo -q "laptop"
```

You will see a table with the columns **Store | Product | Price | Link**.

**What happened:** the program went through the seven configured stores,
kept products whose title contains "laptop", removed duplicates and sorted
them by price, lowest first.

### Exercise 1

1. Search for "computer" instead of "laptop".
2. Search for "gaming".
3. Compare how many results each query returns.

---

## Lesson 2: filtering and sorting

Filters are applied after the search:

```bash
python3 python/buscar_ordenadores.py --demo -q "computer" --max-precio 700
python3 python/buscar_ordenadores.py --demo -q "computer" --min-precio 500 --max-precio 900
python3 python/buscar_ordenadores.py --demo -q "computer" --orden tienda
python3 python/buscar_ordenadores.py --demo -q "computer" --max-resultados 5
```

**Question:** what happens to a product with no price? It is dropped when a
price filter is active, because the program cannot compare it.

### Exercise 2

Find the three cheapest computers under 800 EUR and sort them by store.

---

## Lesson 3: choosing stores

Every store has an `id` in `python/providers.json`. List the ids first:

```bash
python3 python/buscar_ordenadores.py --listar-tiendas
```

Then pick the ones you want, separated by commas:

```bash
python3 python/buscar_ordenadores.py --demo -q "pc" --tiendas mediamarkt,pccomponentes
```

An unknown id ends the program with exit code `2` and an explanation.

---

## Lesson 4: exporting results

The table is nice to read, but CSV or JSON is better for working with data:

```bash
python3 python/buscar_ordenadores.py --demo -q "laptop" --formato csv -o results.csv
python3 python/buscar_ordenadores.py --demo -q "laptop" --formato json -o results.json
```

- **CSV** opens in Excel, LibreOffice Calc or Google Sheets.
- **JSON** is the format used by most APIs and programs.

In JSON you will also see an `errores` array with per-store problems.

### Exercise 3

Open `results.csv` in a spreadsheet and sort by the `precio` column.

---

## Lesson 5: the real search

Remove `--demo` to query the actual stores:

```bash
python3 python/buscar_ordenadores.py -q "laptop" --timeout 15 -v
```

`-v` (verbose) shows per-store errors. It is normal for some to fail: their
HTML may have changed, they may be down, or they may block automation.

**Responsible use:** check the terms of service, do not send many requests
per second, and prefer official APIs when available.

---

## Lesson 6: how it works inside

The code follows a simple idea:

1. `Resultado` is the data type for one product.
2. `Proveedor` is the interface each store implements.
3. `ProveedorDemo` returns local data.
4. `ProveedorHTML` builds a URL with `{query}`, downloads the HTML and
   applies a regular expression with three groups: `titulo`, `precio`, `url`.
5. `buscar()` calls every provider, merges the results, removes duplicates
   and applies the filters.
6. `formato_tabla`, `formato_csv` and `formato_json` prepare the output.

Tests live in `python/tests/`. Run them with:

```bash
python3 -m unittest discover -s python/tests -v
```

---

## Lesson 7: the .NET version

The C# version does exactly the same. Build and run it:

```powershell
cd dotnet\BuscadorOrdenadores
dotnet build -c Release
dotnet run -c Release -- --demo -q "laptop" --formato tabla
```

On Linux or macOS:

```bash
dotnet run --project dotnet/BuscadorOrdenadores -c Release -- --demo -q "laptop"
```

Both versions read the same `providers.json`, so any change to the stores is
reflected in both.

### Exercise 4

Run the same query in Python and .NET with `--formato json` and check that
the results match.

---

## Lesson 8: adding a new store

1. Open `python/providers.json`.
2. Copy a block and change `id`, `nombre`, `pais`, `moneda`, `url` and
   `patron_item`.
3. Make sure the regex has the groups `titulo`, `precio` and `url`.
4. Check with `python3 python/buscar_ordenadores.py --listar-tiendas`.
5. Run a real search with `--tiendas your_id -v` to debug the pattern.

---

## Lesson 9: GitHub, GitLab and the mirror

The repository lives on GitHub and is copied automatically to GitLab:

```bash
# Check mirror status
./scripts/comprobar-espejo.sh

# List GitHub workflows
gh workflow list --repo BENDER35/buscador-ordenadores
```

To force a manual copy:

```bash
gh workflow run mirror-gitlab.yml --repo BENDER35/buscador-ordenadores
```

The `GITLAB_SSH_KEY_B64` secret (GitHub Actions) and the
`GITHUB_SSH_KEY_B64` variable (GitLab CI) hold the private keys that allow
writing to the other service. Never put them in the code; the public keys
are registered as write-enabled deploy keys.

---

## Command summary

| Action | Command |
| --- | --- |
| Demo search | `--demo -q "laptop"` |
| Cheap ones | `--max-precio 700` |
| Export CSV | `--formato csv -o results.csv` |
| List stores | `--listar-tiendas` |
| Show errors | `-v` |
| Tests | `python3 -m unittest discover -s python/tests -v` |
| Build .NET | `dotnet build -c Release` |
| Check mirror | `./scripts/comprobar-espejo.sh` |

## Glossary

- **CLI**: command-line interface; a program you use by typing commands.
- **Provider**: the part of the code that knows how to talk to one store.
- **Pattern / regex**: a template for recognising text inside HTML.
- **Mirror**: an automatic copy of a repository on another service.
- **Release**: a published version with downloadable files, here a ZIP.
