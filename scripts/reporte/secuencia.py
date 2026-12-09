#!/usr/bin/env python3
"""Diagramas de secuencia UML de la version web (seccion 08), dibujados con matplotlib con el estandar grafico.

(a) Alta de pedido: api.js -> POST /api/pedidos (EndpointsPedidos) -> SesionDemo.EjecutarAsync (SemaphoreSlim) ->
    EstadoSesion.RegistrarManual -> ServicioRegistroPedidos.RegistrarManual (validacion, ServicioClientes.Obtener,
    GeneradorDatos.CrearPedido, Registrar: catalogo y buffer de recepcion con su compensacion) -> 201 Created.
(b) Asignacion de carga: flota.js -> POST /api/flota/asignar (EndpointsFlota) -> SesionDemo.EjecutarAsync ->
    ServicioAsignacionCarga.AsignarPendientes (siguiente pedido, best-fit, auditoria) -> OperacionAsignarAVehiculo ->
    ServicioDespacho / Vehiculo / Pedido -> ConvertidorRed.Asignacion -> 200 OK.

Los mensajes nombran metodos reales; cada diagrama deja docs/reporte/diagramas/<nombre>.elementos.json con ellos para
que verificar_diagramas.py compruebe que existen. Escribe docs/reporte/img/generadas/secuencia_alta_pedido_web.png y
secuencia_asignar_carga_web.png.

Uso: python3 scripts/reporte/secuencia.py
"""

import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "diagramas"))
import estilo as e  # noqa: E402

ANCHO_CM = 22.8
FILA_CM = 0.5
CABECERA_CM = 1.25
HUECO_MARCO_CM = 0.45  # lugar para la etiqueta de un marco antes de su primer mensaje

ALTA = {
    "archivo": "secuencia_alta_pedido_web.png",
    "participantes": ["Navegador\n(api.js)", ":Endpoints\nPedidos", ":SesionDemo", ":EstadoSesion", ":Servicio\nRegistroPedidos",
                      ":Servicio\nClientes", ":Generador\nDatos", ":Servicio\nCatalogo", ":Servicio\nDespacho", ":IBuffer\nRecepcion"],
    "mensajes": [
        (0, 1, "POST /api/pedidos {clienteId, paquetes}", "llamada"),
        (1, 2, "EjecutarAsync(e => Alta(e, solicitud))", "llamada"),
        (2, 2, "await _candado.WaitAsync()", "propio"),
        (2, 3, "RegistrarManual(clienteId, paquetes)", "llamada"),
        (3, 4, "RegistrarManual(clienteId, paquetes)", "llamada"),
        (4, 4, "Validado(paquete, i) por paquete", "propio"),
        (4, 5, "cliente = Obtener(clienteId)", "llamada"),
        (4, 6, "pedido = CrearPedido(cliente, pesos, prioridades)", "llamada"),
        (4, 7, "IntentarObtenerPorGuia(guia, out _)", "llamada"),
        (4, 7, "Registrar(paquete)", "llamada"),
        (4, 8, "RecibirPedido(pedido)", "llamada"),
        (8, 9, "Recibir(pedido)", "llamada"),
        (4, 7, "Eliminar(guia); throw", "llamada"),
        (8, 8, "_activos.Agregar(folio, pedido)", "propio"),
        (4, 3, "pedido", "retorno"),
        (3, 3, "Indexar(pedido)", "propio"),
        (3, 2, "ResultadoPedidoDto", "retorno"),
        (2, 2, "finally: _candado.Release()", "propio"),
        (1, 0, "201 Created + ResultadoPedidoDto (folio y guías)", "retorno"),
    ],
    # (operador, guarda, primer mensaje, ultimo mensaje, primer participante, ultimo participante)
    "marcos": [("critical", "[una petición a la vez]", 2, 17, 2, 9),
               ("loop", "[por cada paquete; guía repetida: ClaveDuplicadaException]", 8, 9, 4, 7),
               ("break", "[buffer lleno: DesbordamientoException]", 12, 12, 4, 7)],
    "metodos": ["SesionDemo.EjecutarAsync", "EstadoSesion.RegistrarManual", "ServicioRegistroPedidos.RegistrarManual",
                "ServicioRegistroPedidos.Validado", "ServicioClientes.Obtener", "GeneradorDatos.CrearPedido",
                "ServicioCatalogo.IntentarObtenerPorGuia", "ServicioCatalogo.Registrar", "ServicioCatalogo.Eliminar",
                "ServicioDespacho.RecibirPedido", "IBufferRecepcion.Recibir", "EstadoSesion.Indexar"],
    "campos": [["SesionDemo", "_candado"], ["ServicioDespacho", "_activos"]],
    "clases": ["EndpointsPedidos", "ResultadoPedidoDto", "ClaveDuplicadaException", "DesbordamientoException"],
    "endpoints": ["POST /api/pedidos"],
}

