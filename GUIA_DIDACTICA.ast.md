# Guía didáctica: cómo usar y entender el buscador d'ordenadores

Esta guía ta fecha pa daquién que nunca usó la llinia de comandos. Va
percorriendo'l proyeutu pasu a pasu, dende lo más cenciello hasta lo más
complicáu. Tamién ta en [español](GUIA_DIDACTICA.md) y
[inglés](GUIA_DIDACTICA.en.md).

## Enantes d'empezar

Precises:

- Un terminal (en Windows, PowerShell o Terminal).
- Python 3.8 o superior **o** el SDK de .NET 10.
- Git si quies clonar el repositoriu y probar los espeyos.

Comprueba les versiones:

```bash
python3 --version
dotnet --version
git --version
```

Clona'l proyeutu:

```bash
git clone https://github.com/BENDER35/buscador-ordenadores.git
cd buscador-ordenadores
```

> Si nun quies clonar, baxa'l ZIP de la seición *Releases* y descomprímlu.

---

## Lleición 1: la to primer busca (ensin rede)

El mou `--demo` usa un catálogu d'exemplu, asina que nun depende de que les
tiendes tean accesibles. Ye'l meyor puntu de partida.

```bash
python3 python/buscar_ordenadores.py --demo -q "portátil"
```

Verás una tabla coles columnes **Tienda | Productu | Preciu | Enllaz**.

**Qué pasó:** el programa pasó poles siete tiendes configuraes, quedóse colos
productos que contienen «portátil» nel títulu, quitó los duplicaos y
ordenólos de menor a mayor preciu.

### Exerciciu 1

1. Busca «ordenador» en vez de «portátil».
2. Busca «gaming».
3. Compara cuántos resultaos da cada consulta.

---

## Lleición 2: filtrar y ordenar

Los filtros aplíquense dempués de la busca:

```bash
python3 python/buscar_ordenadores.py --demo -q "ordenador" --max-precio 700
python3 python/buscar_ordenadores.py --demo -q "ordenador" --min-precio 500 --max-precio 900
python3 python/buscar_ordenadores.py --demo -q "ordenador" --orden tienda
python3 python/buscar_ordenadores.py --demo -q "ordenador" --max-resultados 5
```

**Pregunta:** ¿qué pasa con un productu ensin preciu? Descarútalu cuando hai
un filtru de preciu, porque nun se pue comparar.

### Exerciciu 2

Atopa los tres ordenadores más baratos de menos de 800 EUR y ordénalos por
tienda.

---

## Lleición 3: eleición de tiendes

Cada tienda tien un `id` en `python/providers.json`. Primero llista los ids:

```bash
python3 python/buscar_ordenadores.py --listar-tiendas
```

Dempués escueye los que quieras, separtaos por comess:

```bash
python3 python/buscar_ordenadores.py --demo -q "pc" --tiendas mediamarkt,pccomponentes
```

Un id que nun esiste fai que'l programa termine col códigu `2` y esplique
l'error.

---

## Lleición 4: exportar los resultaos

La tabla ye cómoda pa lleela, pero pa trabayar colos datos meyor CSV o JSON:

```bash
python3 python/buscar_ordenadores.py --demo -q "portátil" --formato csv -o resultaos.csv
python3 python/buscar_ordenadores.py --demo -q "portátil" --formato json -o resultaos.json
```

- **CSV**: ábrese con Excel, LibreOffice Calc o Google Sheets.
- **JSON**: ye'l formatu que usen la mayoría de les APIs y programes.

En JSON tamién verás un array `errores` colos problemes de cada tienda.

### Exerciciu 3

Abre `resultaos.csv` con una fueya de cálculu y ordena pola columna
`precio`.

---

## Lleición 5: la busca real

Quita `--demo` pa preguntar a les tiendes de verdá:

```bash
python3 python/buscar_ordenadores.py -q "ordenador portátil" --timeout 15 -v
```

