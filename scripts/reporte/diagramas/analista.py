#!/usr/bin/env python3
"""Diagramas del analista de sistemas (Graphviz): contexto y DFD nivel 1 (D1, D2), casos de uso por subsistema (D3),
modelo de dominio (D6), componentes y paquetes (D9), despliegue (D10), modelo logico de datos (D11) y EDT (G1).

Cada diagrama se escribe en docs/reporte/diagramas/<nombre>.dot junto con <nombre>.elementos.json: las clases,
propiedades, metodos, interfaces, endpoints y dependencias que nombra, para que verificar_diagramas.py compruebe que
existen en el codigo. Notacion del DFD: Yourdon/DeMarco (procesos circulares, almacenes entre dos lineas, entidades
externas rectangulares).

Uso: python3 scripts/reporte/diagramas/analista.py
"""

import json
import os
import re
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import estilo as e  # noqa: E402

h = e.html

# ------------------------------------------------------------------ D1 y D2: diagramas de flujo de datos

EXTERNAS = ["Cliente", "Recepcionista de almacén", "Despachador", "Transportista", "Supervisor / auditor"]

# Flujos del nivel 0 (entidad externa <-> sistema) y el proceso del nivel 1 que los atiende (balanceo).
FLUJOS = [
    ("Cliente", "entra", "pedido (paquetes, domicilio)", "1.0"),
    ("Cliente", "sale", "guía de rastreo", "3.0"),
    ("Cliente", "sale", "confirmación de entrega", "6.0"),
    ("Recepcionista de almacén", "entra", "consulta de guía", "3.0"),
    ("Recepcionista de almacén", "sale", "folio y guías", "1.0"),
    ("Despachador", "entra", "orden de despacho o cancelación", "2.0"),
    ("Despachador", "sale", "pedido más urgente", "2.0"),
    ("Transportista", "entra", "entrega confirmada o fallida", "6.0"),
    ("Transportista", "sale", "hoja de ruta", "5.0"),
    ("Supervisor / auditor", "entra", "solicitud de asignación", "4.0"),
    ("Supervisor / auditor", "entra", "deshacer / rehacer", "7.0"),
    ("Supervisor / auditor", "sale", "reporte de auditoría", "7.0"),
]

PROCESOS = [
    ("1.0", "Recepción", "ServicioRegistroPedidos"), ("2.0", "Despacho\npriorizado", "ServicioDespacho"),
    ("3.0", "Indexación\nde guías", "ServicioCatalogo"), ("4.0", "Asignación\nde carga", "ServicioAsignacionCarga"),
    ("5.0", "Cálculo\nde rutas", "ServicioRuteo"), ("6.0", "Reparto", "ServicioReparto"), ("7.0", "Auditoría", "ServicioAuditoria"),
]

ALMACENES = [
    ("D1", "Buffer de recepción", "IBufferRecepcion"), ("D2", "Cola de prioridad", "ColaPrioridad"),
    ("D3", "Catálogo (hash + AVL)", "ServicioCatalogo"), ("D4", "Red logística (grafo)", "RedLogistica"),
    ("D5", "Flota", "ServicioFlota"), ("D6", "Pilas y bitácora", "ServicioAuditoria"),
]

# Flujos internos del nivel 1: (desde, hacia, etiqueta).
INTERNOS = [
    ("1.0", "D1", "pedido registrado"), ("1.0", "3.0", "paquetes"), ("3.0", "D3", "guía indexada"), ("D3", "3.0", "paquete"),
    ("D1", "2.0", "pedido recibido"), ("2.0", "D2", "pedido en cola"), ("D2", "2.0", "raíz del montículo"),
    ("D2", "4.0", "siguiente por urgencia"), ("D5", "4.0", "capacidad disponible"), ("4.0", "D5", "pedido cargado"),
    ("D4", "5.0", "calles (km)"), ("D5", "6.0", "carga del vehículo"), ("6.0", "5.0", "paradas"), ("5.0", "6.0", "recorrido"),
    ("2.0", "7.0", "operación"), ("4.0", "7.0", "operación"), ("6.0", "7.0", "operación"), ("7.0", "D6", "registro"),
    ("D6", "7.0", "cima de la pila"),
]


def nodo_externa(nombre):
    return f'  "{nombre}" [shape=box, style=filled, fillcolor="{e.GRIS_CLARO}", label="{nombre}"];'


