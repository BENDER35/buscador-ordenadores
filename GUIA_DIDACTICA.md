# Guía didáctica: cómo usar y entender el buscador de ordenadores

Esta guía está pensada para alguien que nunca ha usado la línea de comandos.
Se recorre el proyecto paso a paso, de lo más sencillo a lo más avanzado.
También está disponible en [inglés](GUIA_DIDACTICA.en.md) y
[bable/asturiano](GUIA_DIDACTICA.ast.md).

## Antes de empezar

Necesitas:

- Un terminal (en Windows, PowerShell o Terminal).
- Python 3.8 o superior **o** el SDK de .NET 10.
- Git si quieres clonar el repositorio y probar los espejos.

Comprueba las versiones:

```bash
python3 --version
dotnet --version
git --version
```

Clona el proyecto:

```bash
git clone https://github.com/BENDER35/buscador-ordenadores.git
cd buscador-ordenadores
```

> Si no quieres clonar, también puedes descargar el ZIP de la sección
> *Releases* y descomprimirlo.

---

## Lección 1: tu primera búsqueda (sin red)

El modo `--demo` usa un catálogo de ejemplo, así que no depende de que las
tiendas estén accesibles. Es el mejor punto de partida.

```bash
python3 python/buscar_ordenadores.py --demo -q "portátil"
```

Verás una tabla con columnas **Tienda | Producto | Precio | Enlace**.

**Qué ha pasado:** el programa ha recorrido las siete tiendas configuradas,
ha filtrado los productos cuyo título contiene «portátil», ha quitado los
duplicados y los ha ordenado por precio de menor a mayor.

### Ejercicio 1

1. Busca «ordenador» en vez de «portátil».
2. Busca «gaming».
3. Compara cuántos resultados devuelve cada consulta.

---

## Lección 2: filtrar y ordenar

Los filtros se aplican después de la búsqueda:

```bash
python3 python/buscar_ordenadores.py --demo -q "ordenador" --max-precio 700
python3 python/buscar_ordenadores.py --demo -q "ordenador" --min-precio 500 --max-precio 900
python3 python/buscar_ordenadores.py --demo -q "ordenador" --orden tienda
python3 python/buscar_ordenadores.py --demo -q "ordenador" --max-resultados 5
```

**Pregunta:** ¿qué ocurre si un producto no tiene precio? El programa lo
descarta cuando hay un filtro de precio, porque no puede compararlo.

### Ejercicio 2

Encuentra los tres ordenadores más baratos de menos de 800 EUR y ordénalos
por tienda.

---

## Lección 3: elegir tiendas

Cada tienda tiene un `id` en `python/providers.json`. Primero lista los ids:

```bash
python3 python/buscar_ordenadores.py --listar-tiendas
```

Después selecciona los que quieras, separados por comas:

```bash
python3 python/buscar_ordenadores.py --demo -q "pc" --tiendas mediamarkt,pccomponentes
```

Si escribes un id que no existe, el programa termina con el código `2` y
explica el error.

---

## Lección 4: exportar los resultados

La tabla es cómoda para leer, pero para trabajar con los datos usa CSV o JSON:

```bash
python3 python/buscar_ordenadores.py --demo -q "portátil" --formato csv -o resultados.csv
python3 python/buscar_ordenadores.py --demo -q "portátil" --formato json -o resultados.json
```

- **CSV**: se abre con Excel, LibreOffice Calc o Google Sheets.
- **JSON**: es el formato que usan la mayoría de las APIs y programas.

En JSON verás también un array `errores` con los problemas de cada tienda.

### Ejercicio 3

Abre `resultados.csv` con una hoja de cálculo y ordena por la columna
`precio`.

---

## Lección 5: la búsqueda real

Quita `--demo` para consultar las tiendas de verdad:

```bash
python3 python/buscar_ordenadores.py -q "ordenador portátil" --timeout 15 -v
```

`-v` (verbose) muestra los errores por tienda. Es normal que alguna falle:
puede haber cambiado su HTML, estar caída o bloquear automatizaciones.

**Actitud responsable:** consulta las condiciones de uso, no hagas muchas
peticiones por segundo y prefiere las APIs oficiales cuando existan.

---

## Lección 6: cómo funciona por dentro

El código sigue una idea sencilla:

1. `Resultado` es el tipo de dato de cada producto.
2. `Proveedor` es la interfaz que implementa cada tienda.
3. `ProveedorDemo` devuelve datos locales.
4. `ProveedorHTML` construye una URL con `{query}`, descarga el HTML y aplica
   una expresión regular con tres grupos: `titulo`, `precio`, `url`.
