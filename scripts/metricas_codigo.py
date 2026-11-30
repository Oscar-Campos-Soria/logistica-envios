#!/usr/bin/env python3
"""Metricas de Clean Code para src/**/*.cs, sin dependencias externas.

Reporta:
  - metodos (y constructores) de mas de 40 lineas,
  - tipos (clases, structs, records, interfaces) de mas de 400 lineas,
  - metodos con mas de 4 parametros,
  - anidamiento de bloques de control de mas de 3 niveles dentro de un metodo,
  - archivos con mas de un tipo publico de primer nivel.

Analisis heuristico (no es un compilador): elimina comentarios, cadenas y caracteres, y clasifica cada '{' segun el
texto que lo precede (su "encabezado"). Las lineas se cuentan desde el encabezado hasta la llave de cierre, incluyendo
lineas en blanco pero NO los comentarios XML previos.

Uso: python3 scripts/metricas_codigo.py [--sin-detalle]
Codigo de salida: 0 siempre (es un diagnostico, no una compuerta).
"""

import os
import re
import sys

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(RAIZ, "src")

MAX_LINEAS_METODO = 40
MAX_LINEAS_TIPO = 400
MAX_PARAMETROS = 4
MAX_ANIDAMIENTO = 3

CONTROL = ("if", "else", "for", "foreach", "while", "do", "switch", "try", "catch", "finally", "using", "lock", "fixed", "checked", "unchecked")
RE_TIPO = re.compile(r"\b(?:record\s+(?:struct|class)|class|struct|interface|record|enum)\s+([A-Za-z_]\w*)")
RE_METODO = re.compile(r"([A-Za-z_]\w*)\s*(<[^()]*>)?\s*\(([^()]*(\([^()]*\)[^()]*)*)\)\s*(:\s*(base|this)\s*\(.*\))?\s*(where\s.*)?$", re.S)


def limpiar(texto):
    """Reemplaza comentarios, cadenas y caracteres por espacios (conserva los saltos de linea)."""
    salida = []
    i = 0
    n = len(texto)
    while i < n:
        c = texto[i]
        sig = texto[i + 1] if i + 1 < n else ""
        if c == "/" and sig == "/":
            while i < n and texto[i] != "\n":
                i += 1
            continue
        if c == "/" and sig == "*":
            i += 2
            while i < n and not (texto[i] == "*" and i + 1 < n and texto[i + 1] == "/"):
                salida.append("\n" if texto[i] == "\n" else " ")
                i += 1
            i += 2
            continue
        if c == '"' or (c in "$@" and sig in '"$@'):
            # prefijos $ @ $@ @$
            j = i
            verbatim = False
            while j < n and texto[j] in "$@":
                verbatim = verbatim or texto[j] == "@"
                j += 1
            if j >= n or texto[j] != '"':
                salida.append(c)
                i += 1
                continue
            j += 1
            while j < n:
                if not verbatim and texto[j] == "\\":
                    j += 2
                    continue
                if texto[j] == '"':
                    if verbatim and j + 1 < n and texto[j + 1] == '"':
                        j += 2
                        continue
                    break
                j += 1
            segmento = texto[i:j + 1]
            salida.append('""' + "".join("\n" if ch == "\n" else "" for ch in segmento))
            i = j + 1
            continue
        if c == "'":
            j = i + 1
            while j < n and texto[j] != "'":
                j += 2 if texto[j] == "\\" else 1
            salida.append("' '")
            i = j + 1
            continue
        salida.append(c)
        i += 1
    return "".join(salida)


def contar_parametros(lista):
    lista = lista.strip()
    if not lista:
        return 0
    profundidad = 0
    partes = 1
    for ch in lista:
        if ch in "<([":
            profundidad += 1
        elif ch in ">)]":
            profundidad -= 1
        elif ch == "," and profundidad == 0:
            partes += 1
    return partes