def contexto():
    lineas = [e.dot_cabecera("Contexto", "LR", ", ranksep=1.4, nodesep=0.25"),
              f'  "sistema" [shape=circle, width=1.8, fixedsize=true, style=filled, fillcolor="{e.AZUL_CLARO}", color="{e.AZUL}", '
              f'penwidth=1.8, label="0\\nPlataforma\\nde logística", fontsize=11];']
    for i, externa in enumerate(EXTERNAS):
        lineas.append(nodo_externa(externa))
    for externa, sentido, etiqueta, _ in FLUJOS:
        a, b = (externa, "sistema") if sentido == "entra" else ("sistema", externa)
        lineas.append(f'  "{a}" -> "{b}" [label="{etiqueta}"];')
    lineas.append('  { rank=same; "Cliente"; "Recepcionista de almacén"; "Despachador"; }')
    lineas.append("}")
    e.escribir_dot("dfd_contexto.dot", "\n".join(lineas) + "\n")
    e.escribir_elementos("dfd_contexto", {"clases": [p[2] for p in PROCESOS]})


def nodo_almacen(ident, nombre):
    return (f'  "{ident}" [shape=none, margin=0, label=<<table border="0" cellborder="1" cellspacing="0" cellpadding="3">'
            f'<tr><td sides="TB" bgcolor="{e.AMARILLO_CLARO}"><b>{ident}</b></td><td sides="TB" bgcolor="{e.AMARILLO_CLARO}">{h(nombre)}</td></tr></table>>];')


# Posiciones (cm) del DFD nivel 1, dibujado con matplotlib para controlar donde va cada etiqueta: los procesos siguen el
# flujo del pedido de izquierda a derecha y cada almacen queda junto al proceso que lo usa. "Cliente" aparece dos veces
# (entidad duplicada, marcada con *), como permite la notacion de Yourdon, para no cruzar todo el diagrama.
ANCHO_DFD, ALTO_DFD = 22.8, 14.6
POSICIONES = {
    "Cliente": (1.6, 13.6), "Recepcionista de almacén": (1.6, 7.9), "Despachador": (8.8, 1.2), "Supervisor / auditor": (16.2, 1.2),
    "Transportista": (21.3, 5.7), "Cliente*": (21.3, 11.2),
    "1.0": (5.6, 11.0), "3.0": (5.6, 4.8), "2.0": (9.6, 8.6), "4.0": (15.4, 12.6), "7.0": (13.4, 5.0), "6.0": (19.0, 8.8), "5.0": (18.4, 3.4),
    "D1": (8.4, 13.7), "D2": (12.4, 11.0), "D3": (2.6, 1.2), "D4": (20.4, 0.7), "D5": (19.6, 13.7), "D6": (12.6, 1.2),
}
# Posicion de la etiqueta a lo largo del flujo (0 = origen, 1 = destino) cuando el centro choca con otra.
POSICION_ETIQUETA = {
    ("3.0", "Cliente"): 0.72, ("Supervisor / auditor", "7.0"): 0.3, ("D5", "6.0"): 0.35, ("6.0", "Cliente*"): 0.62, ("Despachador", "2.0"): 0.25, ("2.0", "Despachador"): 0.4, ("7.0", "Supervisor / auditor"): 0.6,
    ("Supervisor / auditor", "4.0"): 0.42, ("6.0", "7.0"): 0.3, ("D2", "4.0"): 0.42,
}
RADIO_PROCESO = 1.15
EXTERNA = (2.9, 1.15)
ALMACEN_ALTO = 0.75


