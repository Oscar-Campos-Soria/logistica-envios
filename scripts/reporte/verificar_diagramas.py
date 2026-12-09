#!/usr/bin/env python3
"""Comprueba que todo lo que nombran los diagramas del documento existe en el codigo.

Lee los manifiestos docs/reporte/diagramas/*.elementos.json que dejan los generadores y verifica contra src/:
  clases / interfaces   un tipo (class, record, struct, interface o enum) con ese nombre
  metodos               "Clase.Metodo": el metodo esta declarado en el archivo del tipo
  propiedades           [Clase, Propiedad]: propiedad o parametro de record del tipo
  campos                [Clase, _campo]: campo declarado en el tipo
  endpoints             "VERBO /ruta": ruta registrada con Map{Get,Post,Put,Delete} (resolviendo MapGroup)
  dependencias          [proyecto, proyecto]: ProjectReference real en el .csproj
  textos                [archivo, texto]: el texto aparece en el archivo
  balance               los flujos del DFD de contexto y los del nivel 1 con entidades externas son los mismos
Ademas comprueba, sin manifiesto: las clases de los diagramas de clases (nodos de clases_*.dot) y que las transiciones
de estados_pedido.dot son exactamente las de la matriz de TransicionesPedido.cs.

Sale con codigo 1 si algo no existe. Uso: python3 scripts/reporte/verificar_diagramas.py
"""

import glob
import json
import os
import re
import sys

RAIZ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
DIAGRAMAS = os.path.join(RAIZ, "docs", "reporte", "diagramas")
RE_TIPO = re.compile(r"\b(?:record\s+(?:struct|class)|class|record|struct|interface|enum)\s+(\w+)")
RE_GRUPO = re.compile(r'(\w+)\s*=\s*app\.MapGroup\("([^"]+)"\)')
RE_MAPEO = re.compile(r'(\w+)\.Map(Get|Post|Put|Delete)\("([^"]*)"')


def fuentes():
    archivos = {}
    for ruta in glob.glob(os.path.join(RAIZ, "src", "**", "*.cs"), recursive=True):
        if f"{os.sep}obj{os.sep}" in ruta or f"{os.sep}bin{os.sep}" in ruta:
            continue
        with open(ruta, encoding="utf-8") as archivo:
            archivos[ruta] = archivo.read()
    return archivos


def indice_tipos(archivos):
    tipos = {}
    for ruta, texto in archivos.items():
        for nombre in RE_TIPO.findall(texto):
            tipos.setdefault(nombre, []).append(ruta)
    return tipos


def endpoints(archivos):
    rutas = set()
    for ruta, texto in archivos.items():
        if f"{os.sep}Logistica.Web{os.sep}" not in ruta:
            continue
        grupos = dict(RE_GRUPO.findall(texto))
        for variable, verbo, camino in RE_MAPEO.findall(texto):
            prefijo = grupos.get(variable, "")
            completo = (prefijo + ("" if camino == "/" else camino)).rstrip("/") or "/"
            rutas.add(f"{verbo.upper()} {completo}")
    return rutas


def declarado(textos, patron):
    return any(re.search(patron, t, re.M) for t in textos)


