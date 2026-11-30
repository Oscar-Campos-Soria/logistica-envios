#!/usr/bin/env python3
"""Tablas de complejidad tomadas TEXTUALMENTE de los <remarks> de la documentacion XML compilada de Logistica.Estructuras.

Solo operaciones publicas (se verifica contra el codigo fuente) con un <remarks> que mencione tiempo o espacio.
Uso: python3 scripts/reporte/complejidad.py <Logistica.Estructuras.xml> <salida.md>
"""

import html
import os
import re
import sys
import xml.etree.ElementTree as ET

RAIZ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SRC = os.path.join(RAIZ, "src", "Logistica.Estructuras")
PREFIJO = "Logistica.Estructuras."
ESTRUCTURAS = [
    ("Arreglo dinámico", "Lineales.ArregloDinamico`1"),
    ("Lista doblemente enlazada", "Lineales.ListaEnlazada`1"),
    ("Pila enlazada", "Lineales.Pila`1"),
    ("Cola circular", "Lineales.ColaCircular`1"),
    ("Cola enlazada", "Lineales.ColaEnlazada`1"),
    ("Cola de prioridad (montículo binario)", "NoLineales.ColaPrioridad`2"),
    ("Tabla hash", "NoLineales.Hash.TablaHash`2"),
    ("Árbol AVL", "NoLineales.Arboles.ArbolAvl`2"),
    ("Árbol binario de búsqueda (línea base)", "NoLineales.Arboles.ArbolBinarioBusqueda`2"),
    ("Grafo ponderado (lista de adyacencia)", "NoLineales.Grafos.GrafoPonderado`1"),
    ("Dijkstra", "NoLineales.Grafos.Algoritmos.Dijkstra"),
    ("Búsqueda secuencial", "Busqueda.BusquedaSecuencial"),
    ("Búsqueda binaria", "Busqueda.BusquedaBinaria"),
    ("QuickSort", "Ordenamiento.QuickSort"),
    ("MergeSort", "Ordenamiento.MergeSort"),
    ("HeapSort", "Ordenamiento.HeapSort"),
    ("InsercionSort", "Ordenamiento.InsercionSort"),
]


def texto(elemento):
    crudo = ET.tostring(elemento, encoding="unicode")
    crudo = re.sub(r'<see cref="[A-Z]:([^"]+)"\s*/>', lambda m: re.sub(r"`\d+|\(.*\)", "", m.group(1)).split(".")[-1], crudo)
    crudo = re.sub(r'<(paramref|typeparamref) name="([^"]+)"\s*/>', r"\2", crudo)
    crudo = re.sub(r"<[^>]+>", " ", crudo)
    return re.sub(r"\s+", " ", html.unescape(crudo)).strip().replace("|", "/")


def es_publico(fuente, nombre):
    if nombre == "#ctor":
        return re.search(r"\bpublic\s+\w+\s*\(", fuente) is not None
    if nombre == "Item":
        return re.search(r"\bpublic\b[^\n;]*\bthis\[", fuente) is not None
    return re.search(r"^\s*public\b[^\n;=]*\b" + re.escape(nombre) + r"\b", fuente, re.M) is not None


def main():
    miembros = ET.parse(sys.argv[1]).getroot().find("members")
    salida = ["<!-- generado por scripts/reporte/complejidad.py a partir de los <remarks> del XML de documentacion: no editar -->", ""]
    for titulo, tipo in ESTRUCTURAS:
        ruta = os.path.join(SRC, *tipo.split("`")[0].split(".")) + ".cs"
        with open(ruta, encoding="utf-8") as archivo:
            fuente = archivo.read()
        filas = []
        vistos = {}
        for m in miembros:
            nombre_completo = m.get("name")
            if not nombre_completo[2:].startswith(PREFIJO + tipo + ".") or nombre_completo[0] not in "MP":
                continue
            resto = nombre_completo[2 + len(PREFIJO + tipo) + 1:]
            if "." in resto.split("(")[0]:
                continue  # miembro de un tipo anidado
            nombre = re.sub(r"``\d+", "", resto.split("(")[0])
            observaciones = m.find("remarks")
            if observaciones is None or not es_publico(fuente, nombre):
                continue
            complejidad = texto(observaciones)
            if not re.search(r"Tiempo|tiempo|espacio|O\(", complejidad):
                continue
            etiqueta = {"#ctor": "constructor", "Item": "indexador [ ]"}.get(nombre, nombre)
            vistos[etiqueta] = vistos.get(etiqueta, 0) + 1
            if vistos[etiqueta] > 1:
                etiqueta = f"{etiqueta} (sobrecarga {vistos[etiqueta]})"
            filas.append((etiqueta, complejidad))
        if not filas:
            continue
        ident = re.sub(r"[^a-z]+", "-", titulo.lower().translate(str.maketrans("áéíóúñ", "aeioun"))).strip("-")
        salida.append("| Operación | Complejidad (texto del código) |")
        salida.append("|-------------|-----------------------------|")
        salida += [f"| `{op}` | {c} |" for op, c in filas]
        relativa = os.path.relpath(ruta, RAIZ)
        salida.append(f": {titulo}: complejidad por operación (fuente: `{relativa}`). {{#tbl:cx-{ident}}}")
        salida.append("")
    with open(sys.argv[2], "w", encoding="utf-8") as destino:
        destino.write("\n".join(salida) + "\n")
    print(f"  complejidad: {sum(1 for l in salida if l.startswith(': '))} tablas")


if __name__ == "__main__":
    main()