def nivel1():
    plt = e.matplotlib_estilo()
    figura = plt.figure(figsize=(e.cm(ANCHO_DFD), e.cm(ALTO_DFD)))
    ejes = figura.add_axes((0, 0, 1, 1))
    ejes.set_xlim(0, ANCHO_DFD)
    ejes.set_ylim(0, ALTO_DFD)
    ejes.set_aspect("equal")
    ejes.axis("off")
    formas = {}
    for ident, nombre, _ in PROCESOS:
        x, y = POSICIONES[ident]
        ejes.add_patch(plt.Circle((x, y), RADIO_PROCESO, facecolor=e.AZUL_CLARO, edgecolor=e.AZUL, linewidth=1.2, zorder=3))
        ejes.text(x, y, f"{ident}\n{nombre}", ha="center", va="center", fontsize=9, zorder=4)
        formas[ident] = ("circulo", x, y, RADIO_PROCESO)
    for ident, nombre, _ in ALMACENES:
        x, y = POSICIONES[ident]
        ancho = 0.95 + 0.17 * len(nombre)
        x0 = x - ancho / 2
        ejes.add_patch(plt.Rectangle((x0, y - ALMACEN_ALTO / 2), ancho, ALMACEN_ALTO, facecolor=e.AMARILLO_CLARO, edgecolor="none", zorder=3))
        for borde in (y - ALMACEN_ALTO / 2, y + ALMACEN_ALTO / 2):
            ejes.plot([x0, x0 + ancho], [borde, borde], color=e.NEGRO, linewidth=1.1, zorder=4)
        ejes.plot([x0 + 0.85, x0 + 0.85], [y - ALMACEN_ALTO / 2, y + ALMACEN_ALTO / 2], color=e.NEGRO, linewidth=0.8, zorder=4)
        ejes.text(x0 + 0.42, y, ident, ha="center", va="center", fontsize=9, fontweight="bold", zorder=5)
        ejes.text(x0 + 0.95, y, nombre, ha="left", va="center", fontsize=9, zorder=5)
        formas[ident] = ("caja", x, y, ancho / 2, ALMACEN_ALTO / 2)
    for externa in EXTERNAS + ["Cliente*"]:
        x, y = POSICIONES[externa]
        ancho, alto = EXTERNA
        ejes.add_patch(plt.Rectangle((x - ancho / 2, y - alto / 2), ancho, alto, facecolor=e.GRIS_CLARO, edgecolor=e.NEGRO, linewidth=1.1, zorder=3))
        etiqueta = externa.replace(" de almacén", "\nde almacén").replace(" / ", " /\n")
        ejes.text(x, y, etiqueta, ha="center", va="center", fontsize=9, zorder=4)
        formas[externa] = ("caja", x, y, ancho / 2, alto / 2)
    flujos = []
    for externa, sentido, etiqueta, proceso in FLUJOS:
        externa = "Cliente*" if externa == "Cliente" and proceso == "6.0" else externa
        flujos.append((externa, proceso, etiqueta) if sentido == "entra" else (proceso, externa, etiqueta))
    flujos += INTERNOS
    pares = {(a, b) for a, b, _ in flujos}
    for a, b, etiqueta in flujos:
        ancho = 10 if (a, b) == ("Supervisor / auditor", "7.0") else 18
        flecha(ejes, formas[a], formas[b], etiqueta, (b, a) in pares, POSICION_ETIQUETA.get((a, b), 0.5), ancho)
    e.guardar_matplotlib(figura, "dfd_nivel1.png", "scripts/reporte/diagramas/analista.py", letra_minima=8)
    externos1 = sorted((x[0], x[1], x[2]) for x in FLUJOS)
    e.escribir_elementos("dfd_nivel1", {"clases": [p[2] for p in PROCESOS] + [a[2] for a in ALMACENES],
                                        "balance": {"nivel0": [list(f) for f in externos1], "nivel1": [list(f) for f in externos1]}})


def borde(forma, dx, dy):
    """Punto del borde de la forma en la direccion (dx, dy) desde su centro."""
    import math

    largo = math.hypot(dx, dy)
    ux, uy = dx / largo, dy / largo
    if forma[0] == "circulo":
        return forma[1] + ux * forma[3], forma[2] + uy * forma[3]
    _, x, y, mx, my = forma
    t = min(mx / abs(ux) if ux else 1e9, my / abs(uy) if uy else 1e9)
    return x + ux * t, y + uy * t


def flecha(ejes, origen, destino, etiqueta, doble, t, ancho):
    """Flujo de datos: flecha recta entre bordes; si hay flujo en sentido contrario, ambos se separan 0.2 cm y cada
    etiqueta se alinea hacia su lado de la linea."""
    import math

    dx, dy = destino[1] - origen[1], destino[2] - origen[2]
    largo = math.hypot(dx, dy)
    nx, ny = -dy / largo, dx / largo
    separacion = 0.2 if doble else 0.0
    x0, y0 = borde(origen, dx, dy)
    x1, y1 = borde(destino, -dx, -dy)
    x0, y0, x1, y1 = x0 + nx * separacion, y0 + ny * separacion, x1 + nx * separacion, y1 + ny * separacion
    ejes.annotate("", xy=(x1, y1), xytext=(x0, y0), zorder=2,
                  arrowprops={"arrowstyle": "-|>", "color": "#333333", "linewidth": 0.9, "mutation_scale": 9, "shrinkA": 0, "shrinkB": 0})
    desplazamiento = 0.12 if doble else 0.0
    ha = va = "center"
    if doble and abs(nx) > 0.45:
        ha = "left" if nx > 0 else "right"
    if doble and abs(ny) > 0.45:
        va = "bottom" if ny > 0 else "top"
    ejes.text(x0 + (x1 - x0) * t + nx * desplazamiento, y0 + (y1 - y0) * t + ny * desplazamiento, partir_simple(etiqueta, ancho), fontsize=8,
              ha=ha, va=va, zorder=6, linespacing=1.0,
              bbox={"boxstyle": "round,pad=0.12", "facecolor": "white", "edgecolor": "none", "alpha": 0.9})


def partir_simple(texto, ancho):
    return partir(texto, ancho).replace("\\n", "\n").replace("&amp;", "&")


# ------------------------------------------------------------------ D3: casos de uso

COLUMNA_CM, FILA_CM, ELIPSE_CM, MARGEN_INFERIOR = 5.3, 1.55, (3.7, 1.25), 0.6


