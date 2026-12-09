#!/usr/bin/env python3
"""Ajusta los anchos relativos de las columnas de las tablas markdown escritas a mano en docs/amsi/secciones/.

pandoc toma el ancho relativo de cada columna del numero de guiones de la fila separadora. Con separadores iguales
(|---|---|) todas las columnas miden lo mismo y las palabras largas se cortan a la mitad. Este script reescribe cada
separador con un ancho proporcional a la palabra mas larga y al largo medio de las celdas de su columna, conservando la
alineacion (:). Es idempotente.

Uso: python3 scripts/amsi/anchos_tablas.py
"""

import glob
import os
import re

RAIZ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
RE_SEPARADOR = re.compile(r"^\|(\s*:?-+:?\s*\|)+\s*$")


def celdas(linea):
    return [c.strip() for c in linea.strip().strip("|").split("|")]


def ancho(columna):
    textos = [re.sub(r"[*`]", "", t) for t in columna]
    palabra = max((len(p) for t in textos for p in t.split()), default=3)
    medio = sum(len(t) for t in textos) / max(len(textos), 1)
    return max(3, round(max(palabra * 1.1, min(medio, 60) * 0.55)))


def ajustar(lineas):
    salida, k = [], 0
    while k < len(lineas):
        if k + 1 < len(lineas) and lineas[k].startswith("|") and RE_SEPARADOR.match(lineas[k + 1]):
            cuerpo = [lineas[k]]
            j = k + 2
            while j < len(lineas) and lineas[j].startswith("|"):
                cuerpo.append(lineas[j])
                j += 1
            columnas = list(zip(*[celdas(l) for l in cuerpo if len(celdas(l)) == len(celdas(cuerpo[0]))]))
            alineaciones = celdas(lineas[k + 1])
            nuevo = []
            for col, alin in zip(columnas, alineaciones):
                guiones = "-" * ancho(col)
                izquierda = ":" if alin.startswith(":") else ""
                derecha = ":" if alin.endswith(":") else ""
                nuevo.append(izquierda + guiones[len(izquierda) + len(derecha):] + derecha if len(guiones) > 2 else izquierda + "---" + derecha)
            salida += [lineas[k], "|" + "|".join(nuevo) + "|"] + cuerpo[1:]
            k = j
        else:
            salida.append(lineas[k])
            k += 1
    return salida


def main():
    cambiados = 0
    for ruta in sorted(glob.glob(os.path.join(RAIZ, "docs", "amsi", "secciones", "*.md"))):
        lineas = open(ruta, encoding="utf-8").read().split("\n")
        nuevas = ajustar(lineas)
        if nuevas != lineas:
            open(ruta, "w", encoding="utf-8").write("\n".join(nuevas))
            cambiados += 1
    print(f"  anchos de tabla ajustados en {cambiados} archivos")


if __name__ == "__main__":
    main()