def analizar(ruta):
    with open(ruta, encoding="utf-8-sig") as archivo:
        texto = limpiar(archivo.read())
    resultados = {"metodos": [], "tipos": [], "parametros": [], "anidamiento": [], "publicos": []}
    pila = []  # (tipo_bloque, nombre, linea_inicio, profundidad_control)
    encabezado = []
    linea = 1
    inicio_encabezado = 1
    for ch in texto:
        if ch == "\n":
            linea += 1
        if ch == "{":
            cabeza = " ".join("".join(encabezado).split())
            bloque, nombre = clasificar(cabeza)
            control_padre = pila[-1][3] if pila else 0
            dentro_metodo = any(b[0] == "metodo" for b in pila)
            profundidad_control = control_padre + 1 if (bloque == "control" and dentro_metodo) else control_padre
            if bloque == "control" and dentro_metodo and profundidad_control > MAX_ANIDAMIENTO:
                metodo = next(b for b in reversed(pila) if b[0] == "metodo")
                resultados["anidamiento"].append((linea, metodo[1], profundidad_control))
            if bloque == "metodo":
                profundidad_control = 0
                cuantos = contar_parametros(lista_parametros(cabeza))
                if cuantos > MAX_PARAMETROS:
                    resultados["parametros"].append((inicio_encabezado, nombre, cuantos))
            if bloque == "tipo" and not any(b[0] in ("tipo", "metodo") for b in pila) and re.search(r"\bpublic\b", cabeza):
                resultados["publicos"].append((inicio_encabezado, nombre))
            pila.append((bloque, nombre, inicio_encabezado, profundidad_control))
            encabezado = []
            inicio_encabezado = linea
        elif ch == "}":
            if pila:
                bloque, nombre, inicio, _ = pila.pop()
                largo = linea - inicio + 1
                if bloque == "metodo" and largo > MAX_LINEAS_METODO:
                    resultados["metodos"].append((inicio, nombre, largo))
                if bloque == "tipo" and largo > MAX_LINEAS_TIPO:
                    resultados["tipos"].append((inicio, nombre, largo))
            encabezado = []
            inicio_encabezado = linea
        elif ch == ";":
            cabeza = " ".join("".join(encabezado).split())
            # tipos posicionales de una linea (record ... ;) y enums no generan bloque; cuentan como tipo publico
            if not pila or all(b[0] not in ("tipo", "metodo") for b in pila):
                m = RE_TIPO.search(cabeza)
                if m and re.search(r"\bpublic\b", cabeza):
                    resultados["publicos"].append((inicio_encabezado, m.group(1)))
            encabezado = []
            inicio_encabezado = linea
        else:
            if not encabezado and ch.isspace():
                if ch == "\n":
                    inicio_encabezado = linea
                continue
            if not encabezado:
                inicio_encabezado = linea
            encabezado.append(ch)
    return resultados


def clasificar(cabeza):
    if not cabeza:
        return "otro", ""
    m = RE_TIPO.search(cabeza)
    if m and not cabeza.rstrip().endswith(")") or (m and re.match(r"^(\[.*\]\s*)*(public|internal|private|protected|sealed|static|abstract|readonly|partial|file|\s)*(class|struct|interface|record|enum)\b", cabeza)):
        return "tipo", m.group(1)
    if cabeza.startswith("namespace"):
        return "otro", ""
    primera = re.split(r"[\s(]", cabeza, maxsplit=1)[0]
    if primera in CONTROL or cabeza.startswith("else"):
        return "control", primera
    if cabeza.endswith("=>") or cabeza.endswith("=") or cabeza.endswith("new") or cabeza.endswith("]") or cabeza.endswith(","):
        return "otro", ""
    if re.search(r"\b(get|set|init|add|remove)$", cabeza):
        return "otro", ""
    m = RE_METODO.search(cabeza)
    if m and not re.search(r"=\s*[^=>]", cabeza.split("(")[0]):
        return "metodo", nombre_metodo(cabeza)
    return "otro", ""