def casos_de_uso():
    """Un diagrama por subsistema, dibujado con matplotlib en las posiciones [columna, fila] de casos_uso.json: actores
    (monigote UML) a los lados, frontera del sistema, asociaciones lisas e include/extend punteadas con su estereotipo."""
    with open(os.path.join(e.REPORTE, "datos", "casos_uso.json"), encoding="utf-8") as archivo:
        datos = json.load(archivo)
    actores = {a["id"]: a["nombre"] for a in datos["actores"]}
    for sub in datos["subsistemas"]:
        casos = [c for c in datos["casos"] if c["subsistema"] == sub["id"]]
        diagrama_casos(sub, casos, actores, [r for r in datos["relaciones"] if r["desde"] in {c["id"] for c in casos}])
        nombre = os.path.splitext(sub["archivo"])[0]
        e.escribir_elementos(nombre, {"metodos": [m for c in casos for m in c["metodos"]], "endpoints": [x for c in casos for x in c["endpoints"]]})


def diagrama_casos(sub, casos, actores, relaciones):
    plt = e.matplotlib_estilo()
    columnas = max(c["pos"][0] for c in casos) + 1
    filas = max(c["pos"][1] for c in casos) + 1
    izquierda, derecha = 2.6, 2.6 if sub["derecha"] else 0.3
    x0 = izquierda + 0.4 + ELIPSE_CM[0] / 2
    ancho = x0 + (columnas - 1) * COLUMNA_CM + ELIPSE_CM[0] / 2 + 0.4 + derecha
    ancho = max(ancho, izquierda + derecha + 0.6 + 0.2 * len(sub["nombre"]))
    alto = filas * FILA_CM + 1.0 + MARGEN_INFERIOR
    figura = plt.figure(figsize=(e.cm(ancho), e.cm(alto)))
    ejes = figura.add_axes((0, 0, 1, 1))
    ejes.set_xlim(0, ancho)
    ejes.set_ylim(0, alto)
    ejes.axis("off")
    centro = {}
    for c in casos:
        x, y = x0 + c["pos"][0] * COLUMNA_CM, alto - 1.0 - c["pos"][1] * FILA_CM - FILA_CM / 2 + 0.1
        centro[c["id"]] = (x, y)
        ejes.add_patch(e.elipse(x, y, ELIPSE_CM))
        ejes.text(x, y, f"{c['id']}\n{partir_simple(c['nombre'], 20)}", ha="center", va="center", fontsize=9, zorder=4, linespacing=1.05)
    ejes.add_patch(plt.Rectangle((izquierda, MARGEN_INFERIOR), ancho - izquierda - derecha, alto - 0.15 - MARGEN_INFERIOR, fill=False, edgecolor=e.AZUL,
                                 linewidth=1.1, zorder=1))
    ejes.text(izquierda + 0.2, alto - 0.45, sub["nombre"], ha="left", va="center", fontsize=10, color=e.AZUL, fontweight="bold")
    for lado, ids in ((0, sub["izquierda"]), (1, sub["derecha"])):
        for a in ids:
            propios = [centro[c["id"]] for c in casos if a in c["actores"]]
            xa = 1.3 if lado == 0 else ancho - 1.3
            ya = sum(p[1] for p in propios) / len(propios)
            e.monigote(ejes, xa, ya, actores[a].replace(" de almacén", "\nde almacén").replace(" / ", " /\n"))
            for p in propios:
                # Cada asociacion llega a la punta de la elipse del lado del actor: asi no atraviesa otros casos.
                inicio = (xa + (0.45 if lado == 0 else -0.45), ya + 0.2)
                punta = (p[0] - ELIPSE_CM[0] / 2, p[1]) if lado == 0 else (p[0] + ELIPSE_CM[0] / 2, p[1])
                ejes.plot([inicio[0], punta[0]], [inicio[1], punta[1]], color="#333333", linewidth=0.9, zorder=2)
    for r in relaciones:
        a, b = centro[r["desde"]], centro[r["hacia"]]
        pa, pb = borde_elipse(a, b), borde_elipse(b, a)
        ejes.annotate("", xy=pb, xytext=pa, zorder=3, arrowprops={"arrowstyle": "->", "linestyle": (0, (4, 3)), "color": "#333333",
                                                               "linewidth": 0.9, "mutation_scale": 10, "shrinkA": 0, "shrinkB": 0})
        vertical = abs(pa[0] - pb[0]) < 0.3
        t = r.get("etiqueta_t", 0.5)
        ejes.text(pa[0] + (pb[0] - pa[0]) * t + (0.12 if vertical else 0), pa[1] + (pb[1] - pa[1]) * t + (0 if vertical else 0.18), f"«{r['tipo']}»",
                  fontsize=8, ha="left" if vertical else "center", va="center", zorder=5,
                  bbox={"boxstyle": "round,pad=0.08", "facecolor": "white", "edgecolor": "none", "alpha": 0.9})
    e.guardar_matplotlib(figura, sub["archivo"], "scripts/reporte/diagramas/analista.py", letra_minima=8)


