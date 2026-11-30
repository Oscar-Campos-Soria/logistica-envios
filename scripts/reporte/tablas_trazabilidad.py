#!/usr/bin/env python3
"""Tablas de las secciones 07 (requerimientos) y 09 (casos de prueba) desde docs/reporte/datos/*.json.

Escribe en docs/reporte/generado/: requerimientos_rf.md, trazabilidad_rf.md, requerimientos_rnf.md y casos_prueba.md.
El "resultado obtenido" de cada caso sale de docs/reporte/fuentes/resultados_pruebas.tsv (nombre completo <TAB> resultado),
que se produce desde el TRX de dotnet test:

  python3 scripts/reporte/tablas_trazabilidad.py --desde-trx <archivo.trx>   # actualiza resultados_pruebas.tsv
  python3 scripts/reporte/tablas_trazabilidad.py                             # escribe las tablas
"""

import glob
import json
import os
import re
import sys
import xml.etree.ElementTree as ET

RAIZ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
R = os.path.join(RAIZ, "docs", "reporte")
TSV = os.path.join(R, "fuentes", "resultados_pruebas.tsv")
CABECERA = "<!-- Generado por scripts/reporte/tablas_trazabilidad.py desde docs/reporte/datos. No editar a mano. -->\n\n"


def desde_trx(ruta):
    raiz = ET.parse(ruta).getroot()
    resultados = [(e.get("testName"), e.get("outcome")) for e in raiz.iter() if e.tag.endswith("UnitTestResult")]
    with open(TSV, "w", encoding="utf-8") as archivo:
        for nombre, resultado in sorted(resultados):
            archivo.write(f"{nombre}\t{resultado}\n")
    aprobadas = sum(1 for _, r in resultados if r == "Passed")
    print(f"  resultados de pruebas: {len(resultados)} ejecutadas, {aprobadas} correctas -> docs/reporte/fuentes/resultados_pruebas.tsv")


def resultados():
    if not os.path.exists(TSV):
        return []
    with open(TSV, encoding="utf-8") as archivo:
        return [tuple(linea.rstrip("\n").split("\t", 1)) for linea in archivo if "\t" in linea]


def derivadas():
    """clase base -> clases de prueba que heredan de ella (las pruebas de una base abstracta corren en sus derivadas)."""
    mapa = {}
    for ruta in glob.glob(os.path.join(RAIZ, "tests", "**", "*.cs"), recursive=True):
        with open(ruta, encoding="utf-8") as archivo:
            for hija, base in re.findall(r"class\s+(\w+)\s*:\s*(\w+)", archivo.read()):
                mapa.setdefault(base, []).append(hija)
    return mapa


DERIVADAS = derivadas()


def obtenido(prueba, filas):
    """Resultado real: todas las ejecuciones (casos de una Theory, o de las clases derivadas si la clase es una base
    abstracta) cuyo nombre termina en .Clase.Metodo."""
    clase, _, metodo = prueba.rpartition(".")
    sufijos = ["." + prueba] + [f".{hija}.{metodo}" for hija in DERIVADAS.get(clase, [])]
    casos = [r for n, r in filas if n.split("(", 1)[0].endswith(tuple(sufijos))]
    if not casos:
        return "Sin ejecutar en esta generación"
    correctas = sum(1 for r in casos if r == "Passed")
    detalle = f" ({correctas} de {len(casos)} casos)" if len(casos) > 1 else ""
    return ("Correcta" if correctas == len(casos) else "FALLIDA") + detalle


def separador(*pesos, derecha=()):
    """Linea separadora de tabla: con --columns pequeno, pandoc toma el ancho relativo de cada columna de sus guiones."""
    return "|" + "|".join("-" * (p - 1) + (":" if i in derecha else "-") for i, p in enumerate(pesos)) + "|"


def codigo(lista):
    return "; ".join(f"`{x}`" for x in lista) if lista else "—"


def celda(texto):
    return texto.replace("|", "\\|")


def tablas_rf(rf):
    catalogo = ["| ID | Requerimiento | Prioridad | Criterio de aceptación |", separador(10, 43, 9, 38)]
    traza = ["| ID | Interfaz (consola y web) | Archivos | Pruebas | Endpoints |", separador(10, 20, 22, 30, 18)]
    for r in rf:
        catalogo.append(f"| {r['id']} | **{r['titulo']}.** {celda(r['descripcion'])} | {r['prioridad']} | {celda(r['criterio'])} |")
        traza.append(f"| {r['id']} | {celda(r['interfaz'])} | {codigo(r['archivos'])} | {codigo(r['pruebas'])} | {codigo(r['endpoints'])} |")
    return (CABECERA + "\n".join(catalogo) + "\n\n: Requerimientos funcionales con prioridad MoSCoW y criterio de aceptación. {#tbl:rf}\n",
            CABECERA + "\n".join(traza) + "\n\n: Trazabilidad de los requerimientos funcionales a interfaz, código, pruebas y endpoints. {#tbl:rf-traza}\n")


