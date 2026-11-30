#!/usr/bin/env python3
"""Pruebas unitarias de la versión Python (sólo biblioteca estándar)."""

import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

import buscar_ordenadores as app  # noqa: E402


class TestPrecios(unittest.TestCase):
    def test_precio_espanol(self):
        self.assertEqual(app.normalizar_precio("1.299,00 €"), 1299.0)

    def test_precio_ingles(self):
        self.assertEqual(app.normalizar_precio("$1,299.00"), 1299.0)

    def test_precio_simple(self):
        self.assertEqual(app.normalizar_precio("649,90 €"), 649.9)

    def test_precio_invalido(self):
        self.assertIsNone(app.normalizar_precio("Consultar"))


class TestBusquedaDemo(unittest.TestCase):
    def setUp(self):
        self.proveedores = app.cargar_proveedores(app.CONFIG_POR_DEFECTO, True)

    def test_hay_resultados(self):
        resultados, errores = app.buscar("portátil", self.proveedores.values())
        self.assertTrue(resultados)
        self.assertEqual(errores, [])

    def test_filtro_precio(self):
        resultados, _ = app.buscar("portátil", self.proveedores.values(), max_precio=700)
        self.assertTrue(resultados)
        self.assertTrue(all(r.precio is not None and r.precio <= 700 for r in resultados))

    def test_orden_por_precio(self):
        resultados, _ = app.buscar("ordenador", self.proveedores.values())
        ordenados = app.ordenar(resultados, "precio")
        precios = [r.precio for r in ordenados if r.precio is not None]
        self.assertEqual(precios, sorted(precios))

    def test_sin_duplicados(self):
        resultados, _ = app.buscar("pc", self.proveedores.values())
        urls = [r.url for r in resultados]
        self.assertEqual(len(urls), len(set(urls)))

    def test_tiendas_correctas(self):
        resultados, _ = app.buscar("portátil", self.proveedores.values())
        self.assertGreater(len({r.tienda for r in resultados}), 1)
        for resultado in resultados:
            self.assertIn(resultado.url.split("/")[3],
                          ("mediamarkt", "carrefour", "pccomponentes",
                           "elcorteingles", "amazon", "walmart", "bestbuy"))

    def test_cli_json(self):
        kodigo = app.main(["--demo", "-q", "portátil", "--formato", "json", "--max-resultados", "2"])
        self.assertEqual(kodigo, 0)

    def test_tienda_desconocida(self):
        kodigo = app.main(["--demo", "--tiendas", "inexistente"])
        self.assertEqual(kodigo, 2)


if __name__ == "__main__":
    unittest.main()