def borde_elipse(centro, hacia):
    """Punto del borde de la elipse de un caso en direccion a otro punto."""
    import math

    dx, dy = hacia[0] - centro[0], hacia[1] - centro[1]
    a, b = ELIPSE_CM[0] / 2, ELIPSE_CM[1] / 2
    t = 1 / math.sqrt((dx / a) ** 2 + (dy / b) ** 2)
    return centro[0] + dx * t, centro[1] + dy * t


# ------------------------------------------------------------------ D6: modelo de dominio

DOMINIO = [
    ("Cliente", ["Id", "Nombre", "CodigoPostal", "NodoDomicilio"]),
    ("Pedido", ["Folio", "Prioridad", "Estado", "FechaRegistro", "PesoTotalKg"]),
    ("Paquete", ["NumeroGuia", "PesoKg", "Prioridad", "CodigoPostal"]),
    ("Vehiculo", ["Placa", "CapacidadKg", "CargaActualKg", "Estado", "CodigoNodoBase"]),
    ("NodoDistribucion", ["Codigo", "Nombre", "Tipo", "CodigoPostal"]),
    ("ConexionVial", ["CodigoOrigen", "CodigoDestino", "DistanciaKm", "DobleSentido"]),
    ("RegistroAuditoria", ["Numero", "Fecha", "Tipo", "Descripcion"]),
]
CONCEPTOS = {"Paquete": "Paquete", "RegistroAuditoria": "Operación de auditoría"}
ASOCIACIONES = [
    ("Cliente", "Pedido", "1", "0..*", "registra"), ("Pedido", "Paquete", "1", "1..*", "contiene"),
    ("Paquete", "Guía", "1", "1", "se rastrea con"), ("Vehiculo", "Pedido", "0..1", "0..*", "carga"),
    ("Cliente", "NodoDistribucion", "0..*", "1", "vive en"), ("Vehiculo", "NodoDistribucion", "0..*", "1", "tiene base en"),
    ("NodoDistribucion", "ConexionVial", "1", "0..*", "origen de"), ("RegistroAuditoria", "Pedido", "0..*", "0..1", "menciona"),
]


def dominio():
    lineas = [e.dot_cabecera("Modelo de dominio", "TB", ", nodesep=0.35, ranksep=0.55")]
    for clase, atributos in DOMINIO:
        nombre = CONCEPTOS.get(clase, clase)
        filas = "".join(f'<tr><td align="left">{a}</td></tr>' for a in atributos)
        lineas.append(f'  "{clase}" [shape=none, margin=0, label=<<table border="1" cellborder="0" cellspacing="0" cellpadding="2" '
                      f'bgcolor="{e.AZUL_CLARO}"><tr><td border="1" sides="B"><b>{h(nombre)}</b></td></tr>{filas}</table>>, fontsize=9];')
    lineas.append(f'  "Guía" [shape=none, margin=0, label=<<table border="1" cellborder="0" cellspacing="0" cellpadding="2" bgcolor="{e.AZUL_CLARO}">'
                  '<tr><td border="1" sides="B"><b>Guía</b></td></tr><tr><td align="left">número (GUIA-nnnnnn)</td></tr></table>>, fontsize=9];')
    for a, b, ma, mb, rol in ASOCIACIONES:
        lineas.append(f'  "{a}" -> "{b}" [arrowhead=none, taillabel="{ma}", headlabel="{mb}", label="{rol}", fontsize=9, labelfontsize=9];')
    lineas.append("}")
    e.escribir_dot("modelo_dominio.dot", "\n".join(lineas) + "\n")
    e.escribir_elementos("modelo_dominio", {"propiedades": [[c, a] for c, atrs in DOMINIO for a in atrs]})


# ------------------------------------------------------------------ D9: componentes

PROYECTOS = ["Logistica.Estructuras", "Logistica.Dominio", "Logistica.Servicios", "Logistica.Consola", "Logistica.Web",
             "Logistica.Benchmark", "Logistica.Tests"]
PUERTOS = {"Logistica.Web": "API HTTP /api/* (localhost:5080)", "Logistica.Consola": "CLI: --demo, --exportar-diagramas",
           "Logistica.Benchmark": "CSV de resultados"}
RE_REFERENCIA = re.compile(r'<ProjectReference\s+Include="[^"]*?([\w.]+)\.csproj"')
RE_INTERFAZ = re.compile(r"^\s*public\s+(?:partial\s+)?interface\s+(I\w+)", re.M)


def carpeta(proyecto):
    return os.path.join(e.RAIZ, "tests" if proyecto.endswith("Tests") else "src", proyecto)


def fuentes(proyecto):
    for raiz, directorios, archivos in os.walk(carpeta(proyecto)):
        directorios[:] = [d for d in directorios if d not in ("bin", "obj")]
        for nombre in archivos:
            if nombre.endswith(".cs"):
                with open(os.path.join(raiz, nombre), encoding="utf-8") as archivo:
                    yield archivo.read()


