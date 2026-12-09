#!/usr/bin/env python3
"""Dibuja la red logistica con las coordenadas REALES del mapa web.

Toma los nodos, las calles y la ruta minima resaltada de docs/reporte/diagramas/red_logistica.dot (lo escribe la consola
con --exportar-diagramas desde RedEjemplo y ServicioRuteo) y las coordenadas de src/Logistica.Web/Red/DisposicionRed.cs
(caja de 1000 x 700, sin cruces de calles), y reescribe el mismo .dot con posiciones fijas (layout neato), etiquetas de
codigo y la paleta del estandar: almacenes azules, acopios verdes, domicilios grises, ruta ALM-01 -> DOM-07 en rojo y
DOM-12 (inaccesible) punteado. Asi el diagrama mide 15 cm de ancho y se lee impreso.

Uso: python3 scripts/reporte/diagramas/red_mapa.py
"""

import os
import re
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import estilo  # noqa: E402

ANCHO_CM = 13.5
RE_POSICION = re.compile(r'new\("([A-Z]{3}-\d{2})",\s*(\d+),\s*(\d+)\)')
RE_NODO = re.compile(r'^\s*"([A-Z]{3}-\d{2})" \[label="[^"]*", ([^\]]*)\];', re.M)
RE_ARISTA = re.compile(r'^\s*"([A-Z]{3}-\d{2})" -> "([A-Z]{3}-\d{2})" \[label="([^"]+)"([^\]]*)\];', re.M)


def main():
    fuente = os.path.join(estilo.DIAGRAMAS, "red_logistica.dot")
    with open(fuente, encoding="utf-8") as archivo:
        dot = archivo.read()
    with open(os.path.join(estilo.RAIZ, "src", "Logistica.Web", "Red", "DisposicionRed.cs"), encoding="utf-8") as archivo:
        posiciones = {c: (int(x), int(y)) for c, x, y in RE_POSICION.findall(archivo.read())}
    escala = ANCHO_CM / 2.54 / 1000
    lineas = [estilo.dot_cabecera("Red logistica", extra=', layout=neato, splines=true, overlap=false'),
              '  node [fixedsize=true, width=0.62, height=0.36, fontsize=9, style=filled];']
    nodos = RE_NODO.findall(dot)
    if len(nodos) != len(posiciones):
        sys.exit(f"red_mapa: {len(nodos)} nodos en el .dot y {len(posiciones)} posiciones en DisposicionRed.cs")
    for codigo, atributos in nodos:
        x, y = posiciones[codigo]
        lineas.append(f'  "{codigo}" [pos="{x * escala:.3f},{(700 - y) * escala:.3f}!", {estilo_nodo(codigo, "color=red" in atributos)}];')
    for origen, destino, km, atributos in RE_ARISTA.findall(dot):
        ruta = "color=red" in atributos
        doble = "dir=both" in atributos
        lineas.append(f'  "{origen}" -> "{destino}" [label="{km}", '
                      f'{"dir=none" if doble else "arrowhead=normal"}, color="{estilo.ROJO if ruta else "#555555"}", '
                      f'penwidth={2.6 if ruta else 1.0}, fontcolor="{estilo.ROJO if ruta else "#333333"}"];')
    lineas.append("}")
    with open(fuente, "w", encoding="utf-8") as archivo:
        archivo.write("\n".join(lineas) + "\n")
    print(f"  red logistica: {len(nodos)} nodos con las coordenadas de DisposicionRed.cs")


def estilo_nodo(codigo, en_ruta):
    borde = f', color="{estilo.ROJO}", penwidth=2.4' if en_ruta else ""
    if codigo.startswith("ALM"):
        return f'shape=box, fillcolor="{estilo.AZUL_CLARO}", color="{estilo.AZUL}"{borde}'
    if codigo.startswith("ACO"):
        return f'shape=hexagon, fillcolor="{estilo.VERDE_CLARO}", color="{estilo.VERDE}"{borde}'
    if codigo == "DOM-12":
        return f'shape=ellipse, fillcolor="{estilo.GRIS_CLARO}", color="{estilo.GRIS}", style="filled,dashed", fontcolor="#555555"'
    return f'shape=ellipse, fillcolor="white", color="#555555"{borde}'


if __name__ == "__main__":
    main()