def tabla_rnf(rnf):
    filas = ["| ID | Categoría | Requerimiento y meta medible | Valor actual | Evidencia |", separador(10, 12, 31, 20, 27)]
    for r in rnf:
        evidencia = codigo(r["archivos"] + r["pruebas"])
        filas.append(f"| {r['id']} | {r['categoria']} | **{r['titulo']}.** {celda(r['meta'])} | {celda(r['medido'])} <!-- fuente: {r['fuente']} --> | {evidencia} |")
    return CABECERA + "\n".join(filas) + "\n\n: Requerimientos no funcionales con meta medible y evidencia. {#tbl:rnf}\n"


def tabla_casos(casos, filas):
    tabla = ["| ID | Tipo | Objetivo | Entrada | Resultado esperado | Resultado obtenido | Prueba que lo automatiza |", separador(10, 10, 12, 15, 17, 11, 25)]
    for c in casos:
        tabla.append(f"| {c['id']} | {c['tipo']} | {celda(c['objetivo'])} | {celda(c['entrada'])} | {celda(c['esperado'])} | "
                     f"{obtenido(c['prueba'], filas)} | `{c['prueba']}` |")
    return (CABECERA + "\n".join(tabla) + "\n\n: Casos de prueba representativos; el resultado obtenido es el de la ejecución real "
            "(docs/reporte/fuentes/resultados_pruebas.tsv). {#tbl:casos}\n")


def tabla_anexo(elementos):
    filas = ["| Fase o entregable | Qué se pide | Dónde se cumple (sección, archivo y prueba) | Estado |", separador(16, 28, 42, 14)]
    for e in elementos:
        donde = f"Secciones: {e['secciones']}. Archivos: {codigo(e['archivos'])}."
        if e["pruebas"]:
            donde += f" Pruebas: {codigo(e['pruebas'])}."
        if e["commits"]:
            donde += f" Commits: {codigo(e['commits'])}."
        filas.append(f"| **{e['id']}.** {e['nombre']} | {celda(e['pide'])} | {donde} | {celda(e['estado'])} |")
    return CABECERA + "\n".join(filas) + "\n\n: Cumplimiento de la guía: 7 fases, 3 entregables obligatorios y 5 criterios de la rúbrica. {#tbl:anexo-a}\n"


def main():
    if len(sys.argv) == 3 and sys.argv[1] == "--desde-trx":
        desde_trx(sys.argv[2])
        return
    with open(os.path.join(R, "datos", "requerimientos.json"), encoding="utf-8") as archivo:
        req = json.load(archivo)
    with open(os.path.join(R, "datos", "casos_prueba.json"), encoding="utf-8") as archivo:
        casos = json.load(archivo)["casos"]
    filas = resultados()
    catalogo, traza = tablas_rf(req["funcionales"])
    salidas = {"requerimientos_rf.md": catalogo, "trazabilidad_rf.md": traza, "requerimientos_rnf.md": tabla_rnf(req["no_funcionales"]),
               "casos_prueba.md": tabla_casos(casos, filas)}
    with open(os.path.join(R, "datos", "anexo_cumplimiento.json"), encoding="utf-8") as archivo:
        salidas["anexo_cumplimiento.md"] = tabla_anexo(json.load(archivo)["elementos"])
    for nombre, texto in salidas.items():
        with open(os.path.join(R, "generado", nombre), "w", encoding="utf-8") as archivo:
            archivo.write(texto)
    sin = sum(1 for c in casos if obtenido(c["prueba"], filas).startswith("Sin"))
    fallidas = sum(1 for c in casos if obtenido(c["prueba"], filas).startswith("FALLIDA"))
    print(f"  requerimientos: {len(req['funcionales'])} RF y {len(req['no_funcionales'])} RNF; casos de prueba: {len(casos)} "
          f"({fallidas} fallidos, {sin} sin resultado)")
    if sin:
        print("  AVISO: hay casos sin resultado; genere con --con-pruebas")


if __name__ == "__main__":
    main()