def componentes():
    """Componentes en notacion de caja negra (UML 2.5): cada proyecto con sus interfaces PROVISTAS (las interfaces
    publicas que declara) y REQUERIDAS (interfaces de los proyectos que referencia y que su codigo nombra), mas sus
    dependencias «use» leidas de los .csproj."""
    provistas, codigo, dependencias = {}, {}, []
    for proyecto in PROYECTOS:
        codigo[proyecto] = "\n".join(fuentes(proyecto))
        provistas[proyecto] = sorted(set(RE_INTERFAZ.findall(codigo[proyecto])))
        with open(os.path.join(carpeta(proyecto), proyecto + ".csproj"), encoding="utf-8") as archivo:
            dependencias += [(proyecto, destino) for destino in RE_REFERENCIA.findall(archivo.read())]
    lineas = [e.dot_cabecera("Componentes", "BT", ", nodesep=0.2, ranksep=0.5")]
    requeridas_todas = {}
    for proyecto in PROYECTOS:
        destinos = [d for o, d in dependencias if o == proyecto]
        requeridas = sorted({i for d in destinos for i in provistas[d] if re.search(r"\b" + i + r"\b", codigo[proyecto])})
        requeridas_todas[proyecto] = requeridas
        ofrece = provistas[proyecto] + ([PUERTOS[proyecto]] if proyecto in PUERTOS else [])
        filas = [f'<tr><td bgcolor="{e.AZUL_CLARO}" border="1" sides="B">«component»<br/><b>{proyecto}</b></td></tr>']
        if ofrece:
            filas.append(f'<tr><td align="left" balign="left"><i>«provided interfaces»</i><br/>{"<br/>".join(lista_corta(ofrece))}</td></tr>')
        if requeridas:
            filas.append(f'<tr><td align="left" balign="left" border="1" sides="T"><i>«required interfaces»</i><br/>{"<br/>".join(lista_corta(requeridas))}</td></tr>')
        lineas.append(f'  "{proyecto}" [shape=none, margin=0, fontsize=9, label=<<table border="1" cellborder="0" cellspacing="0" cellpadding="3" '
                      f'color="{e.AZUL}">{"".join(filas)}</table>>];')
    # Dependencias «use» (flecha punteada); las del proyecto de pruebas, que usa a todos, van en gris para no tapar las demas.
    for origen, destino in dependencias:
        gris = ', color="#9a9a9a"' if origen == "Logistica.Tests" else ""
        lineas.append(f'  "{origen}" -> "{destino}" [style=dashed, arrowhead=vee{gris}];')
    lineas.append('  { rank=same; "Logistica.Consola"; "Logistica.Web"; "Logistica.Benchmark"; "Logistica.Tests"; }')
    lineas.append("}")
    e.escribir_dot("componentes.dot", "\n".join(lineas) + "\n")
    e.escribir_elementos("componentes", {"interfaces": sorted({i for v in provistas.values() for i in v}),
                                         "dependencias": [list(d) for d in dependencias]})


def lista_corta(nombres, por_linea=2):
    """Agrupa nombres de interfaces de dos en dos para que la caja no sea muy ancha."""
    return [h(", ".join(nombres[i:i + por_linea])) for i in range(0, len(nombres), por_linea)]


# ------------------------------------------------------------------ D10: despliegue

def despliegue():
    lineas = [e.dot_cabecera("Despliegue", "TB", ", nodesep=0.25, ranksep=0.35, compound=true")]
    lineas.append(f'  subgraph cluster_equipo {{ label="«device» Equipo del usuario\\n(Linux o Windows, runtime .NET 10)"; '
                  f'fontsize=10; style=filled; fillcolor="{e.GRIS_CLARO}"; color="#555555";')
    lineas.append(f'    subgraph cluster_navegador {{ label="«execution environment»\\nNavegador"; fontsize=9; style=filled; fillcolor=white;')
    lineas.append(f'      "wwwroot" [shape=note, style=filled, fillcolor="{e.AMARILLO_CLARO}", label="«artifact»\\nwwwroot (HTML, CSS, JS)", fontsize=9]; }}')
    lineas.append(f'    subgraph cluster_kestrel {{ label="«execution environment»\\nKestrel, http://localhost:5080"; fontsize=9; style=filled; fillcolor=white;')
    for artefacto in ["Logistica.Web.dll", "Logistica.Servicios.dll", "Logistica.Dominio.dll", "Logistica.Estructuras.dll"]:
        lineas.append(f'      "{artefacto}" [shape=note, style=filled, fillcolor="{e.AZUL_CLARO}", label="«artifact»\\n{artefacto}", fontsize=9];')
    lineas.append(f'      "memoria" [shape=box, style="rounded,dashed", label="estado en memoria\\n(SesionDemo, sin base de datos)", fontsize=9]; }}')
    lineas.append(f'    subgraph cluster_terminal {{ label="«execution environment»\\nTerminal (ejecución alternativa)"; fontsize=9; style=filled; fillcolor=white;')
    lineas.append(f'      "Logistica.Consola.dll" [shape=note, style=filled, fillcolor="{e.AZUL_CLARO}", label="«artifact»\\nLogistica.Consola.dll", fontsize=9]; }}')
    lineas.append("  }")
    lineas += ['  "wwwroot" -> "Logistica.Web.dll" [label="HTTP/JSON\\n(loopback)", dir=both];',
               '  "Logistica.Web.dll" -> "Logistica.Servicios.dll";', '  "Logistica.Servicios.dll" -> "Logistica.Dominio.dll";',
               '  "Logistica.Dominio.dll" -> "Logistica.Estructuras.dll";', '  "Logistica.Web.dll" -> "memoria" [style=dashed, arrowhead=none];',
               '  "Logistica.Consola.dll" -> "Logistica.Servicios.dll" [style=dashed, label="«use»"];', "}"]
    e.escribir_dot("despliegue.dot", "\n".join(lineas) + "\n")
    e.escribir_elementos("despliegue", {"clases": ["SesionDemo"], "textos": [["src/Logistica.Web/Program.cs", "http://localhost:5080"]]})


