#!/usr/bin/env python3
"""Diagrama de actividades UML con carriles (D4): el ciclo completo de un pedido, desde la captura hasta la entrega,
repartido entre los actores y el sistema. Cada accion del sistema nombra el metodo que la realiza (comprobado por
verificar_diagramas.py con el manifiesto actividades_pedido.elementos.json).

Notacion: nodo inicial (circulo negro), acciones (rectangulos redondeados), decisiones y fusiones (rombos) con guardas
entre corchetes, final de flujo (circulo con aspa) y final de actividad (diana).

Uso: python3 scripts/reporte/diagramas/actividades.py
"""

import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import estilo as e  # noqa: E402

CARRILES = ["Recepcionista", "Sistema", "Despachador", "Supervisor", "Transportista"]
ANCHOS = [2.9, 4.3, 2.9, 2.9, 3.0]  # el carril del sistema es mas ancho: sus acciones nombran el metodo
CABECERA = 0.7
FILA = 0.98
ACCION_ALTO = 0.72
ROMBO = 0.42

# id: (tipo, carril, fila, texto). Tipos: inicio, accion, decision, fin (actividad), fin_flujo.
NODOS = {
    "ini": ("inicio", 0, 0, ""),
    "capturar": ("accion", 0, 1, "Capturar pedido\n(cliente y paquetes)"),
    "validar": ("accion", 1, 2, "Validar datos\n(RegistrarManual)"),
    "d_valido": ("decision", 1, 3, ""),
    "error": ("accion", 0, 3, "Ver el error\n(HTTP 400 o 409)"),
    "registrar": ("accion", 1, 4, "Indexar guías y encolar en\nel buffer (Registrar)"),
    "procesar": ("accion", 2, 5, "Procesar recepción"),
    "monticulo": ("accion", 1, 6, "Insertar en el montículo\n(ProcesarRecepcion)"),
    "d_cancelar": ("decision", 2, 7, ""),
    "cancelar": ("accion", 3, 7, "Cancelar pedido\n(Cancelar)"),
    "fin_cancelado": ("fin_flujo", 4, 7, ""),
    "despachar": ("accion", 2, 8, "Despachar el\nmás urgente"),
    "asignar": ("accion", 3, 9, "Asignar carga"),
    "mejor": ("accion", 1, 10, "Elegir vehículo best-fit\n(AsignarPendientes)"),
    "d_cabe": ("decision", 1, 11, ""),
    "pendiente": ("accion", 2, 11, "Queda pendiente\nde carga"),
    "iniciar": ("accion", 4, 12, "Iniciar ruta"),
    "dijkstra": ("accion", 1, 13, "Calcular recorrido\n(PlanificarRecorrido)"),
    "visitar": ("accion", 4, 14, "Visitar la parada"),
    "d_entregado": ("decision", 4, 15, ""),
    "confirmar": ("accion", 4, 16, "Confirmar entrega"),
    "fallida": ("accion", 1, 15, "Volver a Despachado\n(RegistrarEntregaFallida)"),
    "d_paradas": ("decision", 4, 17, ""),
    "finalizar": ("accion", 4, 18, "Finalizar ruta"),
    "fin": ("fin", 4, 19, ""),
}

# (desde, hacia, guarda, ruta). Ruta: None = ortogonal hacia abajo; ("lado", x) = sale por un costado hasta la columna x
# (cm) y entra al destino por arriba o por el costado.
FLUJOS = [
    ("ini", "capturar", "", None), ("capturar", "validar", "", None), ("validar", "d_valido", "", None),
    ("d_valido", "error", "[no]", "horizontal"), ("error", "capturar", "", ("izquierda", 0.07)),
    ("d_valido", "registrar", "[sí]", None), ("registrar", "procesar", "", None), ("procesar", "monticulo", "", None),
    ("monticulo", "d_cancelar", "", None), ("d_cancelar", "cancelar", "[cancelar]", "horizontal"),
    ("cancelar", "fin_cancelado", "", "horizontal"), ("d_cancelar", "despachar", "[despachar]", None),
    ("despachar", "asignar", "", None), ("asignar", "mejor", "", None), ("mejor", "d_cabe", "", None),
    ("d_cabe", "pendiente", "[no cabe]", "horizontal"), ("pendiente", "asignar", "", ("derecha_a", 3)),
    ("d_cabe", "iniciar", "[cabe]", None), ("iniciar", "dijkstra", "", None), ("dijkstra", "visitar", "", None),
    ("visitar", "d_entregado", "", None), ("d_entregado", "confirmar", "[sí]", None), ("d_entregado", "fallida", "[no]", "horizontal"),
    ("confirmar", "d_paradas", "", None), ("fallida", "d_paradas", "", None),
    ("d_paradas", "visitar", "[quedan]", ("derecha", 15.88), (14.78, -18.12, "left")),
    ("d_paradas", "finalizar", "[no quedan]", None, (14.42, -17.98, "right")),
    ("finalizar", "fin", "", None),
]