ASIGNACION = {
    "archivo": "secuencia_asignar_carga_web.png",
    "participantes": ["Navegador\n(api.js)", ":Endpoints\nFlota", ":SesionDemo", ":Servicio\nAsignacionCarga", ":Servicio\nDespacho",
                      ":Servicio\nAuditoria", ":Operacion\nAsignarAVehiculo", ":Vehiculo", ":Pedido", "Convertidor\nRed"],
    "mensajes": [
        (0, 1, "POST /api/flota/asignar", "llamada"),
        (1, 2, "EjecutarAsync(e => ...)", "llamada"),
        (2, 2, "await _candado.WaitAsync()", "propio"),
        (2, 3, "AsignarPendientes()", "llamada"),
        (3, 4, "IntentarVerSiguienteDeCarga / IntentarVerSiguiente", "llamada"),
        (4, 3, "pedido y su origen", "retorno"),
        (3, 3, "ExcedeLaFlota(...); MejorAjuste(flota, peso)", "propio"),
        (3, 6, "new OperacionAsignarAVehiculo(...)", "crear"),
        (3, 5, "Ejecutar(operacion)", "llamada"),
        (5, 6, "Ejecutar()", "llamada"),
        (6, 4, "DespacharParaCarga / TomarSiguienteDeCarga", "llamada"),
        (6, 7, "Cargar(pedido)", "llamada"),
        (6, 8, "CambiarEstado(AsignadoAVehiculo)", "llamada"),
        (5, 5, "_deshacer.Apilar(...); _rehacer.Limpiar()", "propio"),
        (3, 2, "ResultadoAsignacion", "retorno"),
        (2, 9, "Asignacion(resultado, estado)", "llamada"),
        (9, 2, "ResultadoAsignarDto", "retorno"),
        (2, 2, "finally: _candado.Release()", "propio"),
        (1, 0, "200 OK + ResultadoAsignarDto (asignaciones, flota)", "retorno"),
    ],
    "marcos": [("critical", "[una petición a la vez]", 2, 17, 2, 9),
               ("loop", "[IntentarVerSiguiente(out pedido, out origen) y el pedido cabe]", 4, 13, 3, 8)],
    "metodos": ["SesionDemo.EjecutarAsync", "ServicioAsignacionCarga.AsignarPendientes", "ServicioDespacho.IntentarVerSiguienteDeCarga",
                "ServicioDespacho.IntentarVerSiguiente", "ServicioAsignacionCarga.ExcedeLaFlota", "ServicioAsignacionCarga.MejorAjuste",
                "ServicioAsignacionCarga.IntentarVerSiguiente", "ServicioAuditoria.Ejecutar", "OperacionAsignarAVehiculo.Ejecutar",
                "ServicioDespacho.DespacharParaCarga", "ServicioDespacho.TomarSiguienteDeCarga", "Vehiculo.Cargar", "Pedido.CambiarEstado",
                "ConvertidorRed.Asignacion"],
    "campos": [["SesionDemo", "_candado"], ["ServicioAuditoria", "_deshacer"], ["ServicioAuditoria", "_rehacer"]],
    "clases": ["EndpointsFlota", "ResultadoAsignacion", "ResultadoAsignarDto"],
    "endpoints": ["POST /api/flota/asignar"],
}


def alturas(d):
    """Altura de cada mensaje; antes del primer mensaje de cada marco se deja lugar para su etiqueta."""
    ys, y = [], -CABECERA_CM - 0.45
    for k in range(len(d["mensajes"])):
        y -= HUECO_MARCO_CM * sum(1 for m in d["marcos"] if m[2] == k)
        ys.append(y)
        y -= FILA_CM * (1.3 if d["mensajes"][k][3] == "propio" else 1.0)
        y -= 0.3 * sum(1 for m in d["marcos"] if m[3] == k)  # el siguiente mensaje no toca el borde del marco
    return ys, y