# ------------------------------------------------------------------ D11: modelo logico de datos (entidad-relacion)

ENTIDADES = [
    ("CLIENTE", ["PK id", "nombre", "codigo_postal", "FK nodo_domicilio"], "TablaHash<int, Cliente> + ArregloDinamico (ServicioClientes)"),
    ("PEDIDO", ["PK folio", "FK cliente_id", "prioridad", "estado", "fecha_registro", "FK placa (si está cargado)"],
     "buffer (ColaCircular o ColaEnlazada), ColaPrioridad, ListaEnlazada de pendientes y ArregloDinamico del vehículo"),
    ("PAQUETE", ["PK numero_guia", "FK folio", "peso_kg", "prioridad"], "TablaHash<string, Paquete> + ArbolAvl + ArregloDinamico (ServicioCatalogo)"),
    ("VEHICULO", ["PK placa", "capacidad_kg", "estado", "FK nodo_base"], "TablaHash<string, Vehiculo> + ArregloDinamico (ServicioFlota)"),
    ("NODO", ["PK codigo", "nombre", "tipo", "codigo_postal"], "GrafoPonderado<string> + TablaHash<string, NodoDistribucion> (RedLogistica)"),
    ("CONEXION", ["PK, FK origen", "PK, FK destino", "distancia_km"], "lista de adyacencia del GrafoPonderado (ListaEnlazada<AristaPonderada>)"),
    ("REGISTRO_AUDITORIA", ["PK numero", "fecha", "tipo", "descripcion"], "ArregloDinamico (bitácora) + Pila de deshacer y de rehacer"),
]
RELACIONES = [("CLIENTE", "PEDIDO", "teetee", "crowodot"), ("PEDIDO", "PAQUETE", "teetee", "crowtee"),
              ("VEHICULO", "PEDIDO", "teeodot", "crowodot"), ("NODO", "CLIENTE", "teetee", "crowodot"),
              ("NODO", "VEHICULO", "teetee", "crowodot"), ("NODO", "CONEXION", "teetee", "crowodot")]


def entidad_relacion():
    lineas = [e.dot_cabecera("Modelo logico de datos", "TB", ", nodesep=0.3, ranksep=0.45")]
    for nombre, columnas, estructura in ENTIDADES:
        filas = "".join(f'<tr><td align="left">{h(c)}</td></tr>' for c in columnas)
        lineas.append(f'  "{nombre}" [shape=none, margin=0, fontsize=9, label=<<table border="1" cellborder="0" cellspacing="0" cellpadding="2">'
                      f'<tr><td bgcolor="{e.AZUL_CLARO}" border="1" sides="B"><b>{nombre}</b></td></tr>{filas}'
                      f'<tr><td align="left" bgcolor="{e.GRIS_CLARO}"><i>{partir(estructura, 34).replace(chr(92) + "n", "<br align=\'left\'/>")}</i></td></tr></table>>];')
    for a, b, cola, cabeza in RELACIONES:
        lineas.append(f'  "{a}" -> "{b}" [dir=both, arrowtail={cola}, arrowhead={cabeza}];')
    lineas.append("}")
    e.escribir_dot("modelo_datos.dot", "\n".join(lineas) + "\n")
    estructuras = ["TablaHash", "ArregloDinamico", "ColaCircular", "ColaEnlazada", "ColaPrioridad", "ListaEnlazada", "ArbolAvl",
                   "GrafoPonderado", "AristaPonderada", "Pila", "RedLogistica", "ServicioCatalogo", "ServicioClientes", "ServicioFlota"]
    e.escribir_elementos("modelo_datos", {"clases": estructuras})


# ------------------------------------------------------------------ G1: estructura de desglose del trabajo