METODOS = ["ServicioRegistroPedidos.RegistrarManual", "ServicioRegistroPedidos.Registrar", "ServicioDespacho.ProcesarRecepcion",
           "ServicioDespacho.Cancelar", "ServicioAsignacionCarga.AsignarPendientes", "ServicioRuteo.PlanificarRecorrido",
           "ServicioReparto.RegistrarEntregaFallida"]


def x_carril(carril):
    return sum(ANCHOS[:carril])


def ancho_accion(nodo):
    return ANCHOS[NODOS[nodo][1]] - 0.3


def centro(nodo):
    _, carril, fila, _ = NODOS[nodo]
    return x_carril(carril) + ANCHOS[carril] / 2, -(CABECERA + FILA * (fila + 0.5))


def medio_alto(nodo):
    tipo = NODOS[nodo][0]
    return {"accion": ACCION_ALTO / 2, "decision": ROMBO / 2 + 0.03, "inicio": 0.13, "fin": 0.16, "fin_flujo": 0.16}[tipo]


def medio_ancho(nodo):
    tipo = NODOS[nodo][0]
    return {"accion": ancho_accion(nodo) / 2, "decision": ROMBO / 2 + 0.03, "inicio": 0.13, "fin": 0.16, "fin_flujo": 0.16}[tipo]


def dibujar_nodo(eje, plt, nodo):
    from matplotlib.patches import Circle, FancyBboxPatch, Polygon

    tipo, _, _, texto = NODOS[nodo]
    x, y = centro(nodo)
    if tipo == "inicio":
        eje.add_patch(Circle((x, y), 0.13, color=e.NEGRO, zorder=3))
    elif tipo == "fin":
        eje.add_patch(Circle((x, y), 0.16, fill=False, color=e.NEGRO, linewidth=1.1, zorder=3))
        eje.add_patch(Circle((x, y), 0.1, color=e.NEGRO, zorder=3))
    elif tipo == "fin_flujo":
        eje.add_patch(Circle((x, y), 0.16, facecolor="white", edgecolor=e.NEGRO, linewidth=1.1, zorder=3))
        d = 0.16 * 0.7
        eje.plot([x - d, x + d], [y - d, y + d], color=e.NEGRO, linewidth=1.0, zorder=4)
        eje.plot([x - d, x + d], [y + d, y - d], color=e.NEGRO, linewidth=1.0, zorder=4)
    elif tipo == "decision":
        r = ROMBO / 2 + 0.03
        eje.add_patch(Polygon([(x, y + r), (x + r, y), (x, y - r), (x - r, y)], closed=True, facecolor="white", edgecolor=e.NEGRO,
                              linewidth=1.0, zorder=3))
    else:
        sistema = NODOS[nodo][1] == 1
        eje.add_patch(FancyBboxPatch((x - ancho_accion(nodo) / 2, y - ACCION_ALTO / 2), ancho_accion(nodo), ACCION_ALTO,
                                     boxstyle="round,pad=0,rounding_size=0.15", facecolor=e.AZUL_CLARO if sistema else "white",
                                     edgecolor=e.AZUL if sistema else e.NEGRO, linewidth=1.0, zorder=3))
        eje.text(x, y, texto, ha="center", va="center", fontsize=8, zorder=4, linespacing=1.05)


def linea(eje, puntos, guarda="", posicion_guarda=None):  # noqa: D103
    xs, ys = [p[0] for p in puntos], [p[1] for p in puntos]
    eje.plot(xs[:-1] + [xs[-1]], ys[:-1] + [ys[-1]], color="#333333", linewidth=0.9, zorder=2)
    eje.annotate("", xy=puntos[-1], xytext=puntos[-2], zorder=2,
                 arrowprops={"arrowstyle": "-|>", "color": "#333333", "linewidth": 0.9, "mutation_scale": 8, "shrinkA": 0, "shrinkB": 0})
    if guarda:
        gx, gy = posicion_guarda or puntos[0]
        eje.text(gx, gy, guarda, fontsize=8, ha="left", va="center", zorder=5,
                 bbox={"facecolor": "white", "edgecolor": "none", "pad": 0.4, "alpha": 0.9})


