#!/usr/bin/env python3
"""Diagramas de secuencia UML del caso de uso "Asignar carga a la flota" (seccion 08), dibujados con matplotlib.

Los mensajes siguen los metodos reales del codigo:
  - consola: MenuFlota.Asignar -> ServicioAsignacionCarga.AsignarPendientes -> (por pedido) IntentarVerSiguienteDeCarga /
    IntentarVerSiguiente, MejorAjuste (best-fit), ServicioAuditoria.Ejecutar -> OperacionAsignarAVehiculo.Ejecutar ->
    ServicioDespacho.DespacharParaCarga / TomarSiguienteDeCarga, Vehiculo.Cargar, Pedido.CambiarEstado; la auditoria apila
    el registro, vacia rehacer y escribe la bitacora.
  - web: flota.js -> POST /api/flota/asignar (EndpointsFlota) -> SesionDemo.EjecutarAsync (SemaphoreSlim) -> servicios ->
    ConvertidorRed.Asignacion -> JSON.
Escribe docs/reporte/img/generadas/secuencia_asignar_carga.png y secuencia_asignar_carga_web.png.

Uso: python3 scripts/reporte/secuencia.py
"""

import os

import matplotlib

matplotlib.use("Agg")
import matplotlib.pyplot as plt  # noqa: E402
from matplotlib.patches import FancyBboxPatch, Rectangle  # noqa: E402

RAIZ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SALIDA = os.path.join(RAIZ, "docs", "reporte", "img", "generadas")
PASO = 0.62

CONSOLA = {
    "titulo": "Secuencia: Asignar carga a la flota (consola)",
    "participantes": ["Supervisor\n(actor)", "MenuFlota", "ServicioAsignacion\nCarga", "ServicioDespacho", "OperacionAsignar\nAVehiculo",
                      "ServicioAuditoria", "Vehiculo", "Pedido"],
    "mensajes": [
        (0, 1, "opción «Asignar pedidos pendientes»", "llamada"),
        (1, 2, "AsignarPendientes()", "llamada"),
        (2, 3, "IntentarVerSiguienteDeCarga(out p) / IntentarVerSiguiente(out p)", "llamada"),
        (3, 2, "true, pedido p (y su origen)", "retorno"),
        (2, 2, "MejorAjuste(p.PesoTotalKg): vehículo EnBase con menor capacidad sobrante", "propio"),
        (2, 4, "new OperacionAsignarAVehiculo(despacho, v, p, origen)", "crear"),
        (2, 5, "Ejecutar(operacion)", "llamada"),
        (5, 4, "Ejecutar()", "llamada"),
        (4, 3, "DespacharParaCarga() / TomarSiguienteDeCarga()", "llamada"),
        (4, 6, "Cargar(p)", "llamada"),
        (4, 7, "CambiarEstado(AsignadoAVehiculo)", "llamada"),
        (5, 5, "_deshacer.Apilar(registro); _rehacer.Limpiar(); Registrar(bitácora)", "propio"),
        (2, 1, "ResultadoAsignacion (asignaciones, rechazados, motivo)", "retorno"),
        (1, 1, "Presentador.ResultadoAsignacion(...)", "propio"),
    ],
    "marcos": [("loop", "[mientras haya un pedido siguiente y quepa en algún vehículo]", 2, 11, 2, 7)],
}

WEB = {
    "titulo": "Secuencia: Asignar carga a la flota desde la versión web",
    "participantes": ["Navegador\n(flota.js)", "EndpointsFlota\nPOST /api/flota/asignar", "SesionDemo", "ServicioAsignacion\nCarga",
                      "ServicioAuditoria", "ConvertidorRed"],
    "mensajes": [
        (0, 1, "fetch POST /api/flota/asignar", "llamada"),
        (1, 2, "EjecutarAsync(e => ...)", "llamada"),
        (2, 2, "await _candado.WaitAsync()  (SemaphoreSlim(1, 1))", "propio"),
        (2, 3, "AsignarPendientes()", "llamada"),
        (3, 4, "Ejecutar(new OperacionAsignarAVehiculo(...)) por cada pedido", "llamada"),
        (4, 3, "operación apilada en deshacer y anotada en la bitácora", "retorno"),
        (3, 2, "ResultadoAsignacion", "retorno"),
        (2, 5, "Asignacion(resultado, estado)", "llamada"),
        (5, 2, "ResultadoAsignarDto (asignaciones, rechazados, motivo, flota)", "retorno"),
        (2, 2, "finally: _candado.Release()", "propio"),
        (2, 1, "ResultadoAsignarDto", "retorno"),
        (1, 0, "200 OK, application/json", "retorno"),
        (0, 0, "pintar(flota, cambiados); verRecorrido(placa)", "propio"),
    ],
    "marcos": [("ref", "Asignar carga (consola): despachar, best-fit, cargar y auditoría", 3, 5, 3, 4),
               ("critical", "[una petición a la vez sobre la sesión compartida]", 2, 9, 2, 5)],
}