def verificar(manifiesto, archivos, tipos, rutas, faltas):
    def de_tipo(clase):
        return [archivos[r] for r in tipos.get(clase, [])]

    total = 0
    for clase in manifiesto.get("clases", []) + manifiesto.get("interfaces", []):
        total += 1
        if clase not in tipos:
            faltas.append(f"tipo {clase}")
    for metodo in manifiesto.get("metodos", []):
        total += 1
        clase, nombre = metodo.split(".")
        textos = de_tipo(clase)
        # declaracion: un tipo de retorno (o modificador) antes del nombre y el parentesis despues
        if not textos or not declarado(textos, r"^\s*[\w<>\[\],?.() ]*[\w>\]?)]\s+" + re.escape(nombre) + r"\s*(<[^>]*>)?\s*\("):
            faltas.append(f"metodo {metodo}")
    for clase, propiedad in manifiesto.get("propiedades", []):
        total += 1
        textos = de_tipo(clase)
        if not textos or not declarado(textos, r"\b" + re.escape(propiedad) + r"\b\s*(\{|=>|[,)])"):
            faltas.append(f"propiedad {clase}.{propiedad}")
    for clase, campo in manifiesto.get("campos", []):
        total += 1
        textos = de_tipo(clase)
        if not textos or not declarado(textos, r"^\s*private[^(]*\s" + re.escape(campo) + r"\s*[=;]"):
            faltas.append(f"campo {clase}.{campo}")
    for endpoint in manifiesto.get("endpoints", []):
        total += 1
        if endpoint not in rutas:
            faltas.append(f"endpoint {endpoint}")
    for origen, destino in manifiesto.get("dependencias", []):
        total += 1
        csproj = glob.glob(os.path.join(RAIZ, "*", origen, origen + ".csproj"))
        if not csproj or f"{destino}.csproj" not in open(csproj[0], encoding="utf-8").read():
            faltas.append(f"dependencia {origen} -> {destino}")
    for ruta, texto in manifiesto.get("textos", []):
        total += 1
        completa = os.path.join(RAIZ, ruta)
        if not os.path.exists(completa) or texto not in open(completa, encoding="utf-8").read():
            faltas.append(f"texto '{texto}' en {ruta}")
    if "balance" in manifiesto:
        total += 1
        if sorted(map(tuple, manifiesto["balance"]["nivel0"])) != sorted(map(tuple, manifiesto["balance"]["nivel1"])):
            faltas.append("balance del DFD: los flujos externos del nivel 1 no son los del contexto")
    return total


def clases_de_diagramas(tipos, faltas):
    total = 0
    for ruta in glob.glob(os.path.join(DIAGRAMAS, "clases_*.dot")):
        with open(ruta, encoding="utf-8") as archivo:
            for nombre in re.findall(r'^\s*"(\w+)" \[label=', archivo.read(), re.M):
                total += 1
                if nombre not in tipos:
                    faltas.append(f"tipo {nombre} ({os.path.basename(ruta)})")
    return total


def transiciones(archivos, faltas):
    codigo = next(t for r, t in archivos.items() if r.endswith("TransicionesPedido.cs"))
    matriz = set(re.findall(r"Permitir\(m, EstadoPedido\.(\w+), EstadoPedido\.(\w+)\)", codigo))
    with open(os.path.join(DIAGRAMAS, "estados_pedido.dot"), encoding="utf-8") as archivo:
        dibujo = set(re.findall(r'^\s*"(\w+)" -> "(\w+)" \[label=', archivo.read(), re.M))
    for a, b in sorted(matriz ^ dibujo):
        faltas.append(f"transicion {a} -> {b} ({'falta en el diagrama' if (a, b) in matriz else 'no existe en el codigo'})")
    estados = set(re.findall(r"^\s*(\w+)\s*(?:=\s*\d+)?\s*,?\s*$", re.search(r"enum EstadoPedido\s*\{([^}]*)\}",
                                                                 next(t for r, t in archivos.items() if r.endswith("EstadoPedido.cs"))).group(1), re.M))
    for a, b in dibujo:
        for estado in (a, b):
            if estado not in estados:
                faltas.append(f"estado {estado}")
    return len(matriz) + len(estados)


def main():
    archivos = fuentes()
    tipos = indice_tipos(archivos)
    rutas = endpoints(archivos)
    faltas, total = [], 0
    manifiestos = sorted(glob.glob(os.path.join(DIAGRAMAS, "*.elementos.json")))
    for ruta in manifiestos:
        with open(ruta, encoding="utf-8") as archivo:
            antes = len(faltas)
            total += verificar(json.load(archivo), archivos, tipos, rutas, faltas)
            for k in range(antes, len(faltas)):
                faltas[k] += f" ({os.path.basename(ruta).replace('.elementos.json', '')})"
    total += clases_de_diagramas(tipos, faltas)
    total += transiciones(archivos, faltas)
    for falta in faltas:
        print(f"  FALTA {falta}")
    print(f"  diagramas verificados: {len(manifiestos)} manifiestos, {total} elementos comprobados contra el código, {len(faltas)} faltantes")
    sys.exit(1 if faltas else 0)


if __name__ == "__main__":
    main()
