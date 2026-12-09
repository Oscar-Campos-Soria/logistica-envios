#!/usr/bin/env python3
"""Renderiza los diagramas del documento de AMSI: cada docs/amsi/diagramas/*.puml con PlantUML y cada *.dot con
Graphviz, a PNG de 300 dpi en docs/amsi/img/generadas/, y deja junto a cada PNG un .png.json con su letra minima (pt al
tamano natural) y su ancho natural, que usan preparar.py (colocacion) y el control de figuras.

PlantUML mide la letra en px a 96 dpi: un tamano de 11 se imprime a 11 x 0.75 = 8.25 pt; Graphviz la mide en pt.

Uso: python3 scripts/amsi/renderizar.py [nombre ...]
"""

import glob
import os
import re
import struct
import subprocess
import sys

RAIZ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
sys.path.insert(0, os.path.join(RAIZ, "scripts", "reporte", "diagramas"))
import estilo  # noqa: E402

DIAGRAMAS = os.path.join(RAIZ, "docs", "amsi", "diagramas")
IMAGENES = os.path.join(RAIZ, "docs", "amsi", "img", "generadas")
RE_PUML = re.compile(r"(?:FontSize|fontsize)\s*[ =]\s*(\d+(?:\.\d+)?)|<size:(\d+)>", re.I)
RE_DOT = re.compile(r"fontsize\s*=\s*\"?([0-9.]+)")


def ancho_cm(ruta):
    with open(ruta, "rb") as archivo:
        return struct.unpack(">I", archivo.read(24)[16:20])[0] / estilo.DPI * 2.54


def letra_puml(fuente):
    texto = open(fuente, encoding="utf-8").read()
    # Un diagrama que solo usa elementos con letra mayor lo declara: ' letra_minima_px: 12
    declarada = re.search(r"letra_minima_px:\s*(\d+)", texto)
    if declarada:
        return round(int(declarada.group(1)) * 0.75, 2)
    if "!include estilo.iuml" in texto:
        texto += open(os.path.join(DIAGRAMAS, "estilo.iuml"), encoding="utf-8").read()
    tamanos = [float(a or b) for a, b in RE_PUML.findall(texto)]
    return round(min(tamanos) * 0.75, 2) if tamanos else 10.5  # 14 px por omision


def main():
    os.makedirs(IMAGENES, exist_ok=True)
    nombres = sys.argv[1:] or sorted(os.path.splitext(os.path.basename(f))[0]
                                     for f in glob.glob(os.path.join(DIAGRAMAS, "*.puml")) + glob.glob(os.path.join(DIAGRAMAS, "*.dot")))
    for nombre in nombres:
        puml, dot = os.path.join(DIAGRAMAS, nombre + ".puml"), os.path.join(DIAGRAMAS, nombre + ".dot")
        salida = os.path.join(IMAGENES, nombre + ".png")
        if os.path.exists(puml):
            subprocess.run(["plantuml", "-tpng", "-o", IMAGENES, puml], check=True, cwd=DIAGRAMAS,
                           env={**os.environ, "PLANTUML_LIMIT_SIZE": "16384"})  # sin recortar a 4096 px
            letra, origen = letra_puml(puml), "PlantUML: docs/amsi/diagramas/" + nombre + ".puml"
        else:
            subprocess.run(["dot", "-Tpng", f"-Gdpi={estilo.DPI}", dot, "-o", salida], check=True, cwd=DIAGRAMAS)
            tamanos = [float(t) for t in RE_DOT.findall(open(dot, encoding="utf-8").read())]
            letra, origen = (min(tamanos) if tamanos else 14.0), "Graphviz: docs/amsi/diagramas/" + nombre + ".dot"
        estilo.registrar(salida, letra, origen, ancho_cm(salida))
    print(f"  {len(nombres)} diagramas renderizados a {estilo.DPI} dpi en docs/amsi/img/generadas/")


if __name__ == "__main__":
    main()
