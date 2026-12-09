"""Estandar grafico comun a todas las figuras del documento (orden de trabajo final, seccion 2.1).

- Paleta Okabe-Ito, accesible para daltonismo, con el mismo significado en todas las figuras:
  azul = sistema o almacenes, naranja = Express o alerta, verde = completado o riesgo bajo, rojo = error o riesgo alto,
  gris = inactivo. Cada color tiene un tono claro para rellenos.
- Tipografia Liberation Sans; ningun texto por debajo de 8 pt al tamano final; titulos de nodo de 10 a 11 pt.
- PNG a 300 dpi; las graficas de matplotlib se dibujan al tamano final (ancho maximo de 16 cm), asi el tamano de letra
  del codigo es el impreso. Sin titulo dentro de la imagen: el titulo APA va en el documento.
- Cada figura deja junto a su PNG un archivo .json con el tamano de letra minimo usado; preparar.py y el control de
  figuras calculan con el el tamano impreso real (minimo x ancho en la pagina / ancho natural).
"""

import json
import os

RAIZ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))))
REPORTE = os.path.join(RAIZ, "docs", "reporte")
DIAGRAMAS = os.path.join(REPORTE, "diagramas")
IMAGENES = os.path.join(REPORTE, "img", "generadas")
DPI = 300
ANCHO_MAXIMO_CM = 16.0
FUENTE = "Liberation Sans"
LETRA_MINIMA_PT = 8

AZUL = "#0072B2"
NARANJA = "#E69F00"
VERDE = "#009E73"
ROJO = "#D55E00"
GRIS = "#999999"
CELESTE = "#56B4E9"
PURPURA = "#CC79A7"
AMARILLO = "#F0E442"
NEGRO = "#000000"
AZUL_CLARO = "#D6E8F5"
NARANJA_CLARO = "#FBE7BD"
VERDE_CLARO = "#CCEBE2"
ROJO_CLARO = "#F7D7C4"
GRIS_CLARO = "#EBEBEB"
AMARILLO_CLARO = "#FBF7C8"


def cm(valor):
    """Centimetros a pulgadas (matplotlib)."""
    return valor / 2.54


def matplotlib_estilo():
    """Configura matplotlib con el estandar y devuelve pyplot."""
    import matplotlib

    matplotlib.use("Agg")
    import matplotlib.pyplot as plt

    plt.rcParams.update({
        "font.family": "sans-serif",
        "font.sans-serif": [FUENTE, "DejaVu Sans"],
        "font.size": 9,
        "axes.titlesize": 9,
        "axes.labelsize": 9,
        "xtick.labelsize": 8,
        "ytick.labelsize": 8,
        "legend.fontsize": 8,
        "figure.dpi": DPI,
        "savefig.dpi": DPI,
        "axes.spines.top": False,
        "axes.spines.right": False,
        "axes.prop_cycle": matplotlib.cycler(color=[AZUL, NARANJA, VERDE, ROJO, PURPURA, CELESTE, GRIS]),
    })
    return plt


def guardar_matplotlib(figura, nombre, script, letra_minima=LETRA_MINIMA_PT):
    """Guarda al tamano exacto de la figura (sin recortar: el tamano de letra impreso es el del codigo)."""
    ruta = os.path.join(IMAGENES, nombre)
    os.makedirs(IMAGENES, exist_ok=True)
    figura.savefig(ruta, dpi=DPI)
    ancho_cm = figura.get_figwidth() * 2.54
    registrar(ruta, letra_minima, script, ancho_cm)
    import matplotlib.pyplot as plt

    plt.close(figura)
    return ruta


def registrar(ruta_png, letra_minima, script, ancho_natural_cm=None):
    """Escribe ruta_png + '.json' con los datos de legibilidad de la figura."""
    datos = {"letra_minima_pt": letra_minima, "script": script}
    if ancho_natural_cm is not None:
        datos["ancho_natural_cm"] = round(ancho_natural_cm, 2)
    with open(ruta_png + ".json", "w", encoding="utf-8") as archivo:
        json.dump(datos, archivo, ensure_ascii=False, indent=1)


def dot_cabecera(nombre, rankdir="TB", extra=""):
    """Cabecera DOT con la tipografia y los tamanos del estandar (nodos 10 pt, aristas 9 pt, sin titulo interno)."""
    return (f'digraph "{nombre}" {{\n'
            f'  rankdir={rankdir};\n'
            f'  graph [fontname="{FUENTE}", fontsize=10, nodesep=0.35, ranksep=0.45, pad=0.1{extra}];\n'
            f'  node [fontname="{FUENTE}", fontsize=10, color="{NEGRO}", penwidth=1.1];\n'
            f'  edge [fontname="{FUENTE}", fontsize=9, color="#333333", arrowsize=0.7];\n')


def escribir_dot(nombre, contenido):
    os.makedirs(DIAGRAMAS, exist_ok=True)
    ruta = os.path.join(DIAGRAMAS, nombre)
    with open(ruta, "w", encoding="utf-8") as archivo:
        archivo.write(contenido)
    return ruta


def escribir_elementos(nombre, elementos):
    """Manifiesto de los elementos de codigo que nombra un diagrama (lo comprueba verificar_diagramas.py)."""
    ruta = os.path.join(DIAGRAMAS, nombre + ".elementos.json")
    with open(ruta, "w", encoding="utf-8") as archivo:
        json.dump(elementos, archivo, ensure_ascii=False, indent=1)


def html(texto):
    return texto.replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;").replace('"', "&quot;")


def elipse(x, y, tamano):
    """Elipse de caso de uso (relleno azul claro, borde azul)."""
    from matplotlib.patches import Ellipse

    return Ellipse((x, y), tamano[0], tamano[1], facecolor=AZUL_CLARO, edgecolor=AZUL, linewidth=1.1, zorder=3)


def monigote(ejes, x, y, nombre):
    """Actor UML (monigote) centrado en (x, y) con su nombre debajo; unidades en cm."""
    from matplotlib.patches import Circle

    ejes.add_patch(Circle((x, y + 0.62), 0.16, fill=False, linewidth=1.1, color=NEGRO))
    for (x0, y0), (x1, y1) in (((x, y + 0.46), (x, y + 0.05)), ((x - 0.3, y + 0.33), (x + 0.3, y + 0.33)),
                               ((x, y + 0.05), (x - 0.25, y - 0.33)), ((x, y + 0.05), (x + 0.25, y - 0.33))):
        ejes.plot([x0, x1], [y0, y1], color=NEGRO, linewidth=1.1)
    ejes.text(x, y - 0.45, nombre, ha="center", va="top", fontsize=9, linespacing=1.05, zorder=5,
              bbox={"boxstyle": "square,pad=0.05", "facecolor": "white", "edgecolor": "none"})
