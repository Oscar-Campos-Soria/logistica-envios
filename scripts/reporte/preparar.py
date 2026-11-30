#!/usr/bin/env python3
"""Arma el Markdown final del reporte: portada (metadatos) desde datos.json, secciones en orden, inclusiones y
numeracion de figuras y tablas.

Convenciones en las secciones (docs/reporte/secciones/NN-nombre.md):
  - figura:      ![Pie de la figura.](img/archivo.png){#fig:id width=15cm}
  - tabla:       linea de pie despues de la tabla:  : Pie de la tabla. {#tbl:id}
  - referencias: @fig:id -> "Figura N", @tbl:id -> "Tabla N" (un id desconocido es error).
  - inclusion:   <!-- incluir: generado/complejidad.md -->  (ruta relativa a docs/reporte)
  - video:       {{video_url}} -> enlace de datos.json ("video_url") o "[enlace pendiente]" si esta vacio
Uso: python3 scripts/reporte/preparar.py <docs/reporte> <logo.png> <salida.md>
"""

import glob
import json
import os
import re
import sys

RE_FIGURA = re.compile(r"!\[([^\]]*)\]\(([^)\s]+)\)\{#fig:([\w-]+)([^}]*)\}")
RE_TABLA = re.compile(r"^: (.*?)[ \t]*\{#tbl:([\w-]+)\}[ \t]*$", re.M)
RE_REFERENCIA = re.compile(r"@(fig|tbl):([\w-]+)")
RE_INCLUIR = re.compile(r"^<!-- incluir: (\S+) -->$", re.M)


def texto_video(datos):
    """Enlace del video demostrativo desde datos.json ("video_url"); mientras este vacio, "[enlace pendiente]"."""
    url = datos.get("video_url", "").strip()
    return f"<{url}>" if url else "[enlace pendiente]"


def yaml(texto):
    return json.dumps(texto, ensure_ascii=False)  # una cadena JSON es una cadena YAML valida


def portada(datos, logo):
    return "\n".join([
        "---",
        "title: |",
        f"  ![]({logo}){{width=3.5cm}}\\",
        f"  {datos['institucion']}\\",
        f"  {datos['carrera']}",
        f"subtitle: {yaml(datos['titulo'])}",
        "author:",
        f"  - {yaml(datos['materia'])}",
        f"  - {yaml('Alumno: ' + datos['alumno'] + ' (matrícula ' + datos['matricula'] + ')')}",
        f"  - {yaml('Profesor: ' + datos['profesor'])}",
        f"date: {yaml(datos['lugar'] + ', fecha de entrega: ' + datos['fecha_entrega'])}",
        "toc-title: Índice",
        "lang: es-MX",
        "---",
        "",
    ])


RE_ITEM = re.compile(r"^\s*(?:[-*]|\d+\.)\s")


def listas_holgadas(texto):
    """Separa con una linea en blanco los elementos de lista consecutivos: pandoc usa entonces el estilo del cuerpo
    (Body Text, 12 pt e interlineado 1.5) y no el compacto de las celdas de tabla."""
    salida = []
    en_codigo = False
    en_lista = False
    for linea in texto.split("\n"):
        if linea.lstrip().startswith("```"):
            en_codigo = not en_codigo
        es_item = not en_codigo and RE_ITEM.match(linea) is not None
        if es_item and en_lista and salida and salida[-1].strip():
            salida.append("")
        if es_item:
            en_lista = True
        elif not linea.strip():
            pass
        elif not linea.startswith((" ", "\t")):
            en_lista = False
        salida.append(linea)
    return "\n".join(salida)


def numerar(texto):
    numeros = {}
    for clase, patron in (("fig", RE_FIGURA), ("tbl", RE_TABLA)):
        for i, m in enumerate(patron.finditer(texto), start=1):
            ident = m.group(3) if clase == "fig" else m.group(2)
            if (clase, ident) in numeros:
                raise SystemExit(f"Identificador repetido: {clase}:{ident}")
            numeros[(clase, ident)] = i
    texto = RE_FIGURA.sub(lambda m: f"![Figura {numeros[('fig', m.group(3))]}. {m.group(1)}]({m.group(2)}){{{m.group(4).strip()}}}", texto)
    texto = RE_TABLA.sub(lambda m: f": Tabla {numeros[('tbl', m.group(2))]}. {m.group(1)}", texto)

    def referencia(m):
        clave = (m.group(1), m.group(2))
        if clave not in numeros:
            raise SystemExit(f"Referencia a un identificador inexistente: @{m.group(1)}:{m.group(2)}")
        return ("Figura " if m.group(1) == "fig" else "Tabla ") + str(numeros[clave])

    texto = RE_REFERENCIA.sub(referencia, texto)
    figuras = sum(1 for c, _ in numeros if c == "fig")
    return texto, figuras, len(numeros) - figuras


def main():
    raiz, logo, salida = sys.argv[1], sys.argv[2], sys.argv[3]
    with open(os.path.join(raiz, "datos.json"), encoding="utf-8") as archivo:
        datos = json.load(archivo)
    partes = []
    for ruta in sorted(glob.glob(os.path.join(raiz, "secciones", "[0-9][0-9]-*.md"))):
        with open(ruta, encoding="utf-8") as archivo:
            partes.append(archivo.read().strip() + "\n")
    cuerpo = "\n".join(partes)

    def incluir(m):
        with open(os.path.join(raiz, m.group(1)), encoding="utf-8") as archivo:
            return archivo.read().strip()

    cuerpo = RE_INCLUIR.sub(incluir, cuerpo)
    cuerpo = cuerpo.replace("{{video_url}}", texto_video(datos))
    cuerpo = listas_holgadas(cuerpo)
    cuerpo, figuras, tablas = numerar(cuerpo)
    with open(salida, "w", encoding="utf-8") as archivo:
        archivo.write(portada(datos, logo) + "\n" + cuerpo)
    print(f"  secciones: {len(partes)}, figuras: {figuras}, tablas: {tablas}")


if __name__ == "__main__":
    main()
