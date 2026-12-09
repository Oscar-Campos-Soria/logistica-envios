#!/usr/bin/env python3
"""Arma el Markdown final del reporte: portada (metadatos) desde datos.json, secciones en orden, inclusiones y
numeracion de figuras y tablas.

Convenciones en las secciones (docs/reporte/secciones/NN-nombre.md):
  - figura:      ![Titulo de la figura](img/archivo.png){#fig:id width=15cm nota="Fuente..."} -> APA 7: etiqueta y titulo arriba, nota abajo
  - tabla:       linea despues de la tabla:  : Titulo. {#tbl:id nota="..."} (o "(fuente: ...)" en el titulo) -> APA 7
  - referencias: @fig:id -> "Figura N", @tbl:id -> "Tabla N" (un id desconocido es error).
  - inclusion:   <!-- incluir: generado/complejidad.md -->  (ruta relativa a docs/reporte)
Uso: python3 scripts/reporte/preparar.py <docs/reporte> <logo.png> <salida.md>
"""

import glob
import json
import os
import re
import sys

RE_FIGURA = re.compile(r"!\[([^\]]*)\]\(([^)\s]+)\)\{#fig:([\w-]+)([^}]*)\}")
RE_TABLA = re.compile(r"^: (.*?)[ \t]*\{#tbl:([\w-]+)([^}]*)\}[ \t]*$", re.M)
RE_NOTA = re.compile(r'\s*nota="([^"]*)"')
RE_FUENTE = re.compile(r"\s*\((?:fuente|Fuente):\s*([^)]*)\)")
RAIZ_REPORTE = "."
ANCHO_MAXIMO_CM = 16.0
ANCHO_HORIZONTAL_CM = 23.9  # ancho util de una pagina carta horizontal con margenes de 2 cm
SECCIONES_HORIZONTALES = [0]
ANCHOS_IMPRESOS = {}  # ruta de figura -> ancho impreso (cm); lo usa el control de figuras
MARGENES = '<w:pgMar w:top="1418" w:right="1418" w:bottom="1418" w:left="1418" w:header="709" w:footer="709" w:gutter="0"/>'
MARGENES_HORIZONTAL = '<w:pgMar w:top="1134" w:right="1134" w:bottom="1134" w:left="1134" w:header="567" w:footer="567" w:gutter="0"/>'
PIE = '<w:footerReference w:type="default" r:id="rIdPieReporte"/>'


def salto_de_seccion(horizontal, portada=False):
    """Parrafo que TERMINA una seccion (OOXML): sus propiedades son las de la seccion que cierra."""
    tamano = '<w:pgSz w:w="15840" w:h="12240" w:orient="landscape"/>' if horizontal else '<w:pgSz w:w="12240" w:h="15840"/>'
    primera = "<w:titlePg/>" if portada else ""
    return f"\n```{{=openxml}}\n<w:p><w:pPr><w:sectPr>{PIE}{tamano}{MARGENES_HORIZONTAL if horizontal else MARGENES}{primera}</w:sectPr></w:pPr></w:p>\n```\n"
RE_REFERENCIA = re.compile(r"@(fig|tbl):([\w-]+)")
RE_INCLUIR = re.compile(r"^<!-- incluir: (\S+) -->$", re.M)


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


def nota_por_defecto(ruta):
    """Nota APA de una figura segun su origen (si la seccion no la da con nota="...")."""
    nombre = os.path.splitext(os.path.basename(ruta))[0]
    if ruta.startswith("img/benchmark/"):
        return "Elaboración propia con los datos medidos en `benchmark/resultados/` (`scripts/graficar.py`)."
    carpeta = os.path.relpath(os.path.join(RAIZ_REPORTE, "diagramas"), os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))))
    if os.path.exists(os.path.join(RAIZ_REPORTE, "diagramas", nombre + ".puml")):
        return f"Elaboración propia; generada con PlantUML desde `{carpeta}/{nombre}.puml`."
    if os.path.exists(os.path.join(RAIZ_REPORTE, "diagramas", nombre + ".dot")):
        return f"Elaboración propia; generada con Graphviz desde `{carpeta}/{nombre}.dot`."
    return "Elaboración propia."


