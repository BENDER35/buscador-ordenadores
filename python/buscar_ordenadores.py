#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Buscador de ordenadores en tiendas, supermercados e hipermercados.

Herramienta de línea de comandos sin dependencias externas que consulta
varios minoristas (configurables en ``providers.json``) y reúne los
resultados en una única lista ordenable y exportable.

Ejemplos
--------
    python3 python/buscar_ordenadores.py --demo -q "portátil"
    python3 python/buscar_ordenadores.py -q "ordenador" --tiendas mediamarkt,carrefour
    python3 python/buscar_ordenadores.py -q "pc" --max-precio 900 --formato csv -o resultado.csv
"""

from __future__ import annotations

import argparse
import csv
import html as html_lib
import json
import re
import sys
import urllib.parse
import urllib.request
from dataclasses import asdict, dataclass
from pathlib import Path
from typing import Any, Iterable

VERSION = "1.0.0"
USER_AGENT = (
    "Mozilla/5.0 (compatible; BuscadorOrdenadores/1.0; "
    "+https://github.com/BENDER35/buscador-ordenadores)"
)
CONFIG_POR_DEFECTO = Path(__file__).with_name("providers.json")


# --------------------------------------------------------------------------- #
# Modelo de datos
# --------------------------------------------------------------------------- #
@dataclass(frozen=True)
class Resultado:
    """Un ordenador encontrado en una tienda."""

    tienda: str
    titulo: str
    precio: float | None
    moneda: str
    url: str
    pais: str = ""

    def to_dict(self) -> dict[str, Any]:
        return asdict(self)


def normalizar_precio(texto: str | None) -> float | None:
    """Convierte textos como «1.299,00 €» o «$1,299.00» a ``1299.0``."""
    if not texto:
        return None
    limpio = re.sub(r"[^\d.,]", "", texto)
    if not limpio or not any(ch.isdigit() for ch in limpio):
        return None

    tiene_coma = "," in limpio
    tiene_punto = "." in limpio
    if tiene_coma and tiene_punto:
        decimal = "," if limpio.rfind(",") > limpio.rfind(".") else "."
        miles = "." if decimal == "," else ","
        limpio = limpio.replace(miles, "").replace(decimal, ".")
    elif tiene_coma:
        partes = limpio.split(",")
        limpio = (
            "".join(partes[:-1]) + "." + partes[-1]
            if len(partes[-1]) <= 2
            else limpio.replace(",", "")
        )
    elif tiene_punto:
        partes = limpio.split(".")
        limpio = (
            "".join(partes[:-1]) + "." + partes[-1]
            if len(partes[-1]) <= 2
            else limpio.replace(".", "")
        )

    try:
        return float(limpio)
    except ValueError:
        return None


# --------------------------------------------------------------------------- #
# Proveedores
# --------------------------------------------------------------------------- #
class Proveedor:
    """Interfaz común para todas las tiendas."""

    def __init__(self, config: dict[str, Any]) -> None:
        self.id = config["id"]
        self.nombre = config.get("nombre", self.id)
        self.pais = config.get("pais", "")
        self.config = config

    def buscar(self, consulta: str, timeout: float) -> list[Resultado]:
        raise NotImplementedError

    def __repr__(self) -> str:  # pragma: no cover - sólo depuración
        return f"<Proveedor {self.id}>"


class ProveedorDemo(Proveedor):
    """Catálogo local de ejemplo: funciona sin red, ideal para pruebas."""

    CATALOGO: tuple[tuple[str, str, float, str], ...] = (
        ("Portátil MediaBook 14\" Ryzen 5 16 GB 512 GB SSD", "EUR", 649.90,
         "https://ejemplo.es/mediamarkt/portatil-mediabook-14"),
        ("Ordenador sobremesa MediaBook i5 16 GB 1 TB", "EUR", 799.00,
         "https://ejemplo.es/mediamarkt/sobremesa-i5"),
        ("Portátil gamer RTX 4060 16 GB", "EUR", 1199.00,
         "https://ejemplo.es/mediamarkt/portatil-gamer"),
        ("Ordenador portátil Carrefour 15,6\" 8 GB 256 GB", "EUR", 429.00,
         "https://ejemplo.es/carrefour/portatil-156"),
        ("PC sobremesa Carrefour Ryzen 3 8 GB", "EUR", 499.95,
         "https://ejemplo.es/carrefour/pc-ryzen3"),
        ("Portátil ultraligero 13\" 16 GB 512 GB", "EUR", 899.00,
         "https://ejemplo.es/carrefour/ultraligero"),
        ("Portátil PcComponentes 14\" Core Ultra 5", "EUR", 749.00,
         "https://ejemplo.es/pccomponentes/portatil-core-ultra"),
        ("PC gaming PcComponentes RTX 4070 32 GB", "EUR", 1599.00,
         "https://ejemplo.es/pccomponentes/pc-gaming"),
        ("Mini PC PcComponentes N100 16 GB", "EUR", 289.90,
         "https://ejemplo.es/pccomponentes/mini-pc"),
        ("Portátil El Corte Inglés 15,6\" 16 GB", "EUR", 699.00,
         "https://ejemplo.es/elcorteingles/portatil-156"),
        ("Ordenador todo en uno 24\" i5", "EUR", 849.00,
         "https://ejemplo.es/elcorteingles/ordenador-aio"),
        ("Portátil Amazon Basics 15,6\" 8 GB", "EUR", 389.99,
         "https://ejemplo.es/amazon/portatil-basics"),
        ("Ordenador de sobremesa Amazon Ryzen 7", "EUR", 699.00,
         "https://ejemplo.es/amazon/sobremesa-ryzen7"),
        ("Laptop Walmart 14\" Intel Core i5 8 GB", "USD", 529.00,
         "https://ejemplo.es/walmart/laptop-i5"),
        ("Desktop Walmart AMD Ryzen 5 16 GB", "USD", 599.00,
         "https://ejemplo.es/walmart/desktop-ryzen5"),
        ("Laptop BestBuy 15\" Core i7 16 GB", "USD", 749.99,
         "https://ejemplo.es/bestbuy/laptop-i7"),
        ("Gaming desktop BestBuy RTX 4060", "USD", 1299.00,
         "https://ejemplo.es/bestbuy/gaming-desktop"),
    )

    PALABRAS_CLAVE = ("portatil", "ordenador", "laptop", "pc", "sobremesa",
                      "mini", "gaming", "ultraligero", "todo", "desktop")

    def buscar(self, consulta: str, timeout: float) -> list[Resultado]:
        terminos = {t for t in re.split(r"\W+", consulta.lower()) if t}
        if not terminos:
            terminos = set(self.PALABRAS_CLAVE)
        encontrados: list[Resultado] = []
        for titulo, moneda, precio, url in self.CATALOGO:
            if url.split("/")[3] != self.id:
                continue
            texto = titulo.lower()
            coincide = any(
                t in texto or t in self.PALABRAS_CLAVE for t in terminos
            )
            if coincide:
                encontrados.append(
                    Resultado(self.nombre, titulo, precio, moneda, url, self.pais)
                )
        return encontrados


class ProveedorHTML(Proveedor):
    """Proveedor genérico basado en una plantilla de URL y una expresión regular.

    El patrón debe usar grupos con nombre ``titulo``, ``precio`` y ``url``.
    Los patrones se mantienen en ``providers.json`` porque los minoristas
    cambian su marcado con frecuencia.
    """

    def buscar(self, consulta: str, timeout: float) -> list[Resultado]:
        plantilla = self.config.get("url", "")
        if not plantilla:
            raise ValueError("El proveedor no define 'url'")
        url = plantilla.format(query=urllib.parse.quote_plus(consulta))
        cabeceras = {
            "User-Agent": self.config.get("user_agent", USER_AGENT),
            "Accept-Language": self.config.get("idioma", "es-ES,es;q=0.9,en;q=0.8"),
        }
        cabeceras.update(self.config.get("headers", {}))
        peticion = urllib.request.Request(url, headers=cabeceras)
        with urllib.request.urlopen(peticion, timeout=timeout) as respuesta:
            codificacion = respuesta.headers.get_content_charset() or "utf-8"
            cuerpo = respuesta.read().decode(codificacion, errors="replace")

        patron = self.config.get("patron_item")
        if not patron:
            raise ValueError("El proveedor no define 'patron_item'")
        expresion = re.compile(patron, re.IGNORECASE | re.DOTALL)

        resultados: list[Resultado] = []
        moneda = self.config.get("moneda", "EUR")
        for coincidencia in expresion.finditer(cuerpo):
            grupos = coincidencia.groupdict()
            titulo = html_lib.unescape(re.sub(r"<[^>]+>", "", grupos.get("titulo") or "")).strip()
            if not titulo:
                continue
            enlace = html_lib.unescape(grupos.get("url") or "").strip()
            if enlace.startswith("/"):
                enlace = urllib.parse.urljoin(url, enlace)
            resultados.append(
                Resultado(
                    self.nombre,
                    titulo,
                    normalizar_precio(grupos.get("precio")),
                    moneda,
                    enlace,
                    self.pais,
                )
            )
        return resultados


def cargar_proveedores(ruta: Path, modo_demo: bool) -> dict[str, Proveedor]:
    with ruta.open("r", encoding="utf-8") as archivo:
        datos = json.load(archivo)
    proveedores: dict[str, Proveedor] = {}
    for entrada in datos.get("tiendas", []):
        clase = ProveedorDemo if modo_demo else ProveedorHTML
        proveedor = clase(entrada)
        proveedores[proveedor.id] = proveedor
    return proveedores


# --------------------------------------------------------------------------- #
# Lógica de búsqueda
# --------------------------------------------------------------------------- #
def buscar(
    consulta: str,
    proveedores: Iterable[Proveedor],
    timeout: float = 10.0,
    min_precio: float | None = None,
    max_precio: float | None = None,
) -> tuple[list[Resultado], list[tuple[str, str]]]:
    resultados: list[Resultado] = []
    errores: list[tuple[str, str]] = []
    for proveedor in proveedores:
        try:
            resultados.extend(proveedor.buscar(consulta, timeout))
        except Exception as exc:  # un minorista caído no detiene la búsqueda
            errores.append((proveedor.nombre, str(exc)))

    vistos: set[str] = set()
    unicos: list[Resultado] = []
    for resultado in resultados:
        clave = (resultado.url or resultado.titulo).casefold()
        if clave in vistos:
            continue
        vistos.add(clave)
        if min_precio is not None and (resultado.precio is None or resultado.precio < min_precio):
            continue
        if max_precio is not None and (resultado.precio is None or resultado.precio > max_precio):
            continue
        unicos.append(resultado)
    return unicos, errores


def ordenar(resultados: list[Resultado], criterio: str) -> list[Resultado]:
    if criterio == "precio":
        return sorted(resultados, key=lambda r: (r.precio is None, r.precio or 0))
    if criterio == "tienda":
        return sorted(resultados, key=lambda r: (r.tienda.casefold(), r.titulo.casefold()))
    return sorted(resultados, key=lambda r: r.titulo.casefold())


# --------------------------------------------------------------------------- #
# Salida
# --------------------------------------------------------------------------- #
def formato_tabla(resultados: list[Resultado]) -> str:
    if not resultados:
        return "Sin resultados."
    cabeceras = ("Tienda", "Producto", "Precio", "Enlace")
    filas = [
        (
            r.tienda,
            r.titulo,
            "—" if r.precio is None else f"{r.precio:,.2f} {r.moneda}",
            r.url,
        )
        for r in resultados
    ]
    anchos = [max(len(c), *(len(f[i]) for f in filas)) for i, c in enumerate(cabeceras)]
    anchos = [min(a, 60) for a in anchos]

    def render(fila: tuple[str, ...]) -> str:
        return " | ".join(texto[:anchos[i]].ljust(anchos[i]) for i, texto in enumerate(fila))

    separador = "-+-".join("-" * a for a in anchos)
    return "\n".join([render(cabeceras), separador, *(render(f) for f in filas)])


def formato_csv(resultados: list[Resultado]) -> str:
    import io

    buffer = io.StringIO()
    escritor = csv.DictWriter(buffer, fieldnames=["tienda", "titulo", "precio", "moneda", "url", "pais"])
    escritor.writeheader()
    for resultado in resultados:
        escritor.writerow(resultado.to_dict())
    return buffer.getvalue()


def formato_json(resultados: list[Resultado], errores: list[tuple[str, str]]) -> str:
    return json.dumps(
        {
            "version": VERSION,
            "resultados": [r.to_dict() for r in resultados],
            "errores": [{"tienda": t, "error": e} for t, e in errores],
        },
        ensure_ascii=False,
        indent=2,
    )


# --------------------------------------------------------------------------- #
# CLI
# --------------------------------------------------------------------------- #
def construir_parser() -> argparse.ArgumentParser:
    parser = argparse.ArgumentParser(
        description="Busca ordenadores en tiendas, supermercados e hipermercados.",
        epilog="Documentación: https://github.com/BENDER35/buscador-ordenadores",
    )
    parser.add_argument("-q", "--query", default="ordenador portátil", help="texto a buscar")
    parser.add_argument("--demo", action="store_true", help="usa el catálogo local sin red")
    parser.add_argument("--tiendas", help="ids separados por comas (por defecto, todas)")
    parser.add_argument("--min-precio", type=float, help="precio mínimo")
    parser.add_argument("--max-precio", type=float, help="precio máximo")
    parser.add_argument("--orden", choices=("precio", "tienda", "titulo"), default="precio")
    parser.add_argument("--formato", choices=("tabla", "json", "csv"), default="tabla")
    parser.add_argument("-o", "--salida", help="archivo de salida (por defecto, stdout)")
    parser.add_argument("--timeout", type=float, default=10.0, help="segundos por petición")
    parser.add_argument("--max-resultados", type=int, help="número máximo de resultados")
    parser.add_argument("--config", type=Path, default=CONFIG_POR_DEFECTO, help="ruta a providers.json")
    parser.add_argument("--listar-tiendas", action="store_true", help="muestra las tiendas configuradas")
    parser.add_argument("-v", "--verbose", action="store_true", help="muestra errores por tienda")
    parser.add_argument("--version", action="version", version=f"buscar_ordenadores {VERSION}")
    return parser


def main(argv: list[str] | None = None) -> int:
    args = construir_parser().parse_args(argv)
    proveedores = cargar_proveedores(args.config, args.demo)

    if args.listar_tiendas:
        for proveedor in proveedores.values():
            print(f"{proveedor.id:16} {proveedor.nombre} ({proveedor.pais})")
        return 0

    seleccionados = list(proveedores.values())
    if args.tiendas:
        ids = [t.strip() for t in args.tiendas.split(",") if t.strip()]
        desconocidos = [i for i in ids if i not in proveedores]
        if desconocidos:
            print(f"Tienda(s) desconocida(s): {', '.join(desconocidos)}", file=sys.stderr)
            return 2
        seleccionados = [proveedores[i] for i in ids]

    resultados, errores = buscar(
        args.query,
        seleccionados,
        timeout=args.timeout,
        min_precio=args.min_precio,
        max_precio=args.max_precio,
    )
    resultados = ordenar(resultados, args.orden)
    if args.max_resultados is not None:
        resultados = resultados[: args.max_resultados]

    if args.formato == "json":
        texto = formato_json(resultados, errores)
    elif args.formato == "csv":
        texto = formato_csv(resultados)
    else:
        texto = formato_tabla(resultados)

    if args.salida:
        Path(args.salida).write_text(texto, encoding="utf-8")
        print(f"Guardado {len(resultados)} resultado(s) en {args.salida}", file=sys.stderr)
    else:
        print(texto)

    if args.verbose:
        for tienda, error in errores:
            print(f"Aviso: {tienda}: {error}", file=sys.stderr)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