def edt():
    """EDT (matplotlib): el proyecto arriba, sus fases en una fila y, bajo cada fase, sus paquetes de trabajo y su
    entregable en arbol con sangria (una linea vertical baja de la fase y una horizontal llega a cada paquete)."""
    with open(os.path.join(e.REPORTE, "supuestos", "cronograma.json"), encoding="utf-8") as archivo:
        fases = json.load(archivo)["fases"]
    plt = e.matplotlib_estilo()
    columna, separacion, sangria, linea = 2.72, 0.13, 0.28, 0.34
    ancho = len(fases) * columna + (len(fases) - 1) * separacion
    columnas = []
    for i, f in enumerate(fases, start=1):
        fase = [str(i)] + partir_simple(f["nombre"], 13).split("\n")
        paquetes = [partir_simple(f"{i}.{j} {t}", 15).split("\n")
                    for j, t in enumerate((f["A"], f["B"], "Entregable: " + f["entregable"]), start=1)]
        columnas.append((fase, paquetes))
    alto_fase = max(len(c[0]) for c in columnas) * linea + 0.3
    alto_paquetes = max(sum(len(p) * linea + 0.3 for p in c[1]) + 0.2 * 3 for c in columnas)
    alto = 1.0 + 0.45 + alto_fase + 0.3 + alto_paquetes + 0.1
    figura = plt.figure(figsize=(e.cm(ancho), e.cm(alto)))
    ejes = figura.add_axes((0, 0, 1, 1))
    ejes.set_xlim(0, ancho)
    ejes.set_ylim(0, alto)
    ejes.axis("off")
    caja(ejes, ancho / 2 - 4.5, alto - 0.85, 9.0, 0.8, "Proyecto integrador: plataforma de logística", e.AZUL, 10, "white", negrita=True)
    y_barra = alto - 1.2
    ejes.plot([columna / 2, ancho - columna / 2], [y_barra, y_barra], color="#333333", linewidth=0.9)
    ejes.plot([ancho / 2, ancho / 2], [y_barra, alto - 0.85], color="#333333", linewidth=0.9)
    for i, (fase, paquetes) in enumerate(columnas, start=1):
        x = (i - 1) * (columna + separacion)
        y_fase = y_barra - 0.25 - alto_fase
        ejes.plot([x + columna / 2, x + columna / 2], [y_barra, y_barra - 0.25], color="#333333", linewidth=0.9)
        caja(ejes, x, y_fase, columna, alto_fase, "\n".join(fase), e.AZUL_CLARO, 9, e.NEGRO, negrita=True)
        y = y_fase - 0.3
        for j, texto in enumerate(paquetes, start=1):
            alto_caja = len(texto) * linea + 0.3
            relleno = e.VERDE_CLARO if j == 3 else "white"
            caja(ejes, x + sangria, y - alto_caja, columna - sangria, alto_caja, "\n".join(texto), relleno, 8, e.NEGRO)
            ejes.plot([x + 0.12, x + sangria], [y - alto_caja / 2, y - alto_caja / 2], color="#333333", linewidth=0.9)
            ultimo = y - alto_caja / 2
            y -= alto_caja + 0.2
        ejes.plot([x + 0.12, x + 0.12], [y_fase, ultimo], color="#333333", linewidth=0.9)
    e.guardar_matplotlib(figura, "edt.png", "scripts/reporte/diagramas/analista.py", letra_minima=8)


def caja(ejes, x, y, ancho, alto, texto, relleno, tamano, color, negrita=False):
    from matplotlib.patches import FancyBboxPatch

    ejes.add_patch(FancyBboxPatch((x, y), ancho, alto, boxstyle="round,pad=0,rounding_size=0.12", facecolor=relleno,
                                  edgecolor=e.NEGRO, linewidth=0.9, zorder=2))
    ejes.text(x + ancho / 2, y + alto / 2, texto, ha="center", va="center", fontsize=tamano, color=color, zorder=3, linespacing=1.15,
              fontweight="bold" if negrita else "normal")


def partir(texto, ancho=46):
    palabras, filas, actual = [], [], ""
    for p in texto.split():
        # Un identificador mas largo que la linea (p. ej. Directory.Build.props) se corta despues de un punto.
        while len(p) > ancho and "." in p[:ancho]:
            corte = p[:ancho].rindex(".") + 1
            palabras.append(p[:corte])
            p = p[corte:]
        palabras.append(p)
    for p in palabras:
        if len(actual) + len(p) + 1 > ancho and actual:
            filas.append(actual)
            actual = p
        else:
            actual = f"{actual} {p}".strip()
    filas.append(actual)
    return "\\n".join(h(f) for f in filas)


def main():
    contexto()
    nivel1()
    casos_de_uso()
    dominio()
    componentes()
    despliegue()
    entidad_relacion()
    edt()
    print("  diagramas del analista: contexto, DFD nivel 1, 3 de casos de uso, dominio, componentes, despliegue, datos y EDT")


if __name__ == "__main__":
    main()