def bloque_titulo(estilo, etiqueta, titulo):
    titulo = titulo.strip().rstrip(".")
    return f"::: {{custom-style=\"{estilo}\"}}\n**{etiqueta}**\\\n*{titulo}*\n:::\n"


def bloque_nota(nota):
    return f"\n::: {{custom-style=\"Nota de objeto\"}}\n*Nota.* {nota.strip()}\n:::\n"


def separar_nota(titulo, atributos):
    """Devuelve (titulo, nota, atributos sin nota): la nota viene de nota="..." o de "(fuente: ...)" en el titulo."""
    m = RE_NOTA.search(atributos)
    nota = m.group(1) if m else None
    atributos = RE_NOTA.sub("", atributos)
    f = RE_FUENTE.search(titulo)
    if f:
        titulo = RE_FUENTE.sub("", titulo)
        nota = nota or f"Fuente: `{f.group(1).strip()}`."
    return titulo, nota, atributos.strip()


ALTO_VERTICAL_CM = 20.5     # alto maximo de una figura en pagina vertical (deja lugar al titulo y la nota APA)
ALTO_HORIZONTAL_CM = 15.6   # idem en pagina horizontal (margenes de 2 cm)
LETRA_MINIMA_PT = 8.0


def medidas(ruta):
    """Ancho natural (cm), alto natural (cm) y letra minima (pt) de la figura: lo registrado por su generador en el .json
    junto al PNG o, si no hay, el PNG a 300 dpi con letra desconocida (se supone legible)."""
    completa = os.path.join(RAIZ_REPORTE, ruta)
    with open(completa, "rb") as archivo:
        cabecera = archivo.read(24)
    ancho = int.from_bytes(cabecera[16:20], "big") / 300 * 2.54
    alto = int.from_bytes(cabecera[20:24], "big") / 300 * 2.54
    letra = None
    if os.path.exists(completa + ".json"):
        with open(completa + ".json", encoding="utf-8") as archivo:
            datos = json.load(archivo)
        if "ancho_natural_cm" in datos:
            alto *= datos["ancho_natural_cm"] / ancho
            ancho = datos["ancho_natural_cm"]
        letra = datos.get("letra_minima_pt")
    return ancho, alto, letra


def ancho_natural_cm(ruta):
    return medidas(ruta)[0]


def colocacion(ruta):
    """Decide pagina (vertical u horizontal) y ancho impreso de una figura sin width explicito.

    Se prefiere la pagina vertical; la figura se reduce solo si su letra minima impresa sigue en 8 pt o mas. Si no, va
    sola en una pagina horizontal (22.9 x 14.2 cm utiles), reducida tambien solo lo que permita esa misma regla."""
    ancho, alto, letra = medidas(ruta)
    vertical = min(ANCHO_MAXIMO_CM, ancho, ALTO_VERTICAL_CM * ancho / alto)
    if letra is None or vertical >= ancho - 0.05 or letra * vertical / ancho >= LETRA_MINIMA_PT:
        return False, vertical
    horizontal = min(ANCHO_HORIZONTAL_CM, ancho, ALTO_HORIZONTAL_CM * ancho / alto)
    return (True, horizontal) if horizontal > vertical + 0.05 else (False, vertical)