`-v` (verbose) amuesa los errores de cada tienda. Ye normal que dalguna falle:
pue cambiar el so HTML, tar caida o bloquiar automatizaciones.

**Usu responsable:** mira les condiciones d'usu, nun unvies munches peticiones
per segundu y prefiere les API oficiales cuando les haya.

---

## Lleición 6: cómo funciona per dintro

El códigu sigue una idea cenciella:

1. `Resultado` ye'l tipu de datu de cada productu.
2. `Proveedor` ye la interfaz que implementa cada tienda.
3. `ProveedorDemo` devuelve datos locales.
4. `ProveedorHTML` fai una URL con `{query}`, baxa'l HTML y aplica una
   espresión regular con tres grupos: `titulo`, `precio`, `url`.
5. `buscar()` llama a tolos proveedores, axunta los resultaos, quita los
   duplicaos y aplica los filtros.
6. `formato_tabla`, `formato_csv` y `formato_json` preparen la salida.

Les pruebes tán en `python/tests/`. Execútense con:

```bash
python3 -m unittest discover -s python/tests -v
```

---

## Lleición 7: la versión .NET

La versión en C# fai exactamente lo mesmo. Compílala y execútala:

```powershell
cd dotnet\BuscadorOrdenadores
dotnet build -c Release
dotnet run -c Release -- --demo -q "portátil" --formato tabla
```

En Linux o macOS:

```bash
dotnet run --project dotnet/BuscadorOrdenadores -c Release -- --demo -q "portátil"
```

Dambes versiones lleen el mesmu `providers.json`, asina que cualquier cambiu
nas tiendes apaez en dambes.

### Exerciciu 4

Executa la mesma consulta en Python y en .NET con `--formato json` y
comprueba que los resultaos coinciden.

---

## Lleición 8: amestar una tienda nueva

1. Abre `python/providers.json`.
2. Copia un bloque y camuda `id`, `nombre`, `pais`, `moneda`, `url` y
   `patron_item`.
3. Asegúrate de que la regex tenga los grupos `titulo`, `precio` y `url`.
4. Prueba con `python3 python/buscar_ordenadores.py --listar-tiendas`.
5. Fai una busca real con `--tiendas el_to_id -v` pa depurar el patrón.

---

## Lleición 9: GitHub, GitLab y el espeyu

El repositoriu ta en GitHub y cópiase automáticamente a GitLab:

```bash
# Ver el estáu de los espeyos
./scripts/comprobar-espejo.sh

# Ver los workflows de GitHub
gh workflow list --repo BENDER35/buscador-ordenadores
```

Pa forzar una copia manual:

```bash
gh workflow run mirror-gitlab.yml --repo BENDER35/buscador-ordenadores
```

El secretu `GITLAB_SSH_KEY_B64` (GitHub Actions) y la variable
`GITHUB_SSH_KEY_B64` (GitLab CI) guarden les claves privaes que dexen
escribir nel otru serviciu. Nunca les pongas nel códigu; les claves
públiques rexístrense como *deploy keys* con permisu d'escritura.

---

## Resumen de comandos

| Aición | Comandu |
| --- | --- |
| Busca de prueba | `--demo -q "portátil"` |
| Baratos | `--max-precio 700` |
| Exportar CSV | `--formato csv -o resultaos.csv` |
| Llistar tiendes | `--listar-tiendas` |
| Ver errores | `-v` |
| Pruebes | `python3 -m unittest discover -s python/tests -v` |
| Compilar .NET | `dotnet build -c Release` |
| Comprobar espeyu | `./scripts/comprobar-espejo.sh` |

## Vocabulariu

- **CLI**: interfaz de llinia de comandos; programa que s'usa escribiendo
  comandos nun terminal.
- **Proveedor**: la parte del códigu que sabe falar con una tienda.
- **Patrón / regex**: plantilla pa reconocer testu dintro del HTML.
- **Espeyu (mirror)**: copia automática d'un repositoriu n'otru serviciu.
- **Versión (release)**: versión publicada con ficheros descargables, equí un ZIP.
