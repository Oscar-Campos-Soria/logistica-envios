#!/usr/bin/env python3
"""Verifica que exista cada archivo o carpeta que cita README.md. Sin dependencias externas.

Revisa:
  1. destinos de enlaces e imagenes Markdown locales: [texto](ruta) y ![alt](ruta);
  2. rutas entre comillas invertidas que terminan en una extension conocida o en '/': se buscan desde la raiz del
     repositorio, desde src/Logistica.Estructuras/ (la tabla de estructuras usa rutas relativas a esa carpeta) y, si
     es un nombre sin carpeta, en cualquier parte del repositorio;
  3. el arbol de carpetas (bloque que empieza con 'logistica-envios/'): cada carpeta y archivo, y las subcarpetas que
     se listan despues de cada proyecto de src/ y tests/.

Uso: python3 scripts/verificar_readme.py [README.md]
Codigo de salida: 0 si todo existe, 1 si falta algo.
"""

import os
import re
import sys

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
EXTENSIONES = (".cs", ".py", ".md", ".yml", ".txt", ".props", ".targets", ".slnx", ".png", ".csv", ".csproj", ".json")
BASES = ("", os.path.join("src", "Logistica.Estructuras"))
IGNORAR = {"bin", "obj", ".git", "TestResults"}


def todos_los_nombres():
    nombres = set()
    for carpeta, subcarpetas, archivos in os.walk(RAIZ):
        subcarpetas[:] = [s for s in subcarpetas if s not in IGNORAR]
        nombres.update(archivos)
    return nombres


def existe(ruta, nombres):
    ruta = ruta.rstrip("/")
    if any(os.path.exists(os.path.join(RAIZ, base, ruta)) for base in BASES):
        return True
    return "/" not in ruta and ruta in nombres


def rutas_de_enlaces(texto):
    for destino in re.findall(r"!?\[[^\]]*\]\(([^)\s]+)\)", texto):
        if not re.match(r"^(https?:|#|mailto:)", destino):
            yield destino, "enlace"


def rutas_entre_comillas(texto):
    sin_bloques = re.sub(r"```.*?```", "", texto, flags=re.S)
    for token in re.findall(r"`([^`\s]+)`", sin_bloques):
        if token.endswith(EXTENSIONES) or (token.endswith("/") and len(token) > 1):
            yield token, "codigo"


def rutas_del_arbol(texto):
    bloque = re.search(r"```\n(logistica-envios/\n.*?)```", texto, flags=re.S)
    if not bloque:
        return
    pila = []  # carpetas abiertas por nivel
    for linea in bloque.group(1).splitlines()[1:]:
        m = re.match(r"^((?:│   |    )*)(?:├── |└── )?(.*)$", linea)
        nivel = len(m.group(1)) // 4
        contenido = m.group(2)
        partes = re.split(r"\s{2,}", contenido.strip(), maxsplit=1)
        nombre, descripcion = partes[0], (partes[1] if len(partes) > 1 else "")
        pila = pila[:nivel]
        prefijo = "/".join(p.rstrip("/") for p in pila)
        tokens = contenido.split()
        if len(tokens) > 1 and all("." in t and not t.endswith((",", ":")) for t in tokens):
            # linea de varios archivos sueltos: "AGENTS.md  BannedSymbols.txt  ..."
            for archivo in tokens:
                yield (f"{prefijo}/{archivo}" if prefijo else archivo), "arbol"
            continue
        ruta = f"{prefijo}/{nombre}" if prefijo else nombre
        yield ruta, "arbol"
        if nombre.endswith("/"):
            pila.append(nombre)
        if ruta.startswith(("src/Logistica.", "tests/Logistica.")) and descripcion:
            for sub in re.findall(r"([A-Za-z]+)(?:\s*\(([^)]*)\))?", descripcion):
                yield f"{ruta.rstrip('/')}/{sub[0]}", "arbol"
                for interna in re.findall(r"[A-Za-z]+", sub[1]):
                    yield f"{ruta.rstrip('/')}/{sub[0]}/{interna}", "arbol"


def main():
    readme = sys.argv[1] if len(sys.argv) > 1 else os.path.join(RAIZ, "README.md")
    with open(readme, encoding="utf-8") as archivo:
        texto = archivo.read()
    nombres = todos_los_nombres()
    vistas = set()
    faltan = 0
    for origen in (rutas_de_enlaces, rutas_entre_comillas, rutas_del_arbol):
        for ruta, tipo in origen(texto):
            if ruta in vistas:
                continue
            vistas.add(ruta)
            ok = existe(ruta, nombres)
            faltan += 0 if ok else 1
            print(f"{'OK   ' if ok else 'FALTA'} [{tipo}] {ruta}")
    print(f"\n{len(vistas)} rutas revisadas, {faltan} faltantes.")
    return 1 if faltan else 0


if __name__ == "__main__":
    sys.exit(main())
