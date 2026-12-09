#!/usr/bin/env python3
"""Renderiza todos los .dot de docs/reporte/diagramas/ a PNG de 300 dpi en docs/reporte/img/generadas/ y registra, junto a
cada PNG, la letra minima del diagrama (el fontsize mas pequeno declarado; 14 pt si no declara ninguno, el valor por
omision de Graphviz) y su ancho natural.

Uso: python3 scripts/reporte/diagramas/renderizar.py [nombre ...]   (sin nombres, todos los .dot)
"""

import glob
import os
import re
import struct
import subprocess
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import estilo  # noqa: E402

RE_FUENTE = re.compile(r"fontsize\s*=\s*\"?([0-9.]+)")


def ancho_png_cm(ruta):
    with open(ruta, "rb") as archivo:
        cabecera = archivo.read(24)
    ancho = struct.unpack(">I", cabecera[16:20])[0]
    return ancho / estilo.DPI * 2.54


def main():
    fuentes = sorted(glob.glob(os.path.join(estilo.DIAGRAMAS, "*.dot")))
    if len(sys.argv) > 1:
        fuentes = [os.path.join(estilo.DIAGRAMAS, n + ".dot") for n in sys.argv[1:]]
    for fuente in fuentes:
        nombre = os.path.splitext(os.path.basename(fuente))[0]
        salida = os.path.join(estilo.IMAGENES, nombre + ".png")
        subprocess.run(["dot", "-Tpng", f"-Gdpi={estilo.DPI}", fuente, "-o", salida], check=True, cwd=estilo.DIAGRAMAS)  # imagenes relativas
        with open(fuente, encoding="utf-8") as archivo:
            tamanos = [float(t) for t in RE_FUENTE.findall(archivo.read())]
        estilo.registrar(salida, min(tamanos) if tamanos else 14.0, "dot: " + os.path.relpath(fuente, estilo.RAIZ), ancho_png_cm(salida))
    print(f"  {len(fuentes)} diagramas DOT renderizados a {estilo.DPI} dpi")


if __name__ == "__main__":
    main()