def flujo(eje, a, b, guarda, ruta, lugar=None):
    xa, ya = centro(a)
    xb, yb = centro(b)
    if lugar:
        # guarda en un lugar fijo (x, y, alineacion) cuando el automatico se sale del carril
        flujo(eje, a, b, "", ruta)
        eje.text(lugar[0], lugar[1], guarda, fontsize=8, ha=lugar[2], va="center", zorder=5,
                 bbox={"facecolor": "white", "edgecolor": "none", "pad": 0.4, "alpha": 0.9})
        return
    if ruta == "horizontal":
        signo = 1 if xb > xa else -1
        inicio, fin = (xa + signo * medio_ancho(a), ya), (xb - signo * medio_ancho(b), yb)
        linea(eje, [inicio, fin], guarda, ((inicio[0] + 0.05) if signo > 0 else (fin[0] + 0.05), ya + 0.17))
    elif isinstance(ruta, tuple):
        lado, x = ruta
        if lado == "izquierda":
            puntos = [(xa - medio_ancho(a), ya), (x, ya), (x, yb), (xb - medio_ancho(b), yb)]
        elif lado == "derecha_a":
            # sube por la derecha del carril indicado y entra por la derecha del destino
            x = x_carril(x + 1) - 0.08
            puntos = [(xa + medio_ancho(a), ya), (x, ya), (x, yb), (xb + medio_ancho(b), yb)]
        else:
            puntos = [(xa + medio_ancho(a), ya), (x, ya), (x, yb), (xb + medio_ancho(b), yb)]
        linea(eje, puntos, guarda, (xa + medio_ancho(a) + 0.04, ya + 0.17))
    elif abs(xa - xb) < 0.01:
        linea(eje, [(xa, ya - medio_alto(a)), (xb, yb + medio_alto(b))], guarda, (xa + 0.08, ya - medio_alto(a) - 0.16))
    else:
        medio = yb + medio_alto(b) + 0.2
        puntos = [(xa, ya - medio_alto(a)), (xa, medio), (xb, medio), (xb, yb + medio_alto(b))]
        linea(eje, puntos, guarda, (xa + 0.08, ya - medio_alto(a) - 0.16))


def main():
    plt = e.matplotlib_estilo()
    filas = max(n[2] for n in NODOS.values()) + 1
    ancho = sum(ANCHOS)
    alto = CABECERA + FILA * filas + 0.1
    figura = plt.figure(figsize=(e.cm(ancho), e.cm(alto)))
    eje = figura.add_axes((0, 0, 1, 1))
    eje.set_xlim(0, ancho)
    eje.set_ylim(-alto, 0)
    eje.axis("off")
    for i, carril in enumerate(CARRILES):
        x0, w = x_carril(i), ANCHOS[i]
        if i == 1:
            eje.add_patch(plt.Rectangle((x0, -alto), w, alto, facecolor="#F4F8FC", edgecolor="none", zorder=0))
        eje.add_patch(plt.Rectangle((x0, -CABECERA), w, CABECERA, facecolor=e.GRIS_CLARO, edgecolor=e.NEGRO, linewidth=1.0, zorder=1))
        eje.add_patch(plt.Rectangle((x0, -alto), w, alto, fill=False, edgecolor=e.NEGRO, linewidth=1.0, zorder=1))
        eje.text(x0 + w / 2, -CABECERA / 2, carril, ha="center", va="center", fontsize=9, fontweight="bold", zorder=2)
    for a, b, guarda, ruta, *lugar in FLUJOS:
        flujo(eje, a, b, guarda, ruta, lugar[0] if lugar else None)
    for nodo in NODOS:
        dibujar_nodo(eje, plt, nodo)
    e.guardar_matplotlib(figura, "actividades_pedido.png", "scripts/reporte/diagramas/actividades.py", letra_minima=8)
    e.escribir_elementos("actividades_pedido", {"metodos": METODOS})
    print(f"  actividades: {len(NODOS)} nodos en {len(CARRILES)} carriles, {len(FLUJOS)} flujos")


if __name__ == "__main__":
    main()
