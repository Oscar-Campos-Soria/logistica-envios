#!/usr/bin/env python3
"""Comprueba que todo lo que citan los datos del reporte existe de verdad:

  - docs/reporte/datos/requerimientos.json (RF y RNF), riesgos.json, casos_prueba.json y anexo_cumplimiento.json;
  - archivos (rutas relativas a la raiz del repositorio);
  - pruebas: "Clase.Metodo" (o solo "Metodo"), buscadas en tests/**/*.cs como metodos publicos de esa clase;
  - endpoints: "METODO /ruta", tal como se registran en src/Logistica.Web/Api (MapGroup + MapGet/MapPost);
  - commits: existen en el historial de git.

Sale con codigo 1 y la lista de faltantes si algo no existe (el generador del reporte se detiene).
Uso: python3 scripts/reporte/verificar_trazabilidad.py
"""

import glob
import json
import os
import re
import subprocess
import sys

RAIZ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
DATOS = os.path.join(RAIZ, "docs", "reporte", "datos")
RE_CLASE = re.compile(r"\bclass\s+(\w+)")
RE_METODO = re.compile(r"public\s+(?:async\s+Task|void)\s+(\w+)\s*\(")
RE_GRUPO = re.compile(r"(\w+)\s*=\s*app\.MapGroup\(\"([^\"]+)\"\)")
RE_MAPA = re.compile(r"(\w+)\.Map(Get|Post|Put|Delete)\(\"([^\"]+)\"")


def clases_por_posicion(texto):
    """Para cada metodo publico, la clase que lo contiene directamente (la mas interna abierta), siguiendo las llaves."""
    pila, pendiente, profundidad, resultado = [], None, 0, []
    eventos = sorted([(m.start(), "clase", m.group(1)) for m in RE_CLASE.finditer(texto)]
                     + [(m.start(), "metodo", m.group(1)) for m in RE_METODO.finditer(texto)]
                     + [(i, c, None) for i, c in enumerate(texto) if c in "{}"])
    for _, tipo, nombre in eventos:
        if tipo == "clase":
            pendiente = nombre
        elif tipo == "{":
            profundidad += 1
            if pendiente:
                pila.append((pendiente, profundidad))
                pendiente = None
        elif tipo == "}":
            if pila and pila[-1][1] == profundidad:
                pila.pop()
            profundidad -= 1
        elif tipo == "metodo" and pila:
            resultado.append((nombre, pila[-1][0]))
    return resultado


def indice_pruebas():
    """metodo -> conjunto de clases de prueba que lo declaran (la clase que lo contiene directamente)."""
    indice = {}
    for ruta in glob.glob(os.path.join(RAIZ, "tests", "**", "*.cs"), recursive=True):
        if f"{os.sep}bin{os.sep}" in ruta or f"{os.sep}obj{os.sep}" in ruta:
            continue
        with open(ruta, encoding="utf-8") as archivo:
            texto = archivo.read()
        for metodo, clase in clases_por_posicion(texto):
            indice.setdefault(metodo, set()).add(clase)
    return indice


def endpoints():
    rutas = set()
    for ruta in glob.glob(os.path.join(RAIZ, "src", "Logistica.Web", "Api", "*.cs")):
        with open(ruta, encoding="utf-8") as archivo:
            texto = archivo.read()
        grupos = dict(RE_GRUPO.findall(texto))
        for receptor, verbo, plantilla in RE_MAPA.findall(texto):
            completa = (grupos.get(receptor, "") + plantilla).rstrip("/") if receptor in grupos else plantilla
            rutas.add(f"{verbo.upper()} {completa.rstrip('/') or '/'}")
    return rutas


def existe_commit(corto):
    return subprocess.run(["git", "cat-file", "-e", f"{corto}^{{commit}}"], cwd=RAIZ, capture_output=True).returncode == 0


def revisar(origen, elemento, indice, rutas, faltantes, conteo):
    ident = elemento.get("id", "?")
    for archivo in elemento.get("archivos", []):
        conteo["archivos"] += 1
        if not os.path.exists(os.path.join(RAIZ, archivo)):
            faltantes.append(f"{origen} {ident}: archivo {archivo}")
    pruebas = elemento.get("pruebas", []) + ([elemento["prueba"]] if "prueba" in elemento else [])
    for prueba in pruebas:
        conteo["pruebas"] += 1
        clase, _, metodo = prueba.rpartition(".")
        if metodo not in indice or (clase and clase not in indice[metodo]):
            faltantes.append(f"{origen} {ident}: prueba {prueba}")
    for endpoint in elemento.get("endpoints", []):
        conteo["endpoints"] += 1
        if endpoint not in rutas:
            faltantes.append(f"{origen} {ident}: endpoint {endpoint}")
    for commit in elemento.get("commits", []):
        conteo["commits"] += 1
        if not existe_commit(commit):
            faltantes.append(f"{origen} {ident}: commit {commit}")


def main():
    indice, rutas = indice_pruebas(), endpoints()
    faltantes, conteo = [], {"archivos": 0, "pruebas": 0, "endpoints": 0, "commits": 0}
    fuentes = (("requerimientos.json", ("funcionales", "no_funcionales")), ("riesgos.json", ("riesgos",)), ("casos_prueba.json", ("casos",)),
                ("anexo_cumplimiento.json", ("elementos",)))
    elementos = 0
    for nombre, claves in fuentes:
        with open(os.path.join(DATOS, nombre), encoding="utf-8") as archivo:
            datos = json.load(archivo)
        for clave in claves:
            for elemento in datos[clave]:
                elementos += 1
                revisar(nombre, elemento, indice, rutas, faltantes, conteo)
    print(f"  trazabilidad: {elementos} elementos; {conteo['archivos']} archivos, {conteo['pruebas']} pruebas, "
          f"{conteo['endpoints']} endpoints y {conteo['commits']} commits citados; {len(rutas)} endpoints en la API")
    if faltantes:
        for f in faltantes:
            print(f"  FALTA {f}")
        sys.exit(1)
    print("  todo lo citado existe")


if __name__ == "__main__":
    main()