def nombre_metodo(cabeza):
    """Identificador inmediatamente antes del primer '(' (sin sus argumentos genericos)."""
    antes = cabeza[:cabeza.index("(")].rstrip()
    while antes.endswith(">"):  # quitar <...> balanceado al final
        profundidad = 0
        for k in range(len(antes) - 1, -1, -1):
            profundidad += {">": 1, "<": -1}.get(antes[k], 0)
            if profundidad == 0:
                antes = antes[:k].rstrip()
                break
    m = re.search(r"([A-Za-z_]\w*)$", antes)
    return m.group(1) if m else antes


def lista_parametros(cabeza):
    """Contenido del primer parentesis balanceado (la lista de parametros)."""
    inicio = cabeza.index("(")
    profundidad = 0
    for k in range(inicio, len(cabeza)):
        if cabeza[k] == "(":
            profundidad += 1
        elif cabeza[k] == ")":
            profundidad -= 1
            if profundidad == 0:
                return cabeza[inicio + 1:k]
    return cabeza[inicio + 1:]


def main():
    detalle = "--sin-detalle" not in sys.argv
    totales = {"metodos": [], "tipos": [], "parametros": [], "anidamiento": [], "publicos": []}
    archivos = 0
    for carpeta, _, nombres in os.walk(SRC):
        if os.sep + "bin" in carpeta or os.sep + "obj" in carpeta:
            continue
        for nombre in sorted(nombres):
            if not nombre.endswith(".cs"):
                continue
            archivos += 1
            ruta = os.path.join(carpeta, nombre)
            relativa = os.path.relpath(ruta, RAIZ)
            r = analizar(ruta)
            for clave in ("metodos", "tipos", "parametros", "anidamiento"):
                totales[clave] += [(relativa,) + x for x in r[clave]]
            if len(r["publicos"]) > 1:
                totales["publicos"].append((relativa, len(r["publicos"]), ", ".join(n for _, n in r["publicos"])))

    secciones = [
        ("metodos", f"Metodos de mas de {MAX_LINEAS_METODO} lineas", ("archivo:linea", "metodo", "lineas")),
        ("tipos", f"Tipos de mas de {MAX_LINEAS_TIPO} lineas", ("archivo:linea", "tipo", "lineas")),
        ("parametros", f"Metodos con mas de {MAX_PARAMETROS} parametros", ("archivo:linea", "metodo", "parametros")),
        ("anidamiento", f"Anidamiento de control de mas de {MAX_ANIDAMIENTO} niveles", ("archivo:linea", "metodo", "nivel")),
    ]
    print(f"Archivos analizados: {archivos} (src/**/*.cs)\n")
    print("| regla | hallazgos |")
    print("|---|---:|")
    for clave, titulo, _ in secciones:
        print(f"| {titulo} | {len(totales[clave])} |")
    print(f"| Archivos con mas de un tipo publico | {len(totales['publicos'])} |")
    if not detalle:
        return
    for clave, titulo, columnas in secciones:
        print(f"\n### {titulo}\n")
        if not totales[clave]:
            print("(ninguno)")
            continue
        print(f"| {columnas[0]} | {columnas[1]} | {columnas[2]} |")
        print("|---|---|---:|")
        for archivo, ln, nombre, valor in sorted(totales[clave], key=lambda x: (-x[3], x[0])):
            print(f"| {archivo}:{ln} | {nombre} | {valor} |")
    print("\n### Archivos con mas de un tipo publico\n")
    if not totales["publicos"]:
        print("(ninguno)")
    else:
        print("| archivo | tipos publicos | nombres |")
        print("|---|---:|---|")
        for archivo, cuantos, nombres in sorted(totales["publicos"]):
            print(f"| {archivo} | {cuantos} | {nombres} |")


if __name__ == "__main__":
    main()