def posiciones(d):
    """Altura de cada mensaje; antes del primer mensaje de cada marco se deja un hueco para su etiqueta."""
    inicios = {m[2] for m in d["marcos"]}
    ys, y = [], -0.75
    for k in range(len(d["mensajes"])):
        y -= PASO * (0.75 if k in inicios else 0)
        ys.append(y)
        y -= PASO
    return ys


def dibujar(d, ruta):
    n = len(d["participantes"])
    ys = posiciones(d)
    alto = -ys[-1] + 0.6
    fig, eje = plt.subplots(figsize=(1.75 * n + 1.2, alto * 0.9 + 1.0), dpi=150)
    eje.set_xlim(-0.6, n - 0.4)
    eje.set_ylim(-alto, 0.9)
    eje.axis("off")
    eje.set_title(d["titulo"], fontsize=11)
    for x, nombre in enumerate(d["participantes"]):
        eje.add_patch(FancyBboxPatch((x - 0.42, 0.05), 0.84, 0.7, boxstyle="round,pad=0.02", facecolor="#e6eefc", edgecolor="#1f5fd6"))
        eje.text(x, 0.4, nombre, ha="center", va="center", fontsize=7.2)
        eje.plot([x, x], [0.05, -alto + 0.2], linestyle="--", color="#9aa6bb", linewidth=0.8)
    y = lambda k: ys[k]  # noqa: E731
    for tipo, texto, desde, hasta, izquierda, derecha in d["marcos"]:
        y0, y1 = y(desde) + PASO * 0.85, y(hasta) - PASO * 0.45
        eje.add_patch(Rectangle((izquierda - 0.5, y1), derecha - izquierda + 1.0, y0 - y1, fill=False, edgecolor="#5b667a", linewidth=0.9))
        eje.text(izquierda - 0.47, y0 - 0.04, f"{tipo} {texto}", fontsize=6.5, va="top", color="#3c4659",
                 bbox={"facecolor": "white", "edgecolor": "#5b667a", "linewidth": 0.6, "pad": 1.5})
    for k, (a, b, texto, tipo) in enumerate(d["mensajes"]):
        yy = y(k)
        numero = f"{k + 1}. {texto}"
        if tipo == "propio":
            eje.annotate("", xy=(a + 0.02, yy - 0.2), xytext=(a + 0.02, yy), arrowprops={"arrowstyle": "-|>", "connectionstyle": "bar,fraction=-0.6", "color": "black", "linewidth": 0.8})
            eje.text(a + 0.2, yy - 0.08, numero, fontsize=6.8, va="center")
            continue
        estilo = {"llamada": ("-|>", "-"), "crear": ("-|>", "-"), "retorno": ("->", "--")}[tipo]
        eje.annotate("", xy=(b, yy), xytext=(a, yy), arrowprops={"arrowstyle": estilo[0], "linestyle": estilo[1], "color": "black", "linewidth": 0.9})
        eje.text((a + b) / 2, yy + 0.07, numero + (" «create»" if tipo == "crear" else ""), ha="center", va="bottom", fontsize=6.8)
    fig.tight_layout()
    fig.savefig(ruta)
    plt.close(fig)


def main():
    os.makedirs(SALIDA, exist_ok=True)
    for nombre, d in (("secuencia_asignar_carga.png", CONSOLA), ("secuencia_asignar_carga_web.png", WEB)):
        dibujar(d, os.path.join(SALIDA, nombre))
        print(f"  {nombre}: {len(d['participantes'])} participantes, {len(d['mensajes'])} mensajes")


if __name__ == "__main__":
    main()
