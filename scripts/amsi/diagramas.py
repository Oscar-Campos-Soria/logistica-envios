#!/usr/bin/env python3
"""Diagramas del documento de AMSI que no son UML ni DFD:

  Graphviz (docs/amsi/diagramas/*.dot, los renderiza scripts/amsi/renderizar.py):
    arbol_problemas      causas -> problema central -> efectos (seccion 1.1)
    sistema_tgs          el sistema segun la Teoria General de Sistemas (1.2)
    proceso_metodologico etapas del enfoque mixto con sus tecnicas (2.4)
    arbol_decision       regla de asignacion de carga (3.3), verificada contra ServicioAsignacionCarga
    er_chen              modelo entidad-relacion conceptual en notacion de Chen (3.4)
    er_logico            modelo logico en pata de gallo con tipos, PK y FK (3.4)
    mapa_navegacion      mapa de navegacion de la web (3.6), desde las rutas de wwwroot/js/app.js
  matplotlib (docs/amsi/img/generadas/*.png):
    ishikawa (1.1), foda (1.1), pdca (4.5)

Uso: python3 scripts/amsi/diagramas.py
"""

import os
import re
import sys

RAIZ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
sys.path.insert(0, os.path.join(RAIZ, "scripts", "reporte", "diagramas"))
import estilo as e  # noqa: E402

e.IMAGENES = os.path.join(RAIZ, "docs", "amsi", "img", "generadas")
e.DIAGRAMAS = os.path.join(RAIZ, "docs", "amsi", "diagramas")
h = e.html


def caja(nombre, texto, relleno, borde=e.NEGRO, fuente=10, ancho=None, extra=""):
    medida = f", width={ancho}" if ancho else ""
    return (f'  "{nombre}" [shape=box, style="filled,rounded", fillcolor="{relleno}", color="{borde}", fontsize={fuente}'
            f'{medida}, label="{texto}"{extra}];')


# ------------------------------------------------------------------ 1.1 arbol de problemas
EFECTOS = ["Clientes\\ninsatisfechos", "Más costo de\\ncombustible y\\nreentregas",
           "Errores sin\\nrevertir ni\\nrastrear", "Vehículos\\nsubutilizados o\\nsobrecargados"]
PROBLEMA = "Gestión manual e ineficiente de los envíos\\nen la paquetería local (caso simulado)"
CAUSAS = [
    ("Priorización\\nmanual de\\nlos pedidos", ["El orden de\\nsalida depende\\nde la memoria\\ndel despachador"]),
    ("Búsqueda\\nlenta de guías", ["Registro en\\nhojas y listas\\nsin índice"]),
    ("Rutas sin\\noptimizar", ["La ruta se\\nelige por\\ncostumbre"]),
    ("Falta de\\ntrazabilidad y\\nreversibilidad", ["Sin bitácora\\nni forma de\\ndeshacer"]),
    ("Mala\\nasignación\\nde la carga", ["Carga\\nrepartida a ojo,\\nsin capacidades"]),
]


def arbol_problemas():
    l = [e.dot_cabecera("Arbol de problemas", "BT", ", nodesep=0.18, ranksep=0.4")]
    l.append(caja("P", PROBLEMA, e.ROJO_CLARO, e.ROJO, 11, extra=", penwidth=1.6"))
    for k, efecto in enumerate(EFECTOS):
        l.append(caja(f"E{k}", efecto, e.NARANJA_CLARO, e.NARANJA, 10))
        l.append(f'  "P" -> "E{k}";')
    for k, (causa, raices) in enumerate(CAUSAS):
        l.append(caja(f"C{k}", causa, e.AZUL_CLARO, e.AZUL, 10))
        l.append(f'  "C{k}" -> "P";')
        for j, raiz in enumerate(raices):
            l.append(caja(f"R{k}{j}", raiz, "white", "#555555", 9))
            l.append(f'  "R{k}{j}" -> "C{k}";')
    l.append('  { rank=same; ' + " ".join(f'"E{k}";' for k in range(len(EFECTOS))) + " }")
    l.append("}")
    e.escribir_dot("arbol_problemas.dot", "\n".join(l) + "\n")