def figura_apa(m, numero):
    """Figura en formato APA 7. Si no cabe en la pagina vertical con letra de 8 pt o mas (sin width explicito), va sola en
    una pagina horizontal para no reducirla hasta volver ilegible el texto."""
    titulo, nota, atributos = separar_nota(m.group(1), m.group(4))
    horizontal = False
    if "width=" not in atributos:
        horizontal, ancho = colocacion(m.group(2))
        atributos = f"{atributos} width={ancho:.2f}cm".strip()
        ANCHOS_IMPRESOS[m.group(2)] = round(ancho, 2)
    bloque = (bloque_titulo("Titulo de figura", f"Figura {numero}", titulo)
              + f"\n::: {{custom-style=\"Figure\"}}\n![]({m.group(2)}){{{atributos}}}\n:::\n"
              + bloque_nota(nota or nota_por_defecto(m.group(2))))
    if not horizontal:
        return bloque
    SECCIONES_HORIZONTALES[0] += 1
    return salto_de_seccion(False, portada=SECCIONES_HORIZONTALES[0] == 1) + bloque + salto_de_seccion(True)


def tablas_apa(texto, numeros):
    """Cada pie ': titulo {#tbl:id}' que sigue a una tabla se convierte en titulo APA arriba de la tabla y nota abajo."""
    lineas = texto.split("\n")
    salida = []
    for linea in lineas:
        m = RE_TABLA.match(linea)
        if not m:
            salida.append(linea)
            continue
        titulo, nota, _ = separar_nota(m.group(1), m.group(3))
        k = len(salida) - 1
        while k >= 0 and not salida[k].strip():
            k -= 1
        fin = k
        while k >= 0 and salida[k].lstrip().startswith("|"):
            k -= 1
        if fin == k:
            raise SystemExit(f"El pie de la tabla tbl:{m.group(2)} no sigue a una tabla")
        salida.insert(k + 1, bloque_titulo("Titulo de tabla", f"Tabla {numeros[('tbl', m.group(2))]}", titulo))
        salida.append(bloque_nota(nota or "Elaboración propia."))
    return "\n".join(salida)


def numerar(texto):
    numeros = {}
    for clase, patron in (("fig", RE_FIGURA), ("tbl", RE_TABLA)):
        for i, m in enumerate(patron.finditer(texto), start=1):
            ident = m.group(3) if clase == "fig" else m.group(2)
            if (clase, ident) in numeros:
                raise SystemExit(f"Identificador repetido: {clase}:{ident}")
            numeros[(clase, ident)] = i
    texto = RE_FIGURA.sub(lambda m: figura_apa(m, numeros[("fig", m.group(3))]), texto)
    texto = tablas_apa(texto, numeros)

    def referencia(m):
        clave = (m.group(1), m.group(2))
        if clave not in numeros:
            raise SystemExit(f"Referencia a un identificador inexistente: @{m.group(1)}:{m.group(2)}")
        return ("Figura " if m.group(1) == "fig" else "Tabla ") + str(numeros[clave])

    texto = RE_REFERENCIA.sub(referencia, texto)
    figuras = sum(1 for c, _ in numeros if c == "fig")
    return texto, figuras, len(numeros) - figuras


INDICES = """::: {custom-style="Titulo de indice"}
Índice de figuras
:::

@@INDICE_FIGURAS@@

::: {custom-style="Titulo de indice"}
Índice de tablas
:::

@@INDICE_TABLAS@@
"""


def main():
    global RAIZ_REPORTE
    raiz, logo, salida = sys.argv[1], sys.argv[2], sys.argv[3]
    RAIZ_REPORTE = raiz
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
    cuerpo = listas_holgadas(cuerpo)
    cuerpo, figuras, tablas = numerar(cuerpo)
    with open(salida, "w", encoding="utf-8") as archivo:
        archivo.write(portada(datos, logo) + "\n" + INDICES + "\n" + cuerpo)
    # Ancho impreso de cada figura: control_figuras.py calcula con el la letra minima impresa.
    os.makedirs(os.path.join(raiz, "revision"), exist_ok=True)
    with open(os.path.join(raiz, "revision", "anchos_impresos.json"), "w", encoding="utf-8") as archivo:
        json.dump(ANCHOS_IMPRESOS, archivo, ensure_ascii=False, indent=1)
    print(f"  secciones: {len(partes)}, figuras: {figuras} ({SECCIONES_HORIZONTALES[0]} en pagina horizontal), tablas: {tablas}")


if __name__ == "__main__":
    main()