5. `buscar()` llama a todos los proveedores, agrupa los resultados, quita
   duplicados y aplica los filtros.
6. Las funciones `formato_tabla`, `formato_csv` y `formato_json` preparan la
   salida.

Las pruebas están en `python/tests/`. Ejecútalas con:

```bash
python3 -m unittest discover -s python/tests -v
```

---

## Lección 7: la versión .NET

La versión de C# hace exactamente lo mismo. Compílala y ejecútala:

```powershell
cd dotnet\BuscadorOrdenadores
dotnet build -c Release
dotnet run -c Release -- --demo -q "portátil" --formato tabla
```

En Linux o macOS:

```bash
dotnet run --project dotnet/BuscadorOrdenadores -c Release -- --demo -q "portátil"
```

Ambas versiones leen el mismo `providers.json`, así que cualquier cambio en
las tiendas se refleja en las dos.

### Ejercicio 4

Ejecuta la misma consulta en Python y en .NET con `--formato json` y
comprueba que los resultados coinciden.

---

## Lección 8: añadir una tienda nueva

1. Abre `python/providers.json`.
2. Copia un bloque y cambia `id`, `nombre`, `pais`, `moneda`, `url` y
   `patron_item`.
3. Comprueba que la expresión regular tenga los grupos `titulo`, `precio` y
   `url`.
4. Prueba con `python3 python/buscar_ordenadores.py --listar-tiendas`.
5. Haz una búsqueda real con `--tiendas tu_id -v` para depurar el patrón.

---

## Lección 9: GitHub, GitLab y el espejo

El repositorio vive en GitHub y se copia automáticamente en GitLab:

```bash
# Ver el estado de los espejos
./scripts/comprobar-espejo.sh

# Ver los workflows de GitHub
gh workflow list --repo BENDER35/buscador-ordenadores
```

Para forzar una copia manual:

```bash
gh workflow run mirror-gitlab.yml --repo BENDER35/buscador-ordenadores
```

El secreto `GITLAB_SSH_KEY_B64` (GitHub Actions) y la variable
`GITHUB_SSH_KEY_B64` (GitLab CI) guardan las claves privadas que permiten
escribir en el otro servicio. Nunca las pongas en el código; las claves
públicas se registran como *deploy keys* con permiso de escritura.

---

## Resumen de comandos

| Acción | Comando |
| --- | --- |
| Búsqueda de prueba | `--demo -q "portátil"` |
| Baratos | `--max-precio 700` |
| Exportar CSV | `--formato csv -o resultados.csv` |
| Listar tiendas | `--listar-tiendas` |
| Ver errores | `-v` |
| Pruebas | `python3 -m unittest discover -s python/tests -v` |
| Compilar .NET | `dotnet build -c Release` |
| Comprobar espejo | `./scripts/comprobar-espejo.sh` |

## Glosario

- **CLI**: interfaz de línea de comandos; programa que se usa escribiendo
  comandos en un terminal.
- **Proveedor**: parte del código que sabe hablar con una tienda.
- **Patrón / regex**: plantilla para reconocer texto dentro del HTML.
- **Espejo (mirror)**: copia automática de un repositorio en otro servicio.
- **Release**: versión publicada con archivos descargables, aquí un ZIP.


## Apéndice: Windows

1. Instala WSL2 con `wsl --install` y trabaja desde la distro Ubuntu.
2. Para sincronizar espejos desde PowerShell, define `GITLAB_TOKEN` o `GH_TOKEN` y ejecuta el `.ps1` correspondiente en `scripts/`.
3. Comprueba el resultado con `git status` y con `git ls-remote` en ambas plataformas.


## Apéndice: Android

1. Instala Termux desde F-Droid (no desde Google Play) y ejecuta `pkg update && pkg install git openssh`.
2. Clona el repositorio y entra en él: `git clone <url> && cd <repo>`.
3. Para sincronizar espejos desde el móvil, define `GITLAB_TOKEN` o `GH_TOKEN` y ejecuta `scripts/mirror-to-gitlab.termux.sh` o `scripts/mirror-to-github.termux.sh`.
4. Verifica con `git status`, `git ls-remote` y comprobando que los cambios aparecen en la otra plataforma.


## Apéndice: versión Windows (.NET)

1. Instala el SDK de .NET 10 y abre PowerShell en `dotnet/MirrorNet`.
2. Compila con `dotnet publish -c Release -r win-x64 --self-contained false`.
3. Define `GITLAB_TOKEN` o `GH_TOKEN` y ejecuta `MirrorNet.exe --to=gitlab` o `--to=github`.
4. El programa comprueba cada código de salida de `git` y avisa si falla algo.
