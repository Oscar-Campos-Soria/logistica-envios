#!/usr/bin/env python3
"""Resumen de cobertura por proyecto a partir del reporte Cobertura de coverlet. Sin dependencias externas.

Uso:
  dotnet test Logistica.slnx --collect:"XPlat Code Coverage"
  python3 scripts/cobertura.py [ruta/a/coverage.cobertura.xml]

Sin argumento toma el coverage.cobertura.xml MAS RECIENTE bajo tests/**/TestResults/.
Cuenta cada linea una sola vez por archivo (coverlet puede repetir una linea en clases anidadas generadas por el
compilador) y suma las ramas de cada linea a partir de condition-coverage="50% (1/2)".
Codigo de salida: 0 si se pudo leer el reporte, 1 si no se encontro.
"""

import glob
import os
import re
import sys
import xml.etree.ElementTree as ET

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
RE_RAMAS = re.compile(r"\((\d+)/(\d+)\)")


def reporte_mas_reciente():
    candidatos = glob.glob(os.path.join(RAIZ, "tests", "**", "TestResults", "**", "coverage.cobertura.xml"), recursive=True)
    return max(candidatos, key=os.path.getmtime) if candidatos else None


def resumir(ruta):
    """{proyecto: [lineas_cubiertas, lineas_totales, ramas_cubiertas, ramas_totales]} con lineas unicas por archivo."""
    lineas = {}  # (proyecto, archivo, numero) -> (cubierta, ramas_cubiertas, ramas_totales)
    for paquete in ET.parse(ruta).getroot().iter("package"):
        proyecto = paquete.get("name")
        for clase in paquete.iter("class"):
            archivo = clase.get("filename")
            for linea in clase.iter("line"):
                clave = (proyecto, archivo, int(linea.get("number")))
                cubierta = int(linea.get("hits", "0")) > 0
                ramas = (0, 0)
                if linea.get("branch") == "True":
                    m = RE_RAMAS.search(linea.get("condition-coverage", ""))
                    if m:
                        ramas = (int(m.group(1)), int(m.group(2)))
                previa = lineas.get(clave)
                if previa is None:
                    lineas[clave] = (cubierta, ramas[0], ramas[1])
                else:  # la misma linea en otra clase generada: se combina (cubierta si alguna lo esta)
                    lineas[clave] = (previa[0] or cubierta, max(previa[1], ramas[0]), max(previa[2], ramas[1]))
    totales = {}
    for (proyecto, _, _), (cubierta, rc, rt) in lineas.items():
        t = totales.setdefault(proyecto, [0, 0, 0, 0])
        t[0] += 1 if cubierta else 0
        t[1] += 1
        t[2] += rc
        t[3] += rt
    return totales


def porcentaje(parte, total):
    return f"{100.0 * parte / total:.1f} %" if total else "n/a"


def main():
    ruta = sys.argv[1] if len(sys.argv) > 1 else reporte_mas_reciente()
    if not ruta or not os.path.exists(ruta):
        print('No se encontro coverage.cobertura.xml. Ejecute: dotnet test Logistica.slnx --collect:"XPlat Code Coverage"')
        return 1
    totales = resumir(ruta)
    print(f"Reporte: {os.path.relpath(ruta, RAIZ)}\n")
    print("| proyecto | lineas | % lineas | ramas | % ramas |")
    print("|---|---:|---:|---:|---:|")
    suma = [0, 0, 0, 0]
    for proyecto in sorted(totales):
        lc, lt, rc, rt = totales[proyecto]
        suma = [a + b for a, b in zip(suma, totales[proyecto])]
        print(f"| {proyecto} | {lc}/{lt} | {porcentaje(lc, lt)} | {rc}/{rt} | {porcentaje(rc, rt)} |")
    lc, lt, rc, rt = suma
    print(f"| **Total** | {lc}/{lt} | **{porcentaje(lc, lt)}** | {rc}/{rt} | **{porcentaje(rc, rt)}** |")
    return 0


if __name__ == "__main__":
    sys.exit(main())
