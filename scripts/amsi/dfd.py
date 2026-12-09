#!/usr/bin/env python3
"""Diagramas de flujo de datos en notacion Gane-Sarson (seccion 3.3): contexto (nivel 0), nivel 1 y nivel 2 de los
procesos 2.0 (despacho priorizado) y 5.0 (calculo de rutas).

Notacion Gane-Sarson: proceso = rectangulo redondeado con una franja superior para su numero; almacen = rectangulo
abierto por la derecha con una casilla para su identificador; entidad externa = rectangulo con sombra; flujo = flecha
rotulada. Se dibujan con matplotlib en posiciones fijas (cm) para controlar donde va cada rotulo: Graphviz encima los
rotulos de 31 flujos. Cada diagrama deja un manifiesto docs/amsi/diagramas/<nombre>.elementos.json con las clases que lo
implementan y los flujos con entidades externas, para comprobar el balanceo entre niveles (verificar_modelos.py).

Uso: python3 scripts/amsi/dfd.py
"""

import json
import math
import os
import sys

RAIZ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
sys.path.insert(0, os.path.join(RAIZ, "scripts", "reporte", "diagramas"))
import estilo as e  # noqa: E402

e.IMAGENES = os.path.join(RAIZ, "docs", "amsi", "img", "generadas")
e.DIAGRAMAS = os.path.join(RAIZ, "docs", "amsi", "diagramas")

PROCESO = (2.6, 1.35)
ENTIDAD = (2.6, 1.0)
ALMACEN_ALTO = 0.62