# ------------------------------------------------------------------ 1.1 Ishikawa (6M adaptado a servicios)
ESPINAS = [
    ("Métodos", ["Priorización a criterio", "Rutas por costumbre", "Sin procedimiento para deshacer"]),
    ("Mano de obra", ["Dependencia del despachador", "Capacitación informal"]),
    ("Medición", ["Sin indicadores de entrega", "Sin registro de fallidas"]),
    ("Medio ambiente", ["Crecimiento de pedidos en línea", "Tránsito urbano variable"]),
    ("Materiales (información)", ["Guías en hojas sin índice", "Datos de clientes dispersos"]),
    ("Máquinas (tecnología)", ["Sin sistema de información", "Sin cálculo de rutas"]),
]


def partir_texto(texto, ancho):
    filas, actual = [], ""
    for palabra in texto.split():
        if actual and len(actual) + 1 + len(palabra) > ancho:
            filas.append(actual)
            actual = palabra
        else:
            actual = f"{actual} {palabra}".strip()
    return "\n".join(filas + [actual])


def ishikawa():
    """Espina de pescado: tres espinas arriba y tres abajo, separadas 3.9 cm para que cada causa (en dos lineas como
    maximo) quepa entre una espina y la anterior."""
    plt = e.matplotlib_estilo()
    from matplotlib.patches import FancyBboxPatch

    figura = plt.figure(figsize=(e.cm(16), e.cm(10.5)))
    eje = figura.add_axes((0, 0, 1, 1))
    eje.set_xlim(0, 16)
    eje.set_ylim(0, 10.5)
    eje.axis("off")
    medio = 5.25
    eje.annotate("", xy=(13.15, medio), xytext=(0.3, medio), arrowprops={"arrowstyle": "-|>", "linewidth": 1.8, "color": e.NEGRO, "mutation_scale": 14})
    eje.add_patch(FancyBboxPatch((13.25, medio - 1.1), 2.7, 2.2, boxstyle="round,pad=0,rounding_size=0.15", facecolor=e.ROJO_CLARO,
                                 edgecolor=e.ROJO, linewidth=1.3))
    eje.text(14.6, medio, "Envíos lentos,\ncon errores y\nsin trazabilidad", ha="center", va="center", fontsize=10, fontweight="bold")
    for k, (categoria, causas) in enumerate(ESPINAS):
        arriba = k % 2 == 0
        x_base = 4.5 + 3.65 * (k // 2)
        y_fin = 9.7 if arriba else 0.8
        x_fin = x_base - 1.6
        eje.plot([x_fin, x_base + 0.6], [y_fin, medio], color=e.AZUL, linewidth=1.4)
        eje.text(x_fin, y_fin + (0.3 if arriba else -0.3), categoria, ha="center", va="center", fontsize=9, fontweight="bold", color=e.AZUL)
        for j, causa in enumerate(causas):
            fraccion = 0.2 + 0.28 * j
            cx = x_fin + (x_base + 0.6 - x_fin) * fraccion
            cy = y_fin + (medio - y_fin) * fraccion
            eje.plot([cx - 0.5, cx], [cy, cy], color="#555555", linewidth=0.9)
            eje.text(cx - 0.55, cy, partir_texto(causa, 15), ha="right", va="center", fontsize=8, linespacing=1.0)
    e.guardar_matplotlib(figura, "ishikawa.png", "scripts/amsi/diagramas.py")


# ------------------------------------------------------------------ 1.1 FODA
FODA = {
    "Fortalezas": ["Conocimiento del mercado local", "Flota propia pequeña y flexible", "Trato directo con los clientes"],
    "Debilidades": ["Procesos manuales y sin registro", "Decisiones dependientes de una persona",
                    "Sin indicadores de desempeño"],
    "Oportunidades": ["Crecimiento del comercio electrónico", "Herramientas de software libre sin costo de licencia",
                      "Disponibilidad de practicantes de Informática"],
    "Amenazas": ["Paqueterías nacionales con plataformas digitales", "Aumento del costo del combustible",
                 "Obligaciones de protección de datos personales"],
}


def foda():
    plt = e.matplotlib_estilo()
    figura = plt.figure(figsize=(e.cm(16), e.cm(10)))
    eje = figura.add_axes((0, 0, 1, 1))
    eje.set_xlim(0, 16)
    eje.set_ylim(0, 10)
    eje.axis("off")
    colores = {"Fortalezas": (e.VERDE_CLARO, e.VERDE), "Debilidades": (e.NARANJA_CLARO, e.NARANJA),
               "Oportunidades": (e.AZUL_CLARO, e.AZUL), "Amenazas": (e.ROJO_CLARO, e.ROJO)}
    posiciones = {"Fortalezas": (1.4, 5.2), "Debilidades": (8.7, 5.2), "Oportunidades": (1.4, 0.3), "Amenazas": (8.7, 0.3)}
    for nombre, (x, y) in posiciones.items():
        relleno, borde = colores[nombre]
        eje.add_patch(plt.Rectangle((x, y), 7.1, 4.6, facecolor=relleno, edgecolor=borde, linewidth=1.3))
        eje.text(x + 0.25, y + 4.2, nombre, fontsize=10, fontweight="bold", color=borde, va="center")
        for j, punto in enumerate(FODA[nombre]):
            eje.text(x + 0.3, y + 3.45 - 0.95 * j, "• " + partir_texto(punto, 38).replace("\n", "\n   "), fontsize=9, va="center")
    eje.text(0.7, 7.5, "Internos", rotation=90, ha="center", va="center", fontsize=9, fontweight="bold")
    eje.text(0.7, 2.6, "Externos", rotation=90, ha="center", va="center", fontsize=9, fontweight="bold")
    e.guardar_matplotlib(figura, "foda.png", "scripts/amsi/diagramas.py")


# ------------------------------------------------------------------ 1.2 Teoria General de Sistemas
def sistema_tgs():
    l = [e.dot_cabecera("Sistema segun la TGS", "TB", ", nodesep=0.2, ranksep=0.4, compound=true")]
    l.append(f'  subgraph cluster_entorno {{ label="Entorno: clientes, comercio electrónico, red vial de Monclova, marco legal"; '
             f'fontsize=10; style="rounded,dashed"; color="#555555";')
    l.append(caja("ent", "Entradas\\npedidos y paquetes\\ncatálogo de clientes\\nred de calles y flota\\nórdenes de los operadores",
                  e.GRIS_CLARO, "#555555", 10))
    l.append(f'    subgraph cluster_sistema {{ label="Sistema de gestión logística (subsistemas)"; fontsize=10; style=rounded; color="{e.AZUL}";')
    for k, sub in enumerate(["Recepción", "Despacho priorizado", "Catálogo de guías", "Asignación de carga", "Rutas y reparto", "Auditoría"]):
        l.append(caja(f"s{k}", sub, e.AZUL_CLARO, e.AZUL, 10, ancho=1.9))
    l.append('      "s0" -> "s1"; "s0" -> "s2"; "s1" -> "s3"; "s3" -> "s4"; "s1" -> "s5" [style=dashed]; "s3" -> "s5" [style=dashed]; "s4" -> "s5" [style=dashed];')
    l.append("    }")
    l.append(caja("sal", "Salidas\\nguías y folios\\npedido más urgente\\nhojas de ruta\\nentregas y reportes", e.VERDE_CLARO, e.VERDE, 10))
    l.append('  "retro" [shape=plaintext, label="retroalimentación:\\nindicadores, bitácora,\\nentregas fallidas", fontsize=10, '
             'fontcolor="#8a3f00"];')
    l.append('  { rank=same; "ent"; "retro"; }')
    l.append('  "ent" -> "retro" [style=invis];')
    l.append("  }")
    l.append('  "ent" -> "s0" [lhead=cluster_sistema];')
    l.append('  "s4" -> "sal";')
    # la etiqueta de la retroalimentacion es un nodo de texto dentro del entorno (como xlabel cruzaba su borde)
    l.append(f'  "sal" -> "ent" [color="{e.NARANJA}", style=bold, constraint=false];')
    l.append("}")
    e.escribir_dot("sistema_tgs.dot", "\n".join(l) + "\n")


# ------------------------------------------------------------------ 2.4 proceso metodologico
ETAPAS = [
    ("Fundamentación", ["Árbol de problemas", "Ishikawa y FODA", "Instrumentos de recolección", "Marcos teórico y legal"]),
    ("Planeación", ["Objetivos SMART", "Factibilidad (VPN, B/C)", "EDT, PERT/CPM y Gantt", "Registro de riesgos"]),
    ("Ejecución: análisis\\nestructurado", ["Actividades AS-IS y TO-BE", "ERS IEEE 830", "DFD niveles 0, 1 y 2", "Diccionario de datos",
                                            "Español estructurado y tablas de decisión"]),
    ("Ejecución: datos", ["ER de Chen", "Pata de gallo", "Normalización 1FN-3FN", "Esquema relacional"]),
    ("Ejecución: diseño\\norientado a objetos", ["Casos de uso", "Clases", "Secuencia y estados", "Componentes y despliegue"]),
    ("Evaluación", ["Consistencia modelo-código", "Trazabilidad", "ISO/IEC 25010", "PDCA"]),
]


def proceso_metodologico():
    l = [e.dot_cabecera("Proceso metodologico", "TB", ", nodesep=0.12, ranksep=0.3")]
    for k, (etapa, tecnicas) in enumerate(ETAPAS):
        color = e.AZUL if k < 2 else e.VERDE if k < 5 else e.NARANJA
        relleno = e.AZUL_CLARO if k < 2 else e.VERDE_CLARO if k < 5 else e.NARANJA_CLARO
        l.append(caja(f"e{k}", etapa, relleno, color, 10, ancho=2.1, extra=", height=0.8"))
        texto = "\\l".join(h(t) for t in tecnicas) + "\\l"
        l.append(f'  "t{k}" [shape=note, fontsize=9, style=filled, fillcolor=white, label="{texto}"];')
        l.append(f'  "e{k}" -> "t{k}" [arrowhead=none, style=dotted];')
        if k:
            l.append(f'  "e{k - 1}" -> "e{k}" [weight=10];')
        l.append(f'  {{ rank=same; "e{k}"; "t{k}"; }}')
    l.append('  "e5" -> "e2" [label="iteración", style=dashed, color="#8a3f00", fontcolor="#8a3f00", constraint=false];')
    l.append("}")
    texto = "\n".join(l) + "\n"
    e.escribir_dot("proceso_metodologico.dot", texto)


# ------------------------------------------------------------------ 3.3 arbol de decision de la asignacion de carga
def arbol_decision():
    l = [e.dot_cabecera("Arbol de decision", "TB", ", nodesep=0.2, ranksep=0.3")]
    pregunta = 'shape=diamond, style=filled, fillcolor=white, fontsize=9, margin="0.02,0.02"'
    accion = f'shape=box, style="filled,rounded", fontsize=9'
    nodos = [
        ("q0", "¿Hay un pedido\\nsiguiente?", pregunta), ("q1", "¿Hay pendientes\\nde carga?", pregunta),
        ("o1", "origen:\\npendientes de carga", f'shape=box, fontsize=9'), ("o2", "origen:\\ncola de despacho", f'shape=box, fontsize=9'),
        ("q2", "¿Hay vehículos\\nen la flota?", pregunta), ("q3", "¿Su peso excede al\\nvehículo más grande?", pregunta),
        ("q4", "¿Cabe en algún\\nvehículo en base?", pregunta),
        ("a0", "Terminar: se procesó\\ntoda la cola", f'{accion}, fillcolor="{e.VERDE_CLARO}"'),
        ("a1", "Detener: sin vehículos", f'{accion}, fillcolor="{e.ROJO_CLARO}"'),
        ("a2", "Cancelar por peso (auditoría)\\ny seguir con el siguiente", f'{accion}, fillcolor="{e.NARANJA_CLARO}"'),
        ("a3", "Detener sin adelantar:\\nel pedido queda al frente", f'{accion}, fillcolor="{e.ROJO_CLARO}"'),
        ("a4", "Asignar al vehículo en base con\\nmenor capacidad sobrante (best-fit;\\nlos vehículos en ruta se ignoran)\\ny seguir con el siguiente",
         f'{accion}, fillcolor="{e.AZUL_CLARO}"'),
    ]
    for n, t, a in nodos:
        l.append(f'  "{n}" [{a}, label="{t}"];')
    for a, b, r in (("q0", "a0", "no"), ("q0", "q1", "sí"), ("q1", "o1", "sí"), ("q1", "o2", "no"), ("o1", "q2", ""), ("o2", "q2", ""),
                    ("q2", "a1", "no"), ("q2", "q3", "sí"), ("q3", "a2", "sí"), ("q3", "q4", "no"), ("q4", "a3", "no"), ("q4", "a4", "sí")):
        l.append(f'  "{a}" -> "{b}" [label="{r}"];')
    l.append("}")
    e.escribir_dot("arbol_decision.dot", "\n".join(l) + "\n")
    e.escribir_elementos("arbol_decision", {"metodos": ["ServicioAsignacionCarga.AsignarPendientes", "ServicioAsignacionCarga.IntentarVerSiguiente",
                                                          "ServicioAsignacionCarga.ExcedeLaFlota", "ServicioAsignacionCarga.MejorAjuste",
                                                          "ServicioAsignacionCarga.IntentarRechazarPorPeso", "ServicioDespacho.IntentarVerSiguienteDeCarga"],
                                              "textos": [["src/Logistica.Servicios/AsignacionCarga/ServicioAsignacionCarga.cs", "MotivoDetencion.SinVehiculos"],
                                                         ["src/Logistica.Servicios/AsignacionCarga/ServicioAsignacionCarga.cs", "MotivoDetencion.NoCabeEnNingunVehiculo"],
                                                         ["src/Logistica.Servicios/AsignacionCarga/ServicioAsignacionCarga.cs", "MotivoDetencion.ColaVacia"],
                                                         ["src/Logistica.Servicios/AsignacionCarga/ServicioAsignacionCarga.cs", "vehiculo.Estado == EstadoVehiculo.EnBase"]]})


# ------------------------------------------------------------------ 3.4 modelo ER (Chen) y logico (pata de gallo)
# (entidad, [(atributo, clave)], clase del dominio)
ENTIDADES = [
    ("CLIENTE", [("id", True), ("nombre", False), ("código postal", False)], "Cliente"),
    ("PEDIDO", [("folio", True), ("fecha de registro", False), ("prioridad", False), ("estado", False)], "Pedido"),
    ("PAQUETE", [("número de guía", True), ("peso (kg)", False), ("prioridad", False)], "Paquete"),
    ("VEHÍCULO", [("placa", True), ("capacidad (kg)", False), ("estado", False)], "Vehiculo"),
    ("NODO", [("código", True), ("nombre", False), ("tipo", False), ("código postal", False)], "NodoDistribucion"),
]
# (relacion, entidad A, card A, entidad B, card B, atributos de la relacion)
RELACIONES = [
    ("registra", "CLIENTE", "1", "PEDIDO", "N", []), ("contiene", "PEDIDO", "1", "PAQUETE", "N", []),
    ("transporta", "VEHÍCULO", "1", "PEDIDO", "N", []), ("vive en", "CLIENTE", "N", "NODO", "1", []),
    ("tiene base en", "VEHÍCULO", "N", "NODO", "1", []), ("conecta", "NODO", "N", "NODO", "M", ["distancia (km)", "doble sentido"]),
]


POS_ENTIDAD = {"NODO": (4.0, 10.0), "VEHÍCULO": (11.4, 10.0), "CLIENTE": (4.0, 4.6), "PEDIDO": (11.4, 4.6), "PAQUETE": (11.4, 0.9)}
POS_RELACION = {"conecta": (4.0, 12.5), "tiene base en": (7.7, 10.0), "vive en": (4.0, 7.3), "transporta": (11.4, 7.3),
                "registra": (7.7, 4.6), "contiene": (11.4, 2.75)}
POS_ATRIBUTO = {
    ("NODO", "código"): (1.5, 10.7), ("NODO", "nombre"): (1.5, 9.3), ("NODO", "tipo"): (6.4, 11.2), ("NODO", "código postal"): (6.3, 8.7),
    ("VEHÍCULO", "placa"): (14.2, 11.3), ("VEHÍCULO", "capacidad (kg)"): (14.4, 10.0), ("VEHÍCULO", "estado"): (14.2, 8.7),
    ("CLIENTE", "id"): (1.5, 5.7), ("CLIENTE", "nombre"): (1.5, 4.6), ("CLIENTE", "código postal"): (1.8, 3.3),
    ("PEDIDO", "folio"): (14.2, 5.9), ("PEDIDO", "fecha de registro"): (14.3, 4.6), ("PEDIDO", "prioridad"): (8.7, 3.2),
    ("PEDIDO", "estado"): (14.2, 3.3), ("PAQUETE", "número de guía"): (7.9, 0.9), ("PAQUETE", "peso (kg)"): (14.2, 1.6),
    ("PAQUETE", "prioridad"): (14.2, 0.4), ("conecta", "distancia (km)"): (1.6, 12.9), ("conecta", "doble sentido"): (6.6, 12.9),
}


def er_chen():
    """Modelo ER conceptual en notacion de Chen (matplotlib, posiciones fijas): entidades en rectangulos, atributos en
    elipses (la clave subrayada), relaciones en rombos y cardinalidades junto a cada entidad."""
    plt = e.matplotlib_estilo()
    from matplotlib.patches import Ellipse, Polygon

    figura = plt.figure(figsize=(e.cm(16), e.cm(13.6)))
    eje = figura.add_axes((0, 0, 1, 1))
    eje.set_xlim(0, 16)
    eje.set_ylim(0, 13.6)
    eje.set_aspect("equal")
    eje.axis("off")

    def linea(a, b):
        eje.plot([a[0], b[0]], [a[1], b[1]], color="#333333", linewidth=0.9, zorder=1)

    for (dueno, atributo), (x, y) in POS_ATRIBUTO.items():
        centro = POS_ENTIDAD.get(dueno) or POS_RELACION[dueno]
        linea(centro, (x, y))
        ancho = 0.6 + 0.16 * len(atributo)
        eje.add_patch(Ellipse((x, y), ancho, 0.72, facecolor="white", edgecolor=e.NEGRO, linewidth=1.0, zorder=2))
        clave = any(atributo == a and k for ent, atrs, _ in ENTIDADES if ent == dueno for a, k in atrs)
        texto = eje.text(x, y, atributo, ha="center", va="center", fontsize=9, zorder=3)
        if clave:
            eje.plot([x - 0.075 * len(atributo), x + 0.075 * len(atributo)], [y - 0.17, y - 0.17], color=e.NEGRO, linewidth=0.8, zorder=3)
        del texto
    for relacion, a, ca, b, cb, _ in RELACIONES:
        rx, ry = POS_RELACION[relacion]
        for entidad, card, desplaza in ((a, ca, -0.35), (b, cb, 0.35)):
            ex, ey = POS_ENTIDAD[entidad]
            if a == b:  # relacion recursiva: dos lineas separadas
                ex += desplaza
            linea((ex, ey), (rx, ry))
            # cardinalidad junto al borde de la entidad, del lado de la relacion
            import math

            dx, dy = rx - ex, ry - ey
            largo = math.hypot(dx, dy)
            ux, uy = dx / largo, dy / largo
            t = min(1.15 / abs(ux) if ux else 1e9, 0.4 / abs(uy) if uy else 1e9) + 0.3
            eje.text(ex + ux * t - uy * 0.22, ey + uy * t + ux * 0.22, card, fontsize=10, fontweight="bold", zorder=4, color=e.ROJO,
                     ha="center", va="center")
        w, hh = 0.5 + 0.15 * len(relacion), 0.55
        eje.add_patch(Polygon([(rx - w, ry), (rx, ry + hh), (rx + w, ry), (rx, ry - hh)], closed=True, facecolor=e.AMARILLO_CLARO,
                              edgecolor=e.NEGRO, linewidth=1.0, zorder=2))
        eje.text(rx, ry, relacion, ha="center", va="center", fontsize=9, zorder=3)
    for entidad, (x, y) in POS_ENTIDAD.items():
        eje.add_patch(plt.Rectangle((x - 1.15, y - 0.4), 2.3, 0.8, facecolor=e.AZUL_CLARO, edgecolor=e.AZUL, linewidth=1.4, zorder=2))
        eje.text(x, y, entidad, ha="center", va="center", fontsize=10, fontweight="bold", zorder=3)
    e.guardar_matplotlib(figura, "er_chen.png", "scripts/amsi/diagramas.py")
    e.escribir_elementos("er_chen", {"clases": [c for _, _, c in ENTIDADES] + ["ConexionVial"]})


# Esquema relacional en 3FN: (tabla, [(columna, tipo, PK, FK)], estructura que la implementa hoy)
TABLAS = [
    ("cliente", [("id_cliente", "INTEGER", True, None), ("nombre", "VARCHAR(100)", False, None),
                 ("codigo_nodo_domicilio", "VARCHAR(6)", False, "nodo")]),
    ("nodo", [("codigo_nodo", "VARCHAR(6)", True, None), ("nombre", "VARCHAR(60)", False, None),
              ("tipo", "VARCHAR(15)", False, None), ("codigo_postal", "CHAR(5)", False, None)]),
    ("conexion_vial", [("codigo_origen", "VARCHAR(6)", True, "nodo"), ("codigo_destino", "VARCHAR(6)", True, "nodo"),
                       ("distancia_km", "DECIMAL(7,2)", False, None), ("doble_sentido", "BOOLEAN", False, None)]),
    ("pedido", [("folio", "BIGINT", True, None), ("id_cliente", "INTEGER", False, "cliente"), ("fecha_registro", "TIMESTAMP", False, None),
                ("estado", "VARCHAR(20)", False, None), ("placa", "VARCHAR(9)", False, "vehiculo")]),
    ("paquete", [("numero_guia", "VARCHAR(15)", True, None), ("folio", "BIGINT", False, "pedido"), ("peso_kg", "DECIMAL(7,2)", False, None),
                 ("prioridad", "VARCHAR(8)", False, None)]),
    ("vehiculo", [("placa", "VARCHAR(9)", True, None), ("capacidad_kg", "DECIMAL(8,2)", False, None), ("estado", "VARCHAR(7)", False, None),
                  ("codigo_nodo_base", "VARCHAR(6)", False, "nodo")]),
]
# (tabla padre, tabla hija, cola, cabeza): cola en el padre, cabeza en el hijo (pata de gallo)
LIGAS = [("cliente", "pedido", "teetee", "crowodot"), ("pedido", "paquete", "teetee", "crowtee"), ("vehiculo", "pedido", "teeodot", "crowodot"),
         ("nodo", "cliente", "teetee", "crowodot"), ("nodo", "vehiculo", "teetee", "crowodot"), ("nodo", "conexion_vial", "teetee", "crowodot")]


def er_logico():
    l = [e.dot_cabecera("Modelo logico", "TB", ", nodesep=0.3, ranksep=0.55")]
    for tabla, columnas in TABLAS:
        filas = []
        for columna, tipo, pk, fk in columnas:
            marca = "PK" + (", FK" if fk else "") if pk else ("FK" if fk else "")
            nombre = f"<b>{columna}</b>" if pk else columna
            filas.append(f'<tr><td align="left" width="28">{marca}</td><td align="left">{nombre}</td><td align="left">{tipo}</td></tr>')
        l.append(f'  "{tabla}" [shape=none, margin=0, fontsize=9, label=<<table border="1" cellborder="0" cellspacing="0" cellpadding="3" color="{e.AZUL}">'
                 f'<tr><td colspan="3" bgcolor="{e.AZUL_CLARO}"><b>{tabla}</b></td></tr>{"".join(filas)}</table>>];')
    for padre, hija, cola, cabeza in LIGAS:
        l.append(f'  "{padre}" -> "{hija}" [dir=both, arrowtail={cola}, arrowhead={cabeza}, arrowsize=1.0];')
    l.append("}")
    e.escribir_dot("er_logico.dot", "\n".join(l) + "\n")
    e.escribir_elementos("er_logico", {"clases": [c for _, _, c in ENTIDADES] + ["ConexionVial"],
                                       "propiedades": [["Cliente", "Id"], ["Cliente", "Nombre"], ["Cliente", "NodoDomicilio"],
                                                       ["NodoDistribucion", "Codigo"], ["NodoDistribucion", "Tipo"], ["NodoDistribucion", "CodigoPostal"],
                                                       ["ConexionVial", "CodigoOrigen"], ["ConexionVial", "CodigoDestino"], ["ConexionVial", "DistanciaKm"],
                                                       ["ConexionVial", "DobleSentido"], ["Pedido", "Folio"], ["Pedido", "FechaRegistro"], ["Pedido", "Estado"],
                                                       ["Paquete", "NumeroGuia"], ["Paquete", "PesoKg"], ["Paquete", "Prioridad"], ["Vehiculo", "Placa"],
                                                       ["Vehiculo", "CapacidadKg"], ["Vehiculo", "Estado"], ["Vehiculo", "CodigoNodoBase"]]})


# ------------------------------------------------------------------ 3.6 mapa de navegacion
def mapa_navegacion():
    with open(os.path.join(RAIZ, "src", "Logistica.Web", "wwwroot", "js", "app.js"), encoding="utf-8") as archivo:
        codigo = archivo.read()
    rutas = re.search(r"const paginas = \{([^}]*)\}", codigo).group(1).replace(" ", "").split(",")
    l = [e.dot_cabecera("Mapa de navegacion", "LR", ", nodesep=0.12, ranksep=0.6")]
    l.append(caja("inicio", "index.html\\n(menú lateral, siempre visible)", e.GRIS_CLARO, "#555555", 10))
    descripcion = {"dashboard": "Indicadores y flota", "pedidos": "Alta, consulta, filtros\\ny búsqueda de guía",
                   "clientes": "Altas, cambios y bajas\\nde clientes", "despacho": "Buffer y montículo\\nanimados",
                   "red": "Mapa y Dijkstra\\nanimado", "flota": "Vehículos, asignación\\ny reparto", "auditoria": "Pilas y bitácora"}
    usadas = [r for r in descripcion if r in rutas]
    for r in usadas:
        l.append(caja(r, f"#/{r}\\n{descripcion[r]}", e.AZUL_CLARO, e.AZUL, 9))
        l.append(f'  "inicio" -> "{r}";')
    l.append(caja("api", "API HTTP /api/* (JSON)\\nmisma sesión compartida", e.AMARILLO_CLARO, "#555555", 9))
    for r in usadas:
        l.append(f'  "{r}" -> "api" [style=dashed, arrowhead=vee, color="#777777"];')
    l.append("}")
    e.escribir_dot("mapa_navegacion.dot", "\n".join(l) + "\n")
    e.escribir_elementos("mapa_navegacion", {"textos": [["src/Logistica.Web/wwwroot/js/app.js", r] for r in usadas]})
    return usadas


# ------------------------------------------------------------------ 4.5 PDCA
PDCA = [("Planear", "Definir metas medibles (RNF, riesgos, plan)", e.AZUL_CLARO, e.AZUL),
        ("Hacer", "Construir por fases, con pruebas y un commit por fase", e.VERDE_CLARO, e.VERDE),
        ("Verificar", "CI, cobertura, banco de pruebas y verificadores", e.NARANJA_CLARO, e.NARANJA),
        ("Actuar", "Corregir defectos y actualizar el plan", e.ROJO_CLARO, e.ROJO)]


def pdca():
    """Ciclo PDCA: anillo de cuatro sectores con relleno claro y texto negro; la descripcion va partida en lineas cortas
    para que quepa dentro del anillo (entre los radios 2.2 y 5.4)."""
    plt = e.matplotlib_estilo()
    import math
    from matplotlib.patches import Wedge

    figura = plt.figure(figsize=(e.cm(12), e.cm(12)))
    eje = figura.add_axes((0, 0, 1, 1))
    eje.set_xlim(-6, 6)
    eje.set_ylim(-6, 6)
    eje.set_aspect("equal")
    eje.axis("off")
    for k, (fase, texto, relleno, borde) in enumerate(PDCA):
        inicio = 90 - 90 * (k + 1)
        eje.add_patch(Wedge((0, 0), 5.4, inicio, inicio + 90, width=3.2, facecolor=relleno, edgecolor=borde, linewidth=1.5))
        angulo = math.radians(inicio + 45)
        x, y = 3.85 * math.cos(angulo), 3.85 * math.sin(angulo)
        eje.text(x, y + 0.45, fase, ha="center", va="bottom", fontsize=11, fontweight="bold", color=borde)
        eje.text(x, y + 0.3, partir_texto(texto, 18), ha="center", va="top", fontsize=9, linespacing=1.1)
    eje.text(0, 0, "Mejora\ncontinua", ha="center", va="center", fontsize=11, fontweight="bold")
    e.guardar_matplotlib(figura, "pdca.png", "scripts/amsi/diagramas.py")


def main():
    arbol_problemas()
    ishikawa()
    foda()
    sistema_tgs()
    proceso_metodologico()
    arbol_decision()
    er_chen()
    er_logico()
    rutas = mapa_navegacion()
    pdca()
    print(f"  diagramas de AMSI: arbol de problemas, Ishikawa, FODA, TGS, metodologia, decision, ER, logico, navegacion ({len(rutas)} paginas) y PDCA")


if __name__ == "__main__":
    main()