def dibujar(d):
    plt = e.matplotlib_estilo()
    from matplotlib.patches import Rectangle

    n = len(d["participantes"])
    paso = ANCHO_CM / n
    xs = [paso * (i + 0.5) for i in range(n)]
    ys, fondo = alturas(d)
    alto = -fondo + 0.3
    figura = plt.figure(figsize=(e.cm(ANCHO_CM), e.cm(alto)))
    eje = figura.add_axes((0, 0, 1, 1))
    eje.set_xlim(0, ANCHO_CM)
    eje.set_ylim(-alto, 0)
    eje.axis("off")
    for x, nombre in zip(xs, d["participantes"]):
        eje.add_patch(Rectangle((x - paso * 0.46, -CABECERA_CM + 0.1), paso * 0.92, CABECERA_CM - 0.2, facecolor=e.AZUL_CLARO,
                                edgecolor=e.AZUL, linewidth=1.0, zorder=3))
        eje.text(x, -CABECERA_CM / 2, nombre, ha="center", va="center", fontsize=8, zorder=4, linespacing=1.05)
        eje.plot([x, x], [-CABECERA_CM + 0.1, -alto + 0.1], linestyle=(0, (4, 3)), color=e.GRIS, linewidth=0.8, zorder=1)
    for operador, guarda, desde, hasta, izquierda, derecha in d["marcos"]:
        anidado = sum(1 for m in d["marcos"] if m[2] < desde or (m[2] == desde and m[3] > hasta))
        y0 = ys[desde] + 0.36 + HUECO_MARCO_CM * (1 + sum(1 for m in d["marcos"] if m[2] == desde and m[3] < hasta)) - 0.05
        y1 = ys[hasta] - (0.48 if d["mensajes"][hasta][3] == "propio" else 0.15)
        x0, x1 = xs[izquierda] - paso * (0.42 - 0.04 * anidado), xs[derecha] + paso * (0.42 - 0.04 * anidado)
        eje.add_patch(Rectangle((x0, y1), x1 - x0, y0 - y1, fill=False, edgecolor="#444444", linewidth=0.9, zorder=2))
        eje.text(x0 + 0.05, y0 - 0.05, operador, fontsize=8, va="top", fontweight="bold", zorder=5,
                 bbox={"facecolor": "white", "edgecolor": "#444444", "linewidth": 0.7, "boxstyle": "square,pad=0.15"})
        eje.text(x0 + 0.25 + 0.17 * len(operador), y0 - 0.05, guarda, fontsize=8, va="top", zorder=5, color="#222222")
    for k, (a, b, texto, tipo) in enumerate(d["mensajes"]):
        y = ys[k]
        etiqueta = f"{k + 1}: {texto}"
        if tipo == "propio":
            eje.annotate("", xy=(xs[a] + 0.03, y - 0.32), xytext=(xs[a] + 0.03, y), zorder=4,
                         arrowprops={"arrowstyle": "-|>", "connectionstyle": "bar,fraction=-0.9", "color": e.NEGRO, "linewidth": 0.8,
                                     "mutation_scale": 8})
            derecha = a < n - 2  # cerca del borde derecho la etiqueta va a la izquierda de la linea de vida
            eje.text(xs[a] + (0.35 if derecha else -0.1), y - 0.04, etiqueta, fontsize=8, va="center", zorder=5,
                     ha="left" if derecha else "right", bbox={"facecolor": "white", "edgecolor": "none", "pad": 0.5, "alpha": 0.85})
            continue
        flecha = {"llamada": ("-|>", "-"), "crear": ("-|>", (0, (4, 3))), "retorno": ("->", (0, (4, 3)))}[tipo]
        eje.annotate("", xy=(xs[b], y), xytext=(xs[a], y), zorder=4,
                     arrowprops={"arrowstyle": flecha[0], "linestyle": flecha[1], "color": e.NEGRO, "linewidth": 0.9, "mutation_scale": 9})
        eje.text(min(xs[a], xs[b]) + 0.12, y + 0.05, etiqueta + (" «create»" if tipo == "crear" else ""), ha="left", va="bottom",
                 fontsize=8, zorder=5, bbox={"facecolor": "white", "edgecolor": "none", "pad": 0.3, "alpha": 0.85})
    e.guardar_matplotlib(figura, d["archivo"], "scripts/reporte/secuencia.py", letra_minima=8)
    nombre = os.path.splitext(d["archivo"])[0]
    e.escribir_elementos(nombre, {"metodos": d["metodos"], "campos": d["campos"], "clases": d["clases"], "endpoints": d["endpoints"]})


def main():
    for d in (ALTA, ASIGNACION):
        dibujar(d)
        print(f"  {d['archivo']}: {len(d['participantes'])} participantes, {len(d['mensajes'])} mensajes")


if __name__ == "__main__":
    main()