# ------------------------------------------------------------------ catalogo comun (nivel 0 y nivel 1)
EXTERNAS = ["Cliente", "Recepcionista de almacén", "Despachador", "Transportista", "Supervisor / auditor"]
# (entidad, sentido, rotulo, proceso de nivel 1 que lo atiende): el balanceo exige los mismos flujos en ambos niveles.
FLUJOS_EXTERNOS = [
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
PROCESOS = {
    "1.0": ("Recepción", "ServicioRegistroPedidos"), "2.0": ("Despacho priorizado", "ServicioDespacho"),
    "3.0": ("Indexación de guías", "ServicioCatalogo"), "4.0": ("Asignación de carga", "ServicioAsignacionCarga"),
    "5.0": ("Cálculo de rutas", "ServicioRuteo"), "6.0": ("Reparto", "ServicioReparto"), "7.0": ("Auditoría", "ServicioAuditoria"),
}
ALMACENES = {
    "D1": ("Buffer de recepción", "IBufferRecepcion"), "D2": ("Cola de despacho", "ColaPrioridad"),
    "D3": ("Catálogo de guías", "ServicioCatalogo"), "D4": ("Red logística", "RedLogistica"),
    "D5": ("Flota", "ServicioFlota"), "D6": ("Bitácora e historial", "ServicioAuditoria"),
}
INTERNOS_N1 = [
    ("1.0", "D1", "pedido registrado"), ("1.0", "3.0", "paquetes"), ("3.0", "D3", "guía indexada"), ("D3", "3.0", "paquete"),
    ("D1", "2.0", "pedido recibido"), ("2.0", "D2", "pedido en cola"), ("D2", "2.0", "raíz del montículo"),
    ("D2", "4.0", "siguiente por urgencia"), ("D5", "4.0", "capacidad disponible"), ("4.0", "D5", "pedido cargado"),
    ("D4", "5.0", "calles (km)"), ("D5", "6.0", "carga del vehículo"), ("6.0", "5.0", "paradas"), ("5.0", "6.0", "recorrido"),
    ("2.0", "7.0", "operación"), ("4.0", "7.0", "operación"), ("6.0", "7.0", "operación"), ("7.0", "D6", "registro"),
    ("D6", "7.0", "cima de la pila"),
]


def partir(texto, ancho):
    filas, actual = [], ""
    for palabra in texto.split():
        if actual and len(actual) + 1 + len(palabra) > ancho:
            filas.append(actual)
            actual = palabra
        else:
            actual = f"{actual} {palabra}".strip()
    return "\n".join(filas + [actual])


class Lienzo:
    """Dibuja figuras Gane-Sarson en cm y recuerda su forma para recortar las flechas en el borde."""

    def __init__(self, ancho, alto):
        self.plt = e.matplotlib_estilo()
        self.figura = self.plt.figure(figsize=(e.cm(ancho), e.cm(alto)))
        self.eje = self.figura.add_axes((0, 0, 1, 1))
        self.eje.set_xlim(0, ancho)
        self.eje.set_ylim(0, alto)
        self.eje.set_aspect("equal")
        self.eje.axis("off")
        self.formas = {}

    def proceso(self, ident, nombre, x, y, tamano=PROCESO):
        from matplotlib.patches import FancyBboxPatch

        w, h = tamano
        self.eje.add_patch(FancyBboxPatch((x - w / 2, y - h / 2), w, h, boxstyle="round,pad=0,rounding_size=0.25",
                                          facecolor=e.AZUL_CLARO, edgecolor=e.AZUL, linewidth=1.2, zorder=3))
        self.eje.plot([x - w / 2, x + w / 2], [y + h / 2 - 0.42] * 2, color=e.AZUL, linewidth=1.0, zorder=4)
        self.eje.text(x, y + h / 2 - 0.21, ident, ha="center", va="center", fontsize=9, fontweight="bold", zorder=5)
        self.eje.text(x, y - 0.2, partir(nombre, 16), ha="center", va="center", fontsize=9, zorder=5, linespacing=1.05)
        self.formas[ident] = (x, y, w / 2, h / 2)

    def almacen(self, ident, nombre, x, y):
        ancho = 1.0 + 0.165 * len(nombre)
        x0, y0 = x - ancho / 2, y - ALMACEN_ALTO / 2
        self.eje.add_patch(self.plt.Rectangle((x0, y0), ancho, ALMACEN_ALTO, facecolor=e.AMARILLO_CLARO, edgecolor="none", zorder=3))
        for a, b in (((x0, y0), (x0 + ancho, y0)), ((x0, y0 + ALMACEN_ALTO), (x0 + ancho, y0 + ALMACEN_ALTO)),
                     ((x0, y0), (x0, y0 + ALMACEN_ALTO)), ((x0 + 0.85, y0), (x0 + 0.85, y0 + ALMACEN_ALTO))):
            self.eje.plot([a[0], b[0]], [a[1], b[1]], color=e.NEGRO, linewidth=1.1, zorder=4)
        self.eje.text(x0 + 0.42, y, ident, ha="center", va="center", fontsize=9, fontweight="bold", zorder=5)
        self.eje.text(x0 + 0.95, y, nombre, ha="left", va="center", fontsize=9, zorder=5)
        self.formas[ident] = (x, y, ancho / 2, ALMACEN_ALTO / 2)

    def entidad(self, ident, x, y, etiqueta=None, tamano=ENTIDAD):
        w, h = tamano
        self.eje.add_patch(self.plt.Rectangle((x - w / 2 + 0.08, y - h / 2 - 0.08), w, h, facecolor=e.GRIS, edgecolor="none", zorder=2))
        self.eje.add_patch(self.plt.Rectangle((x - w / 2, y - h / 2), w, h, facecolor=e.GRIS_CLARO, edgecolor=e.NEGRO, linewidth=1.1, zorder=3))
        texto = etiqueta or ident.replace(" de almacén", "\nde almacén").replace(" / ", " /\n")
        self.eje.text(x, y, texto, ha="center", va="center", fontsize=9, zorder=4, linespacing=1.05)
        self.formas[ident] = (x, y, w / 2, h / 2)

    def borde(self, ident, dx, dy):
        x, y, mx, my = self.formas[ident]
        largo = math.hypot(dx, dy)
        ux, uy = dx / largo, dy / largo
        t = min(mx / abs(ux) if ux else 1e9, my / abs(uy) if uy else 1e9)
        return x + ux * t, y + uy * t

    def flujo(self, a, b, rotulo, doble=False, t=0.5, ancho=18):
        xa, ya = self.formas[a][:2]
        xb, yb = self.formas[b][:2]
        dx, dy = xb - xa, yb - ya
        largo = math.hypot(dx, dy)
        nx, ny = -dy / largo, dx / largo
        sep = 0.2 if doble else 0.0
        x0, y0 = self.borde(a, dx, dy)
        x1, y1 = self.borde(b, -dx, -dy)
        x0, y0, x1, y1 = x0 + nx * sep, y0 + ny * sep, x1 + nx * sep, y1 + ny * sep
        self.eje.annotate("", xy=(x1, y1), xytext=(x0, y0), zorder=2,
                          arrowprops={"arrowstyle": "-|>", "color": "#333333", "linewidth": 0.9, "mutation_scale": 9, "shrinkA": 0, "shrinkB": 0})
        ha = va = "center"
        if doble and abs(nx) > 0.45:
            ha = "left" if nx > 0 else "right"
        if doble and abs(ny) > 0.45:
            va = "bottom" if ny > 0 else "top"
        desplazamiento = 0.12 if doble else 0.0
        self.eje.text(x0 + (x1 - x0) * t + nx * desplazamiento, y0 + (y1 - y0) * t + ny * desplazamiento, partir(rotulo, ancho),
                      fontsize=8, ha=ha, va=va, zorder=6, linespacing=1.0,
                      bbox={"boxstyle": "round,pad=0.12", "facecolor": "white", "edgecolor": "none", "alpha": 0.9})

    def limite(self, x0, y0, x1, y1, texto, abajo=False):
        """Frontera del proceso que se descompone (nivel 2)."""
        from matplotlib.patches import FancyBboxPatch

        self.eje.add_patch(FancyBboxPatch((x0, y0), x1 - x0, y1 - y0, boxstyle="round,pad=0,rounding_size=0.3", fill=False,
                                          edgecolor=e.AZUL, linewidth=1.0, linestyle=(0, (5, 3)), zorder=1))
        self.eje.text(x0 + 0.2, (y0 + 0.3) if abajo else (y1 - 0.3), texto, fontsize=9, color=e.AZUL, fontweight="bold", va="center", zorder=5)

    def guardar(self, nombre):
        e.guardar_matplotlib(self.figura, nombre + ".png", "scripts/amsi/dfd.py", letra_minima=8)


def flujos_con_dobles(flujos):
    pares = {(a, b) for a, b, _ in flujos}
    return [(a, b, r, (b, a) in pares) for a, b, r in flujos]


# ------------------------------------------------------------------ nivel 0
def contexto():
    """Nivel 0: el sistema como un solo proceso alto al centro y cada entidad a un lado, con sus flujos horizontales y
    paralelos (separados 0.75 cm), para que cada rotulo quede sobre su propia flecha."""
    lienzo = Lienzo(16.0, 12.0)
    lienzo.proceso("0", "Sistema de gestión logística", 8.0, 6.0, tamano=(2.6, 10.6))
    lugares = {"Cliente": (1.5, 9.6), "Recepcionista de almacén": (1.5, 6.0), "Despachador": (1.5, 2.4),
               "Transportista": (14.5, 8.6), "Supervisor / auditor": (14.5, 3.6)}
    for nombre, (x, y) in lugares.items():
        n = sum(1 for f in FLUJOS_EXTERNOS if f[0] == nombre)
        lienzo.entidad(nombre, x, y, tamano=(2.7, max(1.2, 0.75 * n + 0.35)))
    for nombre, (x, y) in lugares.items():
        propios = [(s_, r) for n, s_, r, _ in FLUJOS_EXTERNOS if n == nombre]
        izquierda = x < 8
        for k, (sentido, rotulo) in enumerate(propios):
            yy = y + (k - (len(propios) - 1) / 2) * 0.75 - 0.18
            borde_entidad = x + 1.35 if izquierda else x - 1.35
            borde_sistema = 8.0 - 1.3 if izquierda else 8.0 + 1.3
            a, b = (borde_entidad, borde_sistema) if sentido == "entra" else (borde_sistema, borde_entidad)
            lienzo.eje.annotate("", xy=(b, yy), xytext=(a, yy), zorder=2,
                                arrowprops={"arrowstyle": "-|>", "color": "#333333", "linewidth": 0.9, "mutation_scale": 9,
                                            "shrinkA": 0, "shrinkB": 0})
            lienzo.eje.text((a + b) / 2, yy + 0.06, partir(rotulo, 24), fontsize=8, ha="center", va="bottom", zorder=6, linespacing=1.0)
    lienzo.guardar("dfd_contexto")
    e.escribir_elementos("dfd_contexto", {"clases": [c for _, c in PROCESOS.values()],
                                         "flujos_externos": sorted([n, s_, r] for n, s_, r, _ in FLUJOS_EXTERNOS)})


def dibujar_paralelo(lienzo, a, b, rotulo, desplaza, t):
    xa, ya = lienzo.formas[a][:2]
    xb, yb = lienzo.formas[b][:2]
    dx, dy = xb - xa, yb - ya
    largo = math.hypot(dx, dy)
    nx, ny = -dy / largo, dx / largo
    ux, uy = dx / largo, dy / largo
    x0, y0 = recortar(lienzo.formas[a], xa + nx * desplaza, ya + ny * desplaza, ux, uy)
    x1, y1 = recortar(lienzo.formas[b], xb + nx * desplaza, yb + ny * desplaza, -ux, -uy)
    lienzo.eje.annotate("", xy=(x1, y1), xytext=(x0, y0), zorder=2,
                        arrowprops={"arrowstyle": "-|>", "color": "#333333", "linewidth": 0.9, "mutation_scale": 9, "shrinkA": 0, "shrinkB": 0})
    lienzo.eje.text(x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, partir(rotulo, 14), fontsize=8, ha="center", va="center", zorder=6,
                    linespacing=1.0, bbox={"boxstyle": "round,pad=0.12", "facecolor": "white", "edgecolor": "none", "alpha": 0.95})


def recortar(forma, px, py, ux, uy):
    """Punto donde la recta que parte de (px, py) en la direccion (ux, uy) sale del rectangulo de la forma."""
    cx, cy, mx, my = forma
    pasos = []
    for p, c, m, u in ((px, cx, mx, ux), (py, cy, my, uy)):
        if abs(u) > 1e-9:
            pasos.append(((c + m if u > 0 else c - m) - p) / u)
    s = min(x for x in pasos if x >= 0)
    return px + ux * s, py + uy * s


# ------------------------------------------------------------------ nivel 1
N1 = {
    "Cliente": (1.6, 13.6), "Recepcionista de almacén": (1.6, 7.9), "Despachador": (8.8, 1.2), "Supervisor / auditor": (16.2, 1.2),
    "Transportista": (21.3, 5.7), "Cliente*": (21.3, 11.2),
    "1.0": (5.6, 11.0), "3.0": (5.6, 4.8), "2.0": (9.6, 8.6), "4.0": (15.4, 12.6), "7.0": (13.4, 5.0), "6.0": (19.0, 8.8), "5.0": (18.4, 3.4),
    "D1": (8.4, 13.7), "D2": (12.4, 11.0), "D3": (2.6, 1.2), "D4": (20.4, 0.7), "D5": (19.6, 13.7), "D6": (12.6, 1.2),
}
T_N1 = {("3.0", "Cliente"): 0.72, ("Supervisor / auditor", "7.0"): 0.3, ("Despachador", "2.0"): 0.25, ("2.0", "Despachador"): 0.4,
        ("D5", "6.0"): 0.35, ("6.0", "Cliente*"): 0.62, ("7.0", "Supervisor / auditor"): 0.6, ("Supervisor / auditor", "4.0"): 0.42,
        ("6.0", "7.0"): 0.3, ("D2", "4.0"): 0.42}


def nivel1():
    lienzo = Lienzo(22.8, 14.6)
    for ident, (nombre, _) in PROCESOS.items():
        lienzo.proceso(ident, nombre, *N1[ident], tamano=(2.5, 1.5))
    for ident, (nombre, _) in ALMACENES.items():
        lienzo.almacen(ident, nombre, *N1[ident])
    for externa in EXTERNAS:
        lienzo.entidad(externa, *N1[externa], tamano=(2.9, 1.15))
    lienzo.entidad("Cliente*", *N1["Cliente*"], etiqueta="Cliente*", tamano=(2.9, 1.15))
    flujos = []
    for externa, sentido, rotulo, proceso in FLUJOS_EXTERNOS:
        externa = "Cliente*" if externa == "Cliente" and proceso == "6.0" else externa
        flujos.append((externa, proceso, rotulo) if sentido == "entra" else (proceso, externa, rotulo))
    for a, b, rotulo, doble in flujos_con_dobles(flujos + INTERNOS_N1):
        ancho = 10 if (a, b) == ("Supervisor / auditor", "7.0") else 18
        lienzo.flujo(a, b, rotulo, doble, T_N1.get((a, b), 0.5), ancho)
    lienzo.guardar("dfd_nivel1")
    externos = sorted([n, s, r] for n, s, r, _ in FLUJOS_EXTERNOS)
    e.escribir_elementos("dfd_nivel1", {"clases": [c for _, c in PROCESOS.values()] + [c for _, c in ALMACENES.values()],
                                       "flujos_externos": externos})


# ------------------------------------------------------------------ nivel 2
def nivel2_despacho():
    """2.0 Despacho priorizado: los flujos que cruzan la frontera son los que el nivel 1 asigna a 2.0 (balanceo); la
    orden del despachador del nivel 1 se descompone en orden de despacho y orden de cancelacion."""
    lienzo = Lienzo(16.0, 12.8)
    lienzo.limite(2.9, 1.9, 12.9, 10.9, "2.0 Despacho priorizado", abajo=True)
    for ident, nombre, x, y in (("2.1", "Procesar recepción", 4.9, 8.4), ("2.2", "Seleccionar el más urgente", 10.9, 8.4),
                                ("2.3", "Cancelar pedido", 7.9, 5.2), ("2.4", "Registrar la operación", 10.9, 3.2)):
        lienzo.proceso(ident, nombre, x, y)
    lienzo.almacen("D1", "Buffer de recepción", 3.2, 12.1)
    lienzo.almacen("D2", "Cola de despacho", 8.6, 12.1)
    lienzo.entidad("Despachador", 14.6, 5.9)
    lienzo.entidad("7.0 Auditoría", 14.6, 0.9, etiqueta="7.0 Auditoría\n(proceso)")
    for a, b, r, doble, t in (("D1", "2.1", "pedido recibido", False, 0.5), ("2.1", "D2", "pedido en cola", False, 0.45),
                              ("D2", "2.2", "raíz del montículo", False, 0.55), ("Despachador", "2.2", "orden de despacho", True, 0.4),
                              ("2.2", "Despachador", "pedido más urgente", True, 0.5), ("Despachador", "2.3", "orden de cancelación", False, 0.4),
                              ("2.3", "D2", "marca de cancelado", False, 0.5), ("2.2", "2.4", "pedido despachado", False, 0.74),
                              ("2.3", "2.4", "pedido cancelado", False, 0.45), ("2.4", "7.0 Auditoría", "operación", False, 0.5)):
        # la orden de despacho va en dos lineas para no tocar el flujo vertical 2.2 -> 2.4
        lienzo.flujo(a, b, r, doble, t, ancho=9 if r == "orden de despacho" else 18)
    lienzo.guardar("dfd_nivel2_despacho")
    e.escribir_elementos("dfd_nivel2_despacho", {
        "metodos": ["ServicioDespacho.ProcesarRecepcion", "ServicioDespacho.DespacharSiguiente", "ServicioDespacho.Cancelar",
                    "ServicioAuditoria.Ejecutar"],
        "frontera": sorted([["D1", "entra", "pedido recibido"], ["D2", "sale", "pedido en cola"], ["D2", "entra", "raíz del montículo"],
                            ["Despachador", "entra", "orden de despacho o cancelación"], ["Despachador", "sale", "pedido más urgente"],
                            ["7.0", "sale", "operación"]]),
        "proceso_padre": "2.0"})


def nivel2_rutas():
    """5.0 Calculo de rutas, con el almacen local D5.1 (cache de rutas), que solo usan los subprocesos de 5.0."""
    lienzo = Lienzo(16.0, 12.8)
    lienzo.limite(2.6, 1.9, 13.4, 10.9, "5.0 Cálculo de rutas")
    for ident, nombre, x, y in (("5.1", "Validar origen y destino", 4.6, 8.7), ("5.2", "Consultar la caché", 4.6, 5.3),
                                ("5.3", "Ejecutar Dijkstra", 11.4, 8.7), ("5.4", "Reconstruir el camino", 11.4, 4.8),
                                ("5.5", "Planificar el recorrido", 8.0, 2.95)):
        lienzo.proceso(ident, nombre, x, y)
    lienzo.almacen("D4", "Red logística", 8.0, 12.1)
    lienzo.almacen("D5.1", "Caché de rutas", 4.6, 3.0)
    lienzo.entidad("6.0 Reparto", 1.6, 0.9, etiqueta="6.0 Reparto\n(proceso)")
    lienzo.entidad("Transportista", 14.6, 0.9)
    for a, b, r, doble, t in (("6.0 Reparto", "5.5", "paradas", True, 0.5), ("5.5", "6.0 Reparto", "recorrido", True, 0.5),
                              ("5.5", "5.1", "par origen-destino", False, 0.62), ("D4", "5.1", "nodos", False, 0.5),
                              ("5.1", "5.2", "origen válido", False, 0.5), ("5.2", "D5.1", "resultado nuevo", True, 0.5),
                              ("D5.1", "5.2", "resultado guardado", True, 0.5), ("5.2", "5.3", "origen sin caché", False, 0.55),
                              ("D4", "5.3", "calles (km)", False, 0.5), ("5.3", "5.4", "distancias y predecesores", False, 0.5),
                              ("5.4", "5.5", "ruta mínima", False, 0.4), ("5.4", "Transportista", "hoja de ruta", False, 0.55)):
        lienzo.flujo(a, b, r, doble, t)
    lienzo.guardar("dfd_nivel2_rutas")
    e.escribir_elementos("dfd_nivel2_rutas", {
        "metodos": ["ServicioRuteo.CalcularRuta", "ServicioRuteo.PlanificarRecorrido", "Dijkstra.Calcular"],
        "campos": [["ServicioRuteo", "_cache"]],
        "frontera": sorted([["D4", "entra", "calles (km)"], ["6.0", "entra", "paradas"], ["6.0", "sale", "recorrido"],
                            ["Transportista", "sale", "hoja de ruta"]]),
        "proceso_padre": "5.0"})


def main():
    contexto()
    nivel1()
    nivel2_despacho()
    nivel2_rutas()
    # Flujos de nivel 1 que tocan a cada proceso, para el balanceo de los niveles 2 (verificar_modelos.py)
    flujos = []
    for n, s, r, p in FLUJOS_EXTERNOS:
        flujos.append([p, n, s, r])
    for a, b, r in INTERNOS_N1:
        flujos.append([a, b, "sale", r])
        flujos.append([b, a, "entra", r])
    with open(os.path.join(e.DIAGRAMAS, "dfd_balanceo.json"), "w", encoding="utf-8") as archivo:
        json.dump({"flujos_nivel1": flujos}, archivo, ensure_ascii=False, indent=1)
    print("  DFD (Gane-Sarson): contexto, nivel 1 y nivel 2 de 2.0 y 5.0")


if __name__ == "__main__":
    main()
